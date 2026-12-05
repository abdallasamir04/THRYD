using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.OrgStructure;

namespace SchoolManagement.Web.Services.Hr;

public sealed record HrGrantView(int Id, HrPermission Permission, HrGranteeKind Kind, string Grantee, string? GranteeDetail, HrScope Scope,
    IReadOnlyList<string> Holders, string? GrantedBy, DateTime GrantedAt, DateTime? RevokedAt, string? RevokedBy);

/// <summary>An existing module's own access rule, shown beside the HR permissions (read-only: each module keeps its rule).</summary>
public sealed record ModuleAccessView(string Module, string Href, string Rule, IReadOnlyList<string> Configured);

public sealed record HrPersonPermissions(int StaffId, string Name, IReadOnlyList<(HrPermissions.Info Info, string Reach)> Held);

public sealed record HrPermissionsPage(IReadOnlyList<HrGrantView> Active, IReadOnlyList<HrGrantView> Revoked, IReadOnlyList<(int Id, string Name)> Staff,
    IReadOnlyList<(int Id, string Title, string Unit, LeadershipRoleType RoleType, int Holders)> Positions, IReadOnlyList<(LeadershipRoleType Type, int Holders)> RoleTypes,
    IReadOnlyList<ModuleAccessView> Modules, HrPersonPermissions? Person);

public sealed class HrGrantForm
{
    public HrPermission[] Permissions { get; set; } = [];
    public HrGranteeKind Kind { get; set; } = HrGranteeKind.Position;
    public int? StaffMemberId { get; set; }
    public int? StaffPositionId { get; set; }
    public LeadershipRoleType? RoleType { get; set; }
    public HrScope Scope { get; set; } = HrScope.WholeSchool;
}

public interface IHrPermissionService
{
    Task<HrPermissionsPage> PageAsync(int? personId, CancellationToken ct = default);
    Task<ServiceResult> GrantAsync(HrGrantForm form, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(int grantId, CancellationToken ct = default);
}

/// <summary>
/// HR → Permissions: the Super Admin gives HR permissions to the school's own roles — an organizational position (whoever
/// holds it), a role type (every head of department, every floor supervisor…) or a named staff member — each with a scope.
/// There is no second role system: positions and role types are the organizational structure's, and sign-in roles are
/// unchanged. The other modules' access rules are listed read-only.
/// </summary>
public sealed class HrPermissionService(SchoolDbContext db, ICurrentUser currentUser, IOptionsMonitor<DutyAuditOptions> dutyAudit,
    IOptionsMonitor<OrgStructureOptions> orgStructure, IOptionsMonitor<StudentRecordsOptions> studentRecords, ISchoolTimeService? time = null) : IHrPermissionService
{
    public const string DeniedMessage = "Only the Super Admin can give or take away HR permissions.";
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    public async Task<HrPermissionsPage> PageAsync(int? personId, CancellationToken ct = default)
    {
        Ensure();
        var grants = await db.HrPermissionGrants.AsNoTracking().Include(g => g.StaffMember).Include(g => g.StaffPosition).ThenInclude(p => p!.Unit)
            .OrderBy(g => g.Permission).ThenBy(g => g.Id).ToListAsync(ct);
        var assignments = await db.StaffPositionAssignments.AsNoTracking().Where(a => a.IsCurrent && a.StaffMember.ArchivedAt == null)
            .Select(a => new { a.StaffPositionId, a.Position.RoleType, a.StaffMember.FullName }).ToListAsync(ct);

        HrGrantView View(HrPermissionGrant g)
        {
            var (grantee, detail, holders) = g.GranteeKind switch
            {
                HrGranteeKind.StaffMember => (g.StaffMember?.FullName ?? "—", g.StaffMember?.ArchivedAt is not null ? "Archived staff record" : "Staff member",
                    g.StaffMember is { ArchivedAt: null } s ? new List<string> { s.FullName } : []),
                HrGranteeKind.Position => (g.StaffPosition?.Title ?? "—", g.StaffPosition?.Unit.Name,
                    assignments.Where(a => a.StaffPositionId == g.StaffPositionId).Select(a => a.FullName).Distinct().Order().ToList()),
                _ => (HrPermissions.RoleTypeName(g.RoleType!.Value), "Every holder of this role type",
                    assignments.Where(a => a.RoleType == g.RoleType).Select(a => a.FullName).Distinct().Order().ToList()),
            };
            return new HrGrantView(g.Id, g.Permission, g.GranteeKind, grantee, detail, g.Scope, holders, g.GrantedBy, g.CreatedAt, g.RevokedAt, g.RevokedBy);
        }

        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct);
        var positions = await db.StaffPositions.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Unit.Tier.SortOrder).ThenBy(p => p.Unit.SortOrder).ThenBy(p => p.SortOrder)
            .Select(p => new { p.Id, p.Title, Unit = p.Unit.Name, p.RoleType }).ToListAsync(ct);
        var roleTypes = Enum.GetValues<LeadershipRoleType>()
            .Select(t => (t, assignments.Where(a => a.RoleType == t).Select(a => a.FullName).Distinct().Count())).ToList();

        HrPersonPermissions? person = null;
        if (personId is { } pid && staff.FirstOrDefault(s => s.Id == pid) is { } who)
        {
            var mine = await HrGrantResolver.GrantsOfAsync(db, pid, ct);
            var reach = await HrGrantResolver.ReachAsync(db, pid, mine, ct);
            person = new HrPersonPermissions(pid, who.FullName, HrPermissions.All.Where(i => reach.ContainsKey(i.Permission))
                .Select(i => (i, reach[i.Permission].All ? "Whole school" : $"{reach[i.Permission].StaffIds.Count} staff")).ToList());
        }

        return new HrPermissionsPage(grants.Where(g => g.RevokedAt is null).Select(View).ToList(),
            grants.Where(g => g.RevokedAt is not null).OrderByDescending(g => g.RevokedAt).Take(30).Select(View).ToList(),
            staff.Select(s => (s.Id, s.FullName)).ToList(),
            positions.Select(p => (p.Id, p.Title, p.Unit, p.RoleType, assignments.Count(a => a.StaffPositionId == p.Id))).ToList(),
            roleTypes, await ModulesAsync(ct), person);
    }

    public async Task<ServiceResult> GrantAsync(HrGrantForm form, CancellationToken ct = default)
    {
        Ensure();
        var r = new ServiceResult();
        var permissions = (form.Permissions ?? []).Distinct().Where(Enum.IsDefined).ToList();
        if (permissions.Count == 0) r.AddError("Permissions", "Choose at least one permission.");
        if (!Enum.IsDefined(form.Scope)) r.AddError("Scope", "Choose the scope.");
        var wholeOnly = permissions.Where(p => HrPermissions.Of(p).WholeSchoolOnly).ToList();
        if (form.Scope != HrScope.WholeSchool && wholeOnly.Count > 0)
            r.AddError("Scope", $"{string.Join(", ", wholeOnly.Select(p => HrPermissions.Of(p).Name))}: whole school only.");

        var grant = new HrPermissionGrant { GranteeKind = form.Kind, Scope = form.Scope };
        switch (form.Kind)
        {
            case HrGranteeKind.StaffMember:
                if (form.StaffMemberId is not { } sid || !await db.StaffMembers.AnyAsync(s => s.Id == sid && s.ArchivedAt == null, ct)) r.AddError("StaffMemberId", "Choose a staff member.");
                grant.StaffMemberId = form.StaffMemberId;
                break;
            case HrGranteeKind.Position:
                if (form.StaffPositionId is not { } pid || !await db.StaffPositions.AnyAsync(p => p.Id == pid && p.IsActive, ct)) r.AddError("StaffPositionId", "Choose a position.");
                grant.StaffPositionId = form.StaffPositionId;
                break;
            case HrGranteeKind.RoleType:
                if (form.RoleType is not { } rt || !Enum.IsDefined(rt)) r.AddError("RoleType", "Choose a role type.");
                grant.RoleType = form.RoleType;
                break;
            default:
                r.AddError("Kind", "Choose who the permission is for.");
                break;
        }
        if (!r.Succeeded) return r;

        var existing = await db.HrPermissionGrants.Where(g => g.RevokedAt == null && g.GranteeKind == grant.GranteeKind && g.Scope == grant.Scope
                && g.StaffMemberId == grant.StaffMemberId && g.StaffPositionId == grant.StaffPositionId && g.RoleType == grant.RoleType)
            .Select(g => g.Permission).ToListAsync(ct);
        var added = 0;
        foreach (var p in permissions.Where(p => !existing.Contains(p)))
        {
            db.HrPermissionGrants.Add(new HrPermissionGrant
            {
                Permission = p, GranteeKind = grant.GranteeKind, StaffMemberId = grant.StaffMemberId, StaffPositionId = grant.StaffPositionId,
                RoleType = grant.RoleType, Scope = grant.Scope, GrantedBy = currentUser.AccountName(),
            });
            added++;
        }
        if (added == 0) return ServiceResult.Fail("Permissions", "These permissions are already given with this scope.");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(added);
    }

    public async Task<ServiceResult> RevokeAsync(int grantId, CancellationToken ct = default)
    {
        Ensure();
        var g = await db.HrPermissionGrants.FirstOrDefaultAsync(x => x.Id == grantId, ct);
        if (g is null || g.RevokedAt is not null) return ServiceResult.Fail("", "This permission has already been taken away.");
        g.RevokedAt = _time.UtcNow;
        g.RevokedBy = currentUser.AccountName();
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(g.Id);
    }

    private void Ensure()
    {
        if (!currentUser.IsSuperAdmin) throw new UnauthorizedAccessException(DeniedMessage);
    }

    private async Task<IReadOnlyList<ModuleAccessView>> ModulesAsync(CancellationToken ct)
    {
        var ids = (dutyAudit.CurrentValue.AuthorizedStaffIds ?? []).Concat(orgStructure.CurrentValue.AuthorizedStaffIds ?? [])
            .Concat(studentRecords.CurrentValue.AuthorizedStaffIds ?? []).Distinct().ToList();
        var names = await db.StaffMembers.AsNoTracking().Where(s => ids.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, ct);

        IReadOnlyList<string> Listed(int[]? staff, string[]? positions, string[]? roles) =>
            [.. (staff ?? []).Select(i => names.TryGetValue(i, out var n) ? n : $"Staff #{i}"),
             .. (positions ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => $"Position: {p.Trim()}"),
             .. (roles ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => $"Sign-in role: {p.Trim()}")];

        var d = dutyAudit.CurrentValue;
        var o = orgStructure.CurrentValue;
        var s = studentRecords.CurrentValue;
        var floorTeam = await db.FloorStaffAssignments.AsNoTracking().Where(a => a.IsCurrent).Select(a => a.StaffMemberId).Distinct().CountAsync(ct);
        var floorAudit = await db.FloorAuditAccess.AsNoTracking().Select(a => a.StaffMemberId).Distinct().CountAsync(ct);
        return
        [
            new("Duties & Duty Audit", "/duties", "“DutyAudit” section of the app settings", Listed(d.AuthorizedStaffIds, d.AuthorizedPositions, d.AuthorizedRoles)),
            new("Management & Organizational Structure", "/management", "“OrgStructure” section of the app settings", Listed(o.AuthorizedStaffIds, o.AuthorizedPositions, o.AuthorizedRoles)),
            new("Students & Classes (editing)", "/students/hub", "“StudentRecords” section of the app settings", Listed(s.AuthorizedStaffIds, s.AuthorizedPositions, s.AuthorizedRoles)),
            new("Floor Management", "/floor-management", "Floor team assignments and Floor Audit access (Floor Management)",
                [$"{floorTeam} staff on a floor team", $"{floorAudit} staff with Floor Audit access"]),
        ];
    }
}
