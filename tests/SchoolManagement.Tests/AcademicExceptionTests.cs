using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Pdf;

namespace SchoolManagement.Tests;

/// <summary>
/// Academic Belongings recorded by exception: every student has Book, Copy Book and Homework (delivered on time) by default;
/// teachers record only missing or late items. Service tests run on a fixed Cairo clock in a 2035 quarter (a class with Math
/// 8:00–8:45 and English 8:50–9:35 on Mondays); the HTTP test on a past 2026 Monday (the app runs on the real clock).
/// </summary>
[Collection("db")]
public sealed partial class AcademicExceptionTests(DbFixture fx) : IAsyncLifetime
{
    private static readonly DateOnly QStart = new(2035, 1, 7), QEnd = new(2035, 3, 1);
    private static readonly DateOnly Monday = new(2035, 1, 22);
    private readonly List<(int ClassId, int[] Lessons)> _timetables = [];

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Removes this test's lessons and class-only periods (and the checks on them) so other tests never see them.</summary>
    public async Task DisposeAsync()
    {
        await using var db = fx.NewContext();
        foreach (var (classId, lessons) in _timetables)
        {
            var rows = await db.AcademicMaterialRecords.Where(m => m.TimetableAssignmentId != null && lessons.Contains(m.TimetableAssignmentId.Value)).Select(m => m.Id).ToListAsync();
            await db.BelongingsChanges.Where(c => c.AcademicMaterialRecordId != null && rows.Contains(c.AcademicMaterialRecordId.Value)).ExecuteDeleteAsync();
            await db.AcademicMaterialRecords.Where(m => rows.Contains(m.Id)).ExecuteDeleteAsync();
            await db.TimetableAssignments.Where(t => lessons.Contains(t.Id)).ExecuteDeleteAsync();
            await db.TimeSlots.Where(t => t.SchoolClassId == classId).ExecuteDeleteAsync();
        }
    }

    // ------------------------------------------------------------------ helpers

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

    private static BelongingsDailyService Daily(SchoolDbContext db, ISchoolTimeService time) => new(db, new TestUser(), DbFixture.SessionsAt(db, time), time);
    private static BelongingsHistoryService History(SchoolDbContext db, ISchoolTimeService time) => new(db, new BelongingsService(db, DbFixture.Timetable(db), new TestUser()), time);

    /// <summary>A year whose first quarter has these dates (shared by the tests of a run).</summary>
    private async Task QuarterAsync(DateOnly start, DateOnly end)
    {
        await using var db = fx.NewContext();
        if (await db.AcademicQuarters.AnyAsync(q => q.StartDate == start)) return;
        var svc = new BelongingsService(db, DbFixture.Timetable(db), new TestUser());
        var year = await svc.CreateYearAsync("Year " + DbFixture.Unique());
        Assert.True(year.Succeeded);
        var q1 = (await svc.YearsAsync()).Single(y => y.Id == year.EntityId).Quarters.Single(q => q.Number == 1);
        var r = await svc.UpdateQuarterAsync(q1.Id, "Quarter 1", start, end);
        Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
    }

    private sealed record Timetable(int ClassId, int[] Students, int Math, int English);

    /// <summary>A class of three with its own Monday periods: P1 08:00–08:45 Math, P2 08:50–09:35 English.</summary>
    private async Task<Timetable> TimetableAsync(DateOnly day)
    {
        var classId = await fx.NewClassAsync();
        var ids = new List<int>();
        for (var i = 0; i < 3; i++) ids.Add((await fx.NewStudentAsync(classId)).Id);
        var (teacher, _) = await fx.NewTeacherAsync();
        await using var db = fx.NewContext();
        await db.Students.Where(s => ids.Contains(s.Id)).ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedAt, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        var department = await db.Departments.Select(d => d.Id).FirstAsync();
        var slots = new[] { (1, new TimeOnly(8, 0), new TimeOnly(8, 45)), (2, new TimeOnly(8, 50), new TimeOnly(9, 35)) }
            .Select(x => new TimeSlot { Number = x.Item1, Name = $"Period {x.Item1}", StartTime = x.Item2, EndTime = x.Item3, IsActive = true, SchoolClassId = classId, ReplacesTimeSlotId = x.Item1 })
            .ToList();
        db.TimeSlots.AddRange(slots);
        await db.SaveChangesAsync();
        TimetableAssignment Lesson(TimeSlot slot, string subject) => new()
        {
            SchoolClassId = classId, Day = DayOfWeek.Monday, TimeSlotId = slot.Id, DepartmentId = department, Subject = subject,
            TeacherId = teacher, StartsOn = SchoolWeek.StartOf(day), CreatedBy = "Test",
        };
        var lessons = new[] { Lesson(slots[0], "Math"), Lesson(slots[1], "English") };
        db.TimetableAssignments.AddRange(lessons);
        await db.SaveChangesAsync();
        _timetables.Add((classId, lessons.Select(l => l.Id).ToArray()));
        return new Timetable(classId, ids.ToArray(), lessons[0].Id, lessons[1].Id);
    }

    private static Task<List<AcademicMaterialRecord>> RowsAsync(SchoolDbContext db, int lesson) =>
        db.AcademicMaterialRecords.AsNoTracking().Include(m => m.Record).Where(m => m.TimetableAssignmentId == lesson).ToListAsync();

    // ------------------------------------------------------------------ 1–2. compliant by default; records only for exceptions

    [Fact]
    public async Task Every_student_is_compliant_by_default_and_only_exceptions_create_records()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));

        // No click at all: the lesson in progress opens with every student compliant on all three items.
        var page = (await svc.AcademicClassAsync(t.ClassId, Monday, null))!;
        Assert.Equal(t.English, page.Lesson!.Lesson.SessionId);
        Assert.True(page.CanRecord);
        Assert.Equal((3, 3, 0), (page.Counts.Students, page.Counts.Compliant, page.Counts.WithExceptions));
        Assert.All(page.Rows, r => Assert.Equal((false, (ItemStatus?)null, (ItemStatus?)null, (HomeworkStatus?)null), (r.HasException, r.Book, r.CopyBook, r.Homework)));
        Assert.Equal("No exceptions", (await svc.AcademicClassesAsync(Monday)).Single(c => c.Card.ClassId == t.ClassId).Exceptions == 0 ? "No exceptions" : "?");
        Assert.Empty(await RowsAsync(db, t.English));

        // One exception: one row for that student only; the other two stay compliant with nothing stored.
        var r = await svc.SetAcademicAsync(t.English, Monday, t.Students[0], "CopyBook", ItemStatus.Red);
        Assert.True(r.Saved, r.Message);
        Assert.Equal((3, 2, 1), (r.Counts!.Students, r.Counts.Compliant, r.Counts.WithExceptions));
        var stored = Assert.Single(await RowsAsync(db, t.English));
        Assert.Equal(t.Students[0], stored.Record.StudentId);
        Assert.Equal(1, (await svc.AcademicClassesAsync(Monday)).Single(c => c.Card.ClassId == t.ClassId).Exceptions);
    }

    // ------------------------------------------------------------------ 3–4. independent items; several per student

    [Fact]
    public async Task Book_Copy_Book_and_Homework_are_independent_and_one_student_can_have_several_exceptions()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));
        var (ahmed, mohamed, ali) = (t.Students[0], t.Students[1], t.Students[2]);

        Assert.True((await svc.SetAcademicAsync(t.English, Monday, ahmed, "CopyBook", ItemStatus.Red)).Saved);     // Ahmed → Copy Book missing
        Assert.True((await svc.SetAcademicAsync(t.English, Monday, mohamed, "Book", ItemStatus.Red)).Saved);       // Mohamed → Book missing
        Assert.True((await svc.SetHomeworkAsync(t.English, Monday, ali, HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 55, 0), null)).Saved); // Ali → late
        var r = await svc.SetHomeworkAsync(t.English, Monday, ahmed, HomeworkStatus.NotDelivered, null, null);     // Ahmed → also not delivered
        Assert.True(r.Saved, r.Message);

        // Each item kept on its own: recording one never touched the others.
        var rows = (await RowsAsync(db, t.English)).ToDictionary(m => m.Record.StudentId);
        Assert.Equal(3, rows.Count); // one row per student and lesson, however many items
        Assert.Equal(((ItemStatus?)null, (ItemStatus?)ItemStatus.Red, (HomeworkStatus?)HomeworkStatus.NotDelivered), (rows[ahmed].Book, rows[ahmed].CopyBook, rows[ahmed].Homework));
        Assert.Equal(((ItemStatus?)ItemStatus.Red, (ItemStatus?)null, (HomeworkStatus?)null), (rows[mohamed].Book, rows[mohamed].CopyBook, rows[mohamed].Homework));
        Assert.Equal(((ItemStatus?)null, (ItemStatus?)null, (HomeworkStatus?)HomeworkStatus.Late), (rows[ali].Book, rows[ali].CopyBook, rows[ali].Homework));

        // The page: Ahmed has two exceptions but counts once among the students with exceptions.
        var page = (await svc.AcademicClassAsync(t.ClassId, Monday, null))!;
        Assert.Equal(["Copy Book missing", "Homework not delivered"], page.Rows.Single(x => x.StudentId == ahmed).Exceptions);
        var k = page.Counts;
        Assert.Equal((3, 0, 3, 1, 1, 1, 1), (k.Students, k.Compliant, k.WithExceptions, k.BookMissing, k.CopyBookMissing, k.HomeworkLate, k.HomeworkNotDelivered));

        // The other lesson of the day is untouched: everyone compliant there.
        Assert.Equal(0, (await svc.AcademicClassAsync(t.ClassId, Monday, t.Math))!.Counts.WithExceptions);
    }

    // ------------------------------------------------------------------ 5–6. homework details

    [Fact]
    public async Task Late_homework_keeps_the_actual_hand_in_time_and_Not_delivered_takes_none()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));
        var s = t.Students[0];

        // Late needs a real hand-in time: on or after the lesson's date, not in the future (school clock: 9:00).
        Assert.Contains("handed in", (await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.Late, null, null)).Message);
        Assert.Contains("future", (await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.Late, new DateTime(2035, 1, 22, 9, 30, 0), null)).Message);
        Assert.Contains("before the lesson", (await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.Late, new DateTime(2035, 1, 21, 18, 0, 0), null)).Message);
        Assert.Empty(await RowsAsync(db, t.Math));

        var r = await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 40, 0), "Brought it after the bell");
        Assert.True(r.Saved, r.Message);
        Assert.EndsWith("· Math · Homework: Late · handed in Mon 22 Jan 2035, 8:40 AM.", r.Message);
        var row = Assert.Single(await RowsAsync(db, t.Math));
        Assert.Equal((HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 40, 0), "Brought it after the bell"), (row.Homework!.Value, row.HomeworkSubmittedAt!.Value, row.HomeworkNote));
        Assert.Equal("Already saved.", (await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 40, 0), "Brought it after the bell")).Message);

        // Not delivered: no hand-in time (one sent anyway is not kept), an optional note; the change is a correction.
        r = await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.NotDelivered, new DateTime(2035, 1, 22, 8, 50, 0), null);
        Assert.True(r.Saved, r.Message);
        row = Assert.Single(await RowsAsync(db, t.Math));
        Assert.Equal((HomeworkStatus.NotDelivered, (DateTime?)null, (string?)null), (row.Homework!.Value, row.HomeworkSubmittedAt, row.HomeworkNote));
        var changes = await db.BelongingsChanges.AsNoTracking().Where(c => c.AcademicMaterialRecordId == row.Id).OrderBy(c => c.Id).ToListAsync();
        Assert.Contains(changes, c => c.Item == "Homework" && c.Before == "Late · handed in Mon 22 Jan 2035, 8:40 AM" && c.After == "Not delivered");
        Assert.Contains(changes, c => c.Item == "Homework note" && c.Before == "Brought it after the bell" && c.After == null);
        Assert.True((await svc.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.NotDelivered, null, "Left at home")).Saved);
        Assert.Equal("Left at home", (await RowsAsync(db, t.Math)).Single().HomeworkNote);

        // The database itself refuses a Late homework without a hand-in time, and a time on anything but Late.
        await Assert.ThrowsAnyAsync<Exception>(() => db.AcademicMaterialRecords.Where(m => m.Id == row.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.Homework, HomeworkStatus.Late).SetProperty(m => m.HomeworkSubmittedAt, (DateTime?)null)));
        await Assert.ThrowsAnyAsync<Exception>(() => db.AcademicMaterialRecords.Where(m => m.Id == row.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.HomeworkSubmittedAt, new DateTime(2035, 1, 22, 8, 0, 0))));
    }

    // ------------------------------------------------------------------ 7. clearing restores the default

    [Fact]
    public async Task Clearing_an_exception_restores_the_default_and_keeps_the_correction()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));
        var s = t.Students[0];

        await svc.SetAcademicAsync(t.English, Monday, s, "Book", ItemStatus.Red);
        await svc.SetHomeworkAsync(t.English, Monday, s, HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 52, 0), "Late again");
        Assert.Equal(1, (await svc.AcademicClassAsync(t.ClassId, Monday, null))!.Counts.WithExceptions);

        var r = await svc.ClearAcademicAsync(t.English, Monday, s, "Book");
        Assert.True(r.Saved, r.Message);
        Assert.EndsWith("· English · Book: back to Available.", r.Message);
        Assert.Null(r.Row!.Book);
        Assert.True(r.Row.HasException); // the late homework is still there: items are independent

        r = await svc.SetHomeworkAsync(t.English, Monday, s, HomeworkStatus.OnTime, null, null); // "On time" = clear
        Assert.True(r.Saved, r.Message);
        Assert.Equal(((HomeworkStatus?)null, (DateTime?)null, (string?)null, false), (r.Row!.Homework, r.Row.HomeworkSubmittedAt, r.Row.HomeworkNote, r.Row.HasException));
        Assert.Equal((3, 3, 0), (r.Counts!.Students, r.Counts.Compliant, r.Counts.WithExceptions));
        Assert.Equal("Already saved.", (await svc.ClearAcademicAsync(t.English, Monday, s, "CopyBook")).Message); // nothing to clear

        var row = Assert.Single(await RowsAsync(db, t.English));
        Assert.Equal(((ItemStatus?)null, (ItemStatus?)null, (HomeworkStatus?)null), (row.Book, row.CopyBook, row.Homework));
        var changes = await db.BelongingsChanges.AsNoTracking().Where(c => c.AcademicMaterialRecordId == row.Id).ToListAsync();
        Assert.Contains(changes, c => c.Item == "Book" && c.Before == "Missing" && c.After == "Available (default)");
        Assert.Contains(changes, c => c.Item == "Homework" && c.After == "Delivered on time (default)");
        Assert.False((await svc.ClearAcademicAsync(t.English, Monday, s, "Jacket")).Saved);
    }

    // ------------------------------------------------------------------ 8. Book and Copy Book as before

    [Fact]
    public async Task Book_and_Copy_Book_keep_their_options_and_behaviour()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));
        var s = t.Students[1];

        // Available, Missing and N/A are all still recorded as such; a change of a saved value is a correction tied to the lesson.
        foreach (var status in new[] { ItemStatus.Green, ItemStatus.Red, ItemStatus.NotApplicable })
            Assert.True((await svc.SetAcademicAsync(t.English, Monday, s, "Book", status)).Saved);
        Assert.Equal(ItemStatus.NotApplicable, (await RowsAsync(db, t.English)).Single().Book);
        Assert.Equal("Already saved.", (await svc.SetAcademicAsync(t.English, Monday, s, "Book", ItemStatus.NotApplicable)).Message);
        var changes = await db.BelongingsChanges.AsNoTracking().Where(c => c.Context == "English · Period 2" && c.Item == "Book").OrderBy(c => c.Id).Select(c => new { c.Before, c.After }).ToListAsync();
        Assert.Equal([("Available", "Missing"), ("Missing", "N/A")], changes.TakeLast(2).Select(c => (c.Before!, c.After!)));

        // Unchanged rules: upcoming lessons and Homework as a Book / Copy Book item are refused; "Both available" still fills the gaps.
        var early = Daily(db, CairoAt(Monday, 7, 30));
        Assert.Contains("has not started", (await early.SetAcademicAsync(t.Math, Monday, s, "Book", ItemStatus.Red)).Message);
        Assert.Contains("has not started", (await early.SetHomeworkAsync(t.Math, Monday, s, HomeworkStatus.NotDelivered, null, null)).Message);
        Assert.False((await svc.SetAcademicAsync(t.English, Monday, s, "Homework", ItemStatus.Red)).Saved);
        var all = await svc.AcademicAllAvailableAsync(t.English, Monday, s);
        Assert.Equal((ItemStatus.NotApplicable, ItemStatus.Green), (all.Row!.Book!.Value, all.Row.CopyBook!.Value));
        Assert.False(all.Row.HasException); // N/A is not an exception
    }

    // ------------------------------------------------------------------ 9. reports

    [Fact]
    public async Task Reports_count_compliant_student_lessons_and_each_kind_of_exception()
    {
        await QuarterAsync(QStart, QEnd);
        var t = await TimetableAsync(Monday);
        await using var db = fx.NewContext();
        var svc = Daily(db, CairoAt(Monday, 9, 0));
        var (s0, s1, s2) = (t.Students[0], t.Students[1], t.Students[2]);

        // Math: s0 Book missing + Homework late (two exceptions, one student-lesson); s1 Copy Book N/A (not an exception).
        // English: s2 Homework not delivered; s1 Book missing, then cleared (back to compliant).
        await svc.SetAcademicAsync(t.Math, Monday, s0, "Book", ItemStatus.Red);
        await svc.SetHomeworkAsync(t.Math, Monday, s0, HomeworkStatus.Late, new DateTime(2035, 1, 22, 8, 30, 0), null);
        await svc.SetAcademicAsync(t.Math, Monday, s1, "CopyBook", ItemStatus.NotApplicable);
        await svc.SetHomeworkAsync(t.English, Monday, s2, HomeworkStatus.NotDelivered, null, "Forgot");
        await svc.SetAcademicAsync(t.English, Monday, s1, "Book", ItemStatus.Red);
        await svc.ClearAcademicAsync(t.English, Monday, s1, "Book");

        var history = History(db, CairoAt(Monday, 15, 0));
        var q = new BelongingsQuery { Period = "day", Date = Monday, ClassId = t.ClassId };
        var h = await history.AcademicAsync(q);
        var x = h.Totals;
        // 2 lessons held × 3 students = 6 student-lessons; 2 with exceptions → 4 compliant.
        Assert.Equal((2, 6, 4, 2), (h.Lessons, x.StudentLessons, x.Compliant, x.WithExceptions));
        Assert.Equal((1, 0, 1, 1), (x.BookMissing, x.CopyBookMissing, x.HomeworkLate, x.HomeworkNotDelivered));
        Assert.Equal(66.7, x.CompliantPercent);
        Assert.Equal(2, h.StudentsWithExceptions);
        Assert.Equal("Book missing ×1, Homework late ×1", h.Students.Single(s => s.StudentId == s0).Summary);
        var bySubject = h.BySubject.ToDictionary(g => g.Label);
        Assert.Equal((3, 1, 2), (bySubject["Math"].StudentLessons, bySubject["Math"].WithExceptions, bySubject["Math"].Compliant));
        Assert.Equal((3, 1, 2), (bySubject["English"].StudentLessons, bySubject["English"].WithExceptions, bySubject["English"].Compliant));
        Assert.Equal(6, Assert.Single(h.ByClass).StudentLessons);
        Assert.Equal(6, Assert.Single(h.ByWeek).StudentLessons);

        // The record list: four rows recorded, two with an exception; status filters narrow the list, never the totals.
        Assert.Equal(4, h.Rows.Count);
        var exceptions = await history.AcademicAsync(q.With(f => f.Status = "exceptions"));
        Assert.Equal(2, exceptions.Rows.Count);
        Assert.Equal(6, exceptions.Totals.StudentLessons);
        Assert.Single((await history.AcademicAsync(q.With(f => f.Homework = "Late"))).Rows);
        Assert.Equal(2, (await history.AcademicAsync(q.With(f => f.Homework = "OnTime"))).Rows.Count); // s1's two rows

        // One student, one subject.
        var one = await history.AcademicAsync(q.With(f => { f.StudentId = s0; f.ClassId = null; }));
        Assert.Equal((2, 1, 1), (one.Totals.StudentLessons, one.Totals.WithExceptions, one.Totals.Compliant));
        var english = await history.AcademicAsync(q.With(f => f.Subject = "English"));
        Assert.Equal((1, 3, 1, 1), (english.Lessons, english.Totals.StudentLessons, english.Totals.WithExceptions, english.Totals.HomeworkNotDelivered));

        // The PDF report is built from the same figures.
        var pdf = BelongingsReports.Academic(h);
        var summary = Assert.IsType<PdfSummary>(pdf.Sections[0]);
        Assert.Contains(summary.Items, i => i.Label == "Compliant" && i.Value == "4 · 66.7%");
        Assert.Contains(summary.Items, i => i.Label == "Homework late" && i.Value == "1");
    }

    // ------------------------------------------------------------------ over HTTP

    [Fact]
    public async Task Homework_and_clearing_work_over_http_and_the_downloads_carry_them()
    {
        var day = new DateOnly(2026, 3, 16); // a Monday in the past: the app runs on the real clock
        await QuarterAsync(new(2026, 3, 1), new(2026, 4, 23));
        var t = await TimetableAsync(day);
        var client = fx.Factory.CreateClient();
        var date = SchoolWeek.Iso(day);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/belongings/academic/classes/{t.ClassId}?date={date}&lesson={t.English}"));
        Assert.Contains("Only students with exceptions", page);
        Assert.Contains("data-bl-hw-open=\"Late\"", page);
        Assert.Contains(">Compliant<", page);
        Assert.DoesNotContain("Both available", page);
        var token = TokenPattern().Match(page).Groups[1].Value;

        async Task<(HttpStatusCode Status, JsonElement Json)> Post(string url, Dictionary<string, string> form)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
            req.Headers.Add("RequestVerificationToken", token);
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            var res = await client.SendAsync(req);
            return (res.StatusCode, JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone());
        }
        Dictionary<string, string> Form(int student, params (string, string)[] more)
        {
            var f = new Dictionary<string, string> { ["sessionId"] = t.English.ToString(), ["date"] = date, ["studentId"] = student.ToString() };
            foreach (var (k, v) in more) f[k] = v;
            return f;
        }

        // Late with the hand-in time: saved, the row redrawn with it, the counts updated.
        var (status, json) = await Post("/belongings/academic/homework", Form(t.Students[0], ("status", "Late"), ("submittedAt", $"{date}T10:05"), ("note", "After break")));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("handed in", WebUtility.HtmlDecode(json.GetProperty("row").GetString()));
        Assert.Equal((1, 2), (json.GetProperty("counts").GetProperty("homeworkLate").GetInt32(), json.GetProperty("counts").GetProperty("compliant").GetInt32()));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Post("/belongings/academic/homework", Form(t.Students[1], ("status", "Late")))).Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Post("/belongings/academic/homework", Form(t.Students[1], ("status", "Late"), ("submittedAt", "yesterday")))).Status);
        Assert.Equal(HttpStatusCode.OK, (await Post("/belongings/academic/homework", Form(t.Students[1], ("status", "NotDelivered")))).Status);
        Assert.Equal(HttpStatusCode.OK, (await Post("/belongings/academic/mark", Form(t.Students[2], ("item", "CopyBook"), ("status", "Red")))).Status);

        // Clearing over HTTP.
        (status, json) = await Post("/belongings/academic/clear", Form(t.Students[2], ("item", "CopyBook")));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(2, json.GetProperty("counts").GetProperty("exceptions").GetInt32());

        // History page and both downloads, for that class and day.
        var filters = $"?period=day&date={date}&classId={t.ClassId}";
        var historyPage = WebUtility.HtmlDecode(await client.GetStringAsync("/belongings/academic/history" + filters));
        Assert.Contains("Students with exceptions", historyPage);
        Assert.Contains("Homework late", historyPage);
        Assert.Equal("application/pdf", (await client.GetAsync("/belongings/academic/history/pdf" + filters)).Content.Headers.ContentType?.MediaType);
        var xlsx = await client.GetAsync("/belongings/academic/history/excel" + filters);
        Assert.Equal(HttpStatusCode.OK, xlsx.StatusCode);
        using var wb = new XLWorkbook(await xlsx.Content.ReadAsStreamAsync());
        var records = wb.Worksheet("Records");
        Assert.Equal("Homework", records.Cell(1, 12).GetString());
        var late = records.RowsUsed().Skip(1).Single(r => r.Cell(12).GetString() == "Late");
        Assert.Equal(new DateTime(2026, 3, 16, 10, 5, 0), late.Cell(13).GetDateTime());
        Assert.Equal("After break", late.Cell(14).GetString());
        Assert.Equal(2, wb.Worksheet("Students with exceptions").RowsUsed().Count() - 1);
        var summary = wb.Worksheet("Summary");
        Assert.Contains(summary.RowsUsed(), r => r.Cell(1).GetString() == "Student-lessons" && r.Cell(2).GetValue<int>() == 6);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
