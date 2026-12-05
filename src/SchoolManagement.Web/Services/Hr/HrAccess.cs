using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Hr;

/// <summary>
/// The staff whose records a permission reaches for the current person: everyone (<see cref="All"/>) or a set of staff
/// ids. A person always reaches their own records for their own documents and requests (that is "Self", not a grant).
/// </summary>
public sealed record HrReach(bool All, IReadOnlySet<int> StaffIds)
{
    public static readonly HrReach None = new(false, new HashSet<int>());
    public static readonly HrReach Everyone = new(true, new HashSet<int>());

    public bool Covers(int staffId) => All || StaffIds.Contains(staffId);
    public bool IsEmpty => !All && StaffIds.Count == 0;

    /// <summary>Applies the reach to a query of staff ids (no filter for everyone).</summary>
    public IQueryable<T> Filter<T>(IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, int>> staffId)
    {
        if (All) return query;
        var ids = StaffIds.ToList();
        var p = staffId.Parameters[0];
        var contains = System.Linq.Expressions.Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(int)],
            System.Linq.Expressions.Expression.Constant(ids), staffId.Body);
        return query.Where(System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(contains, p));
    }
}

/// <summary>
/// HR permissions of the person working in this request. The Super Admin holds every permission for the whole school.
/// Anyone else holds what <see cref="HrPermissionGrant"/>s give them — granted to them by name, to an organizational
/// position they currently hold, or to the role type of such a position — each with its scope. Decided once per request,
/// like Duty Audit and the organizational structure grants.
/// </summary>
public interface IHrAccess
{
    /// <summary>The current person's staff id (null for the Super Admin's own account and outside a request).</summary>
    int? StaffId { get; }
    bool IsSuperAdmin { get; }

    Task<bool> HasAsync(HrPermission permission, CancellationToken ct = default);

    /// <summary>Whose records <paramref name="permission"/> covers (none when it is not held).</summary>
    Task<HrReach> ReachAsync(HrPermission permission, CancellationToken ct = default);

    /// <summary>True when any HR permission is held: opens the HR area (each page still checks its own permission).</summary>
    Task<bool> AnyAsync(CancellationToken ct = default);

    async Task EnsureAsync(HrPermission permission, CancellationToken ct = default)
    {
        if (!await HasAsync(permission, ct)) throw new HrAccessDeniedException();
    }
}

public sealed class HrAccessDeniedException() : UnauthorizedAccessException(HrAccess.DeniedMessage);

public sealed class HrAccess(SchoolDbContext db, ICurrentUser currentUser) : IHrAccess
{
    public const string DeniedMessage = "You do not have permission for this. HR permissions are given by the Super Admin under HR → Permissions.";

    private Dictionary<HrPermission, HrReach>? _reach;

    public int? StaffId => currentUser.StaffId;
    public bool IsSuperAdmin => currentUser.IsSuperAdmin;

    public async Task<bool> HasAsync(HrPermission permission, CancellationToken ct = default) =>
        (await LoadAsync(ct)).ContainsKey(permission);

    public async Task<HrReach> ReachAsync(HrPermission permission, CancellationToken ct = default) =>
        (await LoadAsync(ct)).TryGetValue(permission, out var r) ? r : HrReach.None;

    public async Task<bool> AnyAsync(CancellationToken ct = default) => (await LoadAsync(ct)).Count > 0;

    private async Task<Dictionary<HrPermission, HrReach>> LoadAsync(CancellationToken ct)
    {
        if (_reach is not null) return _reach;
        if (currentUser.IsSuperAdmin) return _reach = Enum.GetValues<HrPermission>().ToDictionary(p => p, _ => HrReach.Everyone);
        if (currentUser.StaffId is not { } me) return _reach = [];
        var grants = await HrGrantResolver.GrantsOfAsync(db, me, ct);
        return _reach = await HrGrantResolver.ReachAsync(db, me, grants, ct);
    }
}

/// <summary>Turns grants into what a person holds; shared by <see cref="HrAccess"/> and the Permissions page.</summary>
public static class HrGrantResolver
{
    /// <summary>The active grants that apply to <paramref name="staffId"/>: by name, by a current position or by its role type.</summary>
    public static async Task<List<HrPermissionGrant>> GrantsOfAsync(SchoolDbContext db, int staffId, CancellationToken ct)
    {
        var positions = await db.StaffPositionAssignments.AsNoTracking()
            .Where(a => a.StaffMemberId == staffId && a.IsCurrent)
            .Select(a => new { a.StaffPositionId, a.Position.RoleType }).ToListAsync(ct);
        var positionIds = positions.Select(p => p.StaffPositionId).Distinct().ToList();
        var roleTypes = positions.Select(p => (LeadershipRoleType?)p.RoleType).Distinct().ToList();
        return await db.HrPermissionGrants.AsNoTracking()
            .Where(g => g.RevokedAt == null && (
                (g.GranteeKind == HrGranteeKind.StaffMember && g.StaffMemberId == staffId)
                || (g.GranteeKind == HrGranteeKind.Position && g.StaffPositionId != null && positionIds.Contains(g.StaffPositionId.Value))
                || (g.GranteeKind == HrGranteeKind.RoleType && roleTypes.Contains(g.RoleType))))
            .ToListAsync(ct);
    }

    public static async Task<Dictionary<HrPermission, HrReach>> ReachAsync(SchoolDbContext db, int staffId, IReadOnlyList<HrPermissionGrant> grants, CancellationToken ct)
    {
        var result = new Dictionary<HrPermission, HrReach>();
        if (grants.Count == 0) return result;
        HashSet<int>? department = null, reports = null;
        foreach (var byPermission in grants.GroupBy(g => g.Permission))
        {
            if (byPermission.Any(g => g.Scope == HrScope.WholeSchool)) { result[byPermission.Key] = HrReach.Everyone; continue; }
            var ids = new HashSet<int>();
            if (byPermission.Any(g => g.Scope == HrScope.Department)) ids.UnionWith(department ??= await DepartmentStaffAsync(db, staffId, ct));
            if (byPermission.Any(g => g.Scope == HrScope.DirectReports)) ids.UnionWith(reports ??= await DirectReportsAsync(db, staffId, ct));
            result[byPermission.Key] = new HrReach(false, ids);
        }
        return result;
    }

    /// <summary>Staff of the departments the person currently heads, and of their own department.</summary>
    public static async Task<HashSet<int>> DepartmentStaffAsync(SchoolDbContext db, int staffId, CancellationToken ct)
    {
        var departments = await db.DepartmentHeads.AsNoTracking().Where(h => h.TeacherId == staffId && h.IsCurrent).Select(h => h.DepartmentId).ToListAsync(ct);
        var own = await db.StaffMembers.AsNoTracking().Where(s => s.Id == staffId).Select(s => s.DepartmentId).FirstOrDefaultAsync(ct);
        if (own is { } d) departments.Add(d);
        if (departments.Count == 0) return [];
        return (await db.StaffMembers.AsNoTracking().Where(s => s.DepartmentId != null && departments.Contains(s.DepartmentId.Value)).Select(s => s.Id).ToListAsync(ct)).ToHashSet();
    }

    /// <summary>Staff whose current organizational assignment reports to the person.</summary>
    public static async Task<HashSet<int>> DirectReportsAsync(SchoolDbContext db, int staffId, CancellationToken ct) =>
        (await db.StaffPositionAssignments.AsNoTracking().Where(a => a.IsCurrent && a.ReportsToStaffMemberId == staffId)
            .Select(a => a.StaffMemberId).Distinct().ToListAsync(ct)).ToHashSet();
}

/// <summary>Every HR permission for trusted code outside a user's request (the test suite's direct service calls).</summary>
public sealed class TrustedHrAccess(int? staffId = null) : IHrAccess
{
    public static readonly TrustedHrAccess Instance = new();

    public int? StaffId => staffId;
    public bool IsSuperAdmin => true;
    public Task<bool> HasAsync(HrPermission permission, CancellationToken ct = default) => Task.FromResult(true);
    public Task<HrReach> ReachAsync(HrPermission permission, CancellationToken ct = default) => Task.FromResult(HrReach.Everyone);
    public Task<bool> AnyAsync(CancellationToken ct = default) => Task.FromResult(true);
}

/// <summary>
/// What kind of action a permission allows, shown as a label on the Permissions page so viewing, changing, removing,
/// deciding, verifying and exporting are told apart at a glance.
/// </summary>
public enum HrPermissionAction
{
    View,
    /// <summary>Adds and changes records (upload, replace, edit details).</summary>
    Change,
    Verify,
    Remove,
    /// <summary>Approve, reject or return.</summary>
    Decide,
    Export,
    /// <summary>Changes how a part of HR is set up (not a staff member's records).</summary>
    Settings,
}

/// <summary>
/// What each permission is, for the Permissions page and messages: plain names and one-line descriptions that say exactly
/// what the permission's checks allow (HrAccess, StaffDocumentService, HrRequestService, WorkPlanService, HrReportService).
/// Display text only: the keys (<see cref="HrPermission"/>) and every check are unchanged.
/// </summary>
public static class HrPermissions
{
    /// <summary>A part of HR, in the order of the HR pages. <see cref="Href"/> is the page the permissions open.</summary>
    public sealed record Group(string Key, string Title, string Icon, string Description, string Href);

    /// <param name="Includes">What else the permission brings with it, or a limit on it (one short sentence), if any.</param>
    public sealed record Info(HrPermission Permission, string GroupKey, string Name, string Description, HrPermissionAction Action,
        bool WholeSchoolOnly, string? Includes = null)
    {
        public Group Group => Groups.First(g => g.Key == GroupKey);
    }

    public static readonly IReadOnlyList<Group> Groups =
    [
        new("overview", "HR Overview", "dashboard", "The HR dashboard of whole-school figures.", "/hr/overview"),
        new("documents", "Documents Center", "folder", "Staff documents: who can see, upload, verify and remove them, and how the categories are set up.", "/hr/documents"),
        new("requests", "Requests", "send", "Requests staff send to HR: following them and deciding them.", "/hr/requests"),
        new("work-plans", "Work Plans", "calendar-days", "Each person's daily and weekly plan, built from the timetable, duties, floor posts and tasks.", "/hr/work-plans"),
        new("reports", "Reports", "chart", "HR reports on screen and as Excel downloads.", "/hr/reports"),
    ];

    public static readonly IReadOnlyList<Info> All =
    [
        new(HrPermission.OverviewView, "overview", "View the HR Overview",
            "Open the HR dashboard: workforce, attendance, workload and HR activity figures for the whole school.", HrPermissionAction.View, true),

        new(HrPermission.DocumentsView, "documents", "View staff documents",
            "Open and download the documents of staff in the scope, without changing them.", HrPermissionAction.View, false),
        new(HrPermission.DocumentsManage, "documents", "Upload and edit documents",
            "Upload documents for staff, replace a current document (verified ones too) and edit its details.", HrPermissionAction.Change, false,
            "Includes viewing these staff members' documents."),
        new(HrPermission.DocumentsVerify, "documents", "Verify documents",
            "Mark a document that is waiting for review as verified or rejected.", HrPermissionAction.Verify, false,
            "Never their own documents. Includes viewing these staff members' documents."),
        new(HrPermission.DocumentsRemove, "documents", "Remove documents",
            "Take a document off a staff member's current documents; it stays in their document history.", HrPermissionAction.Remove, false,
            "Includes viewing these staff members' documents."),
        new(HrPermission.DocumentTypesManage, "documents", "Adjust document categories",
            "Edit the nine approved categories: description, who they apply to, whether required, and expiry dates.", HrPermissionAction.Settings, true,
            "Categories cannot be added, renamed or removed."),

        new(HrPermission.RequestsView, "requests", "View staff requests",
            "Follow the requests of staff in the scope and their history, without deciding or commenting.", HrPermissionAction.View, false),
        new(HrPermission.RequestsReview, "requests", "Approve or reject requests",
            "Approve, reject or return a request for clarification, and comment on it.", HrPermissionAction.Decide, false,
            "Never their own requests. Includes viewing these staff members' requests."),

        new(HrPermission.WorkPlansView, "work-plans", "View work plans",
            "See the daily plan board and each person's week: hours, lessons, duties, floor posts and tasks.", HrPermissionAction.View, false,
            "Read-only: plans come from the timetable, duties, floor posts and tasks."),

        new(HrPermission.ReportsView, "reports", "View HR reports",
            "Open the staff, attendance, working hours, duties, workload, documents and requests reports.", HrPermissionAction.View, false,
            "The figures count only staff in the scope."),
        new(HrPermission.ReportsExport, "reports", "Export HR reports",
            "Download the report on screen as an Excel file.", HrPermissionAction.Export, false,
            "Works only together with “View HR reports”, and exports what that scope shows."),
    ];

    public static Info Of(HrPermission p) => All.First(i => i.Permission == p);

    public static string ActionName(HrPermissionAction a) => a switch
    {
        HrPermissionAction.View => "View",
        HrPermissionAction.Change => "Upload & edit",
        HrPermissionAction.Verify => "Verify",
        HrPermissionAction.Remove => "Remove",
        HrPermissionAction.Decide => "Approve / reject",
        HrPermissionAction.Export => "Export",
        HrPermissionAction.Settings => "Settings",
        _ => a.ToString(),
    };

    public static string ScopeName(HrScope s) => s switch
    {
        HrScope.WholeSchool => "Whole school",
        HrScope.Department => "Their department",
        HrScope.DirectReports => "People who report to them",
        _ => s.ToString(),
    };

    /// <summary>Exactly whose records a scope covers (HrGrantResolver).</summary>
    public static string ScopeDescription(HrScope s) => s switch
    {
        HrScope.WholeSchool => "Every staff member.",
        HrScope.Department => "Staff of the departments they head, and of their own department.",
        HrScope.DirectReports => "Staff whose current position reports to them (Positions & Assignments).",
        _ => "",
    };

    public static string RoleTypeName(LeadershipRoleType t) => t switch
    {
        LeadershipRoleType.Executive => "Executive leadership",
        LeadershipRoleType.AcademicLeadership => "Academic leadership",
        LeadershipRoleType.Hod => "Heads of department",
        LeadershipRoleType.Coordinator => "Coordinators",
        LeadershipRoleType.TeamLeader => "Team leaders",
        LeadershipRoleType.FloorSupervisor => "Floor supervisors",
        LeadershipRoleType.OperationsAdmin => "Operations & administration",
        LeadershipRoleType.Specialist => "Specialists",
        LeadershipRoleType.Support => "Support staff",
        LeadershipRoleType.Operational => "Operational staff",
        LeadershipRoleType.HomeroomTeacher => "Homeroom teachers",
        LeadershipRoleType.CoTeacher => "Co-teachers",
        _ => t.ToString(),
    };
}
