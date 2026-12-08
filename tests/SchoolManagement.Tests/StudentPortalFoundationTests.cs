using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Tests;

/// <summary>
/// Student Portal foundation: the new columns keep every existing student Active with no student number, a leaver stops being
/// expected (arrival roster, automatic finalizer, session/belongings rosters) from the date they left while their earlier
/// records stay exactly as stored, and a status change disables or re-enables the student's account. Uses November 2023 dates
/// and its own classes, so no other test's records are involved. Runs on the isolated test database only.
/// </summary>
[Collection("db")]
public class StudentPortalFoundationTests(DbFixture fx)
{
    private sealed class FixedClock(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private sealed class NoUser : ICurrentUser
    {
        public string? Name => "Test admin";
        public int? StaffId => null;
        public bool IsVerified => false;
        public bool IsSuperAdmin => true;
    }

    private static SchoolTimeService CairoAt(DateOnly day, int h, int m)
    {
        var local = day.ToDateTime(new TimeOnly(h, m));
        var offset = TimeZoneInfo.FindSystemTimeZoneById(SchoolTimeService.DefaultTimeZoneId).GetUtcOffset(local);
        return new(new FixedClock(new DateTimeOffset(local, offset)), SchoolTimeService.DefaultTimeZoneId);
    }

    private static ArrivalService At(SchoolDbContext db, DateOnly day, int h, int m) =>
        DbFixture.SchoolAttendanceWith(db, CairoAt(day, h, m), new AttendanceOptions(true, new DateOnly(2023, 1, 1)));

    private static StudentStatusService Status(SchoolDbContext db) =>
        new(db, new NoUser(), new AccountAudit(db, new HttpContextAccessor()), new HttpContextAccessor());

    // Sunday 12 – Tuesday 14 November 2023 (school days).
    private static readonly DateOnly Sun = new(2023, 11, 12), Mon = new(2023, 11, 13), Tue = new(2023, 11, 14);

    private async Task<(int ClassId, int[] Students)> StudentsEnrolledIn2023Async(int count)
    {
        var classId = await fx.NewClassAsync();
        var ids = new List<int>();
        for (var i = 0; i < count; i++) ids.Add((await fx.NewStudentAsync(classId)).Id);
        await using var db = fx.NewContext();
        await db.Students.Where(s => ids.Contains(s.Id)).ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedAt, new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        return (classId, ids.ToArray());
    }

    private static async Task LeaveAsync(SchoolDbContext db, int studentId, DateOnly from, StudentStatus status = StudentStatus.Left)
    {
        db.StudentStatusChanges.Add(new StudentStatusChange { StudentId = studentId, Status = status, EffectiveFrom = from, Reason = "Test", ChangedAt = DateTime.UtcNow });
        await db.Students.Where(s => s.Id == studentId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status));
        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ schema

    [Fact]
    public async Task New_students_are_active_without_a_student_number_and_numbers_are_unique_only_when_present()
    {
        var classId = await fx.NewClassAsync();
        var a = await fx.NewStudentAsync(classId);
        var b = await fx.NewStudentAsync(classId);
        await using var db = fx.NewContext();
        var rows = await db.Students.AsNoTracking().Where(s => s.Id == a.Id || s.Id == b.Id).ToListAsync();
        Assert.All(rows, s => Assert.Equal((StudentStatus.Active, (string?)null), (s.Status, s.StudentNumber)));

        // Two students without a number are fine; the same number twice is refused by the database.
        var number = "T" + DbFixture.Unique()[..10];
        await db.Students.Where(s => s.Id == a.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.StudentNumber, number));
        await Assert.ThrowsAnyAsync<Exception>(() => db.Students.Where(s => s.Id == b.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.StudentNumber, number)));
        await Assert.ThrowsAnyAsync<Exception>(() => db.Students.Where(s => s.Id == b.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, (StudentStatus)9)));
    }

    [Fact]
    public async Task An_account_belongs_to_a_staff_member_or_a_student_never_both_and_one_account_per_student()
    {
        var classId = await fx.NewClassAsync();
        var student = await fx.NewStudentAsync(classId);
        var teacher = await fx.NewTeacherAsync();
        await using var db = fx.NewContext();
        AppUser User(string tag) => new()
        {
            UserName = $"{tag}.{DbFixture.Unique()}@test.local", Email = $"{tag}.{DbFixture.Unique()}@test.local",
            DisplayName = "Test", SecurityStamp = Guid.NewGuid().ToString(),
        };
        var both = User("both");
        both.NormalizedEmail = both.Email!.ToUpperInvariant(); both.NormalizedUserName = both.UserName!.ToUpperInvariant();
        both.StudentId = student.Id; both.StaffMemberId = teacher.Id;
        db.Users.Add(both);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        var first = User("s1"); first.NormalizedEmail = first.Email!.ToUpperInvariant(); first.StudentId = student.Id;
        db.Users.Add(first);
        await db.SaveChangesAsync();
        var second = User("s2"); second.NormalizedEmail = second.Email!.ToUpperInvariant(); second.StudentId = student.Id;
        db.Users.Add(second);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // ------------------------------------------------------------------ dated eligibility

    [Fact]
    public async Task ActiveOn_follows_the_dated_history()
    {
        var (_, s) = await StudentsEnrolledIn2023Async(1);
        await using var db = fx.NewContext();
        await LeaveAsync(db, s[0], Mon);

        async Task<bool> On(DateOnly d) => await db.Students.ActiveOn(db, d).AnyAsync(x => x.Id == s[0]);
        Assert.True(await On(Sun));
        Assert.False(await On(Mon));
        Assert.False(await On(Tue));
        Assert.True(await db.Students.ActiveOnEither(db, Sun, Tue).AnyAsync(x => x.Id == s[0]));

        // Back to Active from Tuesday: Monday stays a non-attending day in the history.
        db.StudentStatusChanges.Add(new StudentStatusChange { StudentId = s[0], Status = StudentStatus.Active, EffectiveFrom = Tue, ChangedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        Assert.True(await On(Sun));
        Assert.False(await On(Mon));
        Assert.True(await On(Tue));
    }

    [Fact]
    public async Task The_finalizer_never_records_a_leaver_after_leaving_and_keeps_earlier_records()
    {
        var (classId, s) = await StudentsEnrolledIn2023Async(2);
        await using var db = fx.NewContext();

        // Sunday: both are expected and both are recorded absent automatically.
        Assert.True((await At(db, Sun, 10, 0).FinalizeAsync(Sun)).Succeeded);
        Assert.Equal(2, await db.StudentArrivals.CountAsync(r => s.Contains(r.StudentId) && r.ArrivalDate == Sun));

        // s[1] leaves from Monday: the roster, the finalizer and manual recording all skip them from that date.
        await LeaveAsync(db, s[1], Mon);
        var list = await At(db, Mon, 10, 0).ChecklistAsync(Mon, classId);
        Assert.Equal([s[0]], list.Rows.Select(r => r.StudentId).ToArray());
        Assert.True((await At(db, Mon, 10, 0).FinalizeAsync(Mon)).Succeeded);
        Assert.False(await db.StudentArrivals.AnyAsync(r => r.StudentId == s[1] && r.ArrivalDate == Mon));
        Assert.True(await db.StudentArrivals.AnyAsync(r => r.StudentId == s[0] && r.ArrivalDate == Mon));
        var manual = await At(db, Tue, 8, 0).RegisterArrivalAsync(s[1], Tue, classId);
        Assert.False(manual.Created);

        // Sunday's automatic absence of the leaver is untouched, and their full history still lists it (Decision 4).
        var sunday = await db.StudentArrivals.AsNoTracking().SingleAsync(r => r.StudentId == s[1] && r.ArrivalDate == Sun);
        Assert.Equal((ArrivalStatus.Absent, Arrivals.AutomaticRecorder), (sunday.Status, sunday.RecordedBy));
        var history = await At(db, Tue, 10, 0).StudentHistoryAsync(s[1], null, null, true);
        Assert.Contains(history.Records, r => r.Date == Sun);
    }

    [Fact]
    public async Task Shared_lesson_rosters_leave_out_students_who_were_not_active_that_day()
    {
        var (classId, s) = await StudentsEnrolledIn2023Async(2);
        await using var db = fx.NewContext();
        await LeaveAsync(db, s[1], Mon);

        var sunday = await Lessons.RosterAsync(db, [classId], Sun, default);
        var monday = await Lessons.RosterAsync(db, [classId], Mon, default);
        Assert.Equal(2, sunday.Count);
        Assert.Equal([s[0]], monday.Select(r => r.Id).ToArray());
        Assert.NotNull(await Lessons.StudentOnAsync(db, s[1], Sun, default));
        Assert.Null(await Lessons.StudentOnAsync(db, s[1], Mon, default));
    }

    // ------------------------------------------------------------------ status changes

    [Fact]
    public async Task A_status_change_is_validated_recorded_and_disables_then_re_enables_the_account()
    {
        var (_, s) = await StudentsEnrolledIn2023Async(1);
        await using var db = fx.NewContext();
        var email = $"status.{DbFixture.Unique()}@test.local";
        var account = new AppUser
        {
            UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Status test", StudentId = s[0], SecurityStamp = "before",
        };
        db.Users.Add(account);
        await db.SaveChangesAsync();
        var service = Status(db);

        Assert.False((await service.ChangeAsync(s[0], StudentStatus.Left, Mon, null)).Ok); // a reason is required
        Assert.False((await service.ChangeAsync(s[0], StudentStatus.Left, SchoolTime.Current.Today.AddDays(1), "Moved")).Ok); // no future dates
        Assert.False((await service.ChangeAsync(s[0], StudentStatus.Active, Mon, null)).Ok); // already Active

        var left = await service.ChangeAsync(s[0], StudentStatus.Left, Mon, "Family moved");
        Assert.True(left.Ok, left.Error);
        Assert.True(left.AccountChanged);
        await using (var check = fx.NewContext())
        {
            var user = await check.Users.AsNoTracking().SingleAsync(u => u.Id == account.Id);
            Assert.True(user.IsDisabled);
            Assert.NotEqual("before", user.SecurityStamp);
            Assert.Equal(StudentStatus.Left, (await check.Students.AsNoTracking().SingleAsync(x => x.Id == s[0])).Status);
            Assert.True(await check.AccountAuditEvents.AnyAsync(e => e.Action == AccountAuditAction.StudentStatusChanged && e.TargetStudentId == s[0]));
        }

        Assert.False((await service.ChangeAsync(s[0], StudentStatus.Active, Sun, null)).Ok); // never before the last change
        var back = await service.ChangeAsync(s[0], StudentStatus.Active, Tue, null);
        Assert.True(back.Ok, back.Error);
        await using (var check = fx.NewContext())
        {
            Assert.False((await check.Users.AsNoTracking().SingleAsync(u => u.Id == account.Id)).IsDisabled);
            Assert.Equal(2, (await Status(check).HistoryAsync(s[0])).Count);
        }
    }
}
