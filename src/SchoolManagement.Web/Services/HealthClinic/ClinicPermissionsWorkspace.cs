using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ organisational groups of the permission catalogue

/// <summary>
/// One group of the Permissions page. Groups only organise the page: the permissions, their numbers, names and descriptions are
/// the catalogue's own (<see cref="ClinicCatalog"/>). A permission added to the catalogue later and not placed in a group appears in
/// "Other permissions", so nothing is ever left off the page.
/// </summary>
public sealed record ClinicPermissionGroup(string Key, string Title, string Icon, IReadOnlyList<ModulePermissionInfo> Permissions);

public static class ClinicPermissionGroups
{
    private static readonly (string Key, string Title, string Icon, ClinicPermission[] Members)[] Layout =
    [
        ("overview", "Overview and dashboard", "dashboard", [ClinicPermission.OverviewView, ClinicPermission.BoardView]),
        ("reception", "Reception and queue", "list-checks", [ClinicPermission.QueueManage]),
        ("visits", "Visits", "clipboard-check", [ClinicPermission.VisitsLog, ClinicPermission.VisitsView, ClinicPermission.VisitsCorrect]),
        ("care", "Clinical care", "stethoscope",
            [ClinicPermission.AssessmentRecord, ClinicPermission.ConsultationRecord, ClinicPermission.ConsultationAmend, ClinicPermission.FollowUpsManage, ClinicPermission.HistoryView]),
        ("observation", "Observation and emergencies", "bed", [ClinicPermission.ObservationManage, ClinicPermission.EmergencyManage]),
        ("discharge", "Discharge and referrals", "log-out", [ClinicPermission.DischargeReturn, ClinicPermission.DischargeCollection, ClinicPermission.ReferralManage]),
        ("profiles", "Health profiles and consent", "heart-pulse",
            [ClinicPermission.ProfilesView, ClinicPermission.ProfilesManage, ClinicPermission.StaffNoticesManage, ClinicPermission.ConsentsRecord]),
        ("medications", "Medications and prescriptions", "pill",
            [ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsAuthorize, ClinicPermission.MedicationsOverride, ClinicPermission.StandingOrdersManage,
             ClinicPermission.MedicationErrorsReport, ClinicPermission.MedicationErrorsReview, ClinicPermission.MedicationsControlledAdminister, ClinicPermission.MedicationsPrescribe]),
        ("stock", "Medicine stock", "package", [ClinicPermission.StockView, ClinicPermission.StockManage]),
        ("injuries", "Injuries and photographs", "camera",
            [ClinicPermission.InjuriesReport, ClinicPermission.InjuriesReview, ClinicPermission.PhotosCapture, ClinicPermission.PhotosView, ClinicPermission.PhotosManage]),
        ("documents", "Sick leave and documents", "file-check",
            [ClinicPermission.SickLeaveReceive, ClinicPermission.SickLeaveReview, ClinicPermission.HealthDocumentsOpen, ClinicPermission.HealthDocumentsAdmissionUpload, ClinicPermission.EmergencyCardsPrint]),
        ("notifications", "Guardian notifications", "bell", [ClinicPermission.NotificationsSend, ClinicPermission.NotificationsView]),
        ("reports", "Reports and exports", "chart", [ClinicPermission.ReportsView, ClinicPermission.ReportsExport]),
        ("staff", "Staff and duty", "users", [ClinicPermission.DutyCheckIn, ClinicPermission.StaffManage, ClinicPermission.CredentialsVerify]),
        ("settings", "Clinic settings", "settings", [ClinicPermission.SetupManage]),
        ("oversight", "Access logs and oversight", "shield-check", [ClinicPermission.AccessLogView]),
    ];

    /// <summary>The page's groups, in order, each with the catalogue's own permission entries; unplaced permissions last.</summary>
    public static IReadOnlyList<ClinicPermissionGroup> All { get; } = Build();

    private static List<ClinicPermissionGroup> Build()
    {
        var catalog = ClinicCatalog.Catalog;
        var placed = new HashSet<int>();
        var groups = new List<ClinicPermissionGroup>();
        foreach (var (key, title, icon, members) in Layout)
        {
            var list = members.Select(m => catalog.Find((int)m)).OfType<ModulePermissionInfo>().ToList();
            placed.UnionWith(list.Select(p => p.Value));
            if (list.Count > 0) groups.Add(new ClinicPermissionGroup(key, title, icon, list));
        }
        var rest = catalog.Permissions.Where(p => !placed.Contains(p.Value)).ToList();
        if (rest.Count > 0) groups.Add(new ClinicPermissionGroup("other", "Other permissions", "lock", rest));
        return groups;
    }
}

// ============================================================================ the account workspace

/// <summary>Which accounts the list shows.</summary>
public enum ClinicAccountFilter
{
    All = 0,
    WithAccess = 1,
    NoAccess = 2,
    NoSignIn = 3,
}

/// <summary>
/// One account of the list: a current staff member (with or without a sign-in account) or a Super Admin account that belongs to
/// no staff record. <see cref="Direct"/> counts the permissions given to the person by name; <see cref="Inherited"/> those that
/// come from a position or role type the person holds.
/// </summary>
public sealed record ClinicAccountRow(int? StaffId, string? AccountId, string Name, string? Email, string? JobTitle, bool HasAccount, bool AccountDisabled,
    bool IsSuperAdmin, int Direct, int Inherited)
{
    public string Key => StaffId is { } s ? $"staff-{s}" : $"account-{AccountId}";
    public string Href => StaffId is { } s ? $"/clinic/permissions?staff={s}" : $"/clinic/permissions?account={Uri.EscapeDataString(AccountId ?? "")}";
}

/// <summary>A permission the selected person holds: by name (<see cref="Direct"/>) and/or through positions and role types (<see cref="Via"/>).</summary>
public sealed record ClinicHeldPermission(int Value, bool Direct, DateTime? Since, string? By, IReadOnlyList<string> Via);

/// <summary>One change on the selected person's clinic permissions (from the grant rows themselves: nothing is ever deleted).</summary>
public sealed record ClinicPermissionChange(DateTime At, bool Given, int Permission, string Name, string? By, string? Account);

/// <summary>A grant given to a position or a role type (it reaches everyone who holds it).</summary>
public sealed record ClinicGroupGrantRow(int Id, int Permission, string Name, string Grantee, HrGranteeKind Kind, string? By, DateTime CreatedAt);

public sealed class ClinicAccountDetail
{
    public required ClinicAccountRow Account { get; init; }

    /// <summary>Every permission the person holds today, by catalogue number.</summary>
    public required IReadOnlyDictionary<int, ClinicHeldPermission> Held { get; init; }

    /// <summary>The state the editor was opened on (the ids of the person's direct grants): a save on an older state is refused.</summary>
    public required string Stamp { get; init; }

    public required IReadOnlyList<ClinicPermissionChange> History { get; init; }

    public bool Has(int permission) => Held.TryGetValue(permission, out var h) && h.Direct;
}

public sealed class ClinicPermissionsWorkspace
{
    public required IReadOnlyList<ClinicAccountRow> Accounts { get; init; }
    public required int TotalAccounts { get; init; }
    public required string? Query { get; init; }
    public required ClinicAccountFilter Filter { get; init; }
    public required ClinicAccountDetail? Selected { get; init; }
    public required IReadOnlyList<ClinicPermissionGroup> Groups { get; init; }
    public required IReadOnlyList<ModuleRoleTemplate> Templates { get; init; }
    public required IReadOnlyList<ClinicGroupGrantRow> GroupGrants { get; init; }
    public required IReadOnlyList<ModuleGranteeOption> Positions { get; init; }
    public required IReadOnlyList<ClinicPermissionChange> RecentChanges { get; init; }
    public required string SignedInAs { get; init; }
    public int PermissionCount => Groups.Sum(g => g.Permissions.Count);
}

/// <summary>The editor's form: exactly the permissions the person should hold by name after saving.</summary>
public sealed class ClinicAccountPermissionsForm
{
    public List<int> Permissions { get; set; } = [];

    /// <summary>The <see cref="ClinicAccountDetail.Stamp"/> the editor was opened on.</summary>
    public string? Stamp { get; set; }

    /// <summary>The role template used as a starting point, if any (kept on the new grant rows for information only).</summary>
    public string? TemplateKey { get; set; }
}

public interface IClinicPermissionsWorkspaceService
{
    Task<ClinicPermissionsWorkspace> PageAsync(string? query, ClinicAccountFilter filter, int? staffId, string? accountId, CancellationToken ct = default);

    /// <summary>
    /// Sets the person's by-name clinic permissions to exactly <see cref="ClinicAccountPermissionsForm.Permissions"/>: gives the new ones,
    /// takes away the ones left out, and records both. <see cref="ServiceResult.EntityId"/> is the number of changes.
    /// </summary>
    Task<ServiceResult> SaveAsync(int staffId, ClinicAccountPermissionsForm form, CancellationToken ct = default);
}

/// <summary>
/// Health &amp; Clinic → Permissions (owner decision, 16 Dec 2026): the verified Super Admin chooses an account and sets exactly the
/// clinic permissions it holds. The Super Admin's own access is automatic (<see cref="ClinicAccess"/>) and is never edited here.
/// Grants are ordinary <see cref="ModuleAccessGrant"/> rows (by name, whole school), so every clinic check reads them as before;
/// taking a permission away marks the row revoked (never deleted), and every save is written to the module activity log.
/// </summary>
public sealed class ClinicPermissionsWorkspaceService(SchoolDbContext db, IClinicAccess clinic, ICurrentUser user) : IClinicPermissionsWorkspaceService
{
    public const string RecordType = "ClinicPermissions";
    public const string OnlySuperAdmin = "Only the Super Admin gives Health & Clinic permissions.";
    public const string StaleMessage = "These permissions were changed in another window or by someone else. Nothing was saved: review the current access and save again.";
    public const string SuperAdminMessage = "This account is a Super Admin: it holds every Health & Clinic permission automatically. Nothing needs to be given or taken away.";

    private void EnsureSuperAdmin()
    {
        clinic.EnsureVerified();
        if (!clinic.IsVerifiedSuperAdmin) throw new ModuleAccessDeniedException(OnlySuperAdmin);
    }

    public async Task<ClinicPermissionsWorkspace> PageAsync(string? query, ClinicAccountFilter filter, int? staffId, string? accountId, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        if (!Enum.IsDefined(filter)) filter = ClinicAccountFilter.All;
        var all = await AccountsAsync(ct);
        var q = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        IEnumerable<ClinicAccountRow> shown = all;
        if (q is not null)
            shown = shown.Where(a => a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || (a.Email?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.JobTitle?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));
        shown = filter switch
        {
            ClinicAccountFilter.WithAccess => shown.Where(a => a.IsSuperAdmin || a.Direct + a.Inherited > 0),
            ClinicAccountFilter.NoAccess => shown.Where(a => !a.IsSuperAdmin && a.Direct + a.Inherited == 0),
            ClinicAccountFilter.NoSignIn => shown.Where(a => !a.HasAccount),
            _ => shown,
        };

        ClinicAccountRow? selectedRow = staffId is { } sid ? all.FirstOrDefault(a => a.StaffId == sid)
            : !string.IsNullOrEmpty(accountId) ? all.FirstOrDefault(a => a.AccountId == accountId) : null;

        var groupGrants = await db.ModuleAccessGrants.AsNoTracking()
            .Where(g => g.Module == ErpModule.HealthClinic && g.RevokedAt == null && g.GranteeKind != HrGranteeKind.StaffMember)
            .Select(g => new { g.Id, g.Permission, g.GranteeKind, Position = g.StaffPosition == null ? null : g.StaffPosition.Title, g.RoleType, g.GrantedBy, g.CreatedAt })
            .ToListAsync(ct);

        return new ClinicPermissionsWorkspace
        {
            Accounts = shown.ToList(),
            TotalAccounts = all.Count,
            Query = q,
            Filter = filter,
            Selected = selectedRow is null ? null : await DetailAsync(selectedRow, ct),
            Groups = ClinicPermissionGroups.All,
            Templates = ClinicCatalog.Catalog.Templates,
            GroupGrants = groupGrants.Select(g => new ClinicGroupGrantRow(g.Id, g.Permission, ClinicCatalog.Catalog.Find(g.Permission)?.Name ?? $"Permission {g.Permission}",
                g.GranteeKind == HrGranteeKind.Position ? g.Position ?? "Position" : g.RoleType is { } r ? OrgLabels.RoleType(r) : "Role type",
                g.GranteeKind, g.GrantedBy, g.CreatedAt)).OrderBy(g => g.Grantee).ThenBy(g => g.Permission).ToList(),
            Positions = await db.StaffPositions.AsNoTracking().OrderBy(p => p.Title).Select(p => new ModuleGranteeOption(p.Id, p.Title)).ToListAsync(ct),
            RecentChanges = await ChangesAsync(db.ModuleAccessGrants.Where(g => g.Module == ErpModule.HealthClinic), 30, ct),
            SignedInAs = user.AccountName() ?? "Super Admin",
        };
    }

    public async Task<ServiceResult> SaveAsync(int staffId, ClinicAccountPermissionsForm form, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.Id == staffId && s.ArchivedAt == null).Select(s => new { s.Id, s.FullName }).FirstOrDefaultAsync(ct);
        if (staff is null) return ServiceResult.Fail("", "Choose a current staff member.");
        if (await IsSuperAdminStaffAsync(staffId, ct)) return ServiceResult.Fail("", SuperAdminMessage);

        var known = ClinicCatalog.Catalog.Permissions.Select(p => p.Value).ToHashSet();
        if (form.Permissions.Any(p => !known.Contains(p))) return ServiceResult.Fail(nameof(form.Permissions), "Unknown permission. Reload the page and try again.");
        var template = string.IsNullOrWhiteSpace(form.TemplateKey) ? null : ClinicCatalog.Catalog.Templates.FirstOrDefault(t => t.Key == form.TemplateKey);
        var wanted = form.Permissions.ToHashSet();

        var current = await db.ModuleAccessGrants
            .Where(g => g.Module == ErpModule.HealthClinic && g.GranteeKind == HrGranteeKind.StaffMember && g.StaffMemberId == staffId && g.RevokedAt == null)
            .ToListAsync(ct);
        if (!string.Equals(StampOf(current.Select(g => g.Id)), form.Stamp ?? "", StringComparison.Ordinal)) return ServiceResult.Fail("", StaleMessage);

        var held = current.Select(g => g.Permission).ToHashSet();
        var added = wanted.Except(held).OrderBy(p => p).ToList();
        // Duplicate active rows for one permission (possible from the older form) are all taken away together.
        var removed = current.Where(g => !wanted.Contains(g.Permission)).ToList();
        if (added.Count == 0 && removed.Count == 0) return ServiceResult.Fail("", "Nothing changed: the selection is the same as the current access.");

        var now = SchoolTime.Current.UtcNow;
        var actor = ModuleActivityLog.Cut(user.AccountName(), ModuleAccessGrant.ActorMaxLength) ?? "Super Admin";
        foreach (var p in added)
            db.ModuleAccessGrants.Add(new ModuleAccessGrant
            {
                Module = ErpModule.HealthClinic, Permission = p, GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId,
                Scope = ModuleGrantScope.WholeSchool, TemplateKey = template?.Key, GrantedBy = actor,
            });
        foreach (var g in removed) { g.RevokedAt = now; g.RevokedBy = actor; }

        string Names(IEnumerable<int> ps) => string.Join(", ", ps.Distinct().Select(p => ClinicCatalog.Catalog.Find(p)?.Name ?? p.ToString(CultureInfo.InvariantCulture)));
        var parts = new List<string>();
        if (added.Count > 0) parts.Add($"given {Names(added)}");
        if (removed.Count > 0) parts.Add($"taken away {Names(removed.Select(r => r.Permission))}");
        db.ModuleActivities.Add(new ModuleActivity
        {
            Module = ErpModule.HealthClinic, RecordType = RecordType, RecordId = staffId,
            Action = wanted.Count == 0 ? "All clinic access removed" : "Clinic access changed",
            Summary = ModuleActivityLog.Cut($"{staff.FullName}: {string.Join("; ", parts)}", ModuleActivity.SummaryMaxLength),
            Actor = actor, ActorStaffId = user.StaffId, At = now,
        });
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(added.Count + removed.Select(r => r.Permission).Distinct().Count());
    }

    // ------------------------------------------------------------------------ helpers

    public static string StampOf(IEnumerable<int> grantIds) => string.Join(".", grantIds.OrderBy(i => i).Select(i => i.ToString(CultureInfo.InvariantCulture)));

    private IQueryable<string> SuperAdminAccountIds() =>
        db.UserRoles.Where(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == ICurrentUser.SuperAdminRole)).Select(ur => ur.UserId);

    private Task<bool> IsSuperAdminStaffAsync(int staffId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.StaffMemberId == staffId && SuperAdminAccountIds().Contains(u.Id), ct);

    private async Task<List<ClinicAccountRow>> AccountsAsync(CancellationToken ct)
    {
        var superIds = (await SuperAdminAccountIds().ToListAsync(ct)).ToHashSet();
        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName)
            .Select(s => new { s.Id, s.FullName, s.JobTitle }).ToListAsync(ct);
        var accounts = await db.Users.AsNoTracking().Where(u => u.StaffMemberId != null || superIds.Contains(u.Id))
            .Select(u => new { u.Id, u.StaffMemberId, u.Email, u.UserName, u.DisplayName, u.IsDisabled }).ToListAsync(ct);
        var byStaff = accounts.Where(a => a.StaffMemberId != null).GroupBy(a => a.StaffMemberId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.IsDisabled).First());

        var direct = (await db.ModuleAccessGrants.AsNoTracking()
                .Where(g => g.Module == ErpModule.HealthClinic && g.RevokedAt == null && g.GranteeKind == HrGranteeKind.StaffMember)
                .Select(g => new { g.StaffMemberId, g.Permission }).ToListAsync(ct))
            .GroupBy(g => g.StaffMemberId!.Value).ToDictionary(g => g.Key, g => g.Select(x => x.Permission).Distinct().Count());
        var inherited = await InheritedAsync(null, ct);

        var rows = new List<ClinicAccountRow>();
        // Super Admin accounts that belong to no staff record first: full access, automatic.
        foreach (var a in accounts.Where(a => a.StaffMemberId is null && superIds.Contains(a.Id)).OrderBy(a => a.Email))
            rows.Add(new ClinicAccountRow(null, a.Id, a.DisplayName is { Length: > 0 } d ? d : "Super Admin", a.Email ?? a.UserName, "Super Admin", true, a.IsDisabled, true, 0, 0));
        foreach (var s in staff)
        {
            byStaff.TryGetValue(s.Id, out var acc);
            var isSuper = acc is not null && superIds.Contains(acc.Id);
            rows.Add(new ClinicAccountRow(s.Id, acc?.Id, s.FullName, acc?.Email ?? acc?.UserName, s.JobTitle, acc is not null, acc?.IsDisabled ?? false, isSuper,
                direct.GetValueOrDefault(s.Id), inherited.TryGetValue(s.Id, out var via) ? via.Count : 0));
        }
        return rows;
    }

    /// <summary>staff id → permission → the positions / role types it comes from (for one person, or everyone when null).</summary>
    private async Task<Dictionary<int, Dictionary<int, List<string>>>> InheritedAsync(int? staffId, CancellationToken ct)
    {
        var grants = await db.ModuleAccessGrants.AsNoTracking()
            .Where(g => g.Module == ErpModule.HealthClinic && g.RevokedAt == null && g.GranteeKind != HrGranteeKind.StaffMember)
            .Select(g => new { g.Permission, g.GranteeKind, g.StaffPositionId, Position = g.StaffPosition == null ? null : g.StaffPosition.Title, g.RoleType }).ToListAsync(ct);
        var result = new Dictionary<int, Dictionary<int, List<string>>>();
        if (grants.Count == 0) return result;
        var assignments = await db.StaffPositionAssignments.AsNoTracking()
            .Where(a => a.IsCurrent && (staffId == null || a.StaffMemberId == staffId))
            .Select(a => new { a.StaffMemberId, a.StaffPositionId, a.Position.RoleType }).ToListAsync(ct);
        foreach (var a in assignments)
            foreach (var g in grants)
            {
                string? via = g.GranteeKind == HrGranteeKind.Position && g.StaffPositionId == a.StaffPositionId ? $"Position: {g.Position}"
                    : g.GranteeKind == HrGranteeKind.RoleType && g.RoleType == a.RoleType ? $"Role type: {OrgLabels.RoleType(a.RoleType)}" : null;
                if (via is null) continue;
                if (!result.TryGetValue(a.StaffMemberId, out var perms)) result[a.StaffMemberId] = perms = [];
                if (!perms.TryGetValue(g.Permission, out var list)) perms[g.Permission] = list = [];
                if (!list.Contains(via)) list.Add(via);
            }
        return result;
    }

    private async Task<ClinicAccountDetail> DetailAsync(ClinicAccountRow row, CancellationToken ct)
    {
        if (row.IsSuperAdmin || row.StaffId is not { } staffId)
            return new ClinicAccountDetail
            {
                Account = row, Stamp = "",
                Held = ClinicCatalog.Catalog.Permissions.ToDictionary(p => p.Value, p => new ClinicHeldPermission(p.Value, false, null, null, ["Super Admin role"])),
                History = [],
            };

        var direct = await db.ModuleAccessGrants.AsNoTracking()
            .Where(g => g.Module == ErpModule.HealthClinic && g.GranteeKind == HrGranteeKind.StaffMember && g.StaffMemberId == staffId && g.RevokedAt == null)
            .Select(g => new { g.Id, g.Permission, g.CreatedAt, g.GrantedBy }).ToListAsync(ct);
        var inherited = (await InheritedAsync(staffId, ct)).GetValueOrDefault(staffId) ?? [];
        var held = new Dictionary<int, ClinicHeldPermission>();
        foreach (var g in direct.OrderBy(g => g.CreatedAt))
            held.TryAdd(g.Permission, new ClinicHeldPermission(g.Permission, true, g.CreatedAt, g.GrantedBy, []));
        foreach (var (p, via) in inherited)
            held[p] = held.TryGetValue(p, out var h) ? h with { Via = via } : new ClinicHeldPermission(p, false, null, null, via);
        return new ClinicAccountDetail
        {
            Account = row, Held = held, Stamp = StampOf(direct.Select(d => d.Id)),
            History = await ChangesAsync(db.ModuleAccessGrants.Where(g => g.Module == ErpModule.HealthClinic && g.GranteeKind == HrGranteeKind.StaffMember && g.StaffMemberId == staffId), 60, ct),
        };
    }

    /// <summary>Grants and removals, newest first, read from the grant rows (given = CreatedAt, taken away = RevokedAt).</summary>
    private static async Task<List<ClinicPermissionChange>> ChangesAsync(IQueryable<ModuleAccessGrant> grants, int take, CancellationToken ct)
    {
        var rows = await grants.AsNoTracking().OrderByDescending(g => g.RevokedAt ?? g.CreatedAt).Take(take)
            .Select(g => new
            {
                g.Permission, g.CreatedAt, g.GrantedBy, g.RevokedAt, g.RevokedBy, g.GranteeKind,
                Who = g.GranteeKind == HrGranteeKind.StaffMember ? g.StaffMember!.FullName : g.GranteeKind == HrGranteeKind.Position ? g.StaffPosition!.Title : null, g.RoleType,
            }).ToListAsync(ct);
        var changes = new List<ClinicPermissionChange>();
        foreach (var r in rows)
        {
            var name = ClinicCatalog.Catalog.Find(r.Permission)?.Name ?? $"Permission {r.Permission}";
            var who = r.GranteeKind == HrGranteeKind.RoleType && r.RoleType is { } rt ? $"Role type: {OrgLabels.RoleType(rt)}"
                : r.GranteeKind == HrGranteeKind.Position ? $"Position: {r.Who}" : r.Who;
            if (r.RevokedAt is { } at) changes.Add(new ClinicPermissionChange(at, false, r.Permission, name, r.RevokedBy, who));
            changes.Add(new ClinicPermissionChange(r.CreatedAt, true, r.Permission, name, r.GrantedBy, who));
        }
        return changes.OrderByDescending(c => c.At).Take(take).ToList();
    }
}
