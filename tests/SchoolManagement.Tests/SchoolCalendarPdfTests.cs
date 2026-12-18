using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using UglyToad.PdfPig;

namespace SchoolManagement.Tests;

/// <summary>
/// School Calendar → Download PDF: the selected year's whole calendar as A4 portrait pages — every month and every visible
/// event exactly once (hidden entries and other years left out), with a page-numbered footer, and no event line split
/// across pages, even in a month taller than a page. The calendar itself is only read.
/// </summary>
[Collection("db")]
public sealed class SchoolCalendarPdfTests(DbFixture fx)
{
    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Calendar PDF tester";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private static readonly DateOnly[] Starts = [new(2061, 8, 1), new(2061, 11, 1), new(2062, 1, 9), new(2062, 4, 2)];
    private static readonly DateOnly[] Ends = [new(2061, 10, 31), new(2062, 1, 8), new(2062, 4, 1), new(2062, 7, 31)];

    private const string LongTitle = "Whole-school Science, Technology, Engineering and Mathematics Exhibition with parent workshops, " +
        "student-led laboratory demonstrations, the robotics league final and the annual award ceremony in the main hall";
    private const string Arabic = "يوم اللغة العربية";
    private static readonly string LongNotes = string.Concat(Enumerable.Repeat("Bring the signed consent form and the project folder. ", 16)).Trim();

    private sealed record Year(int Id, string Name, string Unique);

    private async Task<Year> YearAsync(bool withEvents)
    {
        await using var db = fx.NewContext();
        var belongings = new BelongingsService(db, DbFixture.Timetable(db), new TestUser());
        var unique = DbFixture.Unique();
        var name = "PDF " + unique;
        var year = await belongings.CreateYearAsync(name);
        Assert.True(year.Succeeded);
        var quarters = (await belongings.YearsAsync()).Single(y => y.Id == year.EntityId).Quarters.OrderBy(q => q.Number).Select(q => q.Id).ToArray();
        var svc = new SchoolCalendarService(db);
        for (var i = 0; i < 4; i++) Assert.True((await svc.UpdateQuarterDatesAsync(quarters[i], Starts[i], Ends[i])).Succeeded);
        var id = year.EntityId!.Value;
        if (!withEvents) return new Year(id, name, unique);

        async Task Event(string title, DateOnly? start, DateOnly? end, DateOnly listMonth, CalendarColor color = CalendarColor.None,
            string? accent = null, bool confirm = false, string? notes = null, bool hidden = false, string? label = null)
        {
            var r = await svc.SaveEventAsync(null, id, new CalendarEventInput(title, start, end, label, listMonth, color, accent, confirm, notes, 10, hidden));
            Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
        }
        await Event(LongTitle, new(2061, 9, 14), null, new(2061, 9, 1), CalendarColor.Blue, notes: LongNotes);
        await Event(Arabic, new(2061, 12, 18), null, new(2061, 12, 1), CalendarColor.Green);
        await Event($"Midterm {unique}", new(2061, 10, 28), new(2061, 11, 3), new(2061, 10, 1), CalendarColor.Yellow);   // crosses months
        await Event($"Fire Drill / Project {unique}", new(2061, 10, 12), null, new(2061, 10, 1), CalendarColor.Red, accent: "Fire Drill");
        await Event($"Trip to confirm {unique}", null, null, new(2062, 2, 1), confirm: true);                              // undated
        await Event($"Hidden rehearsal {unique}", new(2062, 2, 10), null, new(2062, 2, 1), hidden: true);
        await Event($"After the year {unique}", new(2062, 8, 5), null, new(2062, 8, 1));                                   // outside the months
        // A month taller than one A4 page: 45 lines in March.
        for (var i = 1; i <= 45; i++)
            await Event($"March line {i:00} {unique}", new(2062, 3, 1 + (i - 1) % 31), null, new(2062, 3, 1), i % 3 == 0 ? CalendarColor.DarkTeal : CalendarColor.None);
        Assert.True((await svc.SetMarkAsync(id, new(2061, 9, 14), CalendarColor.Blue)).Succeeded);
        return new Year(id, name, unique);
    }

    private static string Squash(string s) => Regex.Replace(s, @"\s+", "");

    [Fact]
    public async Task The_whole_year_downloads_as_A4_portrait_pages_with_every_event_once_and_none_split()
    {
        var year = await YearAsync(withEvents: true);
        var other = await YearAsync(withEvents: false);
        await using (var db = fx.NewContext())
            Assert.True((await new SchoolCalendarService(db).SaveEventAsync(null, other.Id,
                new CalendarEventInput($"Other year only {year.Unique}", new(2061, 9, 20), null, null, null, CalendarColor.None, null, false, null, 1, false))).Succeeded);
        int events, marks;
        await using (var db = fx.NewContext()) (events, marks) = (db.SchoolCalendarEvents.Count(), db.SchoolCalendarMarks.Count());

        var client = fx.Factory.CreateClient();
        Assert.Contains($"href=\"/school-calendar/pdf?year={year.Id}\" download", await client.GetStringAsync($"/school-calendar?year={year.Id}"));

        var response = await client.GetAsync($"/school-calendar/pdf?year={year.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"School_Calendar_PDF_{year.Unique}.pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));

        var bytes = await response.Content.ReadAsByteArrayAsync();
        using var pdf = PdfDocument.Open(bytes);
        var pages = pdf.GetPages().ToList();
        Assert.True(pages.Count >= 3);
        Assert.All(pages, p => { Assert.Equal(595, p.Width, 1.0); Assert.Equal(842, p.Height, 1.0); }); // A4 portrait
        var texts = pages.Select(p => Squash(p.Text)).ToList();
        var all = string.Concat(texts);

        // Header on the first page, compact header and "Page x of n" on every page.
        Assert.Contains(Squash("School Calendar"), texts[0]);
        Assert.Contains(Squash("Academic Year Events & Important Dates"), texts[0]);
        for (var i = 0; i < pages.Count; i++) Assert.Contains($"Page{i + 1}of{pages.Count}", texts[i]);
        Assert.All(texts.Skip(1), t => Assert.Contains("AcademicYear", t));

        // The header's one information row, each fact once; no quarters anywhere and no colour key.
        Assert.Contains(Squash("Coverage: Aug 2061 – Jul 2062"), texts[0]);
        Assert.Contains(Squash("12 Months"), texts[0]);
        Assert.Single(Regex.Matches(all, "Exported:"));
        Assert.DoesNotContain("QUARTER", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Squash("1 Aug – 31 Oct 2061"), all);
        Assert.DoesNotContain("COLOURKEY", all, StringComparison.OrdinalIgnoreCase);

        // All twelve months, each once — except the oversized March, whose heading is repeated, marked continued, on its next page.
        foreach (var m in Enumerable.Range(0, 12).Select(i => new DateOnly(2061, 8, 1).AddMonths(i)))
            Assert.Equal(m.Month == 3 ? 2 : 1, Regex.Matches(all, Regex.Escape(m.ToString("MMMMyyyy", System.Globalization.CultureInfo.InvariantCulture))).Count);
        Assert.Single(Regex.Matches(all, "CONTINUED"));

        // Every visible event exactly once, never split between two pages; hidden entries and other years stay out.
        var whole = new[] { LongTitle, LongNotes, $"Midterm {year.Unique}", $"Trip to confirm {year.Unique}", $"After the year {year.Unique}", $"Project {year.Unique}" }
            .Concat(Enumerable.Range(1, 45).Select(i => $"March line {i:00} {year.Unique}"));
        foreach (var t in whole)
        {
            Assert.Equal(1, texts.Sum(p => Regex.Matches(p, Regex.Escape(Squash(t))).Count));
        }
        Assert.DoesNotContain(Squash($"Hidden rehearsal {year.Unique}"), all);
        Assert.DoesNotContain(Squash($"Other year only {year.Unique}"), all);

        // The cross-month range, the flag, the outside-month entry and the Arabic title (in the bundled Arabic font).
        Assert.Contains(Squash("28 Oct – 3 Nov"), all);
        Assert.Contains("TOCONFIRM", all);
        Assert.Contains("Otherdates", all);
        Assert.Contains(pages.SelectMany(p => p.Letters), l => l.FontName?.Contains("NotoSansArabic", StringComparison.Ordinal) == true);

        // The oversized March runs over more than one page, but its lines stay whole and in date order (line 31, on the
        // 31st, is the month's last line; lines 32–45 fall on the 1st–14th).
        var first = texts.FindIndex(p => p.Contains(Squash($"March line 01 {year.Unique}")));
        var last = texts.FindIndex(p => p.Contains(Squash($"March line 31 {year.Unique}")));
        Assert.True(last > first);
        Assert.Contains("March2062", texts[first]);

        // Read only: nothing in the calendar changed.
        await using (var db = fx.NewContext())
        {
            Assert.Equal(events, db.SchoolCalendarEvents.Count());
            Assert.Equal(marks, db.SchoolCalendarMarks.Count());
        }
    }

    [Fact]
    public async Task An_unknown_year_goes_back_to_the_calendar_instead_of_another_years_pdf()
    {
        var client = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/school-calendar/pdf?year=987654");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/school-calendar", response.Headers.Location?.ToString());
    }
}
