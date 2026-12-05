using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Hr;

public sealed class HrReportQuery
{
    /// <summary>staff, attendance, hours, duties, workload, documents or requests.</summary>
    public string? Report { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Department { get; set; }
    public string? Category { get; set; }
    public int? Staff { get; set; }
    /// <summary>Requests: a status; Documents: an expiry window in days (30, 60, 90).</summary>
    public string? Status { get; set; }
    public int? Window { get; set; }

    public const int MaxRangeDays = 366;
    public static readonly (string Key, string Name, string Icon)[] Reports =
    [
        ("staff", "Staff overview", "users"),
        ("attendance", "Attendance", "clock"),
        ("hours", "Working hours", "calendar"),
        ("duties", "Duties & assignments", "shield-check"),
        ("workload", "Workload", "briefcase"),
        ("documents", "Documents", "file-text"),
        ("requests", "Requests", "list-checks"),
    ];

    public bool UsesDates => Report is "attendance" or "duties" or "requests";
}

public sealed record ReportTile(string Label, string Value, string? Note = null, string Tone = "neutral");
public sealed record ReportBar(string Label, int Value, string? Href = null);
public sealed record ReportChart(string Title, IReadOnlyList<ReportBar> Bars, string? Note = null)
{
    public int Total => Bars.Sum(b => b.Value);
}

/// <summary>A table: cells are int, double (a percentage 0–100), DateOnly, TimeOnly or text; null is shown as "—".</summary>
public sealed record ReportTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<object?>> Rows, string Empty, IReadOnlyList<int>? PercentColumns = null)
{
    public bool IsPercent(int column) => PercentColumns?.Contains(column) == true;
}

public sealed record HrReport(HrReportQuery Query, string Title, string Description, DateOnly From, DateOnly To, IReadOnlyList<ReportTile> Tiles,
    IReadOnlyList<ReportChart> Charts, IReadOnlyList<ReportTable> Tables, IReadOnlyList<string> Notes, string? Unavailable,
    IReadOnlyList<(int Id, string Name)> Departments, IReadOnlyList<(int Id, string Name)> Staff, bool CanExport, bool WholeSchool, DateTime GeneratedAt)
{
    public string Scope { get; init; } = "";
}

public interface IHrReportService
{
    Task<HrReport?> BuildAsync(HrReportQuery query, CancellationToken ct = default);
}

/// <summary>
/// HR reports over the existing data: All School Staff and the organizational structure, Staff Attendance (its own rules:
/// Not Recorded is never an absence, automatic absences shown apart), staff working hours, Duties, Floor Management, Tasks,
/// the timetable, Workload (its limit and status rules), and HR documents and requests. Nothing is estimated: a figure the
/// data cannot support is reported as unavailable. Only staff within the "View reports" scope are counted.
/// </summary>
public sealed class HrReportService(SchoolDbContext db, IHrAccess access, IStaffDirectoryService directory, IStaffAttendanceService attendance,
    IWorkloadService workload, ISchoolTimeService? time = null) : IHrReportService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private sealed record Scope(List<StaffDirectoryEntry> Staff, HashSet<int> Ids, StaffDirectory Directory, HrReach Reach, string Label)
    {
        /// <summary>The department filter: an id, "none" or null.</summary>
        public string? Department { get; init; }
        /// <summary>A category or staff member is chosen (records that are not in the directory cannot be split that way).</summary>
        public bool Narrowed { get; init; }
    }

    public async Task<HrReport?> BuildAsync(HrReportQuery q, CancellationToken ct = default)
    {
        if (!await access.HasAsync(HrPermission.ReportsView, ct)) return null;
        var reach = await access.ReachAsync(HrPermission.ReportsView, ct);
        q.Report = HrReportQuery.Reports.Any(r => r.Key == q.Report) ? q.Report : "staff";

        var today = _time.Today;
        var to = q.To is { } t && t <= today ? t : today;
        var from = q.From ?? to.AddDays(-29);
        if (from > to) (from, to) = (to, from);
        if (to.DayNumber - from.DayNumber + 1 > HrReportQuery.MaxRangeDays) from = to.AddDays(-(HrReportQuery.MaxRangeDays - 1));
        q.From = from;
        q.To = to;

        var dir = await directory.LoadAsync(new StaffDirectoryQuery(), ct);
        var staff = dir.All.Where(s => reach.Covers(s.Id)).ToList();
        var label = new List<string>();
        if (StaffCategories.Parse(q.Category) is { } cat) { staff = staff.Where(s => s.Category == cat).ToList(); label.Add(StaffCategories.Name(cat)); } else q.Category = null;
        if (q.Department == "none") { staff = staff.Where(s => s.DepartmentId is null).ToList(); label.Add("No department"); }
        else if (int.TryParse(q.Department, out var dep) && dir.Departments.FirstOrDefault(d => d.Id == dep) is { Name: not null } dn) { staff = staff.Where(s => s.DepartmentId == dep).ToList(); label.Add(dn.Name); }
        else q.Department = null;
        var options = staff.OrderBy(s => s.FullName, StringComparer.OrdinalIgnoreCase).Select(s => (s.Id, s.FullName)).ToList();
        if (q.Staff is { } sid && staff.FirstOrDefault(s => s.Id == sid) is { } one) { staff = [one]; label.Add(one.FullName); } else q.Staff = null;
        var scope = new Scope(staff, staff.Select(s => s.Id).ToHashSet(), dir, reach, label.Count == 0 ? (reach.All ? "Whole school" : "Your scope") : string.Join(" · ", label))
        {
            Department = q.Department,
            Narrowed = q.Category is not null || q.Staff is not null,
        };

        var (title, description, tiles, charts, tables, notes, unavailable) = q.Report switch
        {
            "attendance" => await AttendanceAsync(q, scope, from, to, ct),
            "hours" => await HoursAsync(scope, from, to, ct),
            "duties" => await DutiesAsync(scope, from, to, today, ct),
            "workload" => await WorkloadAsync(scope, today, ct),
            "documents" => await DocumentsAsync(q, scope, today, ct),
            "requests" => await RequestsAsync(q, scope, from, to, ct),
            _ => await StaffAsync(scope, today, ct),
        };
        return new HrReport(q, title, description, from, to, tiles, charts, tables, notes, unavailable, dir.Departments, options,
            await access.HasAsync(HrPermission.ReportsExport, ct), reach.All, _time.UtcNow) { Scope = scope.Label };
    }

    private sealed record Built(string Title, string Description, IReadOnlyList<ReportTile> Tiles, IReadOnlyList<ReportChart> Charts, IReadOnlyList<ReportTable> Tables,
        IReadOnlyList<string> Notes, string? Unavailable = null)
    {
        public void Deconstruct(out string title, out string description, out IReadOnlyList<ReportTile> tiles, out IReadOnlyList<ReportChart> charts,
            out IReadOnlyList<ReportTable> tables, out IReadOnlyList<string> notes, out string? unavailable)
        {
            title = Title; description = Description; tiles = Tiles; charts = Charts; tables = Tables; notes = Notes; unavailable = Unavailable;
        }
    }

    // ------------------------------------------------------------------ A. staff overview

    private async Task<Built> StaffAsync(Scope s, DateOnly today, CancellationToken ct)
    {
        var ids = s.Ids.ToList();
        var records = await db.StaffMembers.AsNoTracking().Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.ContractStartDate, m.ContractEndDate, m.EmploymentType }).ToDictionaryAsync(m => m.Id, ct);
        // Archived staff (inactive) in the same department / category scope; only for whole-school readers.
        var archivedQuery = db.StaffMembers.AsNoTracking().Where(m => m.ArchivedAt != null);
        if (s.Department == "none") archivedQuery = archivedQuery.Where(m => m.DepartmentId == null);
        else if (int.TryParse(s.Department, out var dep)) archivedQuery = archivedQuery.Where(m => m.DepartmentId == dep);
        var showArchived = s.Reach.All && !s.Narrowed;
        var archived = showArchived ? await archivedQuery.Select(m => new { m.Id, m.FullName, m.JobTitle, m.DepartmentId, m.ArchivedAt, m.ArchiveReason }).ToListAsync(ct) : [];
        var units = await db.StaffPositionAssignments.AsNoTracking().Where(a => a.IsCurrent && ids.Contains(a.StaffMemberId))
            .Select(a => new { a.StaffMemberId, a.IsPrimary, Unit = a.Position.Unit.Name, a.Position.Title }).ToListAsync(ct);
        var unitOf = units.GroupBy(u => u.StaffMemberId).ToDictionary(g => g.Key, g => g.OrderByDescending(u => u.IsPrimary).First());
        var ended = s.Staff.Count(m => records.TryGetValue(m.Id, out var r) && r.ContractEndDate < today);

        var tiles = new List<ReportTile>
        {
            new("Active staff", N(s.Staff.Count), "Current staff records"),
            new("Inactive (archived)", showArchived ? N(archived.Count) : "—", showArchived ? "Archived staff records" : s.Reach.All ? "Not split by category or person" : "Whole-school readers only"),
            new("Contract ended", N(ended), "Active records whose contract end date has passed", ended > 0 ? "warning" : "neutral"),
            new("With an organizational position", N(unitOf.Count), $"{Pct(unitOf.Count, s.Staff.Count)} of active staff"),
        };
        var charts = new List<ReportChart>
        {
            new("By staff category", StaffCategories.All.Select(c => new ReportBar(StaffCategories.Name(c), s.Staff.Count(m => m.Category == c), $"/staff/all?category={StaffCategories.Slug(c)}")).ToList()),
            new("By department", s.Staff.GroupBy(m => m.Department ?? "No department").OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => new ReportBar(g.Key, g.Count(), g.First().DepartmentId is { } d ? $"/staff/all?department={d}" : "/staff/all?department=none")).ToList()),
            new("By organizational unit", s.Staff.GroupBy(m => unitOf.TryGetValue(m.Id, out var u) ? u.Unit : "No organizational position").OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => new ReportBar(g.Key, g.Count())).ToList(), "Primary current position (Positions & Assignments)."),
            Top("By job title", s.Staff.Select(m => string.IsNullOrWhiteSpace(m.JobTitle) ? "No job title" : m.JobTitle!.Trim()), 12),
        };
        var rows = s.Staff.OrderBy(m => m.FullName, StringComparer.OrdinalIgnoreCase).Select(m => (IReadOnlyList<object?>)
        [
            m.FullName, m.JobTitle, m.Department ?? "—", StaffCategories.Name(m.Category), unitOf.TryGetValue(m.Id, out var u) ? $"{u.Title} · {u.Unit}" : null,
            records.TryGetValue(m.Id, out var r) ? r.ContractStartDate : null, records.TryGetValue(m.Id, out var r2) ? r2.ContractEndDate : null,
            records.TryGetValue(m.Id, out var r3) && r3.EmploymentType is { } e ? (e == EmploymentType.PartTime ? "Part-time" : "Full-time") : null,
        ]).ToList();
        var tables = new List<ReportTable>
        {
            new("Active staff", ["Name", "Job title", "Department", "Category", "Organizational position", "Contract start", "Contract end", "Employment"], rows, "No staff in this scope."),
        };
        if (showArchived && archived.Count > 0)
            tables.Add(new("Inactive (archived) staff", ["Name", "Job title", "Archived", "Reason"],
                archived.OrderByDescending(a => a.ArchivedAt).Select(a => (IReadOnlyList<object?>)[a.FullName, a.JobTitle, a.ArchivedAt is { } at ? _time.LocalDate(at) : null, a.ArchiveReason]).ToList(),
                "No archived staff."));
        return new Built("Staff overview", "Who works at the school: active and archived staff by category, department, organizational unit and job title.",
            tiles, charts, tables, ["Active = current staff record (not archived). Categories and departments are those of All School Staff."]);
    }

    // ------------------------------------------------------------------ B. attendance

    private async Task<Built> AttendanceAsync(HrReportQuery q, Scope s, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var history = await attendance.HistoryAsync(new StaffAttendanceQuery { Period = "range", From = from, To = to }, ct);
        var lines = history.Lines.Where(l => s.Ids.Contains(l.StaffId)).ToList();
        HrAttendanceState State(StaffAttendanceLine l) => HrAttendance.Classify(l.Status, l.RecordedBy);
        var k = HrAttendanceCounts.Of(lines);

        var tiles = new List<ReportTile>
        {
            new("Expected staff-days", N(k.Expected), $"{history.SchoolDays} school days"),
            new("Present", N(k.Present), Pct(k.Present, k.Expected), "success"),
            new("Late arrivals", N(k.Late), Pct(k.Late, k.Expected), k.Late > 0 ? "warning" : "neutral"),
            new("Absent (recorded)", N(k.Absent), "Recorded by staff", k.Absent > 0 ? "danger" : "neutral"),
            new("Absent (automatic)", N(k.AutomaticAbsent), "Stored at the cutoff with no record", k.AutomaticAbsent > 0 ? "warning" : "neutral"),
            new("Not recorded", N(k.NotRecorded), "Never counted as absent"),
            new("Arrival rate", k.ArrivalRate is { } rate ? $"{rate:0.#}%" : "—", "(Present + Late) ÷ recorded days, the Staff Attendance rule"),
        };

        var byDay = lines.GroupBy(l => l.Date).OrderBy(g => g.Key).Select(g => (g.Key, HrAttendanceCounts.Of(g))).ToList();
        var daily = byDay.Select(d => (IReadOnlyList<object?>)[d.Key, d.Item2.Expected, d.Item2.Present, d.Item2.Late, d.Item2.Absent, d.Item2.AutomaticAbsent, d.Item2.NotRecorded, d.Item2.ArrivalRate]).ToList();
        var monthly = lines.GroupBy(l => new DateOnly(l.Date.Year, l.Date.Month, 1)).OrderBy(g => g.Key).Select(g =>
        {
            var c = HrAttendanceCounts.Of(g);
            return (IReadOnlyList<object?>)[g.Key.ToString("MMMM yyyy", Inv), g.Select(l => l.Date).Distinct().Count(), c.Expected, c.Present, c.Late, c.Absent, c.AutomaticAbsent, c.NotRecorded, c.ArrivalRate];
        }).ToList();
        var perStaff = lines.GroupBy(l => (l.StaffId, l.Name)).OrderBy(g => g.Key.Name, StringComparer.OrdinalIgnoreCase).Select(g =>
        {
            var c = HrAttendanceCounts.Of(g);
            return (IReadOnlyList<object?>)[g.Key.Name, c.Expected, c.Present, c.Late, c.Absent, c.AutomaticAbsent, c.NotRecorded, c.ArrivalRate];
        }).ToList();
        var late = lines.Where(l => State(l) == HrAttendanceState.Late).OrderByDescending(l => l.Date).ThenBy(l => l.Name)
            .Select(l => (IReadOnlyList<object?>)[l.Date, l.Name, l.ArrivalTime, l.Notes]).ToList();
        var absences = lines.Where(l => State(l) is HrAttendanceState.Absent or HrAttendanceState.AutomaticAbsent).OrderByDescending(l => l.Date).ThenBy(l => l.Name)
            .Select(l => (IReadOnlyList<object?>)[l.Date, l.Name, State(l) == HrAttendanceState.AutomaticAbsent ? "Automatic (no record by the cutoff)" : "Recorded", l.Notes]).ToList();

        var charts = new List<ReportChart>
        {
            new("Staff-days by state", [new("Present", k.Present), new("Late", k.Late), new("Absent (recorded)", k.Absent), new("Absent (automatic)", k.AutomaticAbsent), new("Not recorded", k.NotRecorded)]),
        };
        var notes = new List<string>
        {
            "Uses Staff Attendance: expected staff on school days (weekends and school holidays excluded); a missing record is Not recorded, never Absent.",
            "Early departures are not reported: Staff Attendance records the arrival only, not when staff leave.",
        };
        if (k.Expected > 0 && k.RecordedByStaff == 0)
            notes.Insert(0, "No attendance was taken by staff in this period: every stored record is an automatic absence, so these figures do not show who actually attended.");
        return new Built("Attendance", "Daily and monthly staff attendance, late arrivals, absences and trends.", tiles, charts,
        [
            new("Daily attendance", ["Date", "Expected", "Present", "Late", "Absent (recorded)", "Absent (automatic)", "Not recorded", "Arrival rate"], daily, "No school days with expected staff in this period.", [7]),
            new("Monthly attendance", ["Month", "School days", "Expected", "Present", "Late", "Absent (recorded)", "Absent (automatic)", "Not recorded", "Arrival rate"], monthly, "No data.", [8]),
            new("By staff member", ["Name", "Expected", "Present", "Late", "Absent (recorded)", "Absent (automatic)", "Not recorded", "Arrival rate"], perStaff, "No staff expected in this period.", [7]),
            new("Late arrivals", ["Date", "Name", "Arrival", "Notes"], late, "No late arrivals recorded."),
            new("Absences", ["Date", "Name", "Kind", "Notes"], absences, "No absences."),
        ], notes);
    }

    // ------------------------------------------------------------------ C. working hours

    private async Task<Built> HoursAsync(Scope s, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var ids = s.Ids.ToList();
        var hours = await db.StaffMembers.AsNoTracking().Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.FullName, m.WorkStart, m.WorkEnd, m.WorkingHoursType, m.EmploymentType, Days = m.WorkingDays.Select(d => d.Day).ToList() }).ToListAsync(ct);
        var set = hours.Where(h => h.WorkStart is not null && h.WorkEnd is not null && h.WorkEnd > h.WorkStart).ToList();
        double Planned(TimeOnly a, TimeOnly b) => (b - a).TotalHours;
        var avg = set.Count == 0 ? (double?)null : Math.Round(set.Average(h => Planned(h.WorkStart!.Value, h.WorkEnd!.Value)), 2);

        // Planned start vs actual arrival: only where both exist (an arrival time is stored for Present / Late).
        var arrivals = await db.StaffAttendance.AsNoTracking().Where(r => ids.Contains(r.StaffMemberId) && r.Date >= from && r.Date <= to && r.ArrivalTime != null)
            .Select(r => new { r.StaffMemberId, r.Date, Arrival = r.ArrivalTime!.Value }).ToListAsync(ct);
        var start = set.Where(h => h.WorkingHoursType != WorkingHoursType.Flexible).ToDictionary(h => h.Id, h => h.WorkStart!.Value);
        var compared = arrivals.Where(a => start.ContainsKey(a.StaffMemberId)).Select(a => new { a.StaffMemberId, a.Date, a.Arrival, Minutes = (int)Math.Round((a.Arrival - start[a.StaffMemberId]).TotalMinutes) }).ToList();

        var tiles = new List<ReportTile>
        {
            new("Working hours set", $"{N(set.Count)} of {N(hours.Count)}", "Staff records with a start and end time", set.Count == 0 ? "warning" : "neutral"),
            new("Average planned day", avg is { } a ? $"{a:0.##} h" : "—", "From the staff records' working hours"),
            new("Full-time / part-time", $"{hours.Count(h => h.EmploymentType == EmploymentType.FullTime)} / {hours.Count(h => h.EmploymentType == EmploymentType.PartTime)}",
                $"{hours.Count(h => h.EmploymentType is null)} not set"),
            new("Arrivals compared with planned start", N(compared.Count), "Days with both an arrival time and fixed hours"),
        };
        var rows = hours.OrderBy(h => h.FullName, StringComparer.OrdinalIgnoreCase).Select(h => (IReadOnlyList<object?>)
        [
            h.FullName, h.EmploymentType switch { EmploymentType.FullTime => "Full-time", EmploymentType.PartTime => "Part-time", _ => null },
            h.WorkingHoursType switch { WorkingHoursType.Fixed => "Fixed", WorkingHoursType.Flexible => "Flexible", _ => null }, h.WorkStart, h.WorkEnd,
            h.WorkStart is { } ws && h.WorkEnd is { } we && we > ws ? Math.Round(Planned(ws, we), 2).ToString("0.##", Inv) : null,
            h.EmploymentType == EmploymentType.PartTime ? (h.Days.Count == 0 ? null : string.Join(", ", h.Days.OrderBy(d => ((int)d - (int)SchoolWeek.FirstDay + 7) % 7).Select(d => d.ToString()[..3]))) : "School days",
        ]).ToList();
        var names = hours.ToDictionary(h => h.Id, h => h.FullName);
        var vs = compared.GroupBy(c => c.StaffMemberId).OrderBy(g => names[g.Key], StringComparer.OrdinalIgnoreCase).Select(g => (IReadOnlyList<object?>)
            [names[g.Key], g.Count(), (int)Math.Round(g.Average(c => c.Minutes)), g.Count(c => c.Minutes > 0)]).ToList();

        return new Built("Working hours", "Planned working hours from the staff records, and arrivals against the planned start.", tiles, [],
        [
            new("Planned working hours", ["Name", "Employment", "Hours", "Start", "End", "Planned hours / day", "Working days"], rows, "No staff in this scope."),
            new("Arrival vs planned start", ["Name", "Days compared", "Average minutes after start", "Days after start"], vs, "No days with both an arrival time and fixed working hours."),
        ],
        [
            "Planned hours are the Working hours on each staff record (Employment details); “—” means not entered.",
            "Positive minutes = arrived after the planned start; negative = before it.",
        ],
        "Logged working hours, daily hours worked and planned versus actual working time are not available: Staff Attendance records when staff arrive but not when they leave, so hours worked cannot be calculated without inventing a departure time.");
    }

    // ------------------------------------------------------------------ D. duties & assignments

    private async Task<Built> DutiesAsync(Scope s, DateOnly from, DateOnly to, DateOnly today, CancellationToken ct)
    {
        var ids = s.Ids.ToList();
        var duties = await db.DutyAssignments.AsNoTracking().Where(d => d.DutyDate >= from && d.DutyDate <= to)
            .Select(d => new { d.Id, d.DutyDate, d.DutyType, d.Status, d.PrimaryStaffId, d.BackupStaffId, Staff = d.StaffAssignments.Where(a => a.IsCurrent).Select(a => new { a.StaffMemberId, a.Role }).ToList() })
            .ToListAsync(ct);
        var people = duties.SelectMany(d => d.Staff.Select(a => (d.Id, a.StaffMemberId, a.Role))
                .Append((d.Id, d.PrimaryStaffId, DutyRole.Primary))
                .Concat(d.BackupStaffId is { } b ? [(d.Id, b, DutyRole.Backup)] : []))
            .DistinctBy(x => (x.Item1, x.Item2)).Where(x => s.Ids.Contains(x.Item2)).ToList();
        var inScope = duties.Where(d => people.Any(p => p.Item1 == d.Id)).ToList();

        var floors = await db.FloorStaffAssignments.AsNoTracking().Where(a => a.IsCurrent && ids.Contains(a.StaffMemberId))
            .Select(a => new { a.StaffMemberId, Floor = a.Floor.Name }).ToListAsync(ct);
        var tasks = await db.ManagementTasks.AsNoTracking().Where(t => ids.Contains(t.AssignedToId) && t.Status != ManagementTaskStatus.Cancelled)
            .Select(t => new { t.AssignedToId, t.Status, t.DueDate }).ToListAsync(ct);
        var week = SchoolWeek.StartOf(today);
        var lessons = await db.TimetableAssignments.AsNoTracking().ActiveIn(week).Where(t => t.TeacherId != null && ids.Contains(t.TeacherId.Value))
            .GroupBy(t => t.TeacherId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var unassignedQuery = db.TimetableAssignments.AsNoTracking().ActiveIn(week).Where(t => t.TeacherId == null);
        if (int.TryParse(s.Department, out var dep)) unassignedQuery = unassignedQuery.Where(t => t.DepartmentId == dep);
        var showUnassigned = s.Reach.All && !s.Narrowed && s.Department != "none";
        var unassigned = showUnassigned ? await unassignedQuery.GroupBy(t => t.Department.Name).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct) : [];

        bool Open(ManagementTaskStatus st) => st is ManagementTaskStatus.ToDo or ManagementTaskStatus.InProgress or ManagementTaskStatus.OnHold;
        var tiles = new List<ReportTile>
        {
            new("Duty assignments", N(inScope.Count), $"{people.Count} staff placements"),
            new("Covered", N(inScope.Count(d => d.Status == DutyStatus.Covered)), Pct(inScope.Count(d => d.Status == DutyStatus.Covered), inScope.Count), "success"),
            new("Not covered", N(inScope.Count(d => d.Status == DutyStatus.NotCovered)), null, inScope.Any(d => d.Status == DutyStatus.NotCovered) ? "danger" : "neutral"),
            new("Floor team posts", N(floors.Count), $"{floors.Select(f => f.StaffMemberId).Distinct().Count()} staff"),
            new("Open tasks", N(tasks.Count(t => Open(t.Status))), $"{tasks.Count(t => Open(t.Status) && t.DueDate < today)} overdue"),
            new("Unassigned lessons this week", showUnassigned ? N(unassigned.Sum(u => u.N)) : "—", "Timetable lessons without a teacher (not missed lessons)", unassigned.Sum(u => u.N) > 0 ? "warning" : "neutral"),
        };
        var charts = new List<ReportChart>
        {
            new("Duty completion status", Enum.GetValues<DutyStatus>().Select(st => new ReportBar(WorkPlanService.DutyStatusName(st), inScope.Count(d => d.Status == st))).ToList()),
            new("Duties by type", inScope.GroupBy(d => d.DutyType).OrderBy(g => g.Key).Select(g => new ReportBar(DutyComponents.Main(g.Key).Name, g.Count())).ToList()),
            new("Floor team posts by floor", floors.GroupBy(f => f.Floor).OrderBy(g => g.Key).Select(g => new ReportBar(g.Key, g.Count(), "/floor-management")).ToList()),
        };
        if (unassigned.Count > 0) charts.Add(new("Unassigned lessons by department (this week)", unassigned.OrderByDescending(u => u.N).Select(u => new ReportBar(u.Key, u.N, "/timetables")).ToList()));

        var names = s.Staff.ToDictionary(m => m.Id, m => m.FullName);
        var distribution = s.Staff.Select(m => new
        {
            m.FullName,
            Primary = people.Count(p => p.Item2 == m.Id && p.Item3 == DutyRole.Primary),
            Backup = people.Count(p => p.Item2 == m.Id && p.Item3 == DutyRole.Backup),
            Floor = floors.Count(f => f.StaffMemberId == m.Id),
            OpenTasks = tasks.Count(t => t.AssignedToId == m.Id && Open(t.Status)),
            Lessons = lessons.GetValueOrDefault(m.Id),
        }).Where(x => x.Primary + x.Backup + x.Floor + x.OpenTasks + x.Lessons > 0)
          .OrderByDescending(x => x.Primary + x.Backup + x.Floor + x.OpenTasks).ThenBy(x => x.FullName)
          .Select(x => (IReadOnlyList<object?>)[x.FullName, x.Primary, x.Backup, x.Floor, x.OpenTasks, x.Lessons]).ToList();
        var list = inScope.OrderByDescending(d => d.DutyDate).SelectMany(d => people.Where(p => p.Item1 == d.Id).Select(p => (IReadOnlyList<object?>)
            [d.DutyDate, DutyComponents.Main(d.DutyType).Name, names.GetValueOrDefault(p.Item2), p.Item3 == DutyRole.Backup ? "Backup" : "Primary", WorkPlanService.DutyStatusName(d.Status)])).ToList();

        return new Built("Duties & assignments", "Duty assignments and their completion, floor posts, tasks and lessons without a teacher.", tiles, charts,
        [
            new("Assignment distribution", ["Name", "Duties (primary)", "Duties (backup)", "Floor posts", "Open tasks", "Lessons this week"], distribution, "No assignments in this scope."),
            new("Staff duty assignments", ["Date", "Duty", "Staff member", "Role", "Status"], list, "No duty assignments in this period."),
        ],
        [
            "Duty status is the operational status set in Duties (Pending, In progress, Covered, Not covered).",
            "Floor posts are current floor-team assignments; lessons this week come from the timetable.",
        ]);
    }

    // ------------------------------------------------------------------ E. workload

    private async Task<Built> WorkloadAsync(Scope s, DateOnly today, CancellationToken ct)
    {
        var week = SchoolWeek.StartOf(today);
        var max = await workload.MaxAsync(ct);
        var teachers = (await workload.OverviewAsync(week, new WorkloadOverviewQuery(), ct)).Where(t => s.Ids.Contains(t.TeacherId)).ToList();
        var tiles = new List<ReportTile>
        {
            new("Teachers", N(teachers.Count), SchoolWeek.Label(week)),
            new("Weekly limit", $"{max} periods", "Workload settings"),
            new("Average", teachers.Count == 0 ? "—" : $"{teachers.Average(t => t.Total):0.#}", "Periods per teacher"),
            new("Over the limit", N(teachers.Count(t => t.Status == WorkloadStatus.OverLimit)), null, teachers.Any(t => t.Status == WorkloadStatus.OverLimit) ? "danger" : "neutral"),
            new("At the limit", N(teachers.Count(t => t.Status == WorkloadStatus.Full)), null, teachers.Any(t => t.Status == WorkloadStatus.Full) ? "warning" : "neutral"),
            new("Near the limit", N(teachers.Count(t => t.Status == WorkloadStatus.NearCapacity))),
        };
        var charts = new List<ReportChart>
        {
            new("Workload status", [new("Available", teachers.Count(t => t.Status == WorkloadStatus.Available)), new("Near the limit", teachers.Count(t => t.Status == WorkloadStatus.NearCapacity)),
                new("At the limit", teachers.Count(t => t.Status == WorkloadStatus.Full)), new("Over the limit", teachers.Count(t => t.Status == WorkloadStatus.OverLimit))]),
            new("Periods by department", teachers.GroupBy(t => t.DepartmentName ?? "No department").OrderByDescending(g => g.Sum(t => t.Total))
                .Select(g => new ReportBar(g.Key, g.Sum(t => t.Total))).ToList()),
        };
        var byDept = teachers.GroupBy(t => t.DepartmentName ?? "No department").OrderBy(g => g.Key).Select(g => (IReadOnlyList<object?>)
            [g.Key, g.Count(), g.Sum(t => t.Total), Math.Round(g.Average(t => t.Total), 1).ToString("0.#", Inv), g.Count(t => t.Status is WorkloadStatus.Full or WorkloadStatus.OverLimit)]).ToList();
        var rows = teachers.OrderByDescending(t => t.Total).ThenBy(t => t.TeacherName).Select(t => (IReadOnlyList<object?>)
            [t.TeacherName, t.DepartmentName, t.Breakdown.Class, t.Breakdown.Substitution, t.Breakdown.Duty, t.Breakdown.Office, t.Total, t.Max, WorkloadRules.Label(t.Status)]).ToList();
        var exceptions = teachers.Where(t => t.Status is WorkloadStatus.Full or WorkloadStatus.OverLimit).OrderByDescending(t => t.Total)
            .Select(t => (IReadOnlyList<object?>)[t.TeacherName, t.DepartmentName, t.Total, t.Max, t.Total - t.Max]).ToList();
        var notes = new List<string> { "From Workload: this school week's periods and the configured weekly limit; statuses use the Workload rules." };
        if (teachers.Count > 0 && teachers.All(t => t.Total == 0)) notes.Insert(0, "No periods are recorded for this week: every teacher shows 0.");
        return new Built("Workload", "This week's teaching workload by teacher and department, against the configured limit.", tiles, charts,
        [
            new("Workload by department", ["Department", "Teachers", "Periods", "Average", "At or over the limit"], byDept, "No teachers in this scope."),
            new("Workload by teacher", ["Teacher", "Department", "Class", "Substitution", "Duty", "Office", "Total", "Limit", "Status"], rows, "No teachers in this scope."),
            new("Limit exceptions", ["Teacher", "Department", "Periods", "Limit", "Over by"], exceptions, "No teacher is at or over the limit."),
        ], notes);
    }

    // ------------------------------------------------------------------ F. documents

    private async Task<Built> DocumentsAsync(HrReportQuery q, Scope s, DateOnly today, CancellationToken ct)
    {
        var window = q.Window is 30 or 60 or 90 ? q.Window.Value : StaffDocumentRules.ExpiringWithinDays;
        q.Window = window;
        var ids = s.Ids.ToList();
        var docs = await db.StaffDocuments.AsNoTracking().Where(d => d.ReplacedById == null && d.RemovedAt == null && ids.Contains(d.StaffMemberId))
            .Select(d => new { d.StaffMemberId, d.StaffDocumentTypeId, Type = d.Type.Name, d.Status, d.ExpiryDate, d.Title }).ToListAsync(ct);
        var types = await db.StaffDocumentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.SortOrder).ToListAsync(ct);
        var required = types.Where(t => t.IsRequired).ToList();
        var names = s.Staff.ToDictionary(m => m.Id, m => m.FullName);

        var perStaff = s.Staff.Select(m =>
        {
            var mine = docs.Where(d => d.StaffMemberId == m.Id).ToList();
            var missing = required.Where(t => StaffDocumentRules.AppliesTo(t.Audience, m.Category) && !mine.Any(d => d.StaffDocumentTypeId == t.Id && d.Status != StaffDocumentStatus.Rejected)).Select(t => t.Name).ToList();
            return new { m.Id, m.FullName, m.Department, Docs = mine, Missing = missing };
        }).ToList();
        int Exp(DocumentExpiry e) => docs.Count(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today, window) == e);

        var tiles = new List<ReportTile>
        {
            new("Current documents", N(docs.Count), $"{perStaff.Count(p => p.Docs.Count > 0)} of {perStaff.Count} staff have at least one"),
            new("Verified", N(docs.Count(d => d.Status == StaffDocumentStatus.Verified)), Pct(docs.Count(d => d.Status == StaffDocumentStatus.Verified), docs.Count), "success"),
            new("Awaiting verification", N(docs.Count(d => d.Status == StaffDocumentStatus.Pending)), null, docs.Any(d => d.Status == StaffDocumentStatus.Pending) ? "warning" : "neutral"),
            new("Staff missing required", required.Count == 0 ? "—" : N(perStaff.Count(p => p.Missing.Count > 0)),
                required.Count == 0 ? "No category is marked required yet" : $"{required.Count} required categories", perStaff.Any(p => p.Missing.Count > 0) ? "danger" : "neutral"),
            new($"Expiring within {window} days", N(Exp(DocumentExpiry.Expiring)), null, Exp(DocumentExpiry.Expiring) > 0 ? "warning" : "neutral"),
            new("Expired", N(Exp(DocumentExpiry.Expired)), null, Exp(DocumentExpiry.Expired) > 0 ? "danger" : "neutral"),
        };
        var availability = types.Select(t =>
        {
            var applicable = s.Staff.Where(m => StaffDocumentRules.AppliesTo(t.Audience, m.Category)).Select(m => m.Id).ToHashSet();
            var have = docs.Where(d => d.StaffDocumentTypeId == t.Id && applicable.Contains(d.StaffMemberId)).ToList();
            var holders = have.Where(d => d.Status != StaffDocumentStatus.Rejected).Select(d => d.StaffMemberId).Distinct().Count();
            return (IReadOnlyList<object?>)[t.Name, t.IsRequired ? "Required" : "Optional", applicable.Count, holders, have.Count(d => d.Status == StaffDocumentStatus.Verified),
                have.Count(d => d.Status == StaffDocumentStatus.Pending), applicable.Count - holders, applicable.Count == 0 ? null : Math.Round(holders * 100.0 / applicable.Count, 1)];
        }).ToList();
        var byStaff = perStaff.OrderBy(p => p.FullName, StringComparer.OrdinalIgnoreCase).Select(p => (IReadOnlyList<object?>)
        [
            p.FullName, p.Department ?? "—", p.Docs.Count, p.Docs.Count(d => d.Status == StaffDocumentStatus.Verified), p.Docs.Count(d => d.Status == StaffDocumentStatus.Pending),
            p.Docs.Count(d => d.Status == StaffDocumentStatus.Rejected), p.Missing.Count == 0 ? null : string.Join(", ", p.Missing),
            p.Docs.Count(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today, window) == DocumentExpiry.Expired),
        ]).ToList();
        var expiring = docs.Where(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today, window) is DocumentExpiry.Expiring or DocumentExpiry.Expired).OrderBy(d => d.ExpiryDate)
            .Select(d => (IReadOnlyList<object?>)[names.GetValueOrDefault(d.StaffMemberId), d.Type, d.ExpiryDate, d.ExpiryDate!.Value.DayNumber - today.DayNumber]).ToList();
        var byDept = perStaff.GroupBy(p => p.Department ?? "No department").OrderBy(g => g.Key).Select(g => (IReadOnlyList<object?>)
            [g.Key, g.Count(), g.Sum(p => p.Docs.Count), g.Sum(p => p.Docs.Count(d => d.Status == StaffDocumentStatus.Verified)), g.Count(p => p.Missing.Count > 0)]).ToList();

        return new Built("Documents", "Employee document availability, verification, missing required documents and expiry.", tiles,
        [
            new("Documents by status", [new("Verified", docs.Count(d => d.Status == StaffDocumentStatus.Verified)), new("Awaiting verification", docs.Count(d => d.Status == StaffDocumentStatus.Pending)),
                new("Rejected", docs.Count(d => d.Status == StaffDocumentStatus.Rejected))]),
        ],
        [
            new("Availability by category", ["Category", "Requirement", "Staff it applies to", "Staff with it", "Verified", "Awaiting verification", "Staff without it", "Coverage"], availability, "No active categories.", [7]),
            new("By department", ["Department", "Staff", "Documents", "Verified", "Staff missing required"], byDept, "No staff in this scope."),
            new("By staff member", ["Name", "Department", "Documents", "Verified", "Awaiting", "Rejected", "Missing required", "Expired"], byStaff, "No staff in this scope."),
            new("Expired and expiring documents", ["Staff member", "Category", "Expires", "Days left"], expiring, $"No document expires within {window} days."),
        ],
        [
            "Required = categories the school marked required (HR → Documents → Categories). A rejected document does not count as provided.",
            "Expiry is reported only for documents with an expiry date.",
        ]);
    }

    // ------------------------------------------------------------------ G. requests

    private async Task<Built> RequestsAsync(HrReportQuery q, Scope s, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var ids = s.Ids.ToList();
        var start = _time.StartOfDayUtc(from);
        var end = _time.StartOfDayUtc(to.AddDays(1));
        var all = await db.HrRequests.AsNoTracking().Where(r => ids.Contains(r.StaffMemberId) && r.SubmittedAt >= start && r.SubmittedAt < end)
            .Select(r => new { r.Id, r.StaffMemberId, Name = r.StaffMember.FullName, r.Type, r.Subject, r.Status, r.SubmittedAt, r.DecidedAt, r.DecidedBy }).ToListAsync(ct);
        var status = Enum.TryParse<HrRequestStatus>(q.Status, true, out var st) && Enum.IsDefined(st) ? st : (HrRequestStatus?)null;
        q.Status = status?.ToString();
        var requests = status is { } f ? all.Where(r => r.Status == f).ToList() : all;
        var decided = all.Where(r => r.DecidedAt is not null && r.Status is HrRequestStatus.Approved or HrRequestStatus.Rejected).ToList();
        var avgDays = decided.Count == 0 ? (double?)null : Math.Round(decided.Average(r => (r.DecidedAt!.Value - r.SubmittedAt).TotalDays), 1);

        var tiles = new List<ReportTile>
        {
            new("Total requests", N(all.Count), "Submitted in the period"),
            new("Pending", N(all.Count(r => r.Status == HrRequestStatus.Submitted)), "Awaiting a decision", all.Any(r => r.Status == HrRequestStatus.Submitted) ? "info" : "neutral"),
            new("Returned", N(all.Count(r => r.Status == HrRequestStatus.Returned)), "Waiting for the requester"),
            new("Approved", N(all.Count(r => r.Status == HrRequestStatus.Approved)), null, "success"),
            new("Rejected", N(all.Count(r => r.Status == HrRequestStatus.Rejected)), null, all.Any(r => r.Status == HrRequestStatus.Rejected) ? "danger" : "neutral"),
            new("Average processing time", avgDays is { } a ? $"{a:0.#} days" : "—", decided.Count == 0 ? "No decided requests" : $"Submission to decision, {decided.Count} decided"),
        };
        var charts = new List<ReportChart>
        {
            new("Requests by type", Enum.GetValues<HrRequestType>().Select(t => new ReportBar(HrRequestRules.TypeName(t), all.Count(r => r.Type == t), $"/hr/requests?status=all&type={t}")).ToList()),
            new("Requests by status", Enum.GetValues<HrRequestStatus>().Select(x => new ReportBar(HrRequestRules.StatusName(x), all.Count(r => r.Status == x))).ToList()),
        };
        var byType = Enum.GetValues<HrRequestType>().Select(t =>
        {
            var of = all.Where(r => r.Type == t).ToList();
            var dec = decided.Where(r => r.Type == t).ToList();
            return (IReadOnlyList<object?>)[HrRequestRules.TypeName(t), of.Count, of.Count(r => r.Status == HrRequestStatus.Submitted), of.Count(r => r.Status == HrRequestStatus.Approved),
                of.Count(r => r.Status == HrRequestStatus.Rejected), dec.Count == 0 ? null : Math.Round(dec.Average(r => (r.DecidedAt!.Value - r.SubmittedAt).TotalDays), 1).ToString("0.#", Inv)];
        }).ToList();
        var list = requests.OrderByDescending(r => r.SubmittedAt).Select(r => (IReadOnlyList<object?>)
            [$"#{r.Id}", _time.LocalDate(r.SubmittedAt), r.Name, HrRequestRules.TypeName(r.Type), r.Subject, HrRequestRules.StatusName(r.Status),
             r.DecidedAt is { } d ? _time.LocalDate(d) : null, r.DecidedBy]).ToList();
        return new Built("Requests", "Staff requests by type and status, and how long decisions take.", tiles, charts,
        [
            new("By type", ["Type", "Total", "Pending", "Approved", "Rejected", "Average days to decide"], byType, "No requests."),
            new("Requests", ["No.", "Submitted", "Staff member", "Type", "Subject", "Status", "Decided", "Decided by"], list, "No requests in this period."),
        ],
        ["Processing time = from first submission to the decision (approved or rejected); time spent returned for clarification is included."]);
    }

    // ------------------------------------------------------------------ helpers

    private static ReportChart Top(string title, IEnumerable<string> values, int take)
    {
        var groups = values.GroupBy(v => v, StringComparer.OrdinalIgnoreCase).Select(g => (Label: g.First(), N: g.Count())).OrderByDescending(g => g.N).ThenBy(g => g.Label).ToList();
        var bars = groups.Take(take).Select(g => new ReportBar(g.Label, g.N)).ToList();
        if (groups.Count > take) bars.Add(new($"{groups.Count - take} other titles", groups.Skip(take).Sum(g => g.N)));
        return new ReportChart(title, bars);
    }

    private static string N(int n) => n.ToString("N0", Inv);
    private static string? Pct(int part, int whole) => whole == 0 ? null : $"{Math.Round(part * 100.0 / whole):0}%";
}
