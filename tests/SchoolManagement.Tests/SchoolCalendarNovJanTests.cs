using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;

namespace SchoolManagement.Tests;

/// <summary>
/// November 2026 – January 2027 of the printed 2026/2027 teachers' calendar, as confirmed by the school: the events, their
/// list colours and the coloured date cells, which differ where the print differs (13 December, 10 and 25 January).
/// </summary>
[Collection("db")]
public sealed class SchoolCalendarNovJanTests(DbFixture fx)
{
    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Calendar tester";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private const CalendarColor None = CalendarColor.None, Green = CalendarColor.Green, Blue = CalendarColor.Blue,
        Pink = CalendarColor.Pink, Red = CalendarColor.Red, Yellow = CalendarColor.Yellow, Gray = CalendarColor.Gray;

    private static readonly (string Date, string Title, CalendarColor Color)[] November =
    [
        ("1", "Start of Q2", Blue),
        ("12", "Q2 Project Proposal Submission", Green),
        ("16", "Career Day", None),
        ("19", "PTC", Pink),
        ("22–26", "Reading Week", None),
        ("30", "International Day", None),
    ];
    private static readonly (string Date, string Title, CalendarColor Color)[] December =
    [
        ("2", "Mock Exams Submission", Green),
        ("3", "Fire Drill", Red),
        ("6", "Q2 Exams Submission", Green),
        ("8", "Q3 Curriculum Map Submission", Green),
        ("13", "Q2 Projects Submission", Green),
        ("13–15", "Revision", None),
        ("15", "Arabic Day", None),
        ("16–22", "Q2 Exams", Yellow),
        ("22", "Xmas Bazaar", None),
        ("23", "Q3 Lesson Plans Submission", None),
        ("27–31", "Xmas Break", None),
    ];
    private static readonly (string Date, string Title, CalendarColor Color)[] January =
    [
        ("1–9", "Xmas Break", None),
        ("10", "Start of Q3", None),
        ("11–14", "Environmental Awareness", None),
        ("12", "Science Fair Proposal Submission", Green),
        ("13", "Quiz 1 Submission", Green),
        ("21", "Science Fair", None),
        ("25", "National Police Day", Gray),
        ("26", "International Day of Education (UN)", None),
        ("28", "National Police Day Off", None),
    ];

    private async Task<int> LoadedYearAsync()
    {
        await using var db = fx.NewContext();
        var year = await new BelongingsService(db, DbFixture.Timetable(db), new TestUser()).CreateYearAsync("2026–2027 " + DbFixture.Unique());
        Assert.True(year.Succeeded);
        Assert.True((await new SchoolCalendarService(db).LoadReferenceAsync(year.EntityId!.Value)).Result.Succeeded);
        return year.EntityId!.Value;
    }

    [Fact]
    public async Task November_to_January_list_exactly_the_confirmed_events_and_colour_only_the_printed_dates()
    {
        var yearId = await LoadedYearAsync();
        await using var db = fx.NewContext();
        var page = await new SchoolCalendarService(db).PageAsync(yearId);
        CalendarMonth Month(int y, int m) => page.Months.Single(x => x.Month == new DateOnly(y, m, 1));

        foreach (var (y, m, lines) in new[] { (2026, 11, November), (2026, 12, December), (2027, 1, January) })
            Assert.Equal(lines.Select(e => (e.Date, e.Title, e.Color)),
                Month(y, m).Rows.Select(r => (r.DateText, r.Event.Title, r.Event.Color)));

        // Each event once: no "continued" lines (the Reunion Break of 31 Jan – 4 Feb is listed under February only).
        Assert.DoesNotContain(page.Months.SelectMany(x => x.Rows), r => r.Continuation);
        Assert.DoesNotContain(Month(2027, 1).Rows, r => r.Event.Title == "Reunion Break");
        Assert.Contains(Month(2027, 2).Rows, r => r.Event.Title == "Reunion Break");

        // Date cells: exactly the printed ones (13 December green in the list only; 10 January blue on the date only).
        var cells = new[] { Month(2026, 11), Month(2026, 12), Month(2027, 1) }.SelectMany(x => x.Weeks).SelectMany(w => w)
            .Where(d => d.InMonth && d.Color != None).ToDictionary(d => d.Date, d => d.Color);
        var expected = new Dictionary<DateOnly, CalendarColor>
        {
            [new(2026, 11, 1)] = Blue, [new(2026, 11, 12)] = Green,
            [new(2026, 12, 2)] = Green, [new(2026, 12, 3)] = Red, [new(2026, 12, 6)] = Green, [new(2026, 12, 8)] = Green,
            [new(2026, 12, 16)] = Yellow, [new(2026, 12, 17)] = Yellow, [new(2026, 12, 20)] = Yellow, [new(2026, 12, 21)] = Yellow, [new(2026, 12, 22)] = Yellow,
            [new(2027, 1, 10)] = Blue, [new(2027, 1, 12)] = Green, [new(2027, 1, 13)] = Green,
        };
        Assert.Equal(expected.OrderBy(k => k.Key), cells.OrderBy(k => k.Key));
    }

    private sealed class FixedClock(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    /// <summary>
    /// The page as the calendar renders it when the school's "today" is <paramref name="today"/> (10:00 Cairo time), whatever
    /// day the tests run on. Only the calendar service gets the fixed clock: the app-wide school clock is left alone.
    /// </summary>
    private async Task<string> PageOnAsync(int yearId, DateOnly today)
    {
        var clock = new SchoolTimeService(new FixedClock(new DateTimeOffset(today.ToDateTime(new TimeOnly(10, 0)), TimeSpan.FromHours(2))));
        Assert.Equal(today, clock.Today);
        var host = fx.Factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.AddScoped<ISchoolCalendarService>(sp => new SchoolCalendarService(sp.GetRequiredService<SchoolDbContext>(), clock))));
        return WebUtility.HtmlDecode(await host.CreateClient().GetStringAsync($"/school-calendar?year={yearId}"));
    }

    [Fact]
    public async Task The_page_keeps_list_and_date_colours_apart()
    {
        var yearId = await LoadedYearAsync();
        // A day inside the printed months that the assertions below do not pin, so the page is the same on every run day.
        var today = new DateOnly(2026, 12, 15);
        var html = await PageOnAsync(yearId, today);

        // Today's cell (and only it) carries the today style, next to its own colour classes.
        Assert.Single(Regex.Matches(html, "<td class=\"sc-day[^\"]*\\bis-today\\b"));
        Assert.Matches("<td class=\"sc-day[^\"]*\\bis-today\\b[^\"]*\">\\s*<a[^>]*aria-label=\"Tuesday 15 December 2026", html);
        string Month(string id) => Regex.Match(html, $"<article class=\"sc-month\" id=\"m-{id}\".*?</article>", RegexOptions.Singleline).Value;
        int Lines(string month) => Regex.Matches(month, "<li class=\"sc-ev").Count;
        Assert.Equal(6, Lines(Month("2026-11")));
        Assert.Equal(11, Lines(Month("2026-12")));
        Assert.Equal(9, Lines(Month("2027-01")));
        Assert.DoesNotContain("sc-day__dot", html);

        // 13 December: green line, plain date cell.
        Assert.Matches("<li class=\"sc-ev is-colored sc-c-green\">\\s*<a[^>]*>\\s*<span class=\"sc-ev__date\">13</span>", Month("2026-12"));
        Assert.Matches("<td class=\"sc-day has-events\">\\s*<a[^>]*aria-label=\"Sunday 13 December 2026:", Month("2026-12"));
        // 10 January: plain line, blue date cell. 25 January: grey line.
        Assert.Matches("<li class=\"sc-ev\">\\s*<a[^>]*>\\s*<span class=\"sc-ev__date\">10</span>", Month("2027-01"));
        Assert.Matches("<td class=\"sc-day is-marked sc-c-blue has-events\">\\s*<a[^>]*aria-label=\"Sunday 10 January 2027:", Month("2027-01"));
        Assert.Matches("<li class=\"sc-ev is-colored sc-c-gray\">\\s*<a[^>]*>\\s*<span class=\"sc-ev__date\">25</span>", Month("2027-01"));
    }
}
