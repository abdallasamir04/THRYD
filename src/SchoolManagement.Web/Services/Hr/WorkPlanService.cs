using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Services.Hr;

public enum WorkItemKind { Lesson = 1, Duty = 2, Floor = 3, Task = 4 }

/// <summary>One planned responsibility, read from the module that owns it (and changed only there: <see cref="Href"/>).</summary>
public sealed record WorkItem(WorkItemKind Kind, string Title, string? Detail, TimeOnly? Start, TimeOnly? End, string? Status, string Tone, string? Href)
{
    public string Time => Start is { } s ? End is { } e ? Common.TimeText.Range(s, e) : Common.TimeText.Of(s) : "";
}

/// <summary>Working hours and days from the staff record (Employment details). Null values were never entered.</summary>
public sealed record WorkHours(TimeOnly? Start, TimeOnly? End, WorkingHoursType? Type, EmploymentType? Employment, IReadOnlyList<DayOfWeek> Days)
{
    public bool HasHours => Start is not null && End is not null;
    public string Label => HasHours ? $"{Common.TimeText.Range(Start, End, "")}{(Type == WorkingHoursType.Flexible ? " (flexible)" : "")}" : "Hours not set";

    /// <summary>Expected to work on the date: full-time on every school day; part-time on their working days. Null when not known.</summary>
    public bool? WorksOn(DateOnly date, bool schoolDay) => !schoolDay ? false
        : Employment == EmploymentType.PartTime ? Days.Count == 0 ? null : Days.Contains(date.DayOfWeek)
        : true;
}

/// <summary>What actually happened (Staff Attendance): kept apart from the plan, never derived from it.</summary>
public sealed record WorkActual(HrAttendanceState State, TimeOnly? Arrival);

public sealed record WorkPlanRow(int StaffId, string Name, string? JobTitle, string? Department, StaffCategory Category, DateOnly Date, WorkHours Hours,
    bool? Works, IReadOnlyList<WorkItem> Items, WorkActual Actual, IReadOnlyList<string> Conflicts)
{
    public int Count(WorkItemKind kind) => Items.Count(i => i.Kind == kind);
    public bool HasPlan => Items.Count > 0;

    /// <summary>The planned span of the day's timed items.</summary>
    public string? Span => Items.Where(i => i.Start is not null).Select(i => i.Start!.Value).DefaultIfEmpty().Min() is var s && s != default
        ? Common.TimeText.Range(s, Items.Where(i => i.End is not null).Select(i => i.End!.Value).DefaultIfEmpty(s).Max()) : null;
}

public sealed class WorkPlanQuery
{
    public DateOnly? Date { get; set; }
    public string? Department { get; set; }
    public string? Category { get; set; }
    public string? Search { get; set; }
    /// <summary>all, planned (has items), unplanned, conflicts.</summary>
    public string? Show { get; set; }

    public static readonly string[] Shows = ["planned", "unplanned", "conflicts"];
}

public sealed record WorkPlanTotals(int Staff, int Planned, int Lessons, int UnassignedLessons, int Duties, int Floor, int Tasks, int Conflicts, int HoursSet, int Recorded);

public sealed record WorkPlanDay(WorkPlanQuery Query, DateOnly Date, DateOnly Today, bool IsSchoolDay, string? Holiday, IReadOnlyList<WorkPlanRow> Rows,
    WorkPlanTotals Totals, IReadOnlyList<(int Id, string Name)> Departments);

public sealed record WorkPlanWeekDay(DateOnly Date, bool IsSchoolDay, string? Holiday, WorkPlanRow Row);

public sealed record WorkPlanWeek(int StaffId, string Name, string? JobTitle, string? Department, DateOnly WeekStart, DateOnly Today, WorkHours Hours,
    IReadOnlyList<WorkPlanWeekDay> Days, WorkloadSummary? Workload);

public interface IWorkPlanService
{
    Task<WorkPlanDay?> DayAsync(WorkPlanQuery query, CancellationToken ct = default);
    Task<WorkPlanWeek?> WeekAsync(int staffId, DateOnly week, CancellationToken ct = default);
}

/// <summary>
/// Work plans: what each staff member is planned to do on a day — working hours (staff record), lessons (Timetable),
/// duties (Duties), floor posts (Floor Management) and tasks (Tasks) — beside what actually happened (Staff Attendance).
/// Nothing is stored here: every item is read from its own module and changed there, workload comes from Workload, and a
/// plan never marks attendance.
/// </summary>
public sealed class WorkPlanService(SchoolDbContext db, IHrAccess access, IStaffDirectoryService directory, IWorkloadService workload,
    ISchoolTimeService? time = null) : IWorkPlanService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    public async Task<WorkPlanDay?> DayAsync(WorkPlanQuery q, CancellationToken ct = default)
    {
        if (!await access.HasAsync(HrPermission.WorkPlansView, ct)) return null;
        var reach = await access.ReachAsync(HrPermission.WorkPlansView, ct);
        var today = _time.Today;
        var date = q.Date ?? today;
        if (Math.Abs(date.DayNumber - today.DayNumber) > 400) date = today;
        q.Date = date;

        var dir = await directory.LoadAsync(new StaffDirectoryQuery(), ct);
        var staff = dir.All.Where(s => reach.Covers(s.Id)).ToList();
        if (StaffCategories.Parse(q.Category) is { } cat) staff = staff.Where(s => s.Category == cat).ToList(); else q.Category = null;
        if (q.Department == "none") staff = staff.Where(s => s.DepartmentId is null).ToList();
        else if (int.TryParse(q.Department, out var dep) && dir.Departments.Any(d => d.Id == dep)) staff = staff.Where(s => s.DepartmentId == dep).ToList();
        else q.Department = null;
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var key = TextNormalizer.NameKey(q.Search);
            staff = staff.Where(s => TextNormalizer.NameKey(s.FullName).Contains(key) || (s.JobTitle ?? "").Contains(q.Search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var days = await SchoolDays.LoadAsync(db, ct);
        var school = days.IsSchoolDay(date);
        var rows = await RowsAsync(staff.Select(s => (s.Id, s.FullName, s.JobTitle, s.Department, s.Category)).ToList(), [date], days, ct);
        var all = rows.Values.ToList();

        // Lessons on the day with no teacher (Timetable): a gap in the plan, not a missed lesson.
        var week = SchoolWeek.StartOf(date);
        var unassignedQuery = db.TimetableAssignments.AsNoTracking().ActiveIn(week).Where(t => t.TeacherId == null && t.Day == date.DayOfWeek);
        if (int.TryParse(q.Department, out var depId)) unassignedQuery = unassignedQuery.Where(t => t.DepartmentId == depId);
        var unassigned = school && q.Category is null or "academic" && string.IsNullOrWhiteSpace(q.Search) && q.Department != "none"
            ? await unassignedQuery.CountAsync(ct) : 0;

        var totals = new WorkPlanTotals(all.Count, all.Count(r => r.HasPlan), all.Sum(r => r.Count(WorkItemKind.Lesson)), unassigned,
            all.Sum(r => r.Count(WorkItemKind.Duty)), all.Count(r => r.Count(WorkItemKind.Floor) > 0), all.Sum(r => r.Count(WorkItemKind.Task)),
            all.Count(r => r.Conflicts.Count > 0), all.Count(r => r.Hours.HasHours), all.Count(r => r.Actual.State != HrAttendanceState.NotRecorded));

        q.Show = WorkPlanQuery.Shows.Contains(q.Show) ? q.Show : null;
        IEnumerable<WorkPlanRow> shown = q.Show switch
        {
            "planned" => all.Where(r => r.HasPlan),
            "unplanned" => all.Where(r => !r.HasPlan),
            "conflicts" => all.Where(r => r.Conflicts.Count > 0),
            _ => all,
        };
        return new WorkPlanDay(q, date, today, school, days.HolidayOn(date)?.Name,
            shown.OrderByDescending(r => r.Conflicts.Count > 0).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList(), totals, dir.Departments);
    }

    public async Task<WorkPlanWeek?> WeekAsync(int staffId, DateOnly week, CancellationToken ct = default)
    {
        if (!(await access.ReachAsync(HrPermission.WorkPlansView, ct)).Covers(staffId)) return null;
        var person = await db.StaffMembers.AsNoTracking().Where(s => s.Id == staffId)
            .Select(s => new { s.Id, s.FullName, s.JobTitle, Department = s.Department != null ? s.Department.Name : null, IsManagement = s is ManagementMember, IsTeacher = s is Teacher })
            .FirstOrDefaultAsync(ct);
        if (person is null) return null;
        week = SchoolWeek.StartOf(week);
        var category = (await directory.LoadAsync(new StaffDirectoryQuery(), ct)).All.FirstOrDefault(s => s.Id == staffId)?.Category
                       ?? StaffCategories.Of(person.IsManagement, person.JobTitle);
        var dates = Enumerable.Range(0, SchoolWeek.SchoolDays).Select(i => week.AddDays(i)).ToList();
        var days = await SchoolDays.LoadAsync(db, ct);
        var rows = await RowsAsync([(person.Id, person.FullName, person.JobTitle, person.Department, category)], dates, days, ct);
        var list = dates.Select(d => new WorkPlanWeekDay(d, days.IsSchoolDay(d), days.HolidayOn(d)?.Name, rows[(person.Id, d)])).ToList();
        return new WorkPlanWeek(person.Id, person.FullName, person.JobTitle, person.Department, week, _time.Today, list[0].Row.Hours, list,
            person.IsTeacher ? await workload.SummaryAsync(person.Id, week, ct) : null);
    }

    // ------------------------------------------------------------------ composition

    private async Task<Dictionary<(int, DateOnly), WorkPlanRow>> RowsAsync(IReadOnlyList<(int Id, string Name, string? JobTitle, string? Department, StaffCategory Category)> staff,
        IReadOnlyList<DateOnly> dates, SchoolDays days, CancellationToken ct)
    {
        var result = new Dictionary<(int, DateOnly), WorkPlanRow>();
        if (staff.Count == 0) return result;
        var ids = staff.Select(s => s.Id).ToList();
        var first = dates.Min();
        var last = dates.Max();

        var hours = await db.StaffMembers.AsNoTracking().Where(s => ids.Contains(s.Id))
            .Select(s => new { s.Id, s.WorkStart, s.WorkEnd, s.WorkingHoursType, s.EmploymentType, Days = s.WorkingDays.Select(d => d.Day).ToList() })
            .ToDictionaryAsync(s => s.Id, ct);

        // Lessons: the timetable of each date's school week.
        var lessons = new List<(int Teacher, DateOnly Date, WorkItem Item)>();
        foreach (var byWeek in dates.GroupBy(SchoolWeek.StartOf))
        {
            var weekDays = byWeek.Select(d => d.DayOfWeek).ToList();
            var rows = await db.TimetableAssignments.AsNoTracking().ActiveIn(byWeek.Key)
                .Where(t => t.TeacherId != null && ids.Contains(t.TeacherId.Value) && weekDays.Contains(t.Day))
                .Select(t => new { Teacher = t.TeacherId!.Value, t.Day, t.TimeSlot.Number, t.TimeSlot.Name, t.TimeSlot.StartTime, t.TimeSlot.EndTime, Class = t.SchoolClass.Name, t.Subject })
                .ToListAsync(ct);
            foreach (var l in rows)
            {
                var date = byWeek.First(d => d.DayOfWeek == l.Day);
                lessons.Add((l.Teacher, date, new WorkItem(WorkItemKind.Lesson, $"{l.Subject} · {l.Class}", l.Name ?? $"Period {l.Number}", l.StartTime, l.EndTime,
                    null, "neutral", $"/timetable/teachers/{l.Teacher}?week={SchoolWeek.Iso(byWeek.Key)}")));
            }
        }

        // Duties: the primary / backup of the duty, and the duty's staff list.
        var duties = await db.DutyAssignments.AsNoTracking()
            .Where(d => d.DutyDate >= first && d.DutyDate <= last
                && (ids.Contains(d.PrimaryStaffId) || (d.BackupStaffId != null && ids.Contains(d.BackupStaffId.Value)) || d.StaffAssignments.Any(s => s.IsCurrent && ids.Contains(s.StaffMemberId))))
            .Select(d => new
            {
                d.Id, d.DutyDate, d.DutyType, d.Description, d.StartTime, d.EndTime, d.Location, d.Status, d.PrimaryStaffId, d.BackupStaffId,
                Staff = d.StaffAssignments.Where(s => s.IsCurrent).Select(s => new { s.StaffMemberId, s.Role }).ToList(),
            }).ToListAsync(ct);
        var dutyItems = new List<(int Staff, DateOnly Date, WorkItem Item)>();
        foreach (var d in duties)
        {
            var who = new Dictionary<int, DutyRole>();
            foreach (var s in d.Staff) who.TryAdd(s.StaffMemberId, s.Role);
            who.TryAdd(d.PrimaryStaffId, DutyRole.Primary);
            if (d.BackupStaffId is { } b) who.TryAdd(b, DutyRole.Backup);
            foreach (var (staffId, role) in who.Where(w => ids.Contains(w.Key)))
                dutyItems.Add((staffId, d.DutyDate, new WorkItem(WorkItemKind.Duty, d.Description, $"{(role == DutyRole.Backup ? "Backup" : "Primary")}{(d.Location is null ? "" : " · " + d.Location)}",
                    d.StartTime, d.EndTime, DutyStatusName(d.Status), DutyStatusTone(d.Status), DutiesPages.Board(DutyComponents.TypeSlug(d.DutyType), SchoolWeek.Iso(d.DutyDate)))));
        }

        // Floor posts (standing assignments of the floor teams).
        var floors = await db.FloorStaffAssignments.AsNoTracking()
            .Where(a => a.IsCurrent && ids.Contains(a.StaffMemberId) && a.StartDate <= last && (a.EndDate == null || a.EndDate >= first))
            .Select(a => new { a.StaffMemberId, Floor = a.Floor.Name, a.Role, a.Coverage, a.StartDate, a.EndDate }).ToListAsync(ct);

        // Tasks due on the date (Tasks), except cancelled ones.
        var tasks = await db.ManagementTasks.AsNoTracking()
            .Where(t => ids.Contains(t.AssignedToId) && t.DueDate != null && t.DueDate >= first && t.DueDate <= last && t.Status != ManagementTaskStatus.Cancelled)
            .Select(t => new { t.Id, t.AssignedToId, DueDate = t.DueDate!.Value, t.DueTime, t.Title, t.Status }).ToListAsync(ct);

        var attendance = await db.StaffAttendance.AsNoTracking()
            .Where(r => ids.Contains(r.StaffMemberId) && r.Date >= first && r.Date <= last)
            .Select(r => new { r.StaffMemberId, r.Date, r.Status, r.ArrivalTime, By = r.UpdatedBy ?? r.RecordedBy }).ToListAsync(ct);

        foreach (var s in staff)
        {
            var h = hours.TryGetValue(s.Id, out var hh)
                ? new WorkHours(hh.WorkStart, hh.WorkEnd, hh.WorkingHoursType, hh.EmploymentType, hh.Days)
                : new WorkHours(null, null, null, null, []);
            foreach (var date in dates)
            {
                var school = days.IsSchoolDay(date);
                var items = new List<WorkItem>();
                items.AddRange(lessons.Where(l => l.Teacher == s.Id && l.Date == date).Select(l => l.Item));
                items.AddRange(dutyItems.Where(d => d.Staff == s.Id && d.Date == date).Select(d => d.Item));
                if (school)
                    items.AddRange(floors.Where(f => f.StaffMemberId == s.Id && f.StartDate <= date && (f.EndDate == null || f.EndDate >= date))
                        .Select(f => new WorkItem(WorkItemKind.Floor, $"Floor team · {f.Floor}", FloorRoleName(f.Role) + (f.Coverage is null ? "" : " · " + f.Coverage),
                            null, null, null, "neutral", "/floor-management")));
                items.AddRange(tasks.Where(t => t.AssignedToId == s.Id && t.DueDate == date)
                    .Select(t => new WorkItem(WorkItemKind.Task, t.Title, "Task due", t.DueTime, null, TaskStatusName(t.Status),
                        t.Status == ManagementTaskStatus.Completed ? "success" : "neutral", $"/management/tasks/{t.Id}")));
                items = items.OrderBy(i => i.Start ?? TimeOnly.MaxValue).ThenBy(i => i.Kind).ToList();

                var rec = attendance.FirstOrDefault(a => a.StaffMemberId == s.Id && a.Date == date);
                var actual = new WorkActual(HrAttendance.Classify(rec?.Status, rec?.By), rec?.ArrivalTime);
                var works = h.WorksOn(date, school);
                result[(s.Id, date)] = new WorkPlanRow(s.Id, s.Name, s.JobTitle, s.Department, s.Category, date, h, works, items, actual, Conflicts(items, h, works));
            }
        }
        return result;
    }

    /// <summary>Plan problems worth a look: overlapping timed items, items outside working hours, items on a day off.</summary>
    private static List<string> Conflicts(IReadOnlyList<WorkItem> items, WorkHours hours, bool? works)
    {
        var list = new List<string>();
        var timed = items.Where(i => i.Start is not null && i.End is not null && i.Kind is WorkItemKind.Lesson or WorkItemKind.Duty).ToList();
        for (var i = 0; i < timed.Count; i++)
            for (var j = i + 1; j < timed.Count; j++)
                if (timed[i].Start < timed[j].End && timed[j].Start < timed[i].End)
                    list.Add($"{timed[i].Title} ({timed[i].Time}) overlaps {timed[j].Title} ({timed[j].Time})");
        if (hours.HasHours && hours.Type != WorkingHoursType.Flexible)
            foreach (var item in timed.Where(i => i.Start < hours.Start || i.End > hours.End))
                list.Add($"{item.Title} ({item.Time}) is outside working hours {hours.Label}");
        if (works == false && items.Any(i => i.Kind != WorkItemKind.Floor))
            list.Add("Assignments on a day the staff member does not work");
        return list;
    }

    public static string DutyStatusName(DutyStatus s) => s switch
    {
        DutyStatus.Pending => "Pending",
        DutyStatus.InProgress => "In progress",
        DutyStatus.Covered => "Covered",
        DutyStatus.NotCovered => "Not covered",
        _ => s.ToString(),
    };

    private static string DutyStatusTone(DutyStatus s) => s switch
    {
        DutyStatus.Covered => "success",
        DutyStatus.NotCovered => "danger",
        DutyStatus.InProgress => "info",
        _ => "neutral",
    };

    private static string TaskStatusName(ManagementTaskStatus s) => s switch
    {
        ManagementTaskStatus.ToDo => "To do",
        ManagementTaskStatus.InProgress => "In progress",
        ManagementTaskStatus.Completed => "Completed",
        ManagementTaskStatus.OnHold => "On hold",
        _ => s.ToString(),
    };

    private static string FloorRoleName(FloorRole r) => r switch
    {
        FloorRole.StageCoordinator => "Stage coordinator",
        FloorRole.FloorSupervisor => "Floor supervisor",
        FloorRole.Matron => "Matron",
        FloorRole.FloatingMatron => "Floating matron",
        FloorRole.SocialWorker => "Social worker",
        _ => r.ToString(),
    };
}
