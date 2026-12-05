using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.OrgStructure;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Services;

// ------------------------------------------------------------------ query

/// <summary>HR Overview filters: the analysis period, a department (id or "none") and a staff category (academic / management / support).</summary>
public sealed class HrOverviewQuery
{
    /// <summary>7, 30 (default), 90, year (the academic year so far) or custom (<see cref="From"/>–<see cref="To"/>).</summary>
    public string? Period { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    /// <summary>A department id, or "none" (no academic department — the same value as Staff Attendance and All School Staff).</summary>
    public string? Department { get; set; }
    /// <summary>academic, management or support (<see cref="StaffCategories"/>).</summary>
    public string? Category { get; set; }

    public const int MaxRangeDays = 366;
}

// ------------------------------------------------------------------ attendance

/// <summary>
/// How a staff-day reads on the HR Overview. Present, Late and Absent are records saved by a person; an
/// <see cref="AutomaticAbsent"/> is the Absent record Staff Attendance stores by itself when nobody recorded the person by the
/// cutoff (<see cref="StaffAttendanceService.AutomaticRecorder"/>) — kept apart so missing attendance is never read as a
/// confirmed absence. <see cref="NotRecorded"/> has no record at all.
/// </summary>
public enum HrAttendanceState { Present, Late, Absent, AutomaticAbsent, NotRecorded }

public static class HrAttendance
{
    /// <param name="by">Who last saved the record (UpdatedBy, else RecordedBy). A correction by a person makes it a staff record.</param>
    public static HrAttendanceState Classify(StaffAttendanceStatus? status, string? by) => status switch
    {
        StaffAttendanceStatus.Present => HrAttendanceState.Present,
        StaffAttendanceStatus.Late => HrAttendanceState.Late,
        StaffAttendanceStatus.Absent when by == StaffAttendanceService.AutomaticRecorder => HrAttendanceState.AutomaticAbsent,
        StaffAttendanceStatus.Absent => HrAttendanceState.Absent,
        _ => HrAttendanceState.NotRecorded,
    };
}

/// <summary>
/// Staff-days by state. <see cref="Expected"/>, <see cref="Recorded"/> and <see cref="ArrivalRate"/> follow Staff Attendance's
/// own rules (every saved record counts as recorded; arrival rate = Present + Late over recorded days).
/// </summary>
public sealed record HrAttendanceCounts(int Expected, int Present, int Late, int Absent, int AutomaticAbsent)
{
    public static readonly HrAttendanceCounts Zero = new(0, 0, 0, 0, 0);
    public int NotRecorded => Math.Max(0, Expected - Recorded);
    public int Recorded => Present + Late + Absent + AutomaticAbsent;
    /// <summary>Records saved by a person (not the automatic absences).</summary>
    public int RecordedByStaff => Present + Late + Absent;
    public int Arrived => Present + Late;
    /// <summary>Staff Attendance's rate: (Present + Late) ÷ recorded days; null when nothing is recorded.</summary>
    public double? ArrivalRate => Recorded == 0 ? null : Math.Round(Arrived * 100.0 / Recorded, 1);
    public double Share(int part) => Expected == 0 ? 0 : part * 100.0 / Expected;

    public static HrAttendanceCounts Of(IEnumerable<StaffAttendanceLine> lines)
    {
        int n = 0, p = 0, l = 0, a = 0, auto = 0;
        foreach (var line in lines)
        {
            n++;
            switch (HrAttendance.Classify(line.Status, line.RecordedBy))
            {
                case HrAttendanceState.Present: p++; break;
                case HrAttendanceState.Late: l++; break;
                case HrAttendanceState.Absent: a++; break;
                case HrAttendanceState.AutomaticAbsent: auto++; break;
            }
        }
        return new(n, p, l, a, auto);
    }
}

public sealed record HrDay(DateOnly Date, HrAttendanceCounts Counts);

/// <param name="Previous">The previous school day, only when a comparison is valid (see <see cref="HrOverviewService"/>).</param>
public sealed record HrAttendanceToday(DateOnly Date, bool IsSchoolDay, string? Holiday, HrAttendanceCounts Counts, TimeOnly Cutoff,
    bool RecordingOpen, bool AutomaticAbsences, HrDay? Previous);

/// <param name="DaysWithoutStaffRecords">School days with expected staff where nobody recorded anyone (automatic absences / not recorded only).</param>
public sealed record HrAttendanceTrend(IReadOnlyList<HrDay> Days, HrAttendanceCounts Totals, int DaysWithoutStaffRecords)
{
    public int SchoolDays => Days.Count;
    /// <summary>School days on which at least one staff member was expected.</summary>
    public int DaysWithStaff => Days.Count(d => d.Counts.Expected > 0);
    public bool HasRecords => Totals.Recorded > 0;
}

// ------------------------------------------------------------------ workforce

/// <param name="Key">A department id, "management", "academic-none" or "support-none".</param>
public sealed record HrGroup(string Key, string Name, int Count, string Href, bool IsDepartment, bool Selected);

/// <param name="Total">Active staff matching every filter.</param>
/// <param name="ByCategory">Active staff per category with every filter except the category.</param>
/// <param name="ContractEnded">Current staff records whose contract has ended (not counted as active).</param>
/// <param name="Groups">Active staff by department, category filter applied (the department filter only highlights).</param>
/// <param name="EmptyDepartments">Departments with no active staff (shown only without a category filter).</param>
public sealed record HrWorkforce(int Total, IReadOnlyDictionary<StaffCategory, int> ByCategory, int ContractEnded,
    IReadOnlyList<HrGroup> Groups, IReadOnlyList<string> EmptyDepartments)
{
    public int GroupTotal => Groups.Sum(g => g.Count);
}

// ------------------------------------------------------------------ workload

public sealed record HrWorkloadDepartment(string Name, int Teachers, int Periods, int Full, int Over)
{
    public double Average => Teachers == 0 ? 0 : Math.Round(Periods / (double)Teachers, 1);
}

/// <summary>
/// The current school week from the Workload module (its overview, its configured maximum and its status bands), for the
/// teachers among the filtered active staff. Management Team members have no workload (<see cref="Applicable"/> = false).
/// </summary>
public sealed record HrWorkload(bool Applicable, DateOnly Week, int Max, IReadOnlyList<WorkloadSummary> Teachers,
    IReadOnlyList<HrWorkloadDepartment> ByDepartment)
{
    public int Count(WorkloadStatus s) => Teachers.Count(t => t.Status == s);
    public int TotalPeriods => Teachers.Sum(t => t.Total);
    public int Substitutions => Teachers.Sum(t => t.Breakdown.Substitution);
    public bool HasAny => TotalPeriods > 0;
    public double Average => Teachers.Count == 0 ? 0 : Math.Round(TotalPeriods / (double)Teachers.Count, 1);
    public IReadOnlyList<WorkloadSummary> OverLimit => Teachers.Where(t => t.Status == WorkloadStatus.OverLimit).OrderByDescending(t => t.Total).ThenBy(t => t.TeacherName).ToList();
    public IReadOnlyList<WorkloadSummary> AtLimit => Teachers.Where(t => t.Status == WorkloadStatus.Full).OrderBy(t => t.TeacherName).ToList();
}

// ------------------------------------------------------------------ coverage

/// <param name="SchoolWide">True when the lessons are not filtered (no department filter, or a filter lessons do not carry).</param>
public sealed record HrLessons(int Total, int Assigned, int Today, int TodayAssigned, bool SchoolWide)
{
    public int Unassigned => Total - Assigned;
    public int TodayUnassigned => Today - TodayAssigned;
}

public sealed record HrDutySection(DutyType Type, string Name, string Href, SectionCoverage Sections);

/// <param name="DutyStatus">Today's duty coverage points by calculated status (empty on a non-school day).</param>
public sealed record HrCoverage(HrLessons Lessons, IReadOnlyDictionary<DutyStatus, int> DutyStatus, IReadOnlyList<HrDutySection> Duties, bool CanAuditDuties)
{
    public int DutyPoints => DutyStatus.Values.Sum();
}

// ------------------------------------------------------------------ attention and activity

/// <summary>Critical: a rule is broken now. Warning: operations are affected. Info: records to complete.</summary>
public enum HrSeverity { Critical = 1, Warning = 2, Info = 3 }

public sealed record HrAlert(HrSeverity Severity, string Title, string Detail, string Href, string LinkText, IReadOnlyList<(string Name, string Href)> People);

/// <param name="Icon">An icon of the shared sprite.</param>
public sealed record HrActivity(DateTime AtUtc, string Icon, string Text, string Person, string Href, string? Actor);

// ------------------------------------------------------------------ result

public sealed record HrOverview(
    DateOnly Today, DateOnly From, DateOnly To, string Period, string PeriodLabel, bool YearAvailable,
    string? Department, string? Category, IReadOnlyList<(string Value, string Label)> Departments,
    HrWorkforce Workforce, HrAttendanceToday AttendanceToday, HrAttendanceTrend Trend, HrWorkload Workload, HrCoverage Coverage,
    IReadOnlyList<HrAlert> Alerts, IReadOnlyList<HrActivity> Activity, DateTime GeneratedAtUtc)
{
    public bool HasFilters => Department is not null || Category is not null;

    /// <summary>The active staff counted (every filter applied): other HR figures on the HR Overview use the same people.</summary>
    public IReadOnlyCollection<int> Scope { get; init; } = [];

    /// <summary>The filters as query values for links into Staff Attendance / All School Staff (same parameter names there).</summary>
    public string StaffQuery(params (string Key, string? Value)[] extra)
    {
        var parts = new List<string>();
        foreach (var (k, v) in extra.Prepend((Key: "category", Value: Category)).Prepend((Key: "department", Value: Department)))
            if (!string.IsNullOrEmpty(v)) parts.Add($"{k}={Uri.EscapeDataString(v)}");
        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }
}

public interface IHrOverviewService
{
    Task<HrOverview> GetAsync(HrOverviewQuery query, CancellationToken ct = default);
}

/// <summary>
/// HR Overview: a read-only summary of the existing modules, counted on every request (no cache, no writes).
///  - Workforce: All School Staff (current staff records), minus records whose contract has ended.
///  - Attendance: Staff Attendance history (its expected staff, its school days and its records). Reading it never stores the
///    automatic absences (only the daily page and the background run do); automatic absences are shown apart from absences
///    recorded by a person, and Not Recorded is never counted as Absent.
///  - Workload: the Workload overview for the current school week, with its configured maximum and status bands.
///  - Coverage: timetable lessons this week (with / without a teacher) and today's duty coverage from the duty board.
///  - Needs attention and Recent activity: only from rules and histories that already exist.
/// </summary>
public sealed class HrOverviewService(
    SchoolDbContext db, IStaffDirectoryService directory, IStaffAttendanceService attendance, IWorkloadService workload, IDutyService duties,
    IBelongingsService calendar, IDutyAuditAccess dutyAudit, IOrgStructureAccess orgAccess,
    StaffAttendanceOptions? attendanceOptions = null, ISchoolTimeService? time = null) : IHrOverviewService
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;
    private readonly StaffAttendanceOptions _attendance = attendanceOptions ?? new StaffAttendanceOptions();

    public async Task<HrOverview> GetAsync(HrOverviewQuery query, CancellationToken ct = default)
    {
        var today = _time.Today;
        var now = _time.Now;

        // ---- filters
        var category = StaffCategories.Parse(query.Category);
        var categorySlug = category is { } cs ? StaffCategories.Slug(cs) : null;
        var departmentNames = await db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(ct);
        int? departmentId = int.TryParse(query.Department, NumberStyles.None, C, out var di) && departmentNames.Any(d => d.Id == di) ? di : null;
        var department = departmentId?.ToString(C) ?? (query.Department == "none" ? "none" : null);
        var years = await calendar.YearsAsync(ct);
        var (from, to, period, label, yearAvailable) = Range(query, today, years);

        // ---- workforce (All School Staff)
        var staff = await directory.LoadAsync(new StaffDirectoryQuery { Department = department, Category = categorySlug }, ct);
        var ended = (await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null && s.ContractEndDate != null && s.ContractEndDate < today)
                .Select(s => new { s.Id, s.FullName, s.ContractEndDate }).ToListAsync(ct))
            .ToDictionary(s => s.Id);
        var active = staff.Staff.Where(s => !ended.ContainsKey(s.Id)).ToList();
        var scope = active.Select(s => s.Id).ToHashSet();
        var byCategory = StaffCategories.All.ToDictionary(c => c, c => staff.All.Count(s => s.Category == c && !ended.ContainsKey(s.Id)
            && (department is null || (department == "none" ? s.DepartmentId is null : s.DepartmentId == departmentId))));
        var workforce = new HrWorkforce(active.Count, byCategory, staff.Staff.Count(s => ended.ContainsKey(s.Id)),
            Groups(staff.All.Where(s => !ended.ContainsKey(s.Id) && (category is null || s.Category == category)).ToList(), departmentId, department),
            category is null
                ? departmentNames.Where(d => !staff.All.Any(s => s.DepartmentId == d.Id && !ended.ContainsKey(s.Id))).Select(d => d.Name).ToList()
                : []);

        // ---- attendance (Staff Attendance history: never writes)
        var days = await SchoolDays.LoadAsync(db, ct);
        var isSchoolDay = days.IsSchoolDay(today);
        var previous = days.Previous(today);
        var history = await attendance.HistoryAsync(new StaffAttendanceQuery { Period = "range", From = from, To = to, Department = department, Category = categorySlug }, ct);
        var recent = to == today && from <= previous
            ? history.Lines
            : (await attendance.HistoryAsync(new StaffAttendanceQuery { Period = "range", From = previous, To = today, Department = department, Category = categorySlug }, ct)).Lines;
        var byDate = recent.ToLookup(l => l.Date);
        var todayCounts = isSchoolDay ? HrAttendanceCounts.Of(byDate[today]) : HrAttendanceCounts.Zero;
        var cutoff = _attendance.CutoffTime;
        var open = isSchoolDay && new TimeOnly(now.Hour, now.Minute) <= cutoff;
        // A day-on-day comparison only when both days are complete and both were actually recorded by staff.
        var previousCounts = HrAttendanceCounts.Of(byDate[previous]);
        HrDay? compare = isSchoolDay && !open && todayCounts.RecordedByStaff > 0 && previousCounts.RecordedByStaff > 0 ? new HrDay(previous, previousCounts) : null;
        var attendanceToday = new HrAttendanceToday(today, isSchoolDay, days.HolidayOn(today)?.Name, todayCounts, cutoff, open, _attendance.AutomaticAbsences, compare);

        var lines = history.Lines.ToLookup(l => l.Date);
        var trendDays = new List<HrDay>();
        for (var d = from; d <= to; d = d.AddDays(1))
            if (days.IsSchoolDay(d)) trendDays.Add(new HrDay(d, HrAttendanceCounts.Of(lines[d])));
        var trend = new HrAttendanceTrend(trendDays, HrAttendanceCounts.Of(history.Lines),
            trendDays.Count(d => d.Counts.Expected > 0 && d.Counts.RecordedByStaff == 0 && (d.Date < today || !open)));

        // ---- workload (current school week, Workload module)
        var week = SchoolWeek.StartOf(today);
        var max = await workload.MaxAsync(ct);
        var applicable = category != StaffCategory.Management;
        var teachers = applicable ? (await workload.OverviewAsync(week, new WorkloadOverviewQuery(), ct)).Where(t => scope.Contains(t.TeacherId)).ToList() : [];
        var departmentOf = active.ToDictionary(s => s.Id, s => s.Department);
        var workloadView = new HrWorkload(applicable, week, max, teachers,
            teachers.GroupBy(t => departmentOf.GetValueOrDefault(t.TeacherId) ?? "No department")
                .Select(g => new HrWorkloadDepartment(g.Key, g.Count(), g.Sum(t => t.Total), g.Count(t => t.Status == WorkloadStatus.Full), g.Count(t => t.Status == WorkloadStatus.OverLimit)))
                .OrderByDescending(x => x.Average).ThenBy(x => x.Name).ToList());

        // ---- coverage (timetable this week, duties today)
        var lessonsQuery = db.TimetableAssignments.AsNoTracking().ActiveIn(week);
        if (departmentId is { } lessonDept) lessonsQuery = lessonsQuery.Where(l => l.DepartmentId == lessonDept);
        var weekday = today.DayOfWeek;
        var lessonStats = await lessonsQuery.GroupBy(_ => 1)
            .Select(g => new { Total = g.Count(), Assigned = g.Count(l => l.TeacherId != null), Today = g.Count(l => l.Day == weekday), TodayAssigned = g.Count(l => l.Day == weekday && l.TeacherId != null) })
            .SingleOrDefaultAsync(ct);   // one group (or none when there are no lessons)
        var lessons = new HrLessons(lessonStats?.Total ?? 0, lessonStats?.Assigned ?? 0,
            isSchoolDay ? lessonStats?.Today ?? 0 : 0, isSchoolDay ? lessonStats?.TodayAssigned ?? 0 : 0, departmentId is null);
        var canAudit = await dutyAudit.CanAccessAsync(ct);
        IReadOnlyDictionary<DutyStatus, int> dutyStatus = new Dictionary<DutyStatus, int>();
        var dutySections = new List<HrDutySection>();
        if (isSchoolDay)
        {
            dutyStatus = await duties.StatusCountsAsync(today, ct);
            var sections = await duties.SectionCoverageAsync(today, ct);
            foreach (var t in DutyComponents.Types)
                dutySections.Add(new HrDutySection(t, DutyComponents.TypeName(t), DutiesPages.Board(DutyComponents.TypeSlug(t), SchoolWeek.Iso(today)), sections[t]));
        }
        var coverage = new HrCoverage(lessons, dutyStatus, dutySections, canAudit);

        // ---- needs attention, recent activity
        var alerts = await AlertsAsync(today, from, to, department, categorySlug, active, ended.Values.Where(e => staff.Staff.Any(s => s.Id == e.Id))
                .Select(e => (e.Id, e.FullName)).ToList(), attendanceToday, trend, workloadView, coverage, ct);
        var activity = await ActivityAsync(from, to, department is null && category is null ? null : scope, ct);

        var departments = departmentNames.Select(d => (d.Id.ToString(C), d.Name)).Append(("none", "No academic department")).ToList();
        return new HrOverview(today, from, to, period, label, yearAvailable, department, categorySlug, departments,
            workforce, attendanceToday, trend, workloadView, coverage, alerts, activity, _time.UtcNow) { Scope = scope };
    }

    /// <summary>The analysis period, never after today and at most <see cref="HrOverviewQuery.MaxRangeDays"/> days.</summary>
    public static (DateOnly From, DateOnly To, string Period, string Label, bool YearAvailable) Range(HrOverviewQuery q, DateOnly today, IReadOnlyList<YearView> years)
    {
        var year = years.FirstOrDefault(y => y.Quarters.Any(x => x.StartDate <= today && x.EndDate >= today));
        var quarters = year?.Quarters.Where(x => x.IsConfigured).ToList() ?? [];
        var yearStart = quarters.Count > 0 ? quarters.Min(x => x.StartDate!.Value) : (DateOnly?)null;
        var yearAvailable = yearStart is { } ys && ys <= today;
        switch (q.Period)
        {
            case "7": return (today.AddDays(-6), today, "7", "Last 7 days", yearAvailable);
            case "90": return (today.AddDays(-89), today, "90", "Last 90 days", yearAvailable);
            case "year" when yearAvailable:
                var start = yearStart!.Value < today.AddDays(-(HrOverviewQuery.MaxRangeDays - 1)) ? today.AddDays(-(HrOverviewQuery.MaxRangeDays - 1)) : yearStart.Value;
                return (start, today, "year", $"{year!.Name} academic year to date", yearAvailable);
            case "custom":
                var to = q.To ?? today;
                var from = q.From ?? to.AddDays(-29);
                if (to < from) (from, to) = (to, from);
                if (to > today) to = today;
                if (from > to) from = to;
                if (to.DayNumber - from.DayNumber >= HrOverviewQuery.MaxRangeDays) from = to.AddDays(-(HrOverviewQuery.MaxRangeDays - 1));
                return (from, to, "custom", $"{from.ToString("d MMM yyyy", C)} – {to.ToString("d MMM yyyy", C)}", yearAvailable);
            default: return (today.AddDays(-29), today, "30", "Last 30 days", yearAvailable);
        }
    }

    /// <summary>
    /// Active staff per department. Staff without a department are shown by category, so each bar opens exactly its people in
    /// All School Staff: the Management Team, and academic / administrative staff with no department.
    /// </summary>
    private static List<HrGroup> Groups(IReadOnlyList<StaffDirectoryEntry> people, int? departmentId, string? department)
    {
        var groups = people.Where(p => p.DepartmentId is not null).GroupBy(p => (p.DepartmentId!.Value, p.Department!))
            .Select(g => new HrGroup(g.Key.Value.ToString(C), g.Key.Item2, g.Count(), $"/staff/all?department={g.Key.Value.ToString(C)}", true, departmentId == g.Key.Value))
            .ToList();
        var unassigned = people.Where(p => p.DepartmentId is null).ToList();
        foreach (var c in StaffCategories.All)
        {
            var n = unassigned.Count(p => p.Category == c);
            if (n == 0) continue;
            var (key, name) = c switch
            {
                StaffCategory.Management => ("management", "Management Team"),
                StaffCategory.Academic => ("academic-none", "Academic · no department"),
                _ => ("support-none", "Admin & support · no department"),
            };
            groups.Add(new HrGroup(key, name, n, $"/staff/all?department=none&category={StaffCategories.Slug(c)}", false, department == "none"));
        }
        return groups.OrderByDescending(g => g.Count).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private async Task<List<HrAlert>> AlertsAsync(DateOnly today, DateOnly from, DateOnly to, string? department, string? category,
        IReadOnlyList<StaffDirectoryEntry> active, IReadOnlyList<(int Id, string Name)> ended, HrAttendanceToday day, HrAttendanceTrend trend,
        HrWorkload load, HrCoverage coverage, CancellationToken ct)
    {
        var alerts = new List<HrAlert>();
        var iso = SchoolWeek.Iso(today);
        var weekIso = SchoolWeek.Iso(load.Week);
        string Q(string path, params (string Key, string? Value)[] values)
        {
            var parts = values.Append((Key: "department", Value: department)).Append((Key: "category", Value: category))
                .Where(v => !string.IsNullOrEmpty(v.Value)).Select(v => $"{v.Key}={Uri.EscapeDataString(v.Value!)}").ToList();
            return parts.Count == 0 ? path : path + "?" + string.Join("&", parts);
        }

        // Critical: the Workload rule (weekly total above the configured maximum).
        if (load.OverLimit is { Count: > 0 } over)
            alerts.Add(new(HrSeverity.Critical, $"{Ui.Plural(over.Count, "teacher is", "teachers are")} over the weekly workload limit",
                $"More than {load.Max} periods this week (Settings → Workload maximum).", $"/workload?week={weekIso}&status=full", "Open workload",
                over.Take(3).Select(t => (t.TeacherName, $"/workload/teacher/{t.TeacherId}?week={weekIso}")).ToList()));

        // Critical: duty points recorded as not covered today (the duty board's calculated status).
        var notCovered = coverage.DutyStatus.GetValueOrDefault(DutyStatus.NotCovered);
        if (notCovered > 0)
            alerts.Add(new(HrSeverity.Critical, $"{Ui.Plural(notCovered, "duty point", "duty points")} not covered today",
                "Recorded as not covered on today's duty board.",
                coverage.CanAuditDuties ? $"/duties/audit?from={iso}&to={iso}&status=not-covered" : $"/duties/board?date={iso}", "Open duties", []));

        // Warning: staff whose contract has ended while the record is still current (not active staff any more).
        if (ended.Count > 0)
            alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(ended.Count, "staff record has", "staff records have")} an ended contract",
                "The contract end date has passed, so they no longer count as active staff, but the record is still current.", Q("/staff/all"), "Open staff",
                ended.Take(3).Select(e => (e.Name, $"/staff/{e.Id}")).ToList()));

        // Warning: today's register after the cutoff still has staff without a record.
        if (day.IsSchoolDay && !day.RecordingOpen && day.Counts.NotRecorded > 0)
            alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(day.Counts.NotRecorded, "staff member has", "staff members have")} no attendance record today",
                $"Recording closed at {Arrivals.Time(day.Cutoff)}." + (day.AutomaticAbsences ? " They are stored as automatic absences within a minute." : ""),
                Q("/staff/attendance", ("status", "none")), "Open today's register", []));

        // Warning: absences that exist only because nobody took attendance.
        if (trend.Totals.AutomaticAbsent > 0)
        {
            var notTaken = trend.DaysWithoutStaffRecords;
            alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(trend.Totals.AutomaticAbsent, "automatic absence", "automatic absences")} in the period",
                $"Marked Absent only because nobody recorded attendance by {Arrivals.Time(day.Cutoff)}"
                + (notTaken > 0 ? $" — no staff attendance was taken on {notTaken} of {Ui.Plural(trend.DaysWithStaff, "school day", "school days")} with expected staff." : "."),
                Q("/staff/attendance/history", ("period", "range"), ("from", SchoolWeek.Iso(from)), ("to", SchoolWeek.Iso(to)), ("status", "absent")),
                "Open attendance history", []));
        }

        // Warning: lessons this week with no teacher assigned (unassigned, not missed).
        if (coverage.Lessons.Unassigned > 0)
            alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(coverage.Lessons.Unassigned, "lesson", "lessons")} this week have no teacher assigned",
                $"{Ui.Count(coverage.Lessons.Unassigned)} of {Ui.Count(coverage.Lessons.Total)} timetable lessons{(coverage.Lessons.SchoolWide ? "" : " in this department")}. Unassigned is not the same as missed: the lesson is on the timetable without a teacher yet.",
                "/timetable/classes", "Open class timetables", []));

        // Info: academic staff without an academic department (the Staff directory's own grouping).
        var academicNoDept = active.Count(s => s.Category == StaffCategory.Academic && s.DepartmentId is null);
        if (academicNoDept > 0)
            alerts.Add(new(HrSeverity.Info, $"{Ui.Plural(academicNoDept, "academic staff member has", "academic staff members have")} no department",
                "Teaching staff not linked to an academic department are missing from department views and department workload.",
                "/staff/all?department=none&category=academic", "Open staff", []));

        // Info: departments with active staff and no current Head of Department.
        var staffed = active.Where(s => s.DepartmentId is not null).Select(s => s.DepartmentId!.Value).Distinct().ToList();
        if (staffed.Count > 0)
        {
            var headed = await db.DepartmentHeads.AsNoTracking().Where(h => h.IsCurrent && staffed.Contains(h.DepartmentId)).Select(h => h.DepartmentId).Distinct().ToListAsync(ct);
            var headless = active.Where(s => s.DepartmentId is { } d && !headed.Contains(d)).GroupBy(s => s.DepartmentId!.Value)
                .Select(g => (Id: g.Key, Name: g.First().Department!)).OrderBy(g => g.Name).ToList();
            if (headless.Count > 0)
                alerts.Add(new(HrSeverity.Info, $"{Ui.Plural(headless.Count, "department has", "departments have")} no Head of Department",
                    "Departments with active staff and no current HOD appointment.", "/staff/departments/heads", "Open HODs",
                    headless.Take(3).Select(h => (h.Name, $"/staff/departments/{h.Id}")).ToList()));
        }

        // Info: open staff data-quality flags (Staff → Data review), for those who may open that page.
        if (await orgAccess.CanManageAsync(ct))
        {
            var ids = active.Select(s => s.Id).ToList();
            var flags = await db.StaffDataQualityFlags.AsNoTracking().Where(f => !f.IsResolved && f.StaffMember.ArchivedAt == null)
                .Select(f => f.StaffMemberId).ToListAsync(ct);
            var open = flags.Count(ids.Contains);
            if (open > 0)
                alerts.Add(new(HrSeverity.Info, $"{Ui.Plural(open, "staff data check is", "staff data checks are")} open",
                    "Positions to confirm, shared phone numbers or identities to review.", "/staff/data-review", "Open data review", []));
        }

        // HR requests and documents (HR → Requests / Documents) for the staff in view.
        {
            var ids = active.Select(s => s.Id).ToList();
            var waiting = await db.HrRequests.AsNoTracking().CountAsync(r => r.Status == HrRequestStatus.Submitted && ids.Contains(r.StaffMemberId), ct);
            if (waiting > 0)
                alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(waiting, "staff request is", "staff requests are")} waiting for a decision",
                    "Submitted requests not yet approved, rejected or returned.", "/hr/requests", "Open requests", []));
            var docs = await db.StaffDocuments.AsNoTracking().Where(d => d.ReplacedById == null && d.RemovedAt == null && ids.Contains(d.StaffMemberId))
                .Select(d => new { d.Status, d.ExpiryDate }).ToListAsync(ct);
            var pending = docs.Count(d => d.Status == StaffDocumentStatus.Pending);
            if (pending > 0)
                alerts.Add(new(HrSeverity.Info, $"{Ui.Plural(pending, "document is", "documents are")} awaiting verification",
                    "Uploaded staff documents not yet checked by HR.", "/hr/documents?state=pending", "Open documents", []));
            var expired = docs.Count(d => d.ExpiryDate < today);
            if (expired > 0)
                alerts.Add(new(HrSeverity.Warning, $"{Ui.Plural(expired, "staff document has", "staff documents have")} expired",
                    "Current documents whose expiry date has passed.", "/hr/documents?state=expired", "Open documents", []));
        }

        return alerts.OrderBy(a => a.Severity).ToList();
    }

    /// <summary>
    /// Recent staff-related changes inside the period, read from the histories the modules already keep (records added or
    /// archived, HOD appointments, organizational positions, attendance corrections, workload changes). Automatic attendance
    /// records are not activity. Reasons and notes are not shown.
    /// </summary>
    private async Task<List<HrActivity>> ActivityAsync(DateOnly from, DateOnly to, HashSet<int>? scope, CancellationToken ct)
    {
        const int take = 8;
        var start = _time.StartOfDayUtc(from);
        var end = _time.StartOfDayUtc(to.AddDays(1));
        var ids = scope?.ToList();
        var items = new List<HrActivity>();

        var staff = db.StaffMembers.AsNoTracking();
        if (ids is not null) staff = staff.Where(s => ids.Contains(s.Id));
        items.AddRange((await staff.Where(s => s.CreatedAt >= start && s.CreatedAt < end).OrderByDescending(s => s.CreatedAt).Take(take)
                .Select(s => new { s.Id, s.FullName, s.CreatedAt }).ToListAsync(ct))
            .Select(s => new HrActivity(s.CreatedAt, "user-plus", "Staff record added", s.FullName, $"/staff/{s.Id}", null)));
        items.AddRange((await staff.Where(s => s.ArchivedAt >= start && s.ArchivedAt < end).OrderByDescending(s => s.ArchivedAt).Take(take)
                .Select(s => new { s.Id, s.FullName, At = s.ArchivedAt!.Value }).ToListAsync(ct))
            .Select(s => new HrActivity(s.At, "inbox", "Staff record archived", s.FullName, $"/staff/{s.Id}", null)));

        var heads = db.DepartmentHeads.AsNoTracking();
        if (ids is not null) heads = heads.Where(h => ids.Contains(h.TeacherId));
        items.AddRange((await heads.Where(h => h.AssignedAt >= start && h.AssignedAt < end).OrderByDescending(h => h.AssignedAt).Take(take)
                .Select(h => new { h.TeacherId, h.Teacher.FullName, Department = h.Department.Name, h.AssignedAt, h.AssignedBy }).ToListAsync(ct))
            .Select(h => new HrActivity(h.AssignedAt, "crown", $"Appointed Head of {h.Department}", h.FullName, $"/staff/{h.TeacherId}", h.AssignedBy)));
        items.AddRange((await heads.Where(h => h.EndedAt >= start && h.EndedAt < end).OrderByDescending(h => h.EndedAt).Take(take)
                .Select(h => new { h.TeacherId, h.Teacher.FullName, Department = h.Department.Name, At = h.EndedAt!.Value }).ToListAsync(ct))
            .Select(h => new HrActivity(h.At, "crown", $"Ended as Head of {h.Department}", h.FullName, $"/staff/{h.TeacherId}", null)));

        var positions = db.StaffPositionAssignments.AsNoTracking();
        if (ids is not null) positions = positions.Where(p => ids.Contains(p.StaffMemberId));
        items.AddRange((await positions.Where(p => p.CreatedAt >= start && p.CreatedAt < end).OrderByDescending(p => p.CreatedAt).Take(take)
                .Select(p => new { p.StaffMemberId, p.StaffMember.FullName, p.Position.Title, p.CreatedAt, p.AssignedBy }).ToListAsync(ct))
            .Select(p => new HrActivity(p.CreatedAt, "briefcase", $"Assigned position: {p.Title}", p.FullName, $"/staff/{p.StaffMemberId}", p.AssignedBy)));

        var corrections = db.StaffAttendanceCorrections.AsNoTracking();
        if (ids is not null) corrections = corrections.Where(c => ids.Contains(c.Record.StaffMemberId));
        items.AddRange((await corrections.Where(c => c.CorrectedAt >= start && c.CorrectedAt < end).OrderByDescending(c => c.CorrectedAt).Take(take)
                .Select(c => new { c.Record.StaffMemberId, c.Record.StaffMember.FullName, c.Record.Date, c.Before, c.After, c.CorrectedAt, c.CorrectedBy }).ToListAsync(ct))
            .Select(c => new HrActivity(c.CorrectedAt, "clipboard-check", $"Attendance corrected for {c.Date.ToString("d MMM", C)}: {c.Before} → {c.After}", c.FullName,
                $"/staff/attendance/history?period=day&date={SchoolWeek.Iso(c.Date)}&staffId={c.StaffMemberId}", c.CorrectedBy)));

        var load = db.WorkloadHistory.AsNoTracking();
        if (ids is not null) load = load.Where(w => ids.Contains(w.TeacherId));
        items.AddRange((await load.Where(w => w.ChangedAt >= start && w.ChangedAt < end).OrderByDescending(w => w.ChangedAt).Take(take)
                .Select(w => new { w.TeacherId, w.Teacher.FullName, w.Summary, w.WeekStart, w.ChangedAt, w.ChangedBy }).ToListAsync(ct))
            .Select(w => new HrActivity(w.ChangedAt, "chart", w.Summary, w.FullName, $"/workload/teacher/{w.TeacherId}?week={SchoolWeek.Iso(w.WeekStart)}", w.ChangedBy)));

        return items.OrderByDescending(i => i.AtUtc).Take(take).ToList();
    }
}
