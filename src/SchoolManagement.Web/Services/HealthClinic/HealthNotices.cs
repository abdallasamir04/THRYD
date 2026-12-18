using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.FloorManagement;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>Where a staff notice is shown (recorded in the access log's section). Numbers are not stored.</summary>
public enum HealthNoticeLocation
{
    LessonRegister = 1,
    DailyAttendance = 2,
    ClassRoster = 3,
    FloorClassView = 4,
    ProfileHeader = 5,
    PrintedList = 6,
}

public static class HealthNoticeLabels
{
    public const string RecordType = "HealthCondition";
    public const string Unavailable = "Health notices unavailable";
    public const string InteractionHeader = "X-Health-Notice-Interaction";

    public static string Location(HealthNoticeLocation l) => l switch
    {
        HealthNoticeLocation.LessonRegister => "lesson register",
        HealthNoticeLocation.DailyAttendance => "Daily Attendance",
        HealthNoticeLocation.ClassRoster => "class roster",
        HealthNoticeLocation.FloorClassView => "floor class view",
        HealthNoticeLocation.ProfileHeader => "profile header",
        _ => "printed list",
    };

    public static string IconSection(HealthNoticeLocation l) => "Staff notice icon · " + Location(l);
    public static string TextSection(HealthNoticeLocation l) => "Staff notice text · " + Location(l);
    public static string PrintSection(HealthNoticeLocation l) => "Staff notice print · " + Location(l);
}

/// <summary>
/// The icons of one rendered view. <see cref="Students"/> carry a notice the viewer may see (logged before this was built);
/// <see cref="Unavailable"/> means some notices could not be logged and are therefore not shown (fail closed).
/// <see cref="InteractionId"/> is the server-issued page interaction (blueprint §6.3 rule 4).
/// </summary>
public sealed class HealthNoticeBatch
{
    public static readonly HealthNoticeBatch None = new() { Location = HealthNoticeLocation.ClassRoster };

    public required HealthNoticeLocation Location { get; init; }
    public IReadOnlySet<int> Students { get; init; } = new HashSet<int>();
    public bool Unavailable { get; init; }
    public string? InteractionId { get; init; }

    public bool Any => Students.Count > 0 || Unavailable;
    public bool Has(int studentId) => Students.Contains(studentId);
}

/// <summary>The minimum notice (blueprint §4.3): never a condition name, diagnosis, history, medication or document.</summary>
public sealed record StaffNoticeText(string Notice, string? Action, ConditionSeverity Severity, bool RequiresEpinephrine)
{
    public string SeverityLabel => HealthLabels.Severity(Severity);
}

public sealed record StaffNoticeReveal(int StudentId, string StudentName, IReadOnlyList<StaffNoticeText> Notices);

public sealed record StaffNoticePrintStudent(int StudentId, string StudentName, IReadOnlyList<StaffNoticeText> Notices);

public sealed record StaffNoticePrint(string Title, string? ClassName, IReadOnlyList<StaffNoticePrintStudent> Students, DateTime PrintedAt, string? PrintedBy);

public interface IHealthNoticeService
{
    /// <summary>
    /// The notice icons for the students of one rendered list, after reach, sharing approval and consent (with the staff
    /// safety notices scope) are checked, and after each newly visible icon is logged in one save. An automatic refresh
    /// carries the interaction id in the <see cref="HealthNoticeLabels.InteractionHeader"/> header; anything else is a new
    /// interaction.
    /// </summary>
    Task<HealthNoticeBatch> ForStudentsAsync(IEnumerable<int> studentIds, HealthNoticeLocation location, CancellationToken ct = default);

    /// <summary>The notice text for one student (checked again and logged first); null when nothing may be shown.</summary>
    Task<StaffNoticeReveal?> RevealAsync(int studentId, HealthNoticeLocation location, CancellationToken ct = default);

    /// <summary>A printable list for one class (or one student), each notice logged as a print first; null when nothing may be shown.</summary>
    Task<StaffNoticePrint?> PrintClassAsync(int classId, CancellationToken ct = default);
    Task<StaffNoticePrint?> PrintStudentAsync(int studentId, HealthNoticeLocation location, CancellationToken ct = default);
}

/// <summary>
/// The server-side record of which (student, notice) pairs were logged in each page interaction (blueprint §6.3 rule 4). Bound
/// to the signed-in account; kept in memory for a limited time. A missing, expired or foreign id is a new interaction, so
/// errors fall on the side of logging again. The browser never decides what is "already visible".
/// </summary>
public sealed class HealthNoticeInteractions
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(2);
    public const int MaxInteractions = 20_000;

    private sealed class Entry(string account, HealthNoticeLocation location, DateTime created)
    {
        public string Account { get; } = account;
        public HealthNoticeLocation Location { get; } = location;
        public DateTime Created { get; } = created;
        public HashSet<(int Student, int Notice)> Logged { get; } = [];
    }

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public string Start(string account, HealthNoticeLocation location)
    {
        Prune();
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        _entries[id] = new Entry(account, location, DateTime.UtcNow);
        return id;
    }

    /// <summary>The pairs already logged in this interaction, or null when the id is unknown, expired or not this account's.</summary>
    public IReadOnlySet<(int Student, int Notice)>? Logged(string? id, string account, HealthNoticeLocation location)
    {
        if (string.IsNullOrEmpty(id) || id.Length != 32 || !_entries.TryGetValue(id, out var e)) return null;
        if (e.Account != account || e.Location != location || DateTime.UtcNow - e.Created > Lifetime) return null;
        lock (e.Logged) return e.Logged.ToHashSet();
    }

    public void Add(string id, IEnumerable<(int Student, int Notice)> pairs)
    {
        if (!_entries.TryGetValue(id, out var e)) return;
        lock (e.Logged) foreach (var p in pairs) e.Logged.Add(p);
    }

    private void Prune()
    {
        var now = DateTime.UtcNow;
        foreach (var (key, e) in _entries)
            if (now - e.Created > Lifetime) _entries.TryRemove(key, out _);
        if (_entries.Count < MaxInteractions) return;
        foreach (var key in _entries.OrderBy(kv => kv.Value.Created).Take(_entries.Count - MaxInteractions / 2).Select(kv => kv.Key).ToList())
            _entries.TryRemove(key, out _);
    }
}

/// <summary>
/// Staff notices (blueprint D8, §6.3, O10). A notice reaches a viewer only when all hold: the viewer is signed in (verified)
/// and the module is on; the student is in the viewer's reach (homeroom and co-teachers of the current year, the floor team
/// of the class's floor, Student Records holders, Student Affairs records holders for their stage, the verified Super
/// Admin); the condition is active, proposed for sharing and approved; and a valid health data consent with the
/// <see cref="ConsentScopes.StaffSafetyNotices"/> code exists today. Every icon newly visible in an interaction, every
/// text reveal and every print is logged before it is shown; when logging fails nothing is shown. Only the minimum notice
/// leaves this service.
/// </summary>
public sealed class HealthNoticeService(SchoolDbContext db, IClinicAccess clinic, ICurrentUser user, ISensitiveAccessBatchLogger logger,
    HealthNoticeInteractions interactions, IHttpContextAccessor http, IStaffAccessEvaluator staffAccess, IStudentAffairsAccess studentAffairs,
    IClassTeamService teams, IClinicWorkflowStore? workflow = null) : IHealthNoticeService
{
    private StudentReach? _reach;

    public async Task<HealthNoticeBatch> ForStudentsAsync(IEnumerable<int> studentIds, HealthNoticeLocation location, CancellationToken ct = default)
    {
        if (!clinic.Enabled || !clinic.Verified || clinic.RecordsLocked || string.IsNullOrEmpty(user.AccountId)) return new HealthNoticeBatch { Location = location };
        // Staff safety notices switched off by the school (Settings → Workflows): none is shown anywhere.
        if (workflow is not null && !(await workflow.GetAsync(ct)).IsOn(ClinicFeature.StaffNotices)) return new HealthNoticeBatch { Location = location };
        var ids = studentIds.Distinct().ToList();
        if (ids.Count == 0) return new HealthNoticeBatch { Location = location };
        var pairs = await VisibleAsync(ids, ct);
        if (pairs.Count == 0) return new HealthNoticeBatch { Location = location };

        // Rule 4: only an interaction this server issued to this account (and still holds) can suppress re-logging.
        var account = user.AccountId!;
        var sentId = http.HttpContext?.Request.Headers[HealthNoticeLabels.InteractionHeader].ToString();
        var already = interactions.Logged(sentId, account, location);
        var interaction = already is null ? interactions.Start(account, location) : sentId!;
        var fresh = pairs.Where(p => already is null || !already.Contains((p.Student, p.Notice))).ToList();
        if (fresh.Count > 0)
        {
            try
            {
                await logger.RecordManyAsync(ErpModule.HealthClinic,
                    fresh.Select(p => new SensitiveAccessEntry(HealthNoticeLabels.RecordType, p.Notice, HealthNoticeLabels.IconSection(location), SensitiveAccessAction.View, p.Student)).ToList(), ct);
                interactions.Add(interaction, fresh.Select(p => (p.Student, p.Notice)));
            }
            catch (Exception ex) when (ex is DbUpdateException or PendingChangesException or InvalidOperationException)
            {
                // Rule 7: the notices that could not be logged are not shown.
                var logged = pairs.Where(p => already?.Contains((p.Student, p.Notice)) == true).Select(p => p.Student);
                var failed = fresh.Select(p => p.Student).ToHashSet();
                return new HealthNoticeBatch
                {
                    Location = location, InteractionId = interaction, Unavailable = true,
                    Students = logged.Where(s => !failed.Contains(s)).ToHashSet(),
                };
            }
        }
        return new HealthNoticeBatch { Location = location, InteractionId = interaction, Students = pairs.Select(p => p.Student).ToHashSet() };
    }

    public async Task<StaffNoticeReveal?> RevealAsync(int studentId, HealthNoticeLocation location, CancellationToken ct = default)
    {
        clinic.EnsureVerified();
        if (!Enum.IsDefined(location) || location == HealthNoticeLocation.PrintedList) return null;
        var texts = await TextsAsync([studentId], ct);
        if (!texts.TryGetValue(studentId, out var list)) return null;
        // Logged first; a failed log refuses the reveal (rule 7).
        await logger.RecordManyAsync(ErpModule.HealthClinic,
            list.Select(n => new SensitiveAccessEntry(HealthNoticeLabels.RecordType, n.Id, HealthNoticeLabels.TextSection(location), SensitiveAccessAction.View, studentId)).ToList(), ct);
        var name = await db.Students.AsNoTracking().Where(s => s.Id == studentId).Select(s => s.FullName).FirstAsync(ct);
        return new StaffNoticeReveal(studentId, name, list.Select(n => n.Text).ToList());
    }

    public async Task<StaffNoticePrint?> PrintClassAsync(int classId, CancellationToken ct = default)
    {
        clinic.EnsureVerified();
        var cls = await db.Classes.AsNoTracking().Where(c => c.Id == classId).Select(c => new { c.Id, c.Name }).FirstOrDefaultAsync(ct);
        if (cls is null || !(await ReachAsync(ct)).CoversClass(cls.Id)) return null;
        var students = await db.Students.AsNoTracking().Where(s => s.SchoolClassId == classId && s.Status == StudentStatus.Active)
            .OrderBy(s => s.ListNumber).ThenBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct);
        var texts = await TextsAsync(students.Select(s => s.Id).ToList(), ct);
        return await PrintAsync($"Health notices · {cls.Name}", cls.Name, students.Where(s => texts.ContainsKey(s.Id)).Select(s => (s.Id, s.FullName)).ToList(),
            texts, HealthNoticeLocation.PrintedList, ct);
    }

    public async Task<StaffNoticePrint?> PrintStudentAsync(int studentId, HealthNoticeLocation location, CancellationToken ct = default)
    {
        clinic.EnsureVerified();
        if (!Enum.IsDefined(location)) return null;
        var texts = await TextsAsync([studentId], ct);
        if (!texts.ContainsKey(studentId)) return null;
        var s = await db.Students.AsNoTracking().Where(x => x.Id == studentId).Select(x => new { x.Id, x.FullName, Class = x.SchoolClass.Name }).FirstAsync(ct);
        return await PrintAsync($"Health notice · {s.FullName}", s.Class, [(s.Id, s.FullName)], texts, location, ct);
    }

    private async Task<StaffNoticePrint?> PrintAsync(string title, string? className, IReadOnlyList<(int Id, string Name)> students,
        Dictionary<int, List<(int Id, StaffNoticeText Text)>> texts, HealthNoticeLocation location, CancellationToken ct)
    {
        if (students.Count == 0) return null;
        await logger.RecordManyAsync(ErpModule.HealthClinic, students.SelectMany(s => texts[s.Id].Select(n =>
            new SensitiveAccessEntry(HealthNoticeLabels.RecordType, n.Id, HealthNoticeLabels.PrintSection(location), SensitiveAccessAction.Print, s.Id))).ToList(), ct);
        return new StaffNoticePrint(title, className, students.Select(s => new StaffNoticePrintStudent(s.Id, s.Name, texts[s.Id].Select(n => n.Text).ToList())).ToList(),
            SchoolTime.Current.UtcNow, user.AccountName());
    }

    // ------------------------------------------------------------------ the checks

    /// <summary>The (student, condition) pairs the viewer may see now, for students in reach.</summary>
    private async Task<List<(int Student, int Notice)>> VisibleAsync(List<int> ids, CancellationToken ct)
    {
        var inReach = await InReachAsync(ids, ct);
        if (inReach.Count == 0) return [];
        var rows = await Shared(inReach).Select(x => new { x.Condition.Id, x.Condition.StudentId, x.Scope }).ToListAsync(ct);
        // The scope is checked again in memory with the canonical parser: an unknown code never grants anything.
        return rows.Where(r => ConsentScopes.Covers(r.Scope, ConsentScopes.StaffSafetyNotices)).Select(r => (r.StudentId, r.Id)).Distinct().ToList();
    }

    private async Task<Dictionary<int, List<(int Id, StaffNoticeText Text)>>> TextsAsync(List<int> ids, CancellationToken ct)
    {
        var inReach = await InReachAsync(ids, ct);
        if (inReach.Count == 0) return [];
        var rows = await Shared(inReach).OrderByDescending(x => x.Condition.Severity).ThenBy(x => x.Condition.Id)
            .Select(x => new { x.Condition.Id, x.Condition.StudentId, x.Condition.StaffNotice, x.Condition.StaffAction, x.Condition.Severity, x.Condition.RequiresEpinephrine, x.Scope })
            .ToListAsync(ct);
        return rows.Where(r => ConsentScopes.Covers(r.Scope, ConsentScopes.StaffSafetyNotices) && r.StaffNotice is not null)
            .GroupBy(r => r.StudentId)
            .ToDictionary(g => g.Key, g => g.Select(r => (r.Id, new StaffNoticeText(r.StaffNotice!, r.StaffAction, r.Severity, r.RequiresEpinephrine))).ToList());
    }

    /// <summary>Approved, shared, active conditions of the students whose current health data consent covers staff notices today.</summary>
    private IQueryable<SharedRow> Shared(List<int> studentIds)
    {
        var today = SchoolTime.Current.Today;
        var consents = HealthConsentGate.Covering(db.GuardianConsents.AsNoTracking(), ConsentScopes.StaffSafetyNotices, today);
        return db.HealthConditions.AsNoTracking()
            .Where(c => studentIds.Contains(c.StudentId) && c.Active && c.EndedAt == null && c.ShareWithStaff && c.ShareApprovedAt != null && c.StaffNotice != null)
            .Select(c => new SharedRow { Condition = c, Scope = consents.Where(g => g.StudentId == c.StudentId).Select(g => g.Scope).FirstOrDefault() })
            .Where(x => x.Scope != null);
    }

    private sealed class SharedRow
    {
        public HealthCondition Condition { get; init; } = null!;
        public string? Scope { get; init; }
    }

    private async Task<List<int>> InReachAsync(List<int> ids, CancellationToken ct)
    {
        var reach = await ReachAsync(ct);
        if (reach.IsEmpty) return [];
        var students = await db.Students.AsNoTracking().Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.SchoolClassId }).ToListAsync(ct);
        return students.Where(s => reach.CoversClass(s.SchoolClassId)).Select(s => s.Id).ToList();
    }

    /// <summary>The classes whose students' notices the viewer may see (blueprint §6.3 "Reach"). Subject teachers: none yet (no timetable teachers).</summary>
    private async Task<StudentReach> ReachAsync(CancellationToken ct)
    {
        if (_reach is not null) return _reach;
        if (!clinic.Enabled || !clinic.Verified || clinic.RecordsLocked) return _reach = StudentReach.None;
        if (clinic.IsVerifiedSuperAdmin) return _reach = StudentReach.Everyone;
        if (user.StaffId is not { } me) return _reach = StudentReach.None;
        if (await staffAccess.AllowsAsync(StaffAccessRule.StudentRecords, ct)) return _reach = StudentReach.Everyone;
        var records = await studentAffairs.StudentsAsync(StudentAffairsPermission.RecordsView, ct);
        if (records.All) return _reach = StudentReach.Everyone;
        var classes = new HashSet<int>(records.ClassIds);

        var year = await teams.CurrentYearAsync(ct);
        if (year is not null)
            classes.UnionWith(await db.ClassTeachingAssignments.AsNoTracking().Where(a => a.StaffMemberId == me && a.IsActive && a.AcademicYearId == year.Id)
                .Select(a => a.SchoolClassId).ToListAsync(ct));

        // The floor team: the classes of each floor they serve (the floor's grade range, else its Matrons' classes).
        var floors = await db.FloorStaffAssignments.AsNoTracking().Where(a => a.StaffMemberId == me && a.IsCurrent && a.Floor.IsActive)
            .Select(a => new { a.FloorId, a.Floor.GradeRange }).Distinct().ToListAsync(ct);
        if (floors.Count > 0)
        {
            var all = (await db.Classes.AsNoTracking().Where(c => c.IsActive).Select(c => new { c.Id, c.Name, c.SortOrder }).ToListAsync(ct))
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();
            var floorIds = floors.Select(f => f.FloorId).ToList();
            var matrons = await db.FloorStaffClasses.AsNoTracking().Where(c => c.Assignment.IsCurrent && floorIds.Contains(c.Assignment.FloorId))
                .Select(c => new { c.Assignment.FloorId, c.SchoolClassId }).ToListAsync(ct);
            foreach (var f in floors)
            {
                var range = FloorClassRange.Resolve(f.GradeRange, all, c => c.Name, c => c.SortOrder);
                if (range is not null) classes.UnionWith(range.Select(c => c.Id));
                else classes.UnionWith(matrons.Where(m => m.FloorId == f.FloorId).Select(m => m.SchoolClassId));
            }
        }
        return _reach = classes.Count == 0 ? StudentReach.None : new StudentReach(false, classes, new HashSet<string>());
    }
}
