using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.FloorManagement;

// ================================================================== timing rules (pure)

/// <summary>A check's state for one lesson. Completed only when it was saved: time passing never completes a check.</summary>
public enum CheckState
{
    NotYetDue = 1,
    Due = 2,

    /// <summary>Today, past its window while its lesson is still running, not saved: it can still be recorded (late).</summary>
    Overdue = 3,

    /// <summary>Not saved and its lesson has ended (today after the lesson's end, or an earlier day).</summary>
    Missed = 4,
    Completed = 5,

    /// <summary>No requirement: the lesson is cancelled, has no start time, or ends before the check would be due.</summary>
    NotApplicable = 6,
}

/// <summary>The three checks of a lesson: +6, +25 and +40 minutes after the lesson's own start (as Floor Audit's rounds).</summary>
public static class LessonChecks
{
    public const int Count = 3;
    public static bool IsValid(int n) => n is >= 1 and <= Count;

    public static string Name(int n) => n switch { 1 => "First Check", 2 => "Second Check", 3 => "Third Check", _ => "Check" };
    public static string Short(int n) => n switch { 1 => "First", 2 => "Second", 3 => "Third", _ => "" };

    public static string Purpose(int n) => n switch
    {
        1 => "Teacher arrival and classroom readiness",
        2 => "Classroom stability and assistance",
        3 => "Cleanliness, problems and lesson condition",
        _ => "",
    };

    public static int Offset(int n) => FloorAuditRounds.OffsetMinutes[n - 1];
    public static TimeOnly Due(TimeOnly start, int n) => FloorAuditRounds.TimeOf(start, n);

    /// <summary>A check is required when the lesson takes place, has a start time and is still running when the check is due.</summary>
    public static bool Applies(TimeOnly? start, TimeOnly? end, bool cancelled, int n) =>
        !cancelled && start is { } s && (end is not { } e || Due(s, n) < e);

    /// <summary>Why a check has no requirement (null when it applies).</summary>
    public static string? NotApplicableReason(TimeOnly? start, TimeOnly? end, bool cancelled, int n) =>
        cancelled ? "The lesson is cancelled on this date."
        : start is not { } s ? "The period has no start time, so the check cannot be scheduled."
        : end is { } e && Due(s, n) >= e ? $"The lesson ends at {FloorAuditLabels.Time(e)}, before this check would be due ({FloorAuditLabels.Time(Due(s, n))})."
        : null;

    /// <summary>
    /// When a lesson is over for monitoring: its scheduled end — no check deadline falls after the lesson has ended. A lesson
    /// without an end time is over when its third check's window closes.
    /// </summary>
    public static TimeOnly LessonOver(TimeOnly start, TimeOnly? end) => end ?? FloorAuditRounds.WindowEnd(start, null, Count);

    /// <summary>A check's window: until the next check is due (the third: until the lesson is over), never after the lesson's end.</summary>
    public static TimeOnly WindowEnd(TimeOnly start, TimeOnly? end, int n)
    {
        var window = FloorAuditRounds.WindowEnd(start, end, n);
        var over = LessonOver(start, end);
        return window < over ? window : over;
    }

    /// <summary>
    /// Not yet due before start + offset; Due until its window closes (the next check's time; the third: the lesson's end);
    /// then Overdue while the lesson is still running; Missed once the lesson has ended (or on an earlier day). Completed only
    /// when saved (and not cancelled), whatever the time — time passing never completes a check.
    /// </summary>
    public static CheckState State(TimeOnly? start, TimeOnly? end, bool cancelled, int n, bool saved, DateOnly date, DateOnly today, TimeOnly now)
    {
        if (saved) return CheckState.Completed;
        if (!Applies(start, end, cancelled, n)) return CheckState.NotApplicable;
        var s = start!.Value;
        if (date > today || (date == today && now < Due(s, n))) return CheckState.NotYetDue;
        if (date < today) return CheckState.Missed;
        if (now < WindowEnd(s, end, n)) return CheckState.Due;
        return now < LessonOver(s, end) ? CheckState.Overdue : CheckState.Missed;
    }

    public static string Label(CheckState s) => s switch
    {
        CheckState.NotYetDue => "Not yet due",
        CheckState.Due => "Due",
        CheckState.Overdue => "Overdue",
        CheckState.Missed => "Missed",
        CheckState.Completed => "Completed",
        _ => "Not required",
    };
}

/// <summary>A session of a floor on a date: one period number, every lesson the floor's classes have in it.</summary>
public sealed record FloorSession(int Number, IReadOnlyList<LessonView> Lessons)
{
    public string Label => $"Session {Number}";
    private IEnumerable<LessonView> Running => Lessons.Where(l => l.CancelReason is null && l.Start is not null);
    public bool Cancelled => Lessons.Count > 0 && Lessons.All(l => l.CancelReason is not null);
    public TimeOnly? Start => Running.Select(l => l.Start).Min();
    public TimeOnly? End => Running.Select(l => l.End ?? l.Start!.Value.AddMinutes(FloorAuditRounds.OffsetMinutes[^1] + FloorAuditRounds.LastRoundMinutes)).Max();

    /// <summary>When the session has ended: the latest scheduled end of its lessons (no monitoring deadline after the lessons end).</summary>
    public TimeOnly? Over => Running.Select(l => (TimeOnly?)LessonChecks.LessonOver(l.Start!.Value, l.End)).Max();

    /// <summary>All the floor's lessons in it start and end at the same times (the session time is then shown once).</summary>
    public bool UniformTimes => Running.Select(l => (l.Start, l.End)).Distinct().Count() <= 1;
    public bool IsTimed => Start is not null;
}

public enum SessionTiming
{
    Running = 1,
    Upcoming = 2,
    Ended = 3,

    /// <summary>A session of another date (reviewed).</summary>
    OtherDay = 4,
}

/// <summary>
/// The end-of-day picture of a floor once every scheduled session of the date has ended (today after the last lesson's end,
/// or an earlier school day): the school hours from the timetable and the day's monitoring from the saved records.
/// </summary>
public sealed record DaySummary(
    DateOnly Date, bool IsToday, TimeOnly Start, TimeOnly End, int Sessions, int Lessons, int Classes, int ChecksRequired, int ChecksCompleted,
    int ChecksMissed, int LessonsOutstanding, int LessonsCancelled, int ExitEvents, int ExitStudents);

/// <summary>Groups a floor's lessons of a date into sessions and finds the current one. Pure: no database, no clock.</summary>
public static class FloorSessionPlan
{
    public static IReadOnlyList<FloorSession> Build(IEnumerable<LessonView> lessons) =>
        lessons.GroupBy(l => l.SlotNumber).OrderBy(g => g.Key)
            .Select(g => new FloorSession(g.Key, g.OrderBy(l => l.ClassOrder).ThenBy(l => l.ClassName).ToList())).ToList();

    /// <summary>
    /// The session running at <paramref name="now"/> (the latest one started and not over — classes with an earlier break may
    /// already be in the next period), else the next one to start, else the day's last session. Null without timed sessions.
    /// </summary>
    public static FloorSession? Current(IReadOnlyList<FloorSession> sessions, TimeOnly now)
    {
        var timed = sessions.Where(s => s.IsTimed).ToList();
        if (timed.Count == 0) return null;
        return timed.Where(s => s.Start <= now && now < s.Over).OrderBy(s => s.Start).ThenBy(s => s.Number).LastOrDefault()
               ?? timed.Where(s => s.Start > now).OrderBy(s => s.Start).ThenBy(s => s.Number).FirstOrDefault()
               ?? timed.OrderBy(s => s.Over).ThenBy(s => s.Number).Last();
    }

    public static SessionTiming Timing(FloorSession s, DateOnly date, DateOnly today, TimeOnly now) =>
        date != today ? SessionTiming.OtherDay
        : s.Start is { } st && now < st ? SessionTiming.Upcoming
        : s.Over is { } over && now >= over ? SessionTiming.Ended
        : SessionTiming.Running;
}

/// <summary>
/// A floor's classrooms from its grade range as recorded on the floor ("PreK - G1B"): every active class from the first named
/// class to the last, in the school's class order. Pure. Null when the range is missing or does not name two existing classes.
/// </summary>
public static class FloorClassRange
{
    private static readonly Regex Separator = new(@"\s*(?:-|–|—|\bto\b)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static IReadOnlyList<T>? Resolve<T>(string? gradeRange, IReadOnlyList<T> classes, Func<T, string> name, Func<T, int> order)
    {
        if (string.IsNullOrWhiteSpace(gradeRange)) return null;
        var parts = Separator.Split(gradeRange.Trim()).Where(p => p.Length > 0).ToArray();
        if (parts.Length != 2) return null;
        var first = classes.Where(c => string.Equals(name(c).Trim(), parts[0], StringComparison.OrdinalIgnoreCase)).ToList();
        var last = classes.Where(c => string.Equals(name(c).Trim(), parts[1], StringComparison.OrdinalIgnoreCase)).ToList();
        if (first.Count != 1 || last.Count != 1) return null;
        var (from, to) = (order(first[0]), order(last[0]));
        if (from > to) (from, to) = (to, from);
        return classes.Where(c => order(c) >= from && order(c) <= to).OrderBy(order).ThenBy(name).ToList();
    }
}

// ================================================================== read models

public sealed record MonitorFloorCard(
    int Id, string Name, string? GradeRange, bool IsActive, FloorPerson? Coordinator, FloorPerson? Supervisor, IReadOnlyList<string> ClassNames,
    int LessonsToday, int ChecksDone, int ChecksDue, int ExitEvents, int ExitStudents, string? RangeProblem = null)
{
    public bool HasClasses => ClassNames.Count > 0;
}

public sealed record CheckCell(int Number, CheckState State, TimeOnly? Due, int Issues, string? By, DateTime? SubmittedAt, string? Reason, bool Edited = false)
{
    public bool CanOpen => State is CheckState.Due or CheckState.Overdue or CheckState.Completed or CheckState.Missed;
}

public sealed record ExitLine(int Id, int Students, LessonExitDestination Destination, string DestinationName, TimeOnly Time, string? Notes, string? By, DateTime At)
{
    public bool Voided { get; init; }
    public string? VoidedBy { get; init; }
    public DateTime? VoidedAt { get; init; }
    public string? VoidReason { get; init; }
    public int Edits { get; init; }
    public string? UpdatedBy { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public bool CanChange { get; init; }
}

public sealed record ExitSummary(int Events, int Students, IReadOnlyList<(string Destination, int Students)> Breakdown)
{
    public static readonly ExitSummary None = new(0, 0, []);

    /// <summary>Totals of the exits that count (cancelled ones are left out).</summary>
    public static ExitSummary Of(IEnumerable<ExitLine> exits)
    {
        var list = exits.Where(e => !e.Voided).ToList();
        return new ExitSummary(list.Count, list.Sum(e => e.Students),
            list.GroupBy(e => e.DestinationName, StringComparer.OrdinalIgnoreCase).Select(g => (g.First().DestinationName, g.Sum(e => e.Students)))
                .OrderByDescending(x => x.Item2).ThenBy(x => x.Item1).ToList());
    }
}

/// <summary>
/// One class of the floor in the shown session: its lesson (from the timetable, or as recorded when it was monitored), its
/// three checks and its exits. <see cref="HasLesson"/> false: the class has no lesson in this period (nothing is required).
/// </summary>
public sealed record MonitorRow(
    int ClassId, string ClassName, bool HasLesson, string? Subject, string? Teacher, string? Substitute, TimeOnly? Start, TimeOnly? End,
    string? CancelReason, bool AsRecorded, string? MonitoredOn, IReadOnlyList<CheckCell> Checks, ExitSummary Exits, bool CanRecordExit, string? ExitNote);

public sealed class FloorWorkflowPage
{
    public required FloorUser User { get; init; }
    public required MonitorFloorCard Floor { get; init; }
    public required DateOnly Date { get; init; }
    public required DateOnly Today { get; init; }
    public required TimeOnly Now { get; init; }
    public bool IsToday => Date == Today;
    public bool IsSchoolDay { get; init; } = true;
    public string? Holiday { get; init; }
    public IReadOnlyList<FloorSession> Sessions { get; init; } = [];
    public FloorSession? Session { get; init; }
    public int? CurrentNumber { get; init; }
    public SessionTiming Timing { get; init; }

    /// <summary>Following the clock (no session chosen): the page switches to the next session by itself.</summary>
    public bool Live { get; init; }
    public IReadOnlyList<MonitorRow> Rows { get; init; } = [];
    public bool CanCheck { get; init; }
    public bool CanRecordExits { get; init; }

    /// <summary>Every scheduled session of the date has ended (school hours are over): the end-of-day summary. Null otherwise.</summary>
    public DaySummary? DayEnded { get; init; }

    /// <summary>The date's school hours from the floor's timetable (first lesson start, last lesson end); null without timed lessons.</summary>
    public TimeOnly? DayStart { get; init; }
    public TimeOnly? DayEnd { get; init; }

    public int? Previous => Session is null ? null : Sessions.Where(s => s.Number < Session.Number).Select(s => (int?)s.Number).LastOrDefault();
    public int? Next => Session is null ? null : Sessions.Where(s => s.Number > Session.Number).Select(s => (int?)s.Number).FirstOrDefault();
}

/// <summary>One line of a record's audit trail: recorded, edited or cancelled.</summary>
public sealed record ChangeLine(string What, DateTime At, string? By, string? Reason, string? Details);

public sealed record HistoryCheck(int Number, DateTime SubmittedAt, string? By, int Issues, int Edits);

public sealed record HistoryLesson(
    int SessionId, DateOnly Date, int Period, string SessionLabel, string ClassName, string Subject, string? Teacher, TimeOnly Start, TimeOnly? End,
    string? Supervisor, IReadOnlyList<HistoryCheck> Checks, ExitSummary Exits, int CancelledChecks, int CancelledExits);

public sealed record HistoryChange(DateOnly Date, int Period, string ClassName, string Record, FloorLessonChangeAction Action, DateTime At, string? By,
    string? Reason, string Details);

public sealed record FloorMonitoringHistory(MonitorFloorCard Floor, DateOnly From, DateOnly To, IReadOnlyList<HistoryLesson> Lessons, IReadOnlyList<HistoryChange> Changes);

// ================================================================== forms

/// <summary>A check's form. Answers bind from radio buttons ("true" / "false", enum names); the rest describes the lesson.</summary>
public sealed class CheckFormModel
{
    public int FloorId { get; set; }
    public int ClassId { get; set; }
    public string Date { get; set; } = "";
    public int Session { get; set; }
    public int Check { get; set; }

    /// <summary>Editing this saved check (null: recording a new one).</summary>
    public int? EditId { get; set; }
    public string? ChangeReason { get; set; }

    public TeacherArrival? TeacherArrival { get; set; }
    public string? TeacherArrivedAt { get; set; }
    public bool? MaterialsReady { get; set; }
    public LessonAttendanceTaken? AttendanceTaken { get; set; }
    public bool? ClassroomReady { get; set; }
    public string? ReadinessIssue { get; set; }
    public bool? NeedsAssistance { get; set; }
    public string? AssistanceDetails { get; set; }
    public bool? ClassroomStable { get; set; }
    public bool? TeachingProperly { get; set; }
    public bool? LessonProgressing { get; set; }
    public string? ProgressNotes { get; set; }
    public bool? ClassroomClean { get; set; }
    public string? CleanlinessIssue { get; set; }
    public bool? EverythingInOrder { get; set; }
    public bool? ProblemsOccurred { get; set; }
    public string? ProblemDetails { get; set; }
    public bool? TeacherPresent { get; set; }
    public string? Notes { get; set; }

    // ---- display
    public string FloorName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string? Subject { get; set; }
    public string? Teacher { get; set; }
    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
    public TimeOnly? Due { get; set; }
    public CheckState State { get; set; }
    public bool ReadOnly { get; set; }
    public string? ReadOnlyReason { get; set; }
    public int? SavedId { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public int Issues { get; set; }
    public int Edits { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>The saved check can be edited or cancelled by the person working.</summary>
    public bool CanChange { get; set; }
    public bool LateEntry { get; set; }
    public IReadOnlyList<ChangeLine> History { get; set; } = [];
}

public sealed class ExitFormModel
{
    public int FloorId { get; set; }
    public int ClassId { get; set; }
    public string Date { get; set; } = "";
    public int Session { get; set; }

    /// <summary>Editing this saved exit (null: adding one).</summary>
    public int? EditId { get; set; }
    public string? ChangeReason { get; set; }
    public int? StudentCount { get; set; }
    public LessonExitDestination? Destination { get; set; }
    public string? CustomDestination { get; set; }
    public string? ExitTime { get; set; }
    public string? Notes { get; set; }

    // ---- display
    public string FloorName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string? Subject { get; set; }
    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
    public IReadOnlyList<ExitLine> Exits { get; set; } = [];
    public ExitSummary Summary { get; set; } = ExitSummary.None;
    public IReadOnlyList<string> Suggestions { get; set; } = [];
    public bool CanAdd { get; set; }
    public string? CannotAddReason { get; set; }
    public IReadOnlyList<ChangeLine> History { get; set; } = [];
}

/// <summary>Cancelling (voiding) a saved check or exit: the reason is required; the record is kept.</summary>
public sealed class VoidFormModel
{
    public int FloorId { get; set; }

    /// <summary>"check" or "exit".</summary>
    public string Kind { get; set; } = "";
    public int Id { get; set; }
    public int ClassId { get; set; }
    public string Date { get; set; } = "";
    public int Session { get; set; }
    public string? Reason { get; set; }

    // ---- display
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public bool CanVoid { get; set; }
    public string? Problem { get; set; }
}

public interface IFloorMonitoringService
{
    Task<FloorUser> CurrentAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MonitorFloorCard>> FloorsAsync(CancellationToken ct = default);

    /// <summary>A floor's workflow on a date: the chosen session (by period number) or, without one, the current session.</summary>
    Task<FloorWorkflowPage?> FloorAsync(int floorId, DateOnly? date, int? session, CancellationToken ct = default);
    Task<CheckFormModel?> CheckFormAsync(int floorId, int classId, DateOnly date, int session, int check, CancellationToken ct = default);
    Task<ServiceResult> SaveCheckAsync(CheckFormModel form, CancellationToken ct = default);
    Task<CheckFormModel?> EditCheckFormAsync(int floorId, int checkId, CancellationToken ct = default);
    Task<ServiceResult> EditCheckAsync(int floorId, int checkId, CheckFormModel form, CancellationToken ct = default);
    Task<ExitFormModel?> ExitFormAsync(int floorId, int classId, DateOnly date, int session, CancellationToken ct = default);
    Task<ServiceResult> AddExitAsync(ExitFormModel form, CancellationToken ct = default);
    Task<ExitFormModel?> EditExitFormAsync(int floorId, int exitId, CancellationToken ct = default);
    Task<ServiceResult> EditExitAsync(int floorId, int exitId, ExitFormModel form, CancellationToken ct = default);
    Task<VoidFormModel?> VoidFormAsync(int floorId, string kind, int id, CancellationToken ct = default);
    Task<ServiceResult> VoidAsync(int floorId, string kind, int id, string? reason, CancellationToken ct = default);
    Task<FloorMonitoringHistory?> HistoryAsync(int floorId, DateOnly from, DateOnly to, CancellationToken ct = default);
}

/// <summary>
/// Floor Monitoring Workflow. A floor's classrooms are those of its grade range (recorded on the floor: "PreK - G1B"; the
/// Matrons' classes only when a floor has no usable range); the lessons come from the timetable (Lessons.OnAsync: holidays,
/// cancellations, substitutions and class-specific periods included); times are school time (Africa/Cairo). A monitored
/// lesson is recorded only when its first check or exit is saved — never when the page is viewed or refreshed. Permissions
/// follow Floor Management: checks by the floor's Floor Supervisor, its Stage Coordinator and administrators; exits by anyone
/// on the floor's team and administrators; the Super Admin can do everything (late entries, edits and cancellations at any
/// time) without choosing "Working as". Saved records are edited or cancelled, never deleted: every change is logged.
/// </summary>
public sealed class FloorMonitoringService(SchoolDbContext db, IFloorManagementService floors, ISchoolTimeService? time = null)
    : IFloorMonitoringService
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };
    private readonly ISchoolTimeService _clock = time ?? SchoolTime.Current;

    public Task<FloorUser> CurrentAsync(CancellationToken ct = default) => floors.CurrentAsync(ct);

    private static string Actor(FloorUser u) => Trunc(u.Name ?? (u.IsSuperAdmin ? CurrentUserNames.SuperAdmin : null), FloorLessonCheck.PersonMaxLength) ?? "";

    // ================================================================== floors and their classrooms

    private sealed record FloorClasses(IReadOnlyList<(int Id, string Name, int Order)> Classes, string? RangeProblem);

    /// <summary>Each floor's classrooms: its grade range over the class list; without a usable range, its Matrons' classes.</summary>
    private async Task<Dictionary<int, FloorClasses>> FloorClassesAsync(CancellationToken ct)
    {
        var floorRows = await db.Floors.AsNoTracking().Select(f => new { f.Id, f.GradeRange }).ToListAsync(ct);
        var classes = (await db.Classes.AsNoTracking().Where(c => c.IsActive).Select(c => new { c.Id, c.Name, c.SortOrder }).ToListAsync(ct))
            .Select(c => (c.Id, c.Name, Order: c.SortOrder)).OrderBy(c => c.Order).ThenBy(c => c.Name).ToList();
        var matrons = (await db.FloorStaffClasses.AsNoTracking().Where(c => c.Assignment.IsCurrent)
                .Select(c => new { c.Assignment.FloorId, c.SchoolClassId, c.SchoolClass.Name, c.SchoolClass.SortOrder }).ToListAsync(ct))
            .GroupBy(c => c.FloorId)
            .ToDictionary(g => g.Key, g => g.DistinctBy(c => c.SchoolClassId).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => (c.SchoolClassId, c.Name, c.SortOrder)).ToList());
        var result = new Dictionary<int, FloorClasses>();
        foreach (var f in floorRows)
        {
            var range = FloorClassRange.Resolve(f.GradeRange, classes, c => c.Name, c => c.Order);
            if (range is not null) { result[f.Id] = new FloorClasses(range, null); continue; }
            var problem = string.IsNullOrWhiteSpace(f.GradeRange) ? null
                : $"The grade range “{f.GradeRange}” does not name two existing classes; the Matrons' classes are used instead.";
            result[f.Id] = new FloorClasses(matrons.GetValueOrDefault(f.Id) ?? [], problem);
        }
        return result;
    }

    private async Task<List<LessonView>> LessonsAsync(DateOnly date, SchoolDays days, CancellationToken ct) =>
        await Lessons.OnAsync(db, date, days, null, ct, _clock);

    public async Task<IReadOnlyList<MonitorFloorCard>> FloorsAsync(CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        var all = (await floors.FloorsAsync(false, ct)).Where(f => f.IsActive && u.CanView(f.Id)).ToList();
        var classes = await FloorClassesAsync(ct);
        var today = _clock.Today;
        var now = _clock.TimeOfDay;
        var days = await SchoolDays.LoadAsync(db, ct);
        var lessons = await LessonsAsync(today, days, ct);
        var records = await RecordsAsync(all.Select(f => f.Id).ToList(), today, ct);
        return all.Select(f => Card(f, classes.GetValueOrDefault(f.Id) ?? new FloorClasses([], null), lessons, records, today, now)).ToList();
    }

    private static IEnumerable<FloorLessonCheck> Active(IEnumerable<FloorLessonCheck>? checks) => checks?.Where(c => c.VoidedAt == null) ?? [];
    private static IEnumerable<FloorLessonExit> Active(IEnumerable<FloorLessonExit>? exits) => exits?.Where(e => e.VoidedAt == null) ?? [];

    private static MonitorFloorCard Card(FloorTeamCard f, FloorClasses fc, IReadOnlyList<LessonView> lessons,
        IReadOnlyList<FloorLessonSession> records, DateOnly today, TimeOnly now)
    {
        var ids = fc.Classes.Select(c => c.Id).ToHashSet();
        var mine = lessons.Where(l => ids.Contains(l.ClassId)).ToList();
        var rec = records.Where(r => r.FloorId == f.Id).ToList();
        int done = 0, due = 0;
        foreach (var l in mine)
        {
            var r = rec.FirstOrDefault(x => x.SchoolClassId == l.ClassId && x.PeriodNumber == l.SlotNumber);
            for (var n = 1; n <= LessonChecks.Count; n++)
            {
                var saved = Active(r?.Checks).Any(c => c.CheckNumber == n);
                var state = LessonChecks.State(l.Start, l.End, l.CancelReason is not null, n, saved, today, today, now);
                if (state == CheckState.Completed) done++;
                if (state is CheckState.Completed or CheckState.Due or CheckState.Overdue or CheckState.Missed) due++;
            }
        }
        var exits = rec.SelectMany(r => Active(r.Exits)).ToList();
        return new MonitorFloorCard(f.Id, f.Name, f.GradeRange, f.IsActive, f.Lead(FloorRole.StageCoordinator), f.Lead(FloorRole.FloorSupervisor),
            fc.Classes.Select(c => c.Name).ToList(), mine.Count(l => l.CancelReason is null), done, due, exits.Count, exits.Sum(e => e.StudentCount), fc.RangeProblem);
    }

    /// <summary>The monitored lessons of these floors on a date, with their checks and exits (read only).</summary>
    private async Task<List<FloorLessonSession>> RecordsAsync(IReadOnlyCollection<int> floorIds, DateOnly date, CancellationToken ct) =>
        await db.FloorLessonSessions.AsNoTracking().AsSplitQuery().Include(s => s.Checks).Include(s => s.Exits)
            .Where(s => s.Date == date && floorIds.Contains(s.FloorId)).ToListAsync(ct);

    // ================================================================== a floor's workflow

    public async Task<FloorWorkflowPage?> FloorAsync(int floorId, DateOnly? date, int? session, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        var team = (await floors.FloorsAsync(false, ct)).FirstOrDefault(f => f.Id == floorId);
        if (team is null || !u.CanView(floorId)) return null;
        var today = _clock.Today;
        var now = _clock.TimeOfDay;
        var day = date ?? today;
        var days = await SchoolDays.LoadAsync(db, ct);
        var fc = (await FloorClassesAsync(ct)).GetValueOrDefault(floorId) ?? new FloorClasses([], null);
        var classes = fc.Classes;
        var classIds = classes.Select(c => c.Id).ToHashSet();

        // Lessons of the floor's classes; records of the date: this floor's, and any of its classes recorded on another floor.
        var lessons = (await LessonsAsync(day, days, ct)).Where(l => classIds.Contains(l.ClassId)).ToList();
        var records = await db.FloorLessonSessions.AsNoTracking().AsSplitQuery().Include(s => s.Checks).Include(s => s.Exits)
            .Where(s => s.Date == day && (s.FloorId == floorId || classIds.Contains(s.SchoolClassId))).ToListAsync(ct);
        // A class recorded on this floor that no longer belongs to it (or whose lesson changed since) still shows, as recorded.
        foreach (var r in records.Where(r => r.FloorId == floorId && !lessons.Any(l => l.ClassId == r.SchoolClassId && l.SlotNumber == r.PeriodNumber)))
            lessons.Add(FromRecord(r));

        var sessions = FloorSessionPlan.Build(lessons);
        var current = day == today ? FloorSessionPlan.Current(sessions, now) : null;
        var shown = session is { } n ? sessions.FirstOrDefault(s => s.Number == n) : current ?? sessions.FirstOrDefault(s => s.IsTimed) ?? sessions.FirstOrDefault();
        var card = Card(team, fc, day == today ? lessons : [], day == today ? records : [], today, now);

        var rows = new List<MonitorRow>();
        if (shown is not null)
        {
            var allClasses = classes.ToList();
            foreach (var l in shown.Lessons.Where(l => !classIds.Contains(l.ClassId))) allClasses.Add((l.ClassId, l.ClassName, l.ClassOrder));
            foreach (var c in allClasses.OrderBy(c => c.Order).ThenBy(c => c.Name))
            {
                var lesson = shown.Lessons.FirstOrDefault(l => l.ClassId == c.Id);
                var record = records.FirstOrDefault(r => r.SchoolClassId == c.Id && r.PeriodNumber == shown.Number);
                rows.Add(Row(u, floorId, c.Id, c.Name, lesson, record, day, today, now));
            }
        }

        // School hours from the timetable; once the last scheduled lesson has ended, the day's summary from the saved records.
        var timed = sessions.Where(x => x.IsTimed).ToList();
        TimeOnly? dayStart = timed.Count > 0 ? timed.Min(x => x.Start) : null;
        TimeOnly? dayEnd = timed.Count > 0 ? timed.Max(x => x.Over) : null;
        DaySummary? summary = null;
        if (days.IsSchoolDay(day) && dayEnd is { } lastEnd && (day < today || (day == today && now >= lastEnd)))
        {
            var all = sessions.SelectMany(x => x.Lessons.Select(l => Row(u, floorId, l.ClassId, l.ClassName, l,
                records.FirstOrDefault(r => r.SchoolClassId == l.ClassId && r.PeriodNumber == x.Number), day, today, now))).ToList();
            var held = all.Where(r => r.HasLesson && r.CancelReason is null).ToList();
            var cells = held.SelectMany(r => r.Checks).ToList();
            summary = new DaySummary(day, day == today, dayStart!.Value, lastEnd, timed.Count, held.Count, held.Select(r => r.ClassId).Distinct().Count(),
                cells.Count(c => c.State is CheckState.Completed or CheckState.Missed or CheckState.Due or CheckState.Overdue),
                cells.Count(c => c.State == CheckState.Completed), cells.Count(c => c.State == CheckState.Missed),
                held.Count(r => r.Checks.Any(c => c.State == CheckState.Missed)), all.Count(r => r.CancelReason is not null),
                all.Sum(r => r.Exits.Events), all.Sum(r => r.Exits.Students));
        }

        return new FloorWorkflowPage
        {
            DayEnded = summary, DayStart = dayStart, DayEnd = dayEnd,
            User = u, Floor = card, Date = day, Today = today, Now = now, IsSchoolDay = days.IsSchoolDay(day), Holiday = days.HolidayOn(day)?.Name,
            Sessions = sessions, Session = shown, CurrentNumber = current?.Number,
            Timing = shown is null ? SessionTiming.OtherDay : FloorSessionPlan.Timing(shown, day, today, now),
            Live = session is null && day == today, Rows = rows,
            CanCheck = u.LeadsFloor(floorId), CanRecordExits = u.CanSubmit(floorId),
        };
    }

    /// <summary>A recorded lesson as a lesson view (its snapshot: what it was when it was monitored).</summary>
    private static LessonView FromRecord(FloorLessonSession r) =>
        new(r.TimetableAssignmentId ?? 0, r.Date, r.SchoolClassId, r.ClassName, int.MaxValue, r.TimeSlotId, r.PeriodNumber, null, r.Start, r.End, "",
            r.Subject, null, r.TeacherName ?? TimetableText.Unassigned, null, null, null, false);

    private static MonitorRow Row(FloorUser u, int floorId, int classId, string className, LessonView? lesson, FloorLessonSession? record,
        DateOnly date, DateOnly today, TimeOnly now)
    {
        if (lesson is null && record is null)
            return new MonitorRow(classId, className, false, null, null, null, null, null, null, false, null, [], ExitSummary.None, false, null);
        // A monitored lesson shows as it was recorded (subject, teacher, times), whatever the timetable says now.
        var subject = record?.Subject ?? lesson!.Subject;
        var teacher = record is not null ? record.TeacherName : lesson!.TeacherName;
        var start = record?.Start ?? lesson!.Start;
        var end = record is not null ? record.End : lesson!.End;
        var cancelled = record is null ? lesson!.CancelReason : null;
        var elsewhere = record is not null && record.FloorId != floorId ? record.FloorName : null;
        var checks = Enumerable.Range(1, LessonChecks.Count).Select(n =>
        {
            var saved = Active(record?.Checks).FirstOrDefault(c => c.CheckNumber == n);
            var state = LessonChecks.State(start, end, cancelled is not null, n, saved is not null, date, today, now);
            return new CheckCell(n, state, start is { } s ? LessonChecks.Due(s, n) : null, saved?.IssueCount ?? 0, saved?.SubmittedBy, saved?.SubmittedAt,
                state == CheckState.NotApplicable ? LessonChecks.NotApplicableReason(start, end, cancelled is not null, n) : null, saved?.EditCount > 0);
        }).ToList();
        var exits = record is null ? ExitSummary.None : ExitSummary.Of(record.Exits.Select(e => Line(e)));
        var exitNote = ExitBlocked(start, cancelled, date, today, now, u.IsSuperAdmin);
        return new MonitorRow(classId, className, true, subject, teacher, lesson?.SubstituteName, start, end, cancelled, record is not null, elsewhere,
            checks, exits, elsewhere is null && exitNote is null && u.CanSubmit(floorId), exitNote);
    }

    private static ExitLine Line(FloorLessonExit e, bool canChange = false) =>
        new(e.Id, e.StudentCount, e.Destination, e.DestinationName, e.ExitTime, e.Notes, e.RecordedBy, e.CreatedAt)
        {
            Voided = e.VoidedAt is not null, VoidedAt = e.VoidedAt, VoidedBy = e.VoidedBy, VoidReason = e.VoidReason,
            Edits = e.EditCount, UpdatedAt = e.UpdatedAt, UpdatedBy = e.UpdatedBy, CanChange = canChange && e.VoidedAt is null,
        };

    /// <summary>
    /// Why no exit can be recorded now (null: it can). Exits are recorded on the lesson's day once it has started; the Super
    /// Admin may also record one for a lesson of an earlier day.
    /// </summary>
    private static string? ExitBlocked(TimeOnly? start, string? cancelled, DateOnly date, DateOnly today, TimeOnly now, bool superAdmin) =>
        cancelled is not null ? "The lesson is cancelled on this date."
        : start is not { } s ? "The period has no start time."
        : date > today ? "This lesson has not taken place yet."
        : date < today ? (superAdmin ? null : "Exits are recorded on the day of the lesson.")
        : now < s ? $"The lesson starts at {FloorAuditLabels.Time(s)}."
        : null;

    // ================================================================== one class's lesson in a session

    private sealed record Context(FloorTeamCard Floor, int ClassId, string ClassName, LessonView? Lesson, FloorLessonSession? Record, bool OnFloor)
    {
        public string? Subject => Record?.Subject ?? Lesson?.Subject;
        public string? Teacher => Record is not null ? Record.TeacherName : Lesson?.TeacherName;
        public TimeOnly? Start => Record?.Start ?? Lesson?.Start;
        public TimeOnly? End => Record is not null ? Record.End : Lesson?.End;
        public bool Cancelled => Record is null && Lesson?.CancelReason is not null;

        /// <summary>Monitored on another floor (read only here).</summary>
        public string? Elsewhere => Record is not null && Record.FloorId != Floor.Id ? Record.FloorName : null;
    }

    private async Task<Context?> ContextAsync(int floorId, int classId, DateOnly date, int number, CancellationToken ct)
    {
        var floor = (await floors.FloorsAsync(false, ct)).FirstOrDefault(f => f.Id == floorId);
        if (floor is null) return null;
        var classes = (await FloorClassesAsync(ct)).GetValueOrDefault(floorId)?.Classes ?? [];
        var record = await db.FloorLessonSessions.AsNoTracking().AsSplitQuery().Include(s => s.Checks).Include(s => s.Exits)
            .FirstOrDefaultAsync(s => s.SchoolClassId == classId && s.Date == date && s.PeriodNumber == number, ct);
        var onFloor = classes.Any(c => c.Id == classId);
        if (!onFloor && record?.FloorId != floorId) return null;
        var days = await SchoolDays.LoadAsync(db, ct);
        var lesson = (await Lessons.OnAsync(db, date, days, new Lessons.Scope(ClassId: classId), ct, _clock)).FirstOrDefault(l => l.SlotNumber == number);
        if (lesson is null && record is null) return null;
        var name = record?.ClassName ?? lesson?.ClassName ?? classes.First(c => c.Id == classId).Name;
        return new Context(floor, classId, name, lesson, record, onFloor);
    }

    /// <summary>Who is recording, or why they cannot. The Super Admin records under its own name, without "Working as".</summary>
    private static string? IdentityProblem(FloorUser u) =>
        u.StaffId is null && !u.IsSuperAdmin ? "Choose who you are under “Working as” to record monitoring: every record keeps the person who made it." : null;

    /// <summary>
    /// Why the person cannot edit or cancel a saved record of this lesson (null: they can). The Super Admin always can; the
    /// floor's leads (Floor Supervisor, Stage Coordinator, administrators) on the lesson's day; for an exit also whoever recorded it.
    /// </summary>
    private string? ChangeProblem(FloorUser u, Context c, DateOnly date, int? recordedBy = null)
    {
        if (u.IsSuperAdmin) return null;
        var mayChange = u.LeadsFloor(c.Floor.Id) || (recordedBy is { } by && by == u.StaffId && u.CanSubmit(c.Floor.Id));
        if (!mayChange) return recordedBy is null
            ? "Saved checks are corrected by the floor's Floor Supervisor, its Stage Coordinator and Floor Management administrators."
            : "Saved exits are corrected by the person who recorded them, the floor's leads and Floor Management administrators.";
        if (IdentityProblem(u) is { } who) return who;
        if (c.Elsewhere is { } other) return $"This lesson was monitored on the {other}.";
        if (date != _clock.Today) return "Records of an earlier day are corrected by the Super Admin.";
        return null;
    }

    // ================================================================== checks

    public async Task<CheckFormModel?> CheckFormAsync(int floorId, int classId, DateOnly date, int session, int check, CancellationToken ct = default)
    {
        if (!LessonChecks.IsValid(check)) return null;
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        var c = await ContextAsync(floorId, classId, date, session, ct);
        if (c is null) return null;
        var saved = Active(c.Record?.Checks).FirstOrDefault(x => x.CheckNumber == check);
        var form = saved is null ? new CheckFormModel() : FromSaved(saved);
        (form.FloorId, form.ClassId, form.Date, form.Session, form.Check) = (floorId, classId, SchoolWeek.Iso(date), session, check);
        Describe(form, c, saved, date);
        var (readOnly, reason) = CanSaveCheck(u, c, form.State, date, check);
        form.ReadOnly = readOnly;
        form.ReadOnlyReason = reason;
        form.LateEntry = form.State == CheckState.Missed && !readOnly;
        form.CanChange = saved is not null && ChangeProblem(u, c, date) is null;
        form.History = await CheckHistoryAsync(c.Record, check, ct);
        return form;
    }

    private void Describe(CheckFormModel form, Context c, FloorLessonCheck? saved, DateOnly date)
    {
        form.FloorName = c.Floor.Name;
        form.ClassName = c.ClassName;
        form.Subject = c.Subject;
        form.Teacher = c.Teacher;
        form.Start = c.Start;
        form.End = c.End;
        form.Due = saved?.ScheduledTime ?? (c.Start is { } s ? LessonChecks.Due(s, form.Check) : null);
        form.State = LessonChecks.State(c.Start, c.End, c.Cancelled, form.Check, saved is not null, date, _clock.Today, _clock.TimeOfDay);
        form.SavedId = saved?.Id;
        form.SubmittedBy = saved?.SubmittedBy;
        form.SubmittedAt = saved?.SubmittedAt;
        form.Issues = saved?.IssueCount ?? 0;
        form.Edits = saved?.EditCount ?? 0;
        form.UpdatedBy = saved?.UpdatedBy;
        form.UpdatedAt = saved?.UpdatedAt;
    }

    private (bool ReadOnly, string? Reason) CanSaveCheck(FloorUser u, Context c, CheckState state, DateOnly date, int check)
    {
        if (state == CheckState.Completed) return (true, null);
        if (!u.LeadsFloor(c.Floor.Id)) return (true, "Checks are recorded by the floor's Floor Supervisor, its Stage Coordinator and Floor Management administrators.");
        if (IdentityProblem(u) is { } who) return (true, who);
        if (c.Elsewhere is { } other) return (true, $"This lesson was monitored on the {other}.");
        return state switch
        {
            CheckState.NotApplicable => (true, LessonChecks.NotApplicableReason(c.Start, c.End, c.Cancelled, check)),
            CheckState.NotYetDue when date == _clock.Today => (true, $"The {LessonChecks.Name(check)} is due at {FloorAuditLabels.Time(LessonChecks.Due(c.Start!.Value, check))}."),
            CheckState.NotYetDue => (true, "This lesson has not taken place yet."),
            // Missed today (its lesson has ended): the floor's leads can still record it late the same day, as before.
            CheckState.Missed when u.IsSuperAdmin || date == _clock.Today => (false, null),
            CheckState.Missed => (true, "This check was not recorded on the day of the lesson. Only the Super Admin can record it late."),
            _ => (false, null),
        };
    }

    private static CheckFormModel FromSaved(FloorLessonCheck s) => new()
    {
        TeacherArrival = s.TeacherArrival, TeacherArrivedAt = s.TeacherArrivedAt?.ToString("HH:mm", C), MaterialsReady = s.MaterialsReady,
        AttendanceTaken = s.AttendanceTaken, ClassroomReady = s.ClassroomReady, ReadinessIssue = s.ReadinessIssue, NeedsAssistance = s.NeedsAssistance,
        AssistanceDetails = s.AssistanceDetails, ClassroomStable = s.ClassroomStable, TeachingProperly = s.TeachingProperly,
        LessonProgressing = s.LessonProgressing, ProgressNotes = s.ProgressNotes, ClassroomClean = s.ClassroomClean, CleanlinessIssue = s.CleanlinessIssue,
        EverythingInOrder = s.EverythingInOrder, ProblemsOccurred = s.ProblemsOccurred, ProblemDetails = s.ProblemDetails, TeacherPresent = s.TeacherPresent,
        Notes = s.Notes,
    };

    public async Task<ServiceResult> SaveCheckAsync(CheckFormModel form, CancellationToken ct = default)
    {
        if (!LessonChecks.IsValid(form.Check)) return ServiceResult.Fail("", "Choose the first, second or third check.");
        if (ParseDate(form.Date) is not { } date) return ServiceResult.Fail("", "The date is not valid.");
        var u = await CurrentAsync(ct);
        var c = await ContextAsync(form.FloorId, form.ClassId, date, form.Session, ct);
        if (c is null) return ServiceResult.Fail("", "This class has no lesson in this session.");
        var state = LessonChecks.State(c.Start, c.End, c.Cancelled, form.Check, Active(c.Record?.Checks).Any(x => x.CheckNumber == form.Check),
            date, _clock.Today, _clock.TimeOfDay);
        if (state == CheckState.Completed) return ServiceResult.Fail("", $"The {LessonChecks.Name(form.Check)} of {c.ClassName} is already completed.");
        var (readOnly, reason) = CanSaveCheck(u, c, state, date, form.Check);
        if (readOnly) return ServiceResult.Fail("", reason ?? "This check cannot be recorded.");

        var check = new FloorLessonCheck
        {
            CheckNumber = form.Check, ScheduledTime = LessonChecks.Due(c.Start!.Value, form.Check), SubmittedAt = _clock.UtcNow,
            SubmittedByStaffId = u.StaffId, SubmittedBy = Actor(u),
        };
        var errors = Answers(form, check, c.Start!.Value, date);
        if (errors.Count > 0) return Failed(errors);

        var result = await WithSessionAsync(c, date, form.Session, session =>
        {
            check.SessionId = session.Id;
            db.FloorLessonChecks.Add(check);
        }, ct);
        return result ?? ServiceResult.Ok(check.Id);
    }

    /// <summary>A saved check for editing: its answers in the form, editable when the person may correct it.</summary>
    public async Task<CheckFormModel?> EditCheckFormAsync(int floorId, int checkId, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        var saved = await db.FloorLessonChecks.AsNoTracking().Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == checkId, ct);
        if (saved is null) return null;
        var c = await ContextAsync(floorId, saved.Session.SchoolClassId, saved.Session.Date, saved.Session.PeriodNumber, ct);
        if (c is null) return null;
        var form = FromSaved(saved);
        (form.FloorId, form.ClassId, form.Date, form.Session, form.Check, form.EditId) =
            (floorId, saved.Session.SchoolClassId, SchoolWeek.Iso(saved.Session.Date), saved.Session.PeriodNumber, saved.CheckNumber, saved.Id);
        Describe(form, c, saved, saved.Session.Date);
        var problem = saved.VoidedAt is not null ? "This check was cancelled; it can no longer be edited." : ChangeProblem(u, c, saved.Session.Date);
        form.ReadOnly = problem is not null;
        form.ReadOnlyReason = problem;
        form.CanChange = problem is null;
        form.History = await CheckHistoryAsync(c.Record, saved.CheckNumber, ct);
        return form;
    }

    public async Task<ServiceResult> EditCheckAsync(int floorId, int checkId, CheckFormModel form, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        var check = await db.FloorLessonChecks.Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == checkId, ct);
        if (check is null) return ServiceResult.Fail("", "This check no longer exists.");
        if (check.VoidedAt is not null) return ServiceResult.Fail("", "This check was cancelled; it can no longer be edited.");
        var date = check.Session.Date;
        var c = await ContextAsync(floorId, check.Session.SchoolClassId, date, check.Session.PeriodNumber, ct);
        if (c is null) return ServiceResult.Fail("", "This check does not belong to this floor.");
        if (ChangeProblem(u, c, date) is { } problem) return ServiceResult.Fail("", problem);

        form.Check = check.CheckNumber;
        var answers = new FloorLessonCheck { CheckNumber = check.CheckNumber };
        var errors = Answers(form, answers, check.Session.Start, date);
        var reason = ReasonText(form.ChangeReason, nameof(form.ChangeReason), required: false, errors);
        if (errors.Count > 0) return Failed(errors);

        var before = Snapshot(check);
        CopyAnswers(answers, check);
        var after = Snapshot(check);
        if (before == after) return ServiceResult.Fail("", "Nothing was changed.");
        check.UpdatedAt = _clock.UtcNow;
        check.UpdatedByStaffId = u.StaffId;
        check.UpdatedBy = Actor(u);
        check.EditCount++;
        db.FloorLessonChanges.Add(new FloorLessonChange
        {
            SessionId = check.SessionId, CheckId = check.Id, Action = FloorLessonChangeAction.Edited, At = check.UpdatedAt.Value,
            ByStaffId = u.StaffId, By = check.UpdatedBy, Reason = reason, Before = before, After = after,
        });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(check.Id);
    }

    private static void CopyAnswers(FloorLessonCheck from, FloorLessonCheck to)
    {
        (to.TeacherArrival, to.TeacherArrivedAt, to.MaterialsReady, to.AttendanceTaken, to.ClassroomReady, to.ReadinessIssue) =
            (from.TeacherArrival, from.TeacherArrivedAt, from.MaterialsReady, from.AttendanceTaken, from.ClassroomReady, from.ReadinessIssue);
        (to.NeedsAssistance, to.AssistanceDetails, to.ClassroomStable, to.TeachingProperly, to.LessonProgressing, to.ProgressNotes) =
            (from.NeedsAssistance, from.AssistanceDetails, from.ClassroomStable, from.TeachingProperly, from.LessonProgressing, from.ProgressNotes);
        (to.ClassroomClean, to.CleanlinessIssue, to.EverythingInOrder, to.ProblemsOccurred, to.ProblemDetails, to.TeacherPresent, to.Notes, to.IssueCount) =
            (from.ClassroomClean, from.CleanlinessIssue, from.EverythingInOrder, from.ProblemsOccurred, from.ProblemDetails, from.TeacherPresent, from.Notes, from.IssueCount);
    }

    /// <summary>Validates the check's own answers into <paramref name="check"/>; follow-up fields are kept only when they apply.</summary>
    private List<KeyValuePair<string, string>> Answers(CheckFormModel f, FloorLessonCheck check, TimeOnly start, DateOnly date)
    {
        var errors = new List<KeyValuePair<string, string>>();
        void Need(object? value, string field, string message) { if (value is null) errors.Add(new(field, message)); }
        string? Text(string? value, string field, bool required, string message)
        {
            var t = (value ?? "").Trim();
            if (t.Length > FloorLessonCheck.TextMaxLength) errors.Add(new(field, $"Use {FloorLessonCheck.TextMaxLength} characters or fewer."));
            if (required && t.Length == 0) errors.Add(new(field, message));
            return t.Length == 0 ? null : t;
        }
        var issues = 0;
        void Issue(bool when) { if (when) issues++; }

        switch (f.Check)
        {
            case 1:
                Need(f.TeacherArrival is { } ta && Enum.IsDefined(ta) ? ta : null, nameof(f.TeacherArrival), "Choose whether the teacher arrived on time.");
                Need(f.MaterialsReady, nameof(f.MaterialsReady), "Choose whether the belongings and materials are there.");
                Need(f.AttendanceTaken is { } at && Enum.IsDefined(at) ? at : null, nameof(f.AttendanceTaken), "Choose whether attendance was recorded.");
                Need(f.ClassroomReady, nameof(f.ClassroomReady), "Choose whether the classroom is ready.");
                Need(f.NeedsAssistance, nameof(f.NeedsAssistance), "Choose whether the classroom needs assistance.");
                (check.TeacherArrival, check.MaterialsReady, check.AttendanceTaken, check.ClassroomReady, check.NeedsAssistance) =
                    (f.TeacherArrival, f.MaterialsReady, f.AttendanceTaken, f.ClassroomReady, f.NeedsAssistance);
                if (f.TeacherArrival == TeacherArrival.Late)
                {
                    if (!TimeOnly.TryParseExact((f.TeacherArrivedAt ?? "").Trim(), ["HH:mm", "H:mm", "HH:mm:ss"], C, DateTimeStyles.None, out var arrived))
                        errors.Add(new(nameof(f.TeacherArrivedAt), "Enter the time the teacher actually arrived."));
                    else if (arrived <= start) errors.Add(new(nameof(f.TeacherArrivedAt), $"A late arrival is after the lesson's start ({FloorAuditLabels.Time(start)})."));
                    else if (date == _clock.Today && arrived > _clock.TimeOfDay) errors.Add(new(nameof(f.TeacherArrivedAt), "The arrival time cannot be in the future."));
                    else check.TeacherArrivedAt = arrived;
                }
                check.ReadinessIssue = Text(f.ReadinessIssue, nameof(f.ReadinessIssue), f.ClassroomReady == false, "Describe what is not ready.");
                if (f.ClassroomReady != false) check.ReadinessIssue = null;
                check.AssistanceDetails = Text(f.AssistanceDetails, nameof(f.AssistanceDetails), f.NeedsAssistance == true, "Describe the assistance needed.");
                if (f.NeedsAssistance != true) check.AssistanceDetails = null;
                Issue(f.TeacherArrival is TeacherArrival.Late or TeacherArrival.Absent);
                Issue(f.MaterialsReady == false);
                Issue(f.AttendanceTaken == LessonAttendanceTaken.NotCompleted);
                Issue(f.ClassroomReady == false);
                Issue(f.NeedsAssistance == true);
                break;
            case 2:
                Need(f.ClassroomStable, nameof(f.ClassroomStable), "Choose whether the classroom is stable.");
                Need(f.TeachingProperly, nameof(f.TeachingProperly), "Choose whether the teacher is conducting the lesson properly.");
                Need(f.NeedsAssistance, nameof(f.NeedsAssistance), "Choose whether the classroom needs assistance.");
                Need(f.LessonProgressing, nameof(f.LessonProgressing), "Choose whether the lesson is progressing properly.");
                (check.ClassroomStable, check.TeachingProperly, check.NeedsAssistance, check.LessonProgressing) =
                    (f.ClassroomStable, f.TeachingProperly, f.NeedsAssistance, f.LessonProgressing);
                check.AssistanceDetails = Text(f.AssistanceDetails, nameof(f.AssistanceDetails), f.NeedsAssistance == true, "Describe the problem and the assistance needed.");
                if (f.NeedsAssistance != true) check.AssistanceDetails = null;
                check.ProgressNotes = Text(f.ProgressNotes, nameof(f.ProgressNotes), f.LessonProgressing == false, "Explain what is wrong with the lesson's progress.");
                if (f.LessonProgressing != false) check.ProgressNotes = null;
                Issue(f.ClassroomStable == false);
                Issue(f.TeachingProperly == false);
                Issue(f.NeedsAssistance == true);
                Issue(f.LessonProgressing == false);
                break;
            default:
                Need(f.ClassroomClean, nameof(f.ClassroomClean), "Choose whether the classroom is clean and organized.");
                Need(f.EverythingInOrder, nameof(f.EverythingInOrder), "Choose whether everything is in order.");
                Need(f.ProblemsOccurred, nameof(f.ProblemsOccurred), "Choose whether any problems occurred.");
                Need(f.TeacherPresent, nameof(f.TeacherPresent), "Choose whether the teacher is still present.");
                (check.ClassroomClean, check.EverythingInOrder, check.ProblemsOccurred, check.TeacherPresent) =
                    (f.ClassroomClean, f.EverythingInOrder, f.ProblemsOccurred, f.TeacherPresent);
                check.CleanlinessIssue = Text(f.CleanlinessIssue, nameof(f.CleanlinessIssue), f.ClassroomClean == false, "Describe the cleanliness issue.");
                if (f.ClassroomClean != false) check.CleanlinessIssue = null;
                check.ProblemDetails = Text(f.ProblemDetails, nameof(f.ProblemDetails), f.ProblemsOccurred == true, "Describe the problem or incident.");
                if (f.ProblemsOccurred != true) check.ProblemDetails = null;
                Issue(f.ClassroomClean == false);
                Issue(f.EverythingInOrder == false);
                Issue(f.ProblemsOccurred == true);
                Issue(f.TeacherPresent == false);
                break;
        }
        check.Notes = Text(f.Notes, nameof(f.Notes), false, "");
        check.IssueCount = issues;
        return errors;
    }

    /// <summary>The audit trail of one check number of a lesson: each recording (also cancelled ones), edit and cancellation.</summary>
    private async Task<IReadOnlyList<ChangeLine>> CheckHistoryAsync(FloorLessonSession? record, int number, CancellationToken ct)
    {
        if (record is null) return [];
        var checks = record.Checks.Where(x => x.CheckNumber == number).ToList();
        if (checks.Count == 0) return [];
        var ids = checks.Select(x => x.Id).ToList();
        var changes = await db.FloorLessonChanges.AsNoTracking().Where(x => x.CheckId != null && ids.Contains(x.CheckId.Value)).ToListAsync(ct);
        var lines = checks.Select(x => new ChangeLine("Recorded", x.SubmittedAt, x.SubmittedBy, null, null))
            .Concat(changes.Select(x => new ChangeLine(x.Action == FloorLessonChangeAction.Edited ? "Edited" : "Cancelled", x.At, x.By, x.Reason, Differences(x.Before, x.After))));
        return lines.OrderBy(l => l.At).ToList();
    }

    // ================================================================== student exits

    public async Task<ExitFormModel?> ExitFormAsync(int floorId, int classId, DateOnly date, int session, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        var c = await ContextAsync(floorId, classId, date, session, ct);
        if (c is null) return null;
        var form = new ExitFormModel { FloorId = floorId, ClassId = classId, Date = SchoolWeek.Iso(date), Session = session };
        await DescribeAsync(form, c, u, date, ct);
        form.ExitTime = DefaultExitTime(c, date);
        return form;
    }

    private string DefaultExitTime(Context c, DateOnly date)
    {
        var now = _clock.TimeOfDay;
        var t = date == _clock.Today ? (c.End is { } e && now > e ? e : now) : c.Start ?? now;
        return t.ToString("HH:mm", C);
    }

    private async Task DescribeAsync(ExitFormModel form, Context c, FloorUser u, DateOnly date, CancellationToken ct)
    {
        form.FloorName = c.Floor.Name;
        form.ClassName = c.ClassName;
        form.Subject = c.Subject;
        form.Start = c.Start;
        form.End = c.End;
        var exits = c.Record?.Exits.OrderBy(e => e.ExitTime).ThenBy(e => e.Id).ToList() ?? [];
        form.Exits = exits.Select(e => Line(e, ChangeProblem(u, c, date, e.RecordedByStaffId) is null)).ToList();
        form.Summary = ExitSummary.Of(form.Exits);
        form.Suggestions = await db.FloorLessonExits.AsNoTracking().Where(e => e.Destination == LessonExitDestination.Other && e.VoidedAt == null)
            .GroupBy(e => e.DestinationName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).Take(12).ToListAsync(ct);
        var reason = !u.CanSubmit(c.Floor.Id) ? "Exits are recorded by the floor's team and Floor Management administrators."
            : IdentityProblem(u) ?? (c.Elsewhere is { } other ? $"This lesson was monitored on the {other}." : null)
            ?? ExitBlocked(c.Start, c.Cancelled ? "" : null, date, _clock.Today, _clock.TimeOfDay, u.IsSuperAdmin);
        form.CanAdd = reason is null;
        form.CannotAddReason = reason;
        if (exits.Count > 0)
        {
            var ids = exits.Select(e => e.Id).ToList();
            var changes = await db.FloorLessonChanges.AsNoTracking().Where(x => x.ExitId != null && ids.Contains(x.ExitId.Value)).ToListAsync(ct);
            form.History = changes.OrderBy(x => x.At).Select(x => new ChangeLine(
                (x.Action == FloorLessonChangeAction.Edited ? "Edited" : "Cancelled") + " exit at " + FloorAuditLabels.Time(exits.First(e => e.Id == x.ExitId).ExitTime),
                x.At, x.By, x.Reason, Differences(x.Before, x.After))).ToList();
        }
    }

    public static string DestinationLabel(LessonExitDestination d) => d switch
    {
        LessonExitDestination.Clinic => "Doctor / Clinic",
        LessonExitDestination.Toilet => "Toilet",
        _ => "Other",
    };

    private sealed record ExitValues(int Count, LessonExitDestination Destination, string Name, TimeOnly Time, string? Notes);

    /// <summary>Validates an exit's fields: 1–60 students, a destination (typed in for Other), a time inside the lesson and not in the future.</summary>
    private ExitValues? ValidateExit(ExitFormModel form, Context c, DateOnly date, List<KeyValuePair<string, string>> errors)
    {
        if (form.StudentCount is not { } count || count < 1 || count > FloorLessonExit.MaxStudents)
            errors.Add(new(nameof(form.StudentCount), $"Enter how many students left (1–{FloorLessonExit.MaxStudents})."));
        string? name = null;
        if (form.Destination is not { } dest || !Enum.IsDefined(dest)) errors.Add(new(nameof(form.Destination), "Choose where the students went."));
        else if (dest == LessonExitDestination.Other)
        {
            var custom = TextNormalizer.CleanText(form.CustomDestination);
            if (custom.Length == 0) errors.Add(new(nameof(form.CustomDestination), "Enter the destination."));
            else if (custom.Length > FloorLessonExit.DestinationMaxLength) errors.Add(new(nameof(form.CustomDestination), $"Use {FloorLessonExit.DestinationMaxLength} characters or fewer."));
            else name = custom;
        }
        else name = DestinationLabel(dest);
        var start = c.Start!.Value;
        if (!TimeOnly.TryParseExact((form.ExitTime ?? "").Trim(), ["HH:mm", "H:mm", "HH:mm:ss"], C, DateTimeStyles.None, out var exitTime))
            errors.Add(new(nameof(form.ExitTime), "Enter the time the students left."));
        else if (exitTime < start) errors.Add(new(nameof(form.ExitTime), $"The lesson starts at {FloorAuditLabels.Time(start)}."));
        else if (c.End is { } end && exitTime > end) errors.Add(new(nameof(form.ExitTime), $"The lesson ends at {FloorAuditLabels.Time(end)}."));
        else if (date == _clock.Today && exitTime > _clock.TimeOfDay) errors.Add(new(nameof(form.ExitTime), "The exit time cannot be in the future."));
        var notes = (form.Notes ?? "").Trim();
        if (notes.Length > FloorLessonExit.NotesMaxLength) errors.Add(new(nameof(form.Notes), $"Use {FloorLessonExit.NotesMaxLength} characters or fewer."));
        return errors.Count > 0 ? null : new ExitValues(form.StudentCount!.Value, form.Destination!.Value, name!, exitTime, notes.Length == 0 ? null : notes);
    }

    public async Task<ServiceResult> AddExitAsync(ExitFormModel form, CancellationToken ct = default)
    {
        if (ParseDate(form.Date) is not { } date) return ServiceResult.Fail("", "The date is not valid.");
        var u = await CurrentAsync(ct);
        var c = await ContextAsync(form.FloorId, form.ClassId, date, form.Session, ct);
        if (c is null) return ServiceResult.Fail("", "This class has no lesson in this session.");
        var probe = new ExitFormModel();
        await DescribeAsync(probe, c, u, date, ct);
        if (!probe.CanAdd) return ServiceResult.Fail("", probe.CannotAddReason ?? "Exits cannot be recorded for this lesson.");

        var errors = new List<KeyValuePair<string, string>>();
        if (ValidateExit(form, c, date, errors) is not { } v) return Failed(errors);
        var exit = new FloorLessonExit
        {
            StudentCount = v.Count, Destination = v.Destination, DestinationName = v.Name, ExitTime = v.Time, Notes = v.Notes,
            RecordedByStaffId = u.StaffId, RecordedBy = Actor(u), CreatedAt = _clock.UtcNow,
        };
        var result = await WithSessionAsync(c, date, form.Session, session =>
        {
            exit.SessionId = session.Id;
            db.FloorLessonExits.Add(exit);
        }, ct);
        return result ?? ServiceResult.Ok(exit.Id);
    }

    public async Task<ExitFormModel?> EditExitFormAsync(int floorId, int exitId, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        var exit = await db.FloorLessonExits.AsNoTracking().Include(e => e.Session).FirstOrDefaultAsync(e => e.Id == exitId, ct);
        if (exit is null) return null;
        var date = exit.Session.Date;
        var c = await ContextAsync(floorId, exit.Session.SchoolClassId, date, exit.Session.PeriodNumber, ct);
        if (c is null) return null;
        var form = new ExitFormModel
        {
            FloorId = floorId, ClassId = exit.Session.SchoolClassId, Date = SchoolWeek.Iso(date), Session = exit.Session.PeriodNumber, EditId = exit.Id,
            StudentCount = exit.StudentCount, Destination = exit.Destination,
            CustomDestination = exit.Destination == LessonExitDestination.Other ? exit.DestinationName : null,
            ExitTime = exit.ExitTime.ToString("HH:mm", C), Notes = exit.Notes,
        };
        await DescribeAsync(form, c, u, date, ct);
        var problem = exit.VoidedAt is not null ? "This exit was cancelled; it can no longer be edited." : ChangeProblem(u, c, date, exit.RecordedByStaffId);
        form.CanAdd = problem is null;
        form.CannotAddReason = problem;
        return form;
    }

    public async Task<ServiceResult> EditExitAsync(int floorId, int exitId, ExitFormModel form, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        var exit = await db.FloorLessonExits.Include(e => e.Session).FirstOrDefaultAsync(e => e.Id == exitId, ct);
        if (exit is null) return ServiceResult.Fail("", "This exit no longer exists.");
        if (exit.VoidedAt is not null) return ServiceResult.Fail("", "This exit was cancelled; it can no longer be edited.");
        var date = exit.Session.Date;
        var c = await ContextAsync(floorId, exit.Session.SchoolClassId, date, exit.Session.PeriodNumber, ct);
        if (c is null || c.Start is null) return ServiceResult.Fail("", "This exit does not belong to this floor.");
        if (ChangeProblem(u, c, date, exit.RecordedByStaffId) is { } problem) return ServiceResult.Fail("", problem);
        var errors = new List<KeyValuePair<string, string>>();
        var v = ValidateExit(form, c, date, errors);
        var reason = ReasonText(form.ChangeReason, nameof(form.ChangeReason), required: false, errors);
        if (v is null || errors.Count > 0) return Failed(errors);

        var before = Snapshot(exit);
        (exit.StudentCount, exit.Destination, exit.DestinationName, exit.ExitTime, exit.Notes) = (v.Count, v.Destination, v.Name, v.Time, v.Notes);
        var after = Snapshot(exit);
        if (before == after) return ServiceResult.Fail("", "Nothing was changed.");
        exit.UpdatedAt = _clock.UtcNow;
        exit.UpdatedByStaffId = u.StaffId;
        exit.UpdatedBy = Actor(u);
        exit.EditCount++;
        db.FloorLessonChanges.Add(new FloorLessonChange
        {
            SessionId = exit.SessionId, ExitId = exit.Id, Action = FloorLessonChangeAction.Edited, At = exit.UpdatedAt.Value,
            ByStaffId = u.StaffId, By = exit.UpdatedBy, Reason = reason, Before = before, After = after,
        });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(exit.Id);
    }

    // ================================================================== cancelling (voiding) a saved check or exit

    public async Task<VoidFormModel?> VoidFormAsync(int floorId, string kind, int id, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        if (kind == "check")
        {
            var x = await db.FloorLessonChecks.AsNoTracking().Include(c => c.Session).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (x is null) return null;
            var c = await ContextAsync(floorId, x.Session.SchoolClassId, x.Session.Date, x.Session.PeriodNumber, ct);
            if (c is null) return null;
            var problem = x.VoidedAt is not null ? "This check is already cancelled." : ChangeProblem(u, c, x.Session.Date);
            return new VoidFormModel
            {
                FloorId = floorId, Kind = kind, Id = id, ClassId = x.Session.SchoolClassId, Date = SchoolWeek.Iso(x.Session.Date), Session = x.Session.PeriodNumber,
                Title = $"Cancel {LessonChecks.Name(x.CheckNumber)} · {c.ClassName}",
                Summary = $"{x.Session.SessionLabel}, {x.Session.Date.ToString("ddd d MMM yyyy", C)}. Recorded by {x.SubmittedBy ?? "—"} at {_clock.ToLocal(x.SubmittedAt).ToString("h:mm tt", C)}"
                          + (x.IssueCount > 0 ? $" · {x.IssueCount} issue(s)." : "."),
                CanVoid = problem is null, Problem = problem,
            };
        }
        if (kind == "exit")
        {
            var x = await db.FloorLessonExits.AsNoTracking().Include(e => e.Session).FirstOrDefaultAsync(e => e.Id == id, ct);
            if (x is null) return null;
            var c = await ContextAsync(floorId, x.Session.SchoolClassId, x.Session.Date, x.Session.PeriodNumber, ct);
            if (c is null) return null;
            var problem = x.VoidedAt is not null ? "This exit is already cancelled." : ChangeProblem(u, c, x.Session.Date, x.RecordedByStaffId);
            return new VoidFormModel
            {
                FloorId = floorId, Kind = kind, Id = id, ClassId = x.Session.SchoolClassId, Date = SchoolWeek.Iso(x.Session.Date), Session = x.Session.PeriodNumber,
                Title = $"Cancel exit · {c.ClassName}",
                Summary = $"{x.StudentCount} student(s) to {x.DestinationName} at {FloorAuditLabels.Time(x.ExitTime)}, {x.Session.SessionLabel}, "
                          + $"{x.Session.Date.ToString("ddd d MMM yyyy", C)}. Recorded by {x.RecordedBy ?? "—"}.",
                CanVoid = problem is null, Problem = problem,
            };
        }
        return null;
    }

    public async Task<ServiceResult> VoidAsync(int floorId, string kind, int id, string? reason, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        var errors = new List<KeyValuePair<string, string>>();
        var why = ReasonText(reason, "Reason", required: true, errors);
        FloorLessonChange change;
        if (kind == "check")
        {
            var x = await db.FloorLessonChecks.Include(c => c.Session).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (x is null) return ServiceResult.Fail("", "This check no longer exists.");
            if (x.VoidedAt is not null) return ServiceResult.Fail("", "This check is already cancelled.");
            var c = await ContextAsync(floorId, x.Session.SchoolClassId, x.Session.Date, x.Session.PeriodNumber, ct);
            if (c is null) return ServiceResult.Fail("", "This check does not belong to this floor.");
            if (ChangeProblem(u, c, x.Session.Date) is { } problem) return ServiceResult.Fail("", problem);
            if (errors.Count > 0) return Failed(errors);
            (x.VoidedAt, x.VoidedByStaffId, x.VoidedBy, x.VoidReason) = (_clock.UtcNow, u.StaffId, Actor(u), why);
            change = new FloorLessonChange { SessionId = x.SessionId, CheckId = x.Id, Before = Snapshot(x) };
        }
        else if (kind == "exit")
        {
            var x = await db.FloorLessonExits.Include(e => e.Session).FirstOrDefaultAsync(e => e.Id == id, ct);
            if (x is null) return ServiceResult.Fail("", "This exit no longer exists.");
            if (x.VoidedAt is not null) return ServiceResult.Fail("", "This exit is already cancelled.");
            var c = await ContextAsync(floorId, x.Session.SchoolClassId, x.Session.Date, x.Session.PeriodNumber, ct);
            if (c is null) return ServiceResult.Fail("", "This exit does not belong to this floor.");
            if (ChangeProblem(u, c, x.Session.Date, x.RecordedByStaffId) is { } problem) return ServiceResult.Fail("", problem);
            if (errors.Count > 0) return Failed(errors);
            (x.VoidedAt, x.VoidedByStaffId, x.VoidedBy, x.VoidReason) = (_clock.UtcNow, u.StaffId, Actor(u), why);
            change = new FloorLessonChange { SessionId = x.SessionId, ExitId = x.Id, Before = Snapshot(x) };
        }
        else return ServiceResult.Fail("", "Unknown record.");

        (change.Action, change.At, change.ByStaffId, change.By, change.Reason) = (FloorLessonChangeAction.Cancelled, _clock.UtcNow, u.StaffId, Actor(u), why);
        db.FloorLessonChanges.Add(change);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(id);
    }

    private static string? ReasonText(string? value, string field, bool required, List<KeyValuePair<string, string>> errors)
    {
        var t = (value ?? "").Trim();
        if (required && t.Length == 0) errors.Add(new(field, "Give the reason (it is kept with the record)."));
        if (t.Length > FloorLessonChange.ReasonMaxLength) errors.Add(new(field, $"Use {FloorLessonChange.ReasonMaxLength} characters or fewer."));
        return t.Length == 0 ? null : t;
    }

    // ================================================================== audit snapshots

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["TeacherArrival"] = "Teacher arrival", ["TeacherArrivedAt"] = "Arrival time", ["MaterialsReady"] = "Belongings and materials",
        ["AttendanceTaken"] = "Attendance", ["ClassroomReady"] = "Classroom ready", ["ReadinessIssue"] = "What is not ready",
        ["NeedsAssistance"] = "Assistance needed", ["AssistanceDetails"] = "Assistance details", ["ClassroomStable"] = "Classroom stable",
        ["TeachingProperly"] = "Lesson conducted properly", ["LessonProgressing"] = "Lesson progressing", ["ProgressNotes"] = "Progress",
        ["ClassroomClean"] = "Clean and organized", ["CleanlinessIssue"] = "Cleanliness issue", ["EverythingInOrder"] = "Everything in order",
        ["ProblemsOccurred"] = "Problems occurred", ["ProblemDetails"] = "Problem details", ["TeacherPresent"] = "Teacher present",
        ["Notes"] = "Notes", ["Students"] = "Students", ["Destination"] = "Destination", ["ExitTime"] = "Exit time",
    };

    /// <summary>A check's answers as kept in the audit trail (JSON).</summary>
    private static string Snapshot(FloorLessonCheck x) => JsonSerializer.Serialize(new SortedDictionary<string, object?>
    {
        ["TeacherArrival"] = x.TeacherArrival, ["TeacherArrivedAt"] = x.TeacherArrivedAt?.ToString("HH:mm", C), ["MaterialsReady"] = x.MaterialsReady,
        ["AttendanceTaken"] = x.AttendanceTaken, ["ClassroomReady"] = x.ClassroomReady, ["ReadinessIssue"] = x.ReadinessIssue,
        ["NeedsAssistance"] = x.NeedsAssistance, ["AssistanceDetails"] = x.AssistanceDetails, ["ClassroomStable"] = x.ClassroomStable,
        ["TeachingProperly"] = x.TeachingProperly, ["LessonProgressing"] = x.LessonProgressing, ["ProgressNotes"] = x.ProgressNotes,
        ["ClassroomClean"] = x.ClassroomClean, ["CleanlinessIssue"] = x.CleanlinessIssue, ["EverythingInOrder"] = x.EverythingInOrder,
        ["ProblemsOccurred"] = x.ProblemsOccurred, ["ProblemDetails"] = x.ProblemDetails, ["TeacherPresent"] = x.TeacherPresent,
        ["Notes"] = x.Notes, ["IssueCount"] = x.IssueCount,
    }, Json);

    /// <summary>An exit as kept in the audit trail (JSON).</summary>
    private static string Snapshot(FloorLessonExit x) => JsonSerializer.Serialize(new SortedDictionary<string, object?>
    {
        ["Students"] = x.StudentCount, ["Destination"] = x.DestinationName, ["ExitTime"] = x.ExitTime.ToString("HH:mm", C), ["Notes"] = x.Notes,
    }, Json);

    /// <summary>What an edit changed, readable: "Teacher arrival: Late → On time; Notes: — → Seen at 8:10".</summary>
    public static string Differences(string before, string? after)
    {
        if (after is null) return "";
        static Dictionary<string, string?> Read(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!
                    .ToDictionary(p => p.Key, p => p.Value.ValueKind switch
                    {
                        JsonValueKind.Null => null,
                        JsonValueKind.True => "Yes",
                        JsonValueKind.False => "No",
                        JsonValueKind.String => p.Value.GetString(),
                        _ => p.Value.ToString(),
                    });
            }
            catch (JsonException) { return []; }
        }
        static string Show(string? v) => v switch
        {
            null or "" => "—",
            "OnTime" => "On time",
            "NotCompleted" => "Not completed",
            "NotApplicable" => "Not applicable",
            _ => v,
        };
        var (b, a) = (Read(before), Read(after));
        return string.Join("; ", b.Keys.Union(a.Keys).Where(k => k != "IssueCount" && b.GetValueOrDefault(k) != a.GetValueOrDefault(k))
            .Select(k => $"{Labels.GetValueOrDefault(k, k)}: {Show(b.GetValueOrDefault(k))} → {Show(a.GetValueOrDefault(k))}"));
    }

    // ================================================================== the monitored lesson record

    /// <summary>
    /// Runs <paramref name="add"/> with the lesson's record — creating it (with its snapshot) the first time — and saves both in
    /// one transaction. Two people saving at once cannot create two records: the unique index decides and the loser retries
    /// with the existing one. A second save of the same check is refused by its own unique index. Null when saved.
    /// </summary>
    private async Task<ServiceResult?> WithSessionAsync(Context c, DateOnly date, int number, Action<FloorLessonSession> add, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var session = await db.FloorLessonSessions.FirstOrDefaultAsync(s => s.SchoolClassId == c.ClassId && s.Date == date && s.PeriodNumber == number, ct);
                if (session is null)
                {
                    var lesson = c.Lesson!;
                    var supervisor = await db.FloorStaffAssignments.AsNoTracking()
                        .Where(a => a.FloorId == c.Floor.Id && a.Role == FloorRole.FloorSupervisor && a.IsCurrent)
                        .Select(a => new { a.StaffMemberId, a.StaffMember.FullName }).FirstOrDefaultAsync(ct);
                    session = new FloorLessonSession
                    {
                        FloorId = c.Floor.Id, FloorName = Trunc(c.Floor.Name, SchoolFloor.NameMaxLength)!, SchoolClassId = c.ClassId,
                        ClassName = Trunc(lesson.ClassName, FloorLessonSession.NameMaxLength)!, Date = date, TimeSlotId = lesson.SlotId,
                        PeriodNumber = lesson.SlotNumber, SessionLabel = $"Session {lesson.SlotNumber}", Start = lesson.Start!.Value, End = lesson.End,
                        TimetableAssignmentId = lesson.SessionId, Subject = Trunc(lesson.Subject, FloorLessonSession.NameMaxLength)!,
                        TeacherName = Trunc(lesson.SubstituteName is { } sub ? $"{sub} (substituting {lesson.TeacherName})" : lesson.TeacherName, FloorLessonSession.NameMaxLength),
                        SupervisorStaffId = supervisor?.StaffMemberId, SupervisorName = Trunc(supervisor?.FullName, FloorLessonSession.NameMaxLength),
                    };
                    db.FloorLessonSessions.Add(session);
                    await db.SaveChangesAsync(ct);
                }
                add(session);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return null;
            }
            catch (DbUpdateException ex) when (IsDuplicate(ex))
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                // Someone else created the lesson's record at the same moment: once more, with theirs. A second refusal is
                // the check itself (already saved).
                if (attempt == 0) continue;
                return ServiceResult.Fail("", "This was already saved by someone else. The page shows the saved record.");
            }
        }
        return ServiceResult.Fail("", "This could not be saved. Please try again.");
    }

    private static bool IsDuplicate(DbUpdateException ex) =>
        ex.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true
        || ex.InnerException?.Message.Contains("unique index", StringComparison.OrdinalIgnoreCase) == true;

    // ================================================================== history

    public async Task<FloorMonitoringHistory?> HistoryAsync(int floorId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var u = await CurrentAsync(ct);
        if (!u.CanView(floorId)) return null;
        var card = (await FloorsAsync(ct)).FirstOrDefault(f => f.Id == floorId);
        if (card is null) return null;
        if (to < from) (from, to) = (to, from);
        var rows = await db.FloorLessonSessions.AsNoTracking().AsSplitQuery().Include(s => s.Checks).Include(s => s.Exits)
            .Where(s => s.FloorId == floorId && s.Date >= from && s.Date <= to)
            .OrderByDescending(s => s.Date).ThenBy(s => s.PeriodNumber).ThenBy(s => s.ClassName).Take(1000).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var changes = await db.FloorLessonChanges.AsNoTracking().Where(x => ids.Contains(x.SessionId)).OrderByDescending(x => x.At).ToListAsync(ct);
        var bySession = rows.ToDictionary(r => r.Id);
        return new FloorMonitoringHistory(card, from, to,
            rows.Select(s => new HistoryLesson(
                s.Id, s.Date, s.PeriodNumber, s.SessionLabel, s.ClassName, s.Subject, s.TeacherName, s.Start, s.End, s.SupervisorName,
                Active(s.Checks).OrderBy(c => c.CheckNumber).Select(c => new HistoryCheck(c.CheckNumber, c.SubmittedAt, c.SubmittedBy, c.IssueCount, c.EditCount)).ToList(),
                ExitSummary.Of(s.Exits.Select(e => Line(e))), s.Checks.Count(c => c.VoidedAt != null), s.Exits.Count(e => e.VoidedAt != null))).ToList(),
            changes.Select(x =>
            {
                var s = bySession[x.SessionId];
                var record = x.CheckId is { } cid ? LessonChecks.Name(s.Checks.First(c => c.Id == cid).CheckNumber)
                    : $"Exit at {FloorAuditLabels.Time(s.Exits.First(e => e.Id == x.ExitId).ExitTime)}";
                return new HistoryChange(s.Date, s.PeriodNumber, s.ClassName, record, x.Action, x.At, x.By, x.Reason, Differences(x.Before, x.After));
            }).ToList());
    }

    // ================================================================== helpers

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", C, DateTimeStyles.None, out var d) ? d : null;

    private static ServiceResult Failed(IEnumerable<KeyValuePair<string, string>> errors)
    {
        var result = new ServiceResult();
        foreach (var (field, message) in errors) result.AddError(field, message);
        return result;
    }

    private static string? Trunc(string? s, int max) => s is null ? null : s.Length > max ? s[..max] : s;
}
