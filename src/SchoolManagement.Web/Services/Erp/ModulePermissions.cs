using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Erp;

/// <summary>The kind of action a permission allows (shown as a label on the Permissions pages).</summary>
public enum ModulePermissionAction
{
    View,
    Change,
    Decide,
    Restricted,
    Export,
    Configure,
}

/// <summary>One permission of a module, as the Permissions page explains it.</summary>
public sealed record ModulePermissionInfo(int Value, string Group, string Name, string Description, ModulePermissionAction Action,
    bool StageScoped = false, bool DepartmentScoped = false);

/// <summary>
/// A named bundle of permissions (Registrar, Gate / Reception…). Applying it to a grantee creates ordinary grant rows; it is a
/// definition only and is never applied automatically.
/// </summary>
public sealed record ModuleRoleTemplate(string Key, string Name, string Description, IReadOnlyList<int> Permissions);

/// <summary>A module's permission catalog and role templates.</summary>
public sealed record ModuleCatalog(ErpModule Module, string Title, string BaseHref, IReadOnlyList<ModulePermissionInfo> Permissions,
    IReadOnlyList<ModuleRoleTemplate> Templates)
{
    public ModulePermissionInfo? Find(int value) => Permissions.FirstOrDefault(p => p.Value == value);
}

public sealed record ModuleGrantRow(int Id, int Permission, HrGranteeKind Kind, string Grantee, ModuleGrantScope Scope, string? ScopeLabel,
    string? TemplateKey, string? GrantedBy, DateTime CreatedAt);

public sealed record ModuleGranteeOption(int Id, string Label);

public sealed class ModulePermissionsPage
{
    public required ModuleCatalog Catalog { get; init; }
    public required IReadOnlyList<ModuleGrantRow> Active { get; init; }
    public required IReadOnlyList<ModuleGranteeOption> Staff { get; init; }
    public required IReadOnlyList<ModuleGranteeOption> Positions { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Departments { get; init; }
}

/// <summary>The form of the "Give access" panel: permissions (or a template) for one grantee with one scope.</summary>
public sealed class ModuleGrantForm
{
    public List<int> Permissions { get; set; } = [];
    public string? TemplateKey { get; set; }
    public HrGranteeKind GranteeKind { get; set; } = HrGranteeKind.StaffMember;
    public int? StaffMemberId { get; set; }
    public int? StaffPositionId { get; set; }
    public LeadershipRoleType? RoleType { get; set; }
    public ModuleGrantScope Scope { get; set; } = ModuleGrantScope.WholeSchool;
    public string? Stage { get; set; }
    public int? DepartmentId { get; set; }
}

/// <summary>Grants and revokes module permissions (Super Admin only: the controllers carry no staff marker).</summary>
public interface IModuleGrantService
{
    Task<ModulePermissionsPage> PageAsync(ModuleCatalog catalog, CancellationToken ct = default);
    Task<ServiceResult> GrantAsync(ModuleCatalog catalog, ModuleGrantForm form, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(ModuleCatalog catalog, int grantId, CancellationToken ct = default);
}

public sealed class ModuleGrantService(SchoolDbContext db, ICurrentUser user) : IModuleGrantService
{
    public async Task<ModulePermissionsPage> PageAsync(ModuleCatalog catalog, CancellationToken ct = default)
    {
        var grants = await db.ModuleAccessGrants.AsNoTracking()
            .Where(g => g.Module == catalog.Module && g.RevokedAt == null)
            .Select(g => new
            {
                g.Id, g.Permission, g.GranteeKind, Staff = g.StaffMember == null ? null : g.StaffMember.FullName,
                Position = g.StaffPosition == null ? null : g.StaffPosition.Title, g.RoleType, g.Scope, g.ScopeValue, g.TemplateKey, g.GrantedBy, g.CreatedAt,
            }).ToListAsync(ct);
        var departments = catalog.Module == ErpModule.StudentAffairs
            ? await db.ClearanceDepartments.AsNoTracking().OrderBy(d => d.SortOrder).Select(d => new { d.Id, d.Name }).ToListAsync(ct)
            : [];
        string? ScopeLabel(ModuleGrantScope scope, string? value) => scope switch
        {
            ModuleGrantScope.Stage => ClassStages.Find(value)?.Title ?? value,
            ModuleGrantScope.Department => departments.FirstOrDefault(d => d.Id.ToString() == value)?.Name ?? value,
            _ => null,
        };
        return new ModulePermissionsPage
        {
            Catalog = catalog,
            Active = grants.Select(g => new ModuleGrantRow(g.Id, g.Permission, g.GranteeKind,
                g.GranteeKind switch
                {
                    HrGranteeKind.Position => g.Position ?? "Position",
                    HrGranteeKind.RoleType => g.RoleType is { } r ? OrgLabels.RoleType(r) : "Role type",
                    _ => g.Staff ?? "Staff member",
                }, g.Scope, ScopeLabel(g.Scope, g.ScopeValue), g.TemplateKey, g.GrantedBy, g.CreatedAt)).ToList(),
            Staff = await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName)
                .Select(s => new ModuleGranteeOption(s.Id, s.FullName)).ToListAsync(ct),
            Positions = await db.StaffPositions.AsNoTracking().OrderBy(p => p.Title)
                .Select(p => new ModuleGranteeOption(p.Id, p.Title)).ToListAsync(ct),
            Departments = departments.Select(d => (d.Id, d.Name)).ToList(),
        };
    }

    public async Task<ServiceResult> GrantAsync(ModuleCatalog catalog, ModuleGrantForm form, CancellationToken ct = default)
    {
        if (!user.IsSuperAdmin) return ServiceResult.Fail("", "Only the Super Admin gives module permissions.");
        var template = form.TemplateKey is { Length: > 0 } key ? catalog.Templates.FirstOrDefault(t => t.Key == key) : null;
        if (form.TemplateKey is { Length: > 0 } && template is null) return ServiceResult.Fail(nameof(form.TemplateKey), "Choose a role template from the list.");
        var permissions = (template?.Permissions ?? form.Permissions).Distinct().ToList();
        if (permissions.Count == 0) return ServiceResult.Fail(nameof(form.Permissions), "Choose at least one permission or a role template.");
        if (permissions.Any(p => catalog.Find(p) is null)) return ServiceResult.Fail(nameof(form.Permissions), "Unknown permission.");

        switch (form.GranteeKind)
        {
            case HrGranteeKind.StaffMember when form.StaffMemberId is not { } s || !await db.StaffMembers.AnyAsync(m => m.Id == s && m.ArchivedAt == null, ct):
                return ServiceResult.Fail(nameof(form.StaffMemberId), "Choose a current staff member.");
            case HrGranteeKind.Position when form.StaffPositionId is not { } p || !await db.StaffPositions.AnyAsync(x => x.Id == p, ct):
                return ServiceResult.Fail(nameof(form.StaffPositionId), "Choose a position.");
            case HrGranteeKind.RoleType when form.RoleType is not { } r || !Enum.IsDefined(r):
                return ServiceResult.Fail(nameof(form.RoleType), "Choose a role type.");
            case HrGranteeKind.StaffMember or HrGranteeKind.Position or HrGranteeKind.RoleType:
                break;
            default:
                return ServiceResult.Fail(nameof(form.GranteeKind), "Choose who receives the access.");
        }

        string? scopeValue = null;
        if (form.Scope == ModuleGrantScope.Stage)
        {
            if (ClassStages.Find(form.Stage) is not { } stage) return ServiceResult.Fail(nameof(form.Stage), "Choose a school stage.");
            scopeValue = stage.Slug;
        }
        else if (form.Scope == ModuleGrantScope.Department)
        {
            if (catalog.Module != ErpModule.StudentAffairs || form.DepartmentId is not { } d || !await db.ClearanceDepartments.AnyAsync(x => x.Id == d, ct))
                return ServiceResult.Fail(nameof(form.DepartmentId), "Choose a department.");
            scopeValue = d.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        else if (form.Scope != ModuleGrantScope.WholeSchool) return ServiceResult.Fail(nameof(form.Scope), "Choose a scope.");

        var actor = user.AccountName();
        var added = 0;
        foreach (var permission in permissions)
        {
            var info = catalog.Find(permission)!;
            // A stage scope only narrows student-related permissions; a department scope only clearance. Others are whole school.
            var scope = form.Scope switch
            {
                ModuleGrantScope.Stage when info.StageScoped => ModuleGrantScope.Stage,
                ModuleGrantScope.Department when info.DepartmentScoped => ModuleGrantScope.Department,
                _ => ModuleGrantScope.WholeSchool,
            };
            var value = scope == ModuleGrantScope.WholeSchool ? null : scopeValue;
            var exists = await db.ModuleAccessGrants.AnyAsync(g => g.Module == catalog.Module && g.Permission == permission && g.RevokedAt == null
                && g.GranteeKind == form.GranteeKind && g.StaffMemberId == (form.GranteeKind == HrGranteeKind.StaffMember ? form.StaffMemberId : null)
                && g.StaffPositionId == (form.GranteeKind == HrGranteeKind.Position ? form.StaffPositionId : null)
                && g.RoleType == (form.GranteeKind == HrGranteeKind.RoleType ? form.RoleType : null)
                && g.Scope == scope && g.ScopeValue == value, ct);
            if (exists) continue;
            db.ModuleAccessGrants.Add(new ModuleAccessGrant
            {
                Module = catalog.Module, Permission = permission, GranteeKind = form.GranteeKind,
                StaffMemberId = form.GranteeKind == HrGranteeKind.StaffMember ? form.StaffMemberId : null,
                StaffPositionId = form.GranteeKind == HrGranteeKind.Position ? form.StaffPositionId : null,
                RoleType = form.GranteeKind == HrGranteeKind.RoleType ? form.RoleType : null,
                Scope = scope, ScopeValue = value, TemplateKey = template?.Key, GrantedBy = actor,
            });
            added++;
        }
        if (added == 0) return ServiceResult.Fail("", "The grantee already holds these permissions.");
        db.ModuleActivities.Add(new ModuleActivity
        {
            Module = catalog.Module, RecordType = "Permissions", RecordId = 0, Action = "Granted",
            Summary = ModuleActivityLog.Cut($"{added} permission(s){(template is null ? "" : $" from template {template.Name}")}", ModuleActivity.SummaryMaxLength),
            Actor = actor, ActorStaffId = user.StaffId, At = SchoolTime.Current.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(added);
    }

    public async Task<ServiceResult> RevokeAsync(ModuleCatalog catalog, int grantId, CancellationToken ct = default)
    {
        if (!user.IsSuperAdmin) return ServiceResult.Fail("", "Only the Super Admin changes module permissions.");
        var grant = await db.ModuleAccessGrants.FirstOrDefaultAsync(g => g.Id == grantId && g.Module == catalog.Module && g.RevokedAt == null, ct);
        if (grant is null) return ServiceResult.Fail("", "This access was already removed.");
        grant.RevokedAt = SchoolTime.Current.UtcNow;
        grant.RevokedBy = user.AccountName();
        db.ModuleActivities.Add(new ModuleActivity
        {
            Module = catalog.Module, RecordType = "Permissions", RecordId = grant.Id, Action = "Revoked",
            Summary = catalog.Find(grant.Permission)?.Name, Actor = grant.RevokedBy, ActorStaffId = user.StaffId, At = grant.RevokedAt.Value,
        });
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(grant.Id);
    }
}
