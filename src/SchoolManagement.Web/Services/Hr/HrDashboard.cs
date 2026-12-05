using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.Hr;

// ------------------------------------------------------------------ charts (rendered by Views/Hr/Charts/*)

/// <summary>One part of a donut or a stacked bar. <paramref name="Tone"/> is a chart tone (hr-overview.css: tone-*).</summary>
public sealed record ChartSlice(string Label, int Value, string Tone, string? Href = null);

public sealed record DonutChart(string Label, IReadOnlyList<ChartSlice> Slices, string CenterValue, string CenterLabel)
{
    public int Total => Slices.Sum(s => s.Value);
}

/// <param name="Tip">The tooltip lines (the label is its title).</param>
public sealed record BarRow(string Label, double Value, string ValueText, string? Href, string Tone, IReadOnlyList<string> Tip, bool Selected = false);

/// <param name="Limit">A reference value drawn as a dashed line across every bar (the weekly workload maximum).</param>
public sealed record BarChart(string Label, IReadOnlyList<BarRow> Rows, double Max, double? Limit = null, string? LimitLabel = null)
{
    /// <summary>The axis end: a round number at or above the largest value (and the limit).</summary>
    public double Scale => Nice(Math.Max(Max, Limit ?? 0));

    public static double Nice(double v)
    {
        if (v <= 0) return 1;
        var step = Math.Pow(10, Math.Floor(Math.Log10(v)));
        foreach (var m in step >= 10 ? new[] { 1, 2, 2.5, 5, 10 } : [1, 2, 5, 10])
            if (m * step >= v) return m * step;
        return 10 * step;
    }

    /// <summary>Axis ticks in whole steps: quarters, halves or just the ends, whichever divides the scale evenly.</summary>
    public IReadOnlyList<double> Ticks
    {
        get
        {
            var s = Scale;
            foreach (var parts in new[] { 4, 2 })
                if (s / parts % 1 == 0) return Enumerable.Range(0, parts + 1).Select(i => s / parts * i).ToList();
            return [0, s];
        }
    }
}

public sealed record LineSeries(string Label, string Tone, IReadOnlyList<double?> Values, int Total, bool Dashed = false);

/// <summary>One x position (a school day): its axis label, its tooltip and the page it opens.</summary>
public sealed record LinePoint(string Axis, string Title, IReadOnlyList<string> Tip, string Href);

/// <summary>A line chart on a 0–100 % scale (shares of the day's expected staff).</summary>
public sealed record LineChart(string Label, IReadOnlyList<LinePoint> Points, IReadOnlyList<LineSeries> Series);

// ------------------------------------------------------------------ dashboard

public sealed record HrRequestTotals(int Submitted, int Returned, int Approved, int Rejected, int Withdrawn)
{
    public int Total => Submitted + Returned + Approved + Rejected + Withdrawn;
}

public sealed record HrDocumentCounts(int Current, int Verified, int Pending, int Rejected, int Expired, int Expiring);

/// <summary>An organizational tier with its units and the active staff currently holding a position in it.</summary>
public sealed record HrOrgTier(string Name, int Units, int Holders);

/// <param name="PositionHolders">Active staff (in view) holding at least one current position.</param>
/// <param name="OrgChart">The organizational chart, when the person may open it.</param>
public sealed record HrDashboard(HrOverview Overview, HrRequestTotals Requests, HrDocumentCounts Documents,
    IReadOnlyList<HrOrgTier> Tiers, int PositionHolders, string? OrgChart);

public interface IHrDashboardService
{
    Task<HrDashboard> BuildAsync(HrOverviewQuery query, CancellationToken ct = default);
}

/// <summary>
/// HR → Overview: the Phase 1 workforce figures (<see cref="IHrOverviewService"/>: staff, attendance, workload, alerts,
/// activity) plus the HR records and the organizational structure for the same people. Read-only; nothing is cached or
/// written, and every figure is counted from existing records.
/// </summary>
public sealed class HrDashboardService(SchoolDbContext db, IHrOverviewService overview, IStaffAccessEvaluator evaluator,
    IOptionsMonitor<AccountOptions> accounts, ICurrentUser user, ISchoolTimeService? time = null) : IHrDashboardService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    public async Task<HrDashboard> BuildAsync(HrOverviewQuery query, CancellationToken ct = default)
    {
        var o = await overview.GetAsync(query, ct);
        var ids = o.Scope.ToList();
        var today = _time.Today;

        var requests = await db.HrRequests.AsNoTracking().Where(r => ids.Contains(r.StaffMemberId))
            .GroupBy(r => r.Status).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        int R(HrRequestStatus s) => requests.GetValueOrDefault(s);

        var docs = await db.StaffDocuments.AsNoTracking()
            .Where(d => d.ReplacedById == null && d.RemovedAt == null && ids.Contains(d.StaffMemberId))
            .Select(d => new { d.Status, d.ExpiryDate }).ToListAsync(ct);
        var soon = today.AddDays(StaffDocumentRules.ExpiringWithinDays);

        var held = await db.StaffPositionAssignments.AsNoTracking()
            .Where(a => a.IsCurrent && a.StaffMember.ArchivedAt == null && ids.Contains(a.StaffMemberId))
            .Select(a => new { a.StaffMemberId, TierId = a.Position.Unit.OrgTierId }).ToListAsync(ct);
        var tiers = (await db.OrgTiers.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
                .Select(t => new { t.Id, t.Name, Units = db.OrgUnits.Count(u => u.OrgTierId == t.Id) }).ToListAsync(ct))
            .Select(t => new HrOrgTier(t.Name, t.Units, held.Where(h => h.TierId == t.Id).Select(h => h.StaffMemberId).Distinct().Count()))
            .ToList();

        var open = !accounts.CurrentValue.RequireAuthentication || user.IsSuperAdmin || await evaluator.AllowsAsync(StaffAccessRule.OrgStructure, ct);
        return new HrDashboard(o,
            new HrRequestTotals(R(HrRequestStatus.Submitted), R(HrRequestStatus.Returned), R(HrRequestStatus.Approved), R(HrRequestStatus.Rejected), R(HrRequestStatus.Withdrawn)),
            new HrDocumentCounts(docs.Count, docs.Count(d => d.Status == StaffDocumentStatus.Verified), docs.Count(d => d.Status == StaffDocumentStatus.Pending),
                docs.Count(d => d.Status == StaffDocumentStatus.Rejected), docs.Count(d => d.ExpiryDate < today),
                docs.Count(d => d.ExpiryDate >= today && d.ExpiryDate <= soon)),
            tiers, held.Select(h => h.StaffMemberId).Distinct().Count(), open ? "/management/org-chart" : null);
    }
}

/// <summary>
/// The HR Overview charts, built from <see cref="HrDashboard"/> (real counts only; no sample values). Each mark links to the
/// page that lists its records, with the dashboard's department and category filters carried over.
/// </summary>
public static class HrDashboardCharts
{
    private static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;

    private static string Query(string path, params (string Key, string? Value)[] values)
    {
        var parts = values.Where(v => !string.IsNullOrEmpty(v.Value)).Select(v => $"{v.Key}={Uri.EscapeDataString(v.Value!)}").ToList();
        return parts.Count == 0 ? path : path + "?" + string.Join("&", parts);
    }

    private static string Pct(int part, int whole) => whole == 0 ? "0%" : (part * 100.0 / whole).ToString("0.#", C) + "%";

    public static string CategoryTone(StaffCategory c) => c switch { StaffCategory.Academic => "violet", StaffCategory.Management => "blue", _ => "teal" };

    /// <summary>Active staff by category (the department filter applies; the category filter does not, so the whole mix shows).</summary>
    public static DonutChart Composition(HrOverview o)
    {
        var total = o.Workforce.ByCategory.Values.Sum();
        return new("Workforce composition", StaffCategories.All.Select(c => new ChartSlice(StaffCategories.Name(c), o.Workforce.ByCategory.GetValueOrDefault(c), CategoryTone(c),
            Query("/staff/all", ("department", o.Department), ("category", StaffCategories.Slug(c))))).ToList(), total.ToString(C), total == 1 ? "active staff member" : "active staff");
    }

    /// <summary>Active staff by department; staff without a department are grouped by category (the Staff directory's grouping).</summary>
    public static BarChart Departments(HrOverview o)
    {
        var total = o.Workforce.GroupTotal;
        var rows = o.Workforce.Groups.Select(g => new BarRow(g.Name, g.Count, g.Count.ToString(C), g.Href,
            g.IsDepartment ? "violet" : g.Key == "management" ? "blue" : "teal",
            [$"{Ui.Plural(g.Count, "active staff member", "active staff")}", $"{Pct(g.Count, total)} of the staff shown"], g.Selected)).ToList();
        return new("Staff by department", rows, rows.Count == 0 ? 0 : rows.Max(r => r.Value));
    }

    /// <summary>Today's register: recorded states, automatic absences and staff not recorded, kept apart.</summary>
    public static DonutChart Today(HrOverview o) => Day(o, new HrDay(o.AttendanceToday.Date, o.AttendanceToday.Counts));

    /// <summary>
    /// One school day's register (<see cref="HrDashboardDays.Shown"/>): today links to today's register, an earlier day to that
    /// day in the attendance history.
    /// </summary>
    public static DonutChart Day(HrOverview o, HrDay day)
    {
        var c = day.Counts;
        var today = day.Date == o.AttendanceToday.Date;
        string Link(string status) => today
            ? Query("/staff/attendance", ("department", o.Department), ("category", o.Category), ("status", status))
            : Query("/staff/attendance/history", ("period", "day"), ("date", SchoolWeek.Iso(day.Date)), ("department", o.Department), ("category", o.Category), ("status", status));
        var rate = c.ArrivalRate is { } r ? r.ToString("0.#", C) + "%" : "—";
        return new(today ? "Attendance today" : $"Attendance on {day.Date.ToString("d MMM yyyy", C)}", [
            new("Present", c.Present, "green", Link("present")),
            new("Late", c.Late, "amber", Link("late")),
            new("Absent (recorded)", c.Absent, "red", Link("absent")),
            new("Automatic absence", c.AutomaticAbsent, "slate", Link("absent")),
            new("Not recorded", c.NotRecorded, "muted", Link("none")),
        ], rate, "arrival rate");
    }

    /// <summary>Each school day of the period as shares of that day's expected staff (a day with none breaks the lines).</summary>
    public static LineChart Trend(HrOverview o)
    {
        var days = o.Trend.Days;
        double? S(HrDay d, int part) => d.Counts.Expected == 0 ? null : Math.Round(part * 100.0 / d.Counts.Expected, 2);
        var points = days.Select(d =>
        {
            var x = d.Counts;
            return new LinePoint(d.Date.ToString("d MMM", C), d.Date.ToString("dddd d MMM yyyy", C), x.Expected == 0
            ? ["No staff were expected on this day."]
            : [
                $"Expected staff: {x.Expected}", $"Present: {x.Present} ({Pct(x.Present, x.Expected)})", $"Late: {x.Late} ({Pct(x.Late, x.Expected)})",
                $"Absent (recorded): {x.Absent} ({Pct(x.Absent, x.Expected)})", $"Automatic absence: {x.AutomaticAbsent} ({Pct(x.AutomaticAbsent, x.Expected)})",
                $"Not recorded: {x.NotRecorded} ({Pct(x.NotRecorded, x.Expected)})",
            ], Query("/staff/attendance/history", ("period", "day"), ("date", SchoolWeek.Iso(d.Date)), ("department", o.Department), ("category", o.Category)));
        }).ToList();
        var t = o.Trend.Totals;
        return new("Attendance trend, share of expected staff per school day", points,
        [
            new("Present", "green", days.Select(d => S(d, d.Counts.Present)).ToList(), t.Present),
            new("Late", "amber", days.Select(d => S(d, d.Counts.Late)).ToList(), t.Late),
            new("Absent (recorded)", "red", days.Select(d => S(d, d.Counts.Absent)).ToList(), t.Absent),
            new("Automatic absence", "slate", days.Select(d => S(d, d.Counts.AutomaticAbsent)).ToList(), t.AutomaticAbsent),
            new("Not recorded", "muted", days.Select(d => S(d, d.Counts.NotRecorded)).ToList(), t.NotRecorded, Dashed: true),
        ]);
    }

    public static string BandTone(WorkloadStatus s) => s switch
    {
        WorkloadStatus.Available => "green", WorkloadStatus.NearCapacity => "amber", WorkloadStatus.Full => "orange", _ => "red",
    };

    /// <summary>Teachers by the Workload module's status bands (its configured maximum).</summary>
    public static IReadOnlyList<ChartSlice> Bands(HrWorkload w)
    {
        var week = SchoolWeek.Iso(w.Week);
        return
        [
            new("Available", w.Count(WorkloadStatus.Available), BandTone(WorkloadStatus.Available), $"/workload?week={week}&status=available"),
            new("Near capacity", w.Count(WorkloadStatus.NearCapacity), BandTone(WorkloadStatus.NearCapacity), $"/workload?week={week}&status=near"),
            new("Full", w.Count(WorkloadStatus.Full), BandTone(WorkloadStatus.Full), $"/workload?week={week}&status=full"),
            new("Over limit", w.Count(WorkloadStatus.OverLimit), BandTone(WorkloadStatus.OverLimit), $"/workload?week={week}&status=full"),
        ];
    }

    /// <summary>Average weekly periods per teacher by department, against the configured maximum.</summary>
    public static BarChart WorkloadByDepartment(HrWorkload w)
    {
        var week = SchoolWeek.Iso(w.Week);
        var rows = w.ByDepartment.Select(d => new BarRow(d.Name, d.Average, d.Average.ToString("0.#", C),
            $"/workload?week={week}", d.Average > w.Max ? "red" : d.Average >= Math.Max(0, w.Max - 4) ? "amber" : "violet",
            [$"{Ui.Plural(d.Teachers, "teacher", "teachers")} · {d.Periods} periods", $"Average {d.Average.ToString("0.#", C)} of {w.Max} per teacher",
             $"Full: {d.Full} · Over limit: {d.Over}"])).ToList();
        return new("Average weekly periods per teacher by department", rows, rows.Count == 0 ? 0 : rows.Max(r => r.Value), w.Max,
            $"Dashed line: the weekly maximum, {w.Max} periods (Settings → Workload).");
    }

    /// <summary>Active staff holding a current position, by organizational tier.</summary>
    public static BarChart Tiers(HrDashboard d)
    {
        var rows = d.Tiers.Select(t => new BarRow(t.Name, t.Holders, t.Holders.ToString(C), d.OrgChart, "indigo",
            [Ui.Plural(t.Holders, "position holder", "position holders"), Ui.Plural(t.Units, "unit", "units")])).ToList();
        return new("Staff across the organizational structure", rows, rows.Count == 0 ? 0 : rows.Max(r => r.Value));
    }
}

public static class HrDashboardDays
{
    /// <summary>
    /// The day the attendance donut shows: today when it is a school day with expected staff, otherwise the latest school day of
    /// the period that had expected staff (its records, never invented). Null when the period has none.
    /// </summary>
    public static HrDay? Shown(HrOverview o) =>
        o.AttendanceToday.IsSchoolDay && o.AttendanceToday.Counts.Expected > 0
            ? new HrDay(o.AttendanceToday.Date, o.AttendanceToday.Counts)
            : o.Trend.Days.LastOrDefault(d => d.Counts.Expected > 0 && d.Date < o.AttendanceToday.Date);
}
