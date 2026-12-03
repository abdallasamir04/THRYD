using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;

namespace SchoolManagement.Tests;

/// <summary>
/// The Student Checklist (Personal / Academic Belongings) finds the quarter of a date from the School Calendar. A quarter holds
/// the dates of its School Calendar (the school's approved quarters, back to back through the year), or its 8 school weeks
/// while those are not set. The year below mirrors the development database's 2026–2027 setup eleven years on (2037–2038 has
/// the same weekdays): School Calendar quarters 1 Aug – 31 Oct, 1 Nov – 9 Jan, 10 Jan – 3 Apr, 4 Apr – 31 Jul, and 8-week dates
/// with gaps between them (Q1 ends Thu 26 Nov, Q2 starts Sun 6 Dec). 3 December (a Thursday, the gap) is in Quarter 2.
/// </summary>
[Collection("db")]
public sealed class BelongingsQuarterDetectionTests(DbFixture fx)
{
    private const int Shift = 11; // 2026–2027 → 2037–2038
    private static DateOnly D(int year, int month, int day) => new(year + Shift, month, day);

    private static readonly (DateOnly Start, DateOnly End)[] EightWeeks =
        [(D(2026, 10, 4), D(2026, 11, 26)), (D(2026, 12, 6), D(2027, 1, 28)), (D(2027, 2, 9), D(2027, 4, 1)), (D(2027, 4, 11), D(2027, 6, 2))];
    private static readonly (DateOnly Start, DateOnly End)[] SchoolCalendar =
        [(D(2026, 8, 1), D(2026, 10, 31)), (D(2026, 11, 1), D(2027, 1, 9)), (D(2027, 1, 10), D(2027, 4, 3)), (D(2027, 4, 4), D(2027, 7, 31))];

    private static readonly DateOnly Dec3 = D(2026, 12, 3);

    private sealed class FixedClock(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private static SchoolTimeService CairoAt(DateOnly day, int h, int m)
    {
        var local = day.ToDateTime(new TimeOnly(h, m));
        var offset = TimeZoneInfo.FindSystemTimeZoneById(SchoolTimeService.DefaultTimeZoneId).GetUtcOffset(local);
        return new(new FixedClock(new DateTimeOffset(local, offset)), SchoolTimeService.DefaultTimeZoneId);
    }

    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Test runner";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private static BelongingsService Calendar(SchoolDbContext db) => new(db, DbFixture.Timetable(db), new TestUser());
    private static BelongingsDailyService Daily(SchoolDbContext db, ISchoolTimeService time) => new(db, new TestUser(), DbFixture.SessionsAt(db, time), time);

    private async Task<(int ClassId, int[] Students)> ClassAsync(int students)
    {
        var classId = await fx.NewClassAsync();
        var ids = new List<int>();
        for (var i = 0; i < students; i++) ids.Add((await fx.NewStudentAsync(classId)).Id);
        await using var db = fx.NewContext();
        await db.Students.Where(s => ids.Contains(s.Id)).ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedAt, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        return (classId, ids.ToArray());
    }

    /// <summary>A year with four quarters: 8-week dates always, School Calendar dates when given.</summary>
    private static async Task<(int YearId, string Name, int[] Quarters)> YearAsync(SchoolDbContext db, (DateOnly, DateOnly)[] weeks, (DateOnly, DateOnly)[]? calendar)
    {
        var name = "Year " + DbFixture.Unique();
        var year = await Calendar(db).CreateYearAsync(name);
        Assert.True(year.Succeeded);
        var ids = await db.AcademicQuarters.Where(q => q.AcademicYearId == year.EntityId).OrderBy(q => q.Number).Select(q => q.Id).ToArrayAsync();
        for (var i = 0; i < weeks.Length; i++)
        {
            var r = await Calendar(db).UpdateQuarterAsync(ids[i], $"Quarter {i + 1}", weeks[i].Item1, weeks[i].Item2);
            Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
            if (calendar is not null)
                Assert.True((await new SchoolCalendarService(db).UpdateQuarterDatesAsync(ids[i], calendar[i].Item1, calendar[i].Item2)).Succeeded);
        }
        return (year.EntityId!.Value, name, ids);
    }

    [Fact]
    public async Task A_date_between_the_8_week_ranges_belongs_to_its_School_Calendar_quarter_and_can_be_recorded()
    {
        await using var db = fx.NewContext();
        var (yearId, yearName, q) = await YearAsync(db, EightWeeks, SchoolCalendar);
        var (classId, s) = await ClassAsync(3);
        var svc = Daily(db, CairoAt(Dec3, 9, 0));

        // 3 December: detected from the date alone, shown with its year; the checklist is usable.
        var page = (await svc.PersonalClassAsync(classId, Dec3))!;
        Assert.Equal(("Quarter 2", yearName), (page.Quarter, page.YearName));
        Assert.True(page.InQuarter);
        Assert.True(page.CanRecord);
        var academic = (await svc.AcademicClassAsync(classId, Dec3, null))!;
        Assert.Equal(("Quarter 2", yearName), (academic.Quarter, academic.YearName));

        // Saving works, and the record is linked to Quarter 2.
        var r = await svc.SetPersonalAsync(s[0], Dec3, "Jacket", ItemStatus.Green);
        Assert.True(r.Saved, r.Message);
        Assert.True((await svc.PersonalAllAvailableAsync(s[0], Dec3)).Row!.Complete);
        Assert.Equal(q[1], await db.BelongingsRecords.Where(x => x.StudentId == s[0] && x.Date == Dec3).Select(x => x.AcademicQuarterId).SingleAsync());

        // Earlier dates map to their own quarters, by the School Calendar (15 Nov is printed in Quarter 2, even though the
        // 8-week dates of Quarter 1 run to 26 Nov; 15 Sep is in Quarter 1 before its 8 weeks start).
        foreach (var (date, number) in new[] { (D(2026, 9, 15), 1), (D(2026, 10, 20), 1), (D(2026, 11, 15), 2), (D(2026, 11, 30), 2) })
        {
            Assert.Equal($"Quarter {number}", (await svc.PersonalClassAsync(classId, date))!.Quarter);
            var saved = await svc.SetPersonalAsync(s[1], date, "SchoolBag", ItemStatus.Red);
            Assert.True(saved.Saved, $"{date}: {saved.Message}");
            Assert.Equal(q[number - 1], await db.BelongingsRecords.Where(x => x.StudentId == s[1] && x.Date == date).Select(x => x.AcademicQuarterId).SingleAsync());
        }

        // Later dates of the year (shown, not yet recordable: future) and their quarters.
        Assert.Equal("Quarter 3", (await svc.PersonalClassAsync(classId, D(2027, 2, 2)))!.Quarter);   // before Q3's 8 weeks
        Assert.Equal("Quarter 4", (await svc.PersonalClassAsync(classId, D(2027, 7, 13)))!.Quarter);  // after Q4's 8 weeks

        // A date outside every quarter is refused with the reason, and the page says so.
        var before = D(2026, 7, 20);
        var outside = await Daily(db, CairoAt(Dec3, 9, 0)).SetPersonalAsync(s[2], before, "Jacket", ItemStatus.Green);
        Assert.False(outside.Saved);
        Assert.Contains("not inside any quarter", outside.Message);
        var outsidePage = (await svc.PersonalClassAsync(classId, before))!;
        Assert.Null(outsidePage.Quarter);
        Assert.False(outsidePage.CanRecord);
        Assert.False(await db.BelongingsRecords.AnyAsync(x => x.StudentId == s[2]));

        // History: the quarter filter holds exactly the records linked to the quarter.
        var history = new BelongingsHistoryService(db, Calendar(db), CairoAt(Dec3, 9, 0));
        foreach (var (quarterId, expected) in new[] { (q[0], 2), (q[1], 3) })
        {
            var query = new BelongingsQuery { YearId = yearId, Period = "quarter", QuarterId = quarterId, ClassId = classId };
            var report = await history.PersonalAsync(query);
            Assert.Equal(expected, report.Total);
            var linked = await db.BelongingsRecords.Where(x => x.SchoolClassId == classId && x.AcademicQuarterId == quarterId).CountAsync();
            Assert.Equal(linked, report.Total);
        }

        // Editing the quarter (as the Academic Calendar form does) still works with a record on 3 December; School Calendar
        // dates that would leave a saved record out are refused.
        Assert.True((await Calendar(db).UpdateQuarterAsync(q[1], "Quarter 2", EightWeeks[1].Start, EightWeeks[1].End)).Succeeded);
        var narrowed = await new SchoolCalendarService(db).UpdateQuarterDatesAsync(q[1], D(2026, 12, 6), SchoolCalendar[1].End);
        Assert.False(narrowed.Succeeded);
        Assert.Contains("outside", narrowed.Errors.Single().Value);
        Assert.True((await new SchoolCalendarService(db).UpdateQuarterDatesAsync(q[1], SchoolCalendar[1].Start, SchoolCalendar[1].End)).Succeeded);
    }

    [Fact]
    public async Task A_year_without_School_Calendar_dates_keeps_its_8_week_quarters()
    {
        await using var db = fx.NewContext();
        var (_, yearName, q) = await YearAsync(db, [(new(2039, 1, 9), new(2039, 3, 3))], null);
        var (classId, s) = await ClassAsync(1);
        var svc = Daily(db, CairoAt(new(2039, 3, 15), 9, 0));

        var inside = new DateOnly(2039, 2, 15);
        Assert.Equal(("Quarter 1", yearName), ((await svc.PersonalClassAsync(classId, inside))!.Quarter, (await svc.PersonalClassAsync(classId, inside))!.YearName));
        Assert.True((await svc.SetPersonalAsync(s[0], inside, "Jacket", ItemStatus.Green)).Saved);
        Assert.Equal(q[0], await db.BelongingsRecords.Where(x => x.StudentId == s[0] && x.Date == inside).Select(x => x.AcademicQuarterId).SingleAsync());

        // After its 8 weeks: outside every quarter.
        var after = new DateOnly(2039, 3, 15);
        Assert.Null((await svc.PersonalClassAsync(classId, after))!.Quarter);
        Assert.Contains("not inside any quarter", (await svc.SetPersonalAsync(s[0], after, "Jacket", ItemStatus.Green)).Message);
    }
}
