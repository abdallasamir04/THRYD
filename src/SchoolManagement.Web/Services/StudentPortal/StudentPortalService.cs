using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentPortal;

// ---------------------------------------------------------------------- portal DTOs (never an entity or an admin model)

/// <summary>The signed-in student's own record as the portal shows it. No name marks or colours, no notes, no other student.</summary>
public sealed record PortalStudent(int Id, string FullName, int ClassId, string ClassName, int? ListNumber, string? StudentNumber, string? Religion,
    string? SecondLanguage, DateOnly? AdmissionDate, DismissalMethod? DismissalMethod, string? ParentContactNumber, DateOnly? BirthDate,
    StudentStatus Status, DateTime UpdatedAt)
{
    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? FullName;

    /// <summary>Religion as stored, with the two codes the official list uses spelled out (M, CH); any other code — "GH" included — exactly as stored.</summary>
    public string ReligionText => Religion?.Trim() switch
    {
        null or "" => "Not recorded",
        "M" => "Islam",
        "CH" => "Christianity",
        _ => Religion,
    };

    public string SecondLanguageText => StudentMarks.LanguageName(SecondLanguage) ?? "Not applicable";
}

/// <param name="ExcusedMedical">An absent day covered by an approved attendance excuse from the clinic (blueprint D3, "Absent (excused – medical)").
/// A label only: the stored record stays Absent.</param>
public sealed record PortalAttendanceRow(DateOnly Date, ArrivalStatus Status, TimeOnly? ArrivalTime, LateStatus? Late, string ClassName, bool ExcusedMedical = false);

public sealed record PortalAttendanceSummary(int Recorded, int Present, int Absent, int Late);

public sealed record PortalAttendance(PortalAttendanceSummary AllTime, PortalAttendanceSummary? Quarter, string? QuarterName,
    IReadOnlyList<PortalAttendanceRow> Rows, IReadOnlyList<DateOnly> Months, DateOnly? Month);

/// <summary>One period of a day in the student's timetable (break rows included; no ids, notes or links).</summary>
public sealed record PortalPeriod(string Name, TimeOnly? Start, TimeOnly? End, string Times, bool IsBreak, string? Subject, string? Teacher, bool Cancelled);

public sealed record PortalDay(DateOnly Date, DayOfWeek Day, IReadOnlyList<PortalPeriod> Periods);

public sealed record PortalTimetable(DateOnly Week, IReadOnlyList<PortalDay> Days);

public sealed record PortalHome(PortalStudent Student, string? YearName, string? QuarterName, int? WeekNumber, int? WeekCount,
    PortalDay? Day, bool DayIsToday, PortalPeriod? Current, PortalAttendanceSummary AllTime, PortalAttendanceSummary? Quarter,
    IReadOnlyList<StudentCalendarEvent> Upcoming, bool HasPhoto);

/// <summary>
/// Read-only Student Portal data. Every method takes the student id the controller got from <see cref="ICurrentStudent"/>
/// (never from the request) and reads only that student's records, or the timetable of that student's current class.
/// </summary>
public interface IStudentPortalService
{
    Task<PortalStudent?> StudentAsync(int me, CancellationToken ct = default);
    Task<PortalHome?> HomeAsync(int me, CancellationToken ct = default);
    Task<PortalAttendance> AttendanceAsync(int me, DateOnly? month, CancellationToken ct = default);
    Task<PortalTimetable?> TimetableAsync(int me, DateOnly week, CancellationToken ct = default);

    /// <summary>The current academic year's and quarter's names (null when not set up), as on the Home page.</summary>
    Task<(string? YearName, string? QuarterName)> PeriodAsync(CancellationToken ct = default);
}

public sealed class StudentPortalService(SchoolDbContext db, ITimetableService timetable, IBelongingsService quarters, IClassTeamService years,
    ISchoolCalendarService calendar, IStudentPhotoStore photos,
    Microsoft.Extensions.Options.IOptionsMonitor<HealthClinic.HealthClinicOptions>? clinic = null) : IStudentPortalService
{
    public Task<PortalStudent?> StudentAsync(int me, CancellationToken ct = default) =>
        db.Students.AsNoTracking().Where(s => s.Id == me)
            .Select(s => new PortalStudent(s.Id, s.FullName, s.SchoolClassId, s.SchoolClass.Name, s.ListNumber, s.StudentNumber, s.Religion,
                s.SecondLanguage, s.AdmissionApplicationDate, s.DismissalMethod, s.ParentContactNumber, s.BirthDate, s.Status, s.UpdatedAt))
            .FirstOrDefaultAsync(ct);

    private static PortalAttendanceSummary Summarise(IEnumerable<PortalAttendanceRow> rows)
    {
        var list = rows.ToList();
        return new(list.Count, list.Count(r => r.Status == ArrivalStatus.Present), list.Count(r => r.Status == ArrivalStatus.Absent),
            list.Count(r => r.Status == ArrivalStatus.Present && r.Late == LateStatus.Late));
    }

    /// <summary>Every stored arrival record of the student, as stored (automatic absences included, nothing relabelled).</summary>
    private Task<List<PortalAttendanceRow>> RecordsAsync(int me, CancellationToken ct) =>
        db.StudentArrivals.AsNoTracking().Where(r => r.StudentId == me).OrderByDescending(r => r.ArrivalDate)
            .Select(r => new PortalAttendanceRow(r.ArrivalDate, r.Status, r.ArrivalTime, r.LateStatus, r.SchoolClass.Name, false))
            .ToListAsync(ct);

    public async Task<PortalAttendance> AttendanceAsync(int me, DateOnly? month, CancellationToken ct = default)
    {
        var all = await RecordsAsync(me, ct);
        var quarter = await quarters.QuarterForDateAsync(SchoolTime.Today, ct);
        var inQuarter = quarter is { StartDate: { } qs, EndDate: { } qe } ? all.Where(r => r.Date >= qs && r.Date <= qe).ToList() : null;
        var months = all.Select(r => new DateOnly(r.Date.Year, r.Date.Month, 1)).Distinct().OrderByDescending(m => m).ToList();
        var selected = month is { } m ? new DateOnly(m.Year, m.Month, 1) : (DateOnly?)null;
        var rows = selected is { } s ? all.Where(r => r.Date.Year == s.Year && r.Date.Month == s.Month).ToList() : all;
        rows = await ExcusedAsync(me, rows, ct);
        return new PortalAttendance(Summarise(all), inQuarter is null ? null : Summarise(inQuarter), quarter?.Name, rows, months, selected);
    }

    /// <summary>
    /// Marks absent days covered by an approved attendance excuse (only while Health &amp; Clinic is on: excuses come from the clinic,
    /// and with it off nothing new is read). Excuses carry no clinical detail; the label is the student's own.
    /// </summary>
    private async Task<List<PortalAttendanceRow>> ExcusedAsync(int me, List<PortalAttendanceRow> rows, CancellationToken ct)
    {
        if (clinic?.CurrentValue.Enabled != true || !rows.Any(r => r.Status == ArrivalStatus.Absent)) return rows;
        var excuses = await db.AttendanceExcuses.AsNoTracking().Where(e => e.StudentId == me && e.Status == AttendanceExcuseStatus.Approved)
            .Select(e => new { e.FromDate, e.ToDate }).ToListAsync(ct);
        if (excuses.Count == 0) return rows;
        return rows.Select(r => r.Status == ArrivalStatus.Absent && excuses.Any(e => r.Date >= e.FromDate && r.Date <= e.ToDate) ? r with { ExcusedMedical = true } : r).ToList();
    }

    public async Task<PortalTimetable?> TimetableAsync(int me, DateOnly week, CancellationToken ct = default)
    {
        var classId = await db.Students.AsNoTracking().Where(s => s.Id == me).Select(s => (int?)s.SchoolClassId).FirstOrDefaultAsync(ct);
        if (classId is not { } cid) return null;
        var grid = await timetable.ClassGridAsync(cid, SchoolWeek.StartOf(week), ct);
        var days = Enum.GetValues<DayOfWeek>().Where(ScheduleRules.IsSchoolDay)
            .Select(d => new PortalDay(ScheduleRules.DateOf(grid.Week, d), d, Periods(grid, d))).ToList();
        return new PortalTimetable(grid.Week, days);
    }

    /// <summary>The day's periods in time order: lessons (subject, teacher once assigned), and breaks; empty slots are left out.</summary>
    private static List<PortalPeriod> Periods(TimetableGrid grid, DayOfWeek day)
    {
        var list = new List<PortalPeriod>();
        foreach (var slot in grid.Slots.OrderBy(s => s.Start ?? TimeOnly.MaxValue).ThenBy(s => s.Number))
        {
            var session = grid.Session(day, slot.Id);
            if (slot.IsBreak && slot.AppliesOn(day) && grid.Structure.Contains(slot.Id))
            {
                list.Add(new PortalPeriod(slot.Label, slot.Start, slot.End, slot.Times, true, null, null, false));
                continue;
            }
            if (session is null || !grid.Scheduled(day, slot)) continue;
            list.Add(new PortalPeriod(slot.Label, slot.Start, slot.End, slot.Times, false, session.Subject, session.TeacherName, grid.CancelReason(session) is not null));
        }
        return list;
    }

    public async Task<(string? YearName, string? QuarterName)> PeriodAsync(CancellationToken ct = default) =>
        ((await years.CurrentYearAsync(ct))?.Name, (await quarters.QuarterForDateAsync(SchoolTime.Today, ct))?.Name);

    public async Task<PortalHome?> HomeAsync(int me, CancellationToken ct = default)
    {
        var student = await StudentAsync(me, ct);
        if (student is null) return null;
        var today = SchoolTime.Today;
        var year = await years.CurrentYearAsync(ct);
        var quarter = await quarters.QuarterForDateAsync(today, ct);
        var week = quarter?.Weeks.FirstOrDefault(w => today >= w.WeekStart && today <= w.WeekEnd);

        // Today, or the next school day when today has no lessons (weekend).
        var day = today;
        for (var i = 0; i < 7 && !ScheduleRules.IsSchoolDay(day.DayOfWeek); i++) day = day.AddDays(1);
        var grid = await TimetableAsync(me, day, ct);
        var portalDay = grid?.Days.FirstOrDefault(d => d.Date == day);
        var now = TimeOnly.FromDateTime(SchoolTime.Now);
        var current = day == today && portalDay is not null
            ? portalDay.Periods.FirstOrDefault(p => p.Start is { } s && p.End is { } e && now >= s && now < e)
              ?? portalDay.Periods.FirstOrDefault(p => p.Start is { } s && s > now)
            : null;

        var all = await RecordsAsync(me, ct);
        var inQuarter = quarter is { StartDate: { } qs, EndDate: { } qe } ? all.Where(r => r.Date >= qs && r.Date <= qe).ToList() : null;
        var (_, events) = await calendar.StudentEventsAsync(ct);
        var upcoming = events.Where(e => e.LastDate is { } last && last >= today).OrderBy(e => e.StartDate).Take(3).ToList();

        return new PortalHome(student, year?.Name, quarter?.Name, week?.Number, quarter?.Weeks.Count, portalDay, day == today, current,
            Summarise(all), inQuarter is null ? null : Summarise(inQuarter), upcoming, photos.Find(me) is not null);
    }
}
