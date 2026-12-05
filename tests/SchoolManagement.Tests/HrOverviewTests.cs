using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Hr;
using SchoolManagement.Web.Services.OrgStructure;

namespace SchoolManagement.Tests;

/// <summary>
/// HR Overview: figures read from the existing modules on the test database only. Attendance follows Staff Attendance (Not
/// Recorded is never Absent; automatic absences are kept apart; reading never writes), the Cairo school clock decides the day
/// and the cutoff, workload follows the Workload module and its configured maximum, and department counts follow the staff
/// records. Each test works in its own new department so other tests' data never changes the numbers.
/// </summary>
[Collection("db")]
public sealed class HrOverviewTests(DbFixture fx) : IAsyncLifetime
{
    /// <summary>Departments this test created: removed afterwards (their teachers stay, without a department), so the school's
    /// own department list seen by other tests never changes.</summary>
    private readonly List<int> _departments = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_departments.Count == 0) return;
        await using var db = fx.NewContext();
        await db.StaffMembers.Where(s => s.DepartmentId != null && _departments.Contains(s.DepartmentId.Value))
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.DepartmentId, (int?)null));
        await db.Departments.Where(d => _departments.Contains(d.Id)).ExecuteDeleteAsync();
    }

    private sealed class FixedClock(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "HR tester";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private static SchoolTimeService CairoAt(DateOnly day, int h, int m)
    {
        var local = day.ToDateTime(new TimeOnly(h, m));
        var offset = TimeZoneInfo.FindSystemTimeZoneById(SchoolTimeService.DefaultTimeZoneId).GetUtcOffset(local);
        return new(new FixedClock(new DateTimeOffset(local, offset)), SchoolTimeService.DefaultTimeZoneId);
    }

    /// <summary>The services of the test host (one scope, one context), with Staff Attendance and the HR Overview on <paramref name="clock"/>.</summary>
    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, StaffAttendanceService Attendance, HrOverviewService Hr, IWorkloadService Workload) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Host At(ISchoolTimeService clock, StaffAttendanceOptions? options = null)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        options ??= new StaffAttendanceOptions();
        var attendance = new StaffAttendanceService(db, new TestUser(), DbFixture.Settings(db), new BelongingsService(db, DbFixture.Timetable(db), new TestUser()), clock, options);
        var hr = new HrOverviewService(db, sp.GetRequiredService<IStaffDirectoryService>(), attendance, sp.GetRequiredService<IWorkloadService>(),
            sp.GetRequiredService<IDutyService>(), sp.GetRequiredService<IBelongingsService>(), sp.GetRequiredService<IDutyAuditAccess>(),
            sp.GetRequiredService<IOrgStructureAccess>(), options, clock);
        return new Host(scope, db, attendance, hr, sp.GetRequiredService<IWorkloadService>());
    }

    /// <summary>A school day (not a weekend or holiday) of the test run.</summary>
    private async Task<DateOnly> SchoolDayAsync(DateOnly from)
    {
        await using var db = fx.NewContext();
        var days = await SchoolDays.LoadAsync(db, default);
        var d = from;
        while (!days.IsSchoolDay(d)) d = d.AddDays(1);
        return d;
    }

    /// <summary>A new department and <paramref name="count"/> teachers in it, under contract since 2020 (expected every school day).</summary>
    private async Task<(int Department, List<int> Teachers)> DepartmentAsync(int count)
    {
        await using var db = fx.NewContext();
        var dept = await DbFixture.Departments(db).CreateAsync("HR Dept " + DbFixture.Unique(), null, null, null);
        Assert.True(dept.Succeeded, string.Join("; ", dept.Errors.Select(e => e.Value)));
        _departments.Add(dept.EntityId!.Value);
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var t = await DbFixture.Teachers(db).CreateAsync("Teacher " + DbFixture.Unique(), "Math Teacher", null, dept.EntityId, null);
            Assert.True(t.Succeeded, string.Join("; ", t.Errors.Select(e => e.Value)));
            Assert.True((await new StaffEmploymentService(db).SaveAsync(t.EntityId!.Value, new StaffEmploymentInput
            {
                ContractStartDate = new DateOnly(2020, 1, 1), EmploymentType = EmploymentType.FullTime, WorkingHoursType = WorkingHoursType.Fixed,
                WorkStart = new TimeOnly(8, 0), WorkEnd = new TimeOnly(15, 0),
            })).Succeeded);
            ids.Add(t.EntityId!.Value);
        }
        return (dept.EntityId!.Value, ids);
    }

    private static HrOverviewQuery For(int department) => new() { Department = department.ToString(System.Globalization.CultureInfo.InvariantCulture) };

    // ------------------------------------------------------------------ attendance

    [Fact]
    public void Automatic_absences_are_kept_apart_and_no_record_is_never_absent()
    {
        Assert.Equal(HrAttendanceState.AutomaticAbsent, HrAttendance.Classify(StaffAttendanceStatus.Absent, StaffAttendanceService.AutomaticRecorder));
        Assert.Equal(HrAttendanceState.Absent, HrAttendance.Classify(StaffAttendanceStatus.Absent, "Ms. Office"));     // recorded (or corrected) by a person
        Assert.Equal(HrAttendanceState.NotRecorded, HrAttendance.Classify(null, null));
        Assert.Equal(HrAttendanceState.Late, HrAttendance.Classify(StaffAttendanceStatus.Late, StaffAttendanceService.AutomaticRecorder));

        var counts = new HrAttendanceCounts(Expected: 10, Present: 4, Late: 1, Absent: 2, AutomaticAbsent: 1);
        Assert.Equal(2, counts.NotRecorded);
        Assert.Equal(7, counts.RecordedByStaff);
        Assert.Equal(62.5, counts.ArrivalRate);                 // Staff Attendance's rule: (present + late) ÷ recorded
        Assert.Null(HrAttendanceCounts.Zero.ArrivalRate);       // nothing recorded: unavailable, not 0 %
    }

    [Fact]
    public async Task Today_matches_Staff_Attendance_before_and_after_the_Cairo_cutoff_and_reading_never_writes()
    {
        var day = await SchoolDayAsync(new DateOnly(2024, 10, 13));
        var (dept, t) = await DepartmentAsync(4);

        // 09:00 Cairo: three recorded (present, late, absent), one not yet.
        using (var h = At(CairoAt(day, 9, 0)))
        {
            Assert.True((await h.Attendance.MarkAsync(t[0], day, StaffAttendanceStatus.Present)).Saved);
            Assert.True((await h.Attendance.MarkAsync(t[1], day, StaffAttendanceStatus.Late)).Saved);
            Assert.True((await h.Attendance.MarkAsync(t[2], day, StaffAttendanceStatus.Absent)).Saved);
        }

        using (var h = At(CairoAt(day, 9, 10)))
        {
            var hr = await h.Hr.GetAsync(For(dept));
            Assert.Equal(day, hr.Today);
            Assert.Equal(4, hr.Workforce.Total);
            var c = hr.AttendanceToday.Counts;
            Assert.True(hr.AttendanceToday.RecordingOpen);
            Assert.Equal((4, 1, 1, 1, 0, 1), (c.Expected, c.Present, c.Late, c.Absent, c.AutomaticAbsent, c.NotRecorded));

            // The same figures as the Staff Attendance register for that department.
            var rows = (await h.Attendance.DayAsync(day, new StaffAttendanceFilter(Department: dept.ToString()))).Rows;
            Assert.Equal(rows.Count, c.Expected);
            Assert.Equal(rows.Count(r => r.Status == StaffAttendanceStatus.Present), c.Present);
            Assert.Equal(rows.Count(r => r.Status == StaffAttendanceStatus.Absent), c.Absent + c.AutomaticAbsent);
            Assert.Equal(rows.Count(r => r.Status is null), c.NotRecorded);
            Assert.DoesNotContain(hr.Alerts, a => a.Title.Contains("no attendance record today"));
        }

        // 09:45 with automatic absences on: still Not Recorded until Staff Attendance stores the absence; the HR Overview stores nothing.
        var options = new StaffAttendanceOptions(AutomaticAbsences: true, From: day);
        using (var h = At(CairoAt(day, 9, 45), options))
        {
            var before = await h.Db.StaffAttendance.CountAsync();
            var hr = await h.Hr.GetAsync(For(dept));
            Assert.Equal(before, await h.Db.StaffAttendance.CountAsync());
            Assert.False(hr.AttendanceToday.RecordingOpen);
            Assert.Equal(1, hr.AttendanceToday.Counts.NotRecorded);
            Assert.Equal(0, hr.AttendanceToday.Counts.AutomaticAbsent);
            Assert.Contains(hr.Alerts, a => a.Severity == HrSeverity.Warning && a.Title.Contains("no attendance record today"));

            // The existing finalizer stores it: an automatic absence, shown apart from the recorded one.
            Assert.True((await h.Attendance.FinalizeAsync(day)).Succeeded);
            hr = await h.Hr.GetAsync(For(dept));
            var c = hr.AttendanceToday.Counts;
            Assert.Equal((1, 1, 0), (c.Absent, c.AutomaticAbsent, c.NotRecorded));
            Assert.Equal(1, hr.Trend.Totals.AutomaticAbsent);
            Assert.Contains(hr.Alerts, a => a.Title.Contains("automatic absence"));
        }
    }

    [Fact]
    public async Task The_day_is_the_Cairo_date_not_the_UTC_date()
    {
        // 22:30 UTC on the evening before is already the next day in Cairo (UTC+2, or +3 in summer time).
        var day = new DateOnly(2025, 6, 10);
        var utc = new DateTimeOffset(day.AddDays(-1).ToDateTime(new TimeOnly(22, 30)), TimeSpan.Zero);
        using var h = At(new SchoolTimeService(new FixedClock(utc), SchoolTimeService.DefaultTimeZoneId));
        var hr = await h.Hr.GetAsync(new HrOverviewQuery { Period = "7" });
        Assert.Equal(day, hr.Today);
        Assert.Equal((day.AddDays(-6), day), (hr.From, hr.To));
    }

    [Fact]
    public void Periods_never_go_past_today_or_beyond_a_year()
    {
        var today = new DateOnly(2026, 12, 3);
        Assert.Equal((today.AddDays(-29), today, "30"), Pick(HrOverviewService.Range(new HrOverviewQuery(), today, [])));
        Assert.Equal((today.AddDays(-89), today, "90"), Pick(HrOverviewService.Range(new HrOverviewQuery { Period = "90" }, today, [])));
        // A custom range ending in the future stops today; one longer than a year keeps its last 366 days; reversed dates are swapped.
        Assert.Equal((new DateOnly(2026, 11, 1), today, "custom"),
            Pick(HrOverviewService.Range(new HrOverviewQuery { Period = "custom", From = new DateOnly(2026, 11, 1), To = new DateOnly(2027, 1, 1) }, today, [])));
        Assert.Equal((today.AddDays(-365), today, "custom"),
            Pick(HrOverviewService.Range(new HrOverviewQuery { Period = "custom", From = new DateOnly(2020, 1, 1), To = today }, today, [])));
        Assert.Equal((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 20), "custom"),
            Pick(HrOverviewService.Range(new HrOverviewQuery { Period = "custom", From = new DateOnly(2026, 11, 20), To = new DateOnly(2026, 11, 1) }, today, [])));
        // "Academic year" without a configured current year falls back to the default period.
        Assert.Equal("30", HrOverviewService.Range(new HrOverviewQuery { Period = "year" }, today, []).Period);

        static (DateOnly, DateOnly, string) Pick((DateOnly From, DateOnly To, string Period, string Label, bool Year) r) => (r.From, r.To, r.Period);
    }

    // ------------------------------------------------------------------ workforce and workload

    [Fact]
    public async Task Department_counts_follow_current_staff_records()
    {
        var (dept, t) = await DepartmentAsync(3);
        await using (var db = fx.NewContext())
        {
            // An archived record is not current staff; an ended contract is not active staff.
            var archived = await db.StaffMembers.FirstAsync(s => s.Id == t[0]);
            archived.ArchivedAt = DateTime.UtcNow.AddDays(-1);
            var ended = await db.StaffMembers.FirstAsync(s => s.Id == t[1]);
            ended.ContractEndDate = new DateOnly(2025, 1, 31);
            await db.SaveChangesAsync();
        }
        var day = await SchoolDayAsync(new DateOnly(2025, 6, 1));
        using var h = At(CairoAt(day, 12, 0));
        var hr = await h.Hr.GetAsync(For(dept));
        Assert.Equal(1, hr.Workforce.Total);
        Assert.Equal(1, hr.Workforce.ContractEnded);
        var group = Assert.Single(hr.Workforce.Groups, g => g.Key == dept.ToString());
        Assert.Equal(1, group.Count);
        Assert.True(group.Selected);
        Assert.Equal($"/staff/all?department={dept}", group.Href);
        Assert.Contains(hr.Alerts, a => a.Title.Contains("ended contract") && a.People.Any(p => p.Href == $"/staff/{t[1]}"));

        // The whole school: every current, in-contract staff record is in exactly one group.
        var all = await h.Hr.GetAsync(new HrOverviewQuery());
        var current = await h.Db.StaffMembers.CountAsync(s => s.ArchivedAt == null && (s.ContractEndDate == null || s.ContractEndDate >= day));
        Assert.Equal(current, all.Workforce.Total);
        Assert.Equal(current, all.Workforce.GroupTotal);

        // The Management Team category has no teaching workload.
        Assert.False((await h.Hr.GetAsync(new HrOverviewQuery { Category = "management" })).Workload.Applicable);
    }

    [Fact]
    public async Task Workload_matches_the_Workload_module_and_its_configured_maximum()
    {
        var day = await SchoolDayAsync(new DateOnly(2025, 9, 7));
        var week = SchoolWeek.StartOf(day);
        var (dept, t) = await DepartmentAsync(2);
        using var h = At(CairoAt(day, 12, 0));
        Assert.True((await h.Workload.CreateAsync(new WorkloadInput(t[0], week, WorkloadCategory.Office, 6, null, null, "Office hours"))).Succeeded);
        Assert.True((await h.Workload.CreateAsync(new WorkloadInput(t[1], week, WorkloadCategory.Substitution, 2, null, null, "Cover"))).Succeeded);

        var hr = await h.Hr.GetAsync(For(dept));
        Assert.Equal(week, hr.Workload.Week);
        foreach (var id in t)
        {
            var mine = Assert.Single(hr.Workload.Teachers, x => x.TeacherId == id);
            var module = (await h.Workload.SummaryAsync(id, week))!;
            Assert.Equal((module.Total, module.Max, module.Status), (mine.Total, mine.Max, mine.Status));
        }
        Assert.Equal(8, hr.Workload.TotalPeriods);
        Assert.Equal(2, hr.Workload.Substitutions);
        Assert.Equal(4.0, hr.Workload.Average);
        Assert.Empty(hr.Workload.OverLimit);

        // Lowering the configured maximum below a teacher's total makes them over the limit (no threshold of the dashboard's own).
        Assert.True((await DbFixture.Settings(h.Db).SaveMaxWeeklyPeriodsAsync(5)).Succeeded);
        try
        {
            hr = await h.Hr.GetAsync(For(dept));
            Assert.Equal(5, hr.Workload.Max);
            Assert.Equal(t[0], Assert.Single(hr.Workload.OverLimit).TeacherId);
            Assert.Contains(hr.Alerts, a => a.Severity == HrSeverity.Critical && a.People.Any(p => p.Href.StartsWith($"/workload/teacher/{t[0]}")));
        }
        finally
        {
            Assert.True((await DbFixture.Settings(h.Db).SaveMaxWeeklyPeriodsAsync(24)).Succeeded);
        }
    }

    // ------------------------------------------------------------------ page

    [Fact]
    public async Task The_overview_is_its_own_page_and_filters_return_only_the_dashboard()
    {
        var client = fx.Factory.CreateClient();
        var page = await client.GetAsync("/hr/overview");                        // HR landing page → the Overview card
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("<h1 class=\"page-title\">Overview</h1>", html);
        Assert.Contains("href=\"/hr\"", html);                                  // the sidebar entry and the way back
        Assert.Contains("data-list-filter=\"#hr-body\"", html);
        foreach (var chart in new[] { "ch-composition", "ch-departments", "ch-today", "ch-trend", "ch-workload", "ch-org", "ch-attention", "ch-activity" })
            Assert.Contains($"id=\"{chart}\"", html);
        Assert.DoesNotContain("data-hr-card", html);                              // the section cards stay on the landing page

        var request = new HttpRequestMessage(HttpMethod.Get, "/hr/overview?period=custom&from=2026-01-01&to=2026-01-31&category=nonsense&department=999999");
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var body = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, body.StatusCode);
        var partial = await body.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<html", partial);
        Assert.Contains("Needs attention", partial);
        Assert.DoesNotContain("Filtered:", partial);                              // unknown category / department are ignored
    }

    [Fact]
    public async Task The_overview_charts_draw_exactly_the_counted_figures()
    {
        var (dept, t) = await DepartmentAsync(3);
        var day = await SchoolDayAsync(new DateOnly(2025, 6, 1));
        using var h = At(CairoAt(day, 12, 0));
        var hr = await h.Hr.GetAsync(For(dept));
        Assert.Equal(t.ToHashSet(), hr.Scope.ToHashSet());                        // the people every other figure is counted for

        // Workforce: the donut is the category counts; each slice opens those staff in this department.
        var mix = HrDashboardCharts.Composition(hr);
        Assert.Equal(hr.Workforce.ByCategory.Values.Sum(), mix.Total);
        var academic = mix.Slices.Single(s => s.Label == StaffCategories.Name(StaffCategory.Academic));
        Assert.Equal(3, academic.Value);
        Assert.Equal($"/staff/all?department={dept}&category=academic", academic.Href);

        // Departments: one bar per group (the department filter highlights its own), with the staff directory's count and link.
        var bars = HrDashboardCharts.Departments(hr);
        Assert.Equal(hr.Workforce.Groups.Select(g => (g.Name, (double)g.Count)), bars.Rows.Select(r => (r.Label, r.Value)));
        var bar = Assert.Single(bars.Rows, r => r.Selected);
        Assert.Equal(3, bar.Value);
        Assert.Equal($"/staff/all?department={dept}", bar.Href);
        Assert.True(bars.Scale >= bars.Max);

        // Attendance today: every expected staff member is in exactly one slice; automatic absences are their own slice.
        var today = HrDashboardCharts.Today(hr);
        Assert.Equal(hr.AttendanceToday.Counts.Expected, today.Total);
        Assert.Contains(today.Slices, s => s.Label == "Automatic absence");

        // Trend: one point per school day, and each line is that day's share of its expected staff.
        var trend = HrDashboardCharts.Trend(hr);
        Assert.Equal(hr.Trend.Days.Count, trend.Points.Count);
        Assert.Equal(5, trend.Series.Count);
        for (var i = 0; i < hr.Trend.Days.Count; i++)
        {
            var c = hr.Trend.Days[i].Counts;
            var shares = trend.Series.Select(x => x.Values[i]).ToList();
            if (c.Expected == 0) Assert.All(shares, v => Assert.Null(v));
            else Assert.Equal(100, shares.Sum(v => v!.Value), 1);                 // present + late + absent + automatic + not recorded
        }
        Assert.Equal(hr.Trend.Totals.AutomaticAbsent, trend.Series.Single(x => x.Label == "Automatic absence").Total);

        // Workload: the bands cover every teacher; the department bars carry the configured maximum as their limit line.
        Assert.Equal(hr.Workload.Teachers.Count, HrDashboardCharts.Bands(hr.Workload).Sum(b => b.Value));
        Assert.Equal(hr.Workload.Max, HrDashboardCharts.WorkloadByDepartment(hr.Workload).Limit);
    }
}
