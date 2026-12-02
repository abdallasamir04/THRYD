using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.FloorManagement;

namespace SchoolManagement.Tests;

/// <summary>
/// Floor Management → Floor Monitoring Workflow: one session at a time detected from the timetable and the school clock
/// (Cairo), every class of the floor under it (from the Matrons' classes in Floor Management), the three checks at +6 / +25 /
/// +40 minutes from each lesson's own start (never completed by time passing, saved once), student exits (several per
/// lesson, totals and destinations), history snapshots, permissions and the pages themselves. Runs on the test database
/// only, on a far-future Wednesday with each test's own floor, classes and class-specific periods.
/// </summary>
[Collection("db")]
public class FloorMonitoringTests(DbFixture fx) : IAsyncLifetime
{
    private readonly List<int> _slots = [];
    private readonly List<int> _lessons = [];

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>The periods and lessons a test added are retired afterwards (as Floor Audit's tests do). Records stay, as history does.</summary>
    public async Task DisposeAsync()
    {
        await using var db = fx.NewContext();
        if (_lessons.Count > 0)
            await db.TimetableAssignments.Where(t => _lessons.Contains(t.Id) && t.EndedOn == null).ExecuteUpdateAsync(u => u.SetProperty(t => t.EndedOn, t => t.StartsOn));
        if (_slots.Count > 0)
            await db.TimeSlots.Where(t => _slots.Contains(t.Id)).ExecuteUpdateAsync(u => u.SetProperty(t => t.ArchivedAt, DateTime.UtcNow).SetProperty(t => t.IsActive, false));
    }

    // ---------------------------------------------------------------- helpers

    private sealed class FixedClock(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    private sealed class User(int? staffId, string? name, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => name;
        public int? StaffId => staffId;
        public bool IsVerified => false;
        public bool IsSuperAdmin => superAdmin;
    }

    /// <summary>A Wednesday (school day, Cairo UTC+2 in March) far from other tests' dates.</summary>
    private static readonly DateOnly Day = new(2031, 3, 12);
    private const int P1 = 951, P2 = 952;

    private static ISchoolTimeService ClockAt(DateOnly date, int hour, int minute) =>
        new SchoolTimeService(new FixedClock(new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(2))), SchoolTimeService.DefaultTimeZoneId);

    private static FloorMonitoringService For(SchoolDbContext db, (int Id, string Name) who, ISchoolTimeService clock) =>
        new(db, new FloorManagementService(db, new User(who.Id, who.Name)), clock);

    private static FloorMonitoringService AsSuperAdmin(SchoolDbContext db, ISchoolTimeService clock) =>
        new(db, new FloorManagementService(db, new User(null, null, superAdmin: true)), clock);

    private sealed record Scenario(int Floor, string FloorName, int OtherFloor, (int Id, string Name) Coordinator, (int Id, string Name) Supervisor,
        (int Id, string Name) Matron, (int Id, string Name) Outsider, int C1, int C2, int C3, int C4, int C1P1Lesson)
    {
        public (int Id, string Name) Matron2 { get; init; }
    }

    private async Task<int> NewFloorAsync(string name, string? gradeRange = null)
    {
        await using var db = fx.NewContext();
        var floor = new SchoolFloor { Name = name, NormalizedName = name.ToUpperInvariant(), SortOrder = 95, GradeRange = gradeRange, IsActive = true,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.Floors.Add(floor);
        await db.SaveChangesAsync();
        return floor.Id;
    }

    private async Task<int> AssignAsync(int floorId, int staffId, FloorRole role, params int[] classes)
    {
        await using var db = fx.NewContext();
        var a = new FloorStaffAssignment { FloorId = floorId, StaffMemberId = staffId, Role = role, IsCurrent = true, StartDate = SchoolWeek.StartOf(Day),
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.FloorStaffAssignments.Add(a);
        await db.SaveChangesAsync();
        foreach (var c in classes) db.FloorStaffClasses.Add(new FloorStaffClass { FloorStaffAssignmentId = a.Id, SchoolClassId = c });
        await db.SaveChangesAsync();
        return a.Id;
    }

    /// <summary>A class-specific period numbered <paramref name="number"/> for the class, and one lesson in it on <see cref="Day"/>'s weekday.</summary>
    private async Task<int> LessonAsync(int classId, int number, TimeOnly start, string subject, int minutes = 45)
    {
        var teacher = await fx.NewTeacherAsync();
        await using var db = fx.NewContext();
        var slot = new TimeSlot { Number = number, Name = "FM " + DbFixture.Unique()[..5], StartTime = start, EndTime = start.AddMinutes(minutes),
            SchoolClassId = classId, DayMask = 0, IsActive = true, UpdatedAt = DateTime.UtcNow };
        db.TimeSlots.Add(slot);
        await db.SaveChangesAsync();
        var dept = await db.Departments.Select(d => d.Id).FirstAsync();
        var lesson = new TimetableAssignment { SchoolClassId = classId, Day = Day.DayOfWeek, TimeSlotId = slot.Id, DepartmentId = dept, Subject = subject,
            TeacherId = teacher.Id, StartsOn = SchoolWeek.StartOf(Day) };
        db.TimetableAssignments.Add(lesson);
        await db.SaveChangesAsync();
        _slots.Add(slot.Id);
        _lessons.Add(lesson.Id);
        return lesson.Id;
    }

    /// <summary>
    /// A floor whose grade range is C1 – C3 (Stage Coordinator, Floor Supervisor, a Matron with C1–C3, a second Matron) and
    /// another floor whose range is C4 (a Matron with C4). The classes get their own consecutive class order, so the ranges
    /// hold exactly them. Session 951 08:00–08:45: C1 Science, C2 Maths, C4 (other floor). Session 952 09:00–09:45: C1 English, C3 Arabic.
    /// </summary>
    private async Task<Scenario> ScenarioAsync()
    {
        var u = DbFixture.Unique();
        var (c1, c2, c3, c4) = (await fx.NewClassAsync(), await fx.NewClassAsync(), await fx.NewClassAsync(), await fx.NewClassAsync());
        var names = new Dictionary<int, string>();
        await using (var cdb = fx.NewContext())
        {
            var order = 100_000 + Random.Shared.Next(1, 80_000) * 10;
            foreach (var (id, i) in new[] { c1, c2, c3, c4 }.Select((id, i) => (id, i)))
                await cdb.Classes.Where(c => c.Id == id).ExecuteUpdateAsync(x => x.SetProperty(c => c.SortOrder, order + i));
            names = await cdb.Classes.Where(c => c.Id == c1 || c.Id == c2 || c.Id == c3 || c.Id == c4).ToDictionaryAsync(c => c.Id, c => c.Name);
        }
        var floor = await NewFloorAsync($"Monitor {u}", $"{names[c1]} - {names[c3]}");
        var other = await NewFloorAsync($"Monitor other {u}", $"{names[c4]} – {names[c4]}");
        var (sc, fs, matron, outsider, otherMatron) = (await fx.NewTeacherAsync(), await fx.NewTeacherAsync(), await fx.NewTeacherAsync(),
            await fx.NewTeacherAsync(), await fx.NewTeacherAsync());
        var matron2 = await fx.NewTeacherAsync();
        await AssignAsync(floor, matron2.Id, FloorRole.Matron);
        await AssignAsync(floor, sc.Id, FloorRole.StageCoordinator);
        await AssignAsync(floor, fs.Id, FloorRole.FloorSupervisor);
        await AssignAsync(floor, matron.Id, FloorRole.Matron, c1, c2, c3);
        await AssignAsync(other, otherMatron.Id, FloorRole.Matron, c4);
        var l1 = await LessonAsync(c1, P1, new TimeOnly(8, 0), "Science");
        await LessonAsync(c2, P1, new TimeOnly(8, 0), "Maths");
        await LessonAsync(c4, P1, new TimeOnly(8, 0), "Other floor subject");
        await LessonAsync(c1, P2, new TimeOnly(9, 0), "English");
        await LessonAsync(c3, P2, new TimeOnly(9, 0), "Arabic");
        return new Scenario(floor, $"Monitor {u}", other, sc, fs, matron, outsider, c1, c2, c3, c4, l1) { Matron2 = matron2 };
    }

    private static CheckFormModel First(Scenario s, int classId) => new()
    {
        ClassId = classId, Date = SchoolWeek.Iso(Day), Session = P1, Check = 1, FloorId = s.Floor,
        TeacherArrival = TeacherArrival.OnTime, MaterialsReady = true, AttendanceTaken = LessonAttendanceTaken.Completed, ClassroomReady = true, NeedsAssistance = false,
    };

    private static string Errors(ServiceResult r) => string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}"));

    private static LessonView LV(int classId, int number, TimeOnly? start, TimeOnly? end, string? cancelled = null) =>
        new(0, Day, classId, "C" + classId, classId, number, number, null, start, end, "Dept", "Subject", null, "Teacher", null, null, cancelled, false);

    // ---------------------------------------------------------------- timing rules (pure)

    [Fact]
    public void Checks_are_due_6_25_and_40_minutes_after_the_lessons_own_start_and_never_complete_by_themselves()
    {
        var (start, end) = (new TimeOnly(8, 0), new TimeOnly(8, 45));
        CheckState At(int n, int h, int m, bool saved = false, DateOnly? date = null) =>
            LessonChecks.State(start, end, false, n, saved, date ?? Day, Day, new TimeOnly(h, m));

        Assert.Equal(new TimeOnly(8, 6), LessonChecks.Due(start, 1));
        Assert.Equal(new TimeOnly(8, 25), LessonChecks.Due(start, 2));
        Assert.Equal(new TimeOnly(8, 40), LessonChecks.Due(start, 3));
        Assert.Equal(new TimeOnly(11, 21), LessonChecks.Due(new TimeOnly(11, 15), 1)); // a class-specific start (after a break)

        Assert.Equal(CheckState.NotYetDue, At(1, 8, 5));
        Assert.Equal(CheckState.Due, At(1, 8, 6));
        Assert.Equal(CheckState.Due, At(1, 8, 24));
        Assert.Equal(CheckState.Overdue, At(1, 8, 25));                // past its window while the lesson runs: still not completed
        Assert.Equal(CheckState.Overdue, At(1, 8, 44));
        Assert.Equal(CheckState.Missed, At(1, 8, 45));                 // the lesson has ended: missed, not overdue indefinitely
        Assert.Equal(CheckState.Missed, At(1, 14, 0));
        Assert.Equal(CheckState.Due, At(2, 8, 25));
        Assert.Equal(CheckState.Due, At(3, 8, 44));                    // the third check's window closes with the lesson
        Assert.Equal(CheckState.Missed, At(3, 8, 45));                 // no deadline after the lesson has ended
        Assert.Equal(new TimeOnly(8, 45), LessonChecks.WindowEnd(start, end, 3));
        Assert.Equal(CheckState.Missed, At(1, 8, 0, date: Day.AddDays(-1)));
        Assert.Equal(CheckState.NotYetDue, At(1, 23, 0, date: Day.AddDays(7)));
        Assert.Equal(CheckState.Completed, At(2, 8, 1, saved: true));

        // A short lesson ends before its third check: nothing is required. Cancelled or untimed lessons have no checks.
        Assert.Equal(CheckState.NotApplicable, LessonChecks.State(start, new TimeOnly(8, 30), false, 3, false, Day, Day, new TimeOnly(8, 41)));
        Assert.Equal(CheckState.Due, LessonChecks.State(start, new TimeOnly(8, 30), false, 2, false, Day, Day, new TimeOnly(8, 26)));
        Assert.Equal(CheckState.NotApplicable, LessonChecks.State(start, end, true, 1, false, Day, Day, new TimeOnly(8, 10)));
        Assert.Equal(CheckState.NotApplicable, LessonChecks.State(null, null, false, 1, false, Day, Day, new TimeOnly(8, 10)));
    }

    [Fact]
    public void The_current_session_is_the_running_one_then_the_next_and_switches_by_itself()
    {
        var sessions = FloorSessionPlan.Build([
            LV(1, 1, new TimeOnly(8, 0), new TimeOnly(9, 0)), LV(2, 1, new TimeOnly(8, 0), new TimeOnly(9, 0)),
            LV(1, 2, new TimeOnly(9, 0), new TimeOnly(9, 45)), LV(2, 2, new TimeOnly(9, 0), new TimeOnly(9, 45)),
            // After a class-specific break: period 3 starts at 10:15 for class 1, 9:45 for class 2.
            LV(1, 3, new TimeOnly(10, 15), new TimeOnly(11, 0)), LV(2, 3, new TimeOnly(9, 45), new TimeOnly(10, 30)),
            LV(1, 5, null, null),
        ]);
        Assert.Equal([1, 2, 3, 5], sessions.Select(s => s.Number));
        Assert.Equal(2, sessions[0].Lessons.Count);
        Assert.True(sessions[0].UniformTimes);
        Assert.False(sessions[2].UniformTimes);
        Assert.Equal(new TimeOnly(9, 45), sessions[2].Start);
        Assert.Equal(new TimeOnly(11, 0), sessions[2].End);

        int? At(int h, int m) => FloorSessionPlan.Current(sessions, new TimeOnly(h, m))?.Number;
        Assert.Equal(1, At(7, 30));   // before school: the first session (upcoming)
        Assert.Equal(1, At(8, 30));
        Assert.Equal(1, At(8, 55));   // period 1's third check is open until its end (9:00; at least 8:50)
        Assert.Equal(2, At(9, 5));
        Assert.Equal(2, At(9, 10));
        Assert.Equal(3, At(9, 50));   // a class is already in period 3; the latest started session wins
        Assert.Equal(3, At(15, 0));   // after school: the last session
        Assert.Equal(SessionTiming.Upcoming, FloorSessionPlan.Timing(sessions[0], Day, Day, new TimeOnly(7, 30)));
        Assert.Equal(SessionTiming.Running, FloorSessionPlan.Timing(sessions[0], Day, Day, new TimeOnly(8, 30)));
        Assert.Equal(SessionTiming.Ended, FloorSessionPlan.Timing(sessions[0], Day, Day, new TimeOnly(9, 30)));
        Assert.Equal(SessionTiming.OtherDay, FloorSessionPlan.Timing(sessions[0], Day, Day.AddDays(1), new TimeOnly(8, 30)));
        Assert.Null(FloorSessionPlan.Current(FloorSessionPlan.Build([LV(1, 1, null, null)]), new TimeOnly(8, 0)));
    }

    // ---------------------------------------------------------------- the floor page

    [Fact]
    public async Task The_school_day_is_upcoming_before_its_first_lesson_and_ended_after_its_last_with_a_summary_of_saved_records()
    {
        var s = await ScenarioAsync();

        // Before school: the first session is upcoming; nothing is due; the day has not ended.
        var before = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 7, 30)).FloorAsync(s.Floor, null, null);
        Assert.Equal(SessionTiming.Upcoming, before!.Timing);
        Assert.Equal(P1, before.Session!.Number);
        Assert.Equal(new TimeOnly(8, 0), before.DayStart);
        Assert.Equal(new TimeOnly(9, 45), before.DayEnd);
        Assert.Null(before.DayEnded);
        Assert.All(before.Rows.Where(r => r.HasLesson).SelectMany(r => r.Checks), c => Assert.Equal(CheckState.NotYetDue, c.State));

        // One check is saved during the first lesson.
        var r = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 10)).SaveCheckAsync(First(s, s.C1));
        Assert.True(r.Succeeded, Errors(r));

        // During the last session the day has not ended; its unsaved first check is overdue while its lesson runs.
        var during = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 9, 44)).FloorAsync(s.Floor, null, null);
        Assert.Equal(SessionTiming.Running, during!.Timing);
        Assert.Null(during.DayEnded);
        Assert.Equal(CheckState.Overdue, during.Rows.Single(x => x.ClassId == s.C1).Checks[0].State);

        // After the last lesson's end (9:45): the school day has ended. The page stays on today, on the final session shown as ended.
        await using var db = fx.NewContext();
        var countBefore = await db.FloorLessonChecks.CountAsync();
        var after = await For(db, s.Supervisor, ClockAt(Day, 15, 0)).FloorAsync(s.Floor, null, null);
        Assert.Equal(Day, after!.Date);
        Assert.Equal(P2, after.Session!.Number);
        Assert.Equal(SessionTiming.Ended, after.Timing);
        Assert.True(after.Live);
        Assert.NotEqual(SessionTiming.Running, after.Timing);
        var day = after.DayEnded!;
        Assert.True(day.IsToday);
        Assert.Equal((new TimeOnly(8, 0), new TimeOnly(9, 45)), (day.Start, day.End));
        Assert.Equal(2, day.Sessions);
        Assert.Equal(4, day.Lessons);                                  // C1 and C2 in 951; C1 and C3 in 952
        Assert.Equal(3, day.Classes);
        Assert.Equal(12, day.ChecksRequired);
        Assert.Equal(1, day.ChecksCompleted);                          // the saved check stays completed
        Assert.Equal(11, day.ChecksMissed);                            // the others are missed — never completed, never overdue indefinitely
        Assert.Equal(4, day.LessonsOutstanding);
        Assert.Equal(0, day.ExitStudents);
        Assert.Equal([CheckState.Missed, CheckState.Missed, CheckState.Missed], after.Rows.Single(x => x.ClassId == s.C1).Checks.Select(c => c.State));
        Assert.DoesNotContain(after.Rows.SelectMany(x => x.Checks), c => c.State == CheckState.Overdue);
        Assert.Equal(P1, after.Previous);                              // earlier sessions stay reviewable
        var first = await For(db, s.Supervisor, ClockAt(Day, 15, 0)).FloorAsync(s.Floor, null, P1);
        Assert.Equal(CheckState.Completed, first!.Rows.Single(x => x.ClassId == s.C1).Checks[0].State);
        Assert.NotNull(first.DayEnded);
        Assert.Equal(countBefore, await db.FloorLessonChecks.CountAsync()); // nothing created or completed by time passing

        // The floor's leads can still record a missed check the same day (a late entry, saved with its actual time).
        var form = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 15, 0)).CheckFormAsync(s.Floor, s.C1, Day, P2, 1);
        Assert.Equal(CheckState.Missed, form!.State);
        Assert.False(form.ReadOnly);
        Assert.True(form.LateEntry);

        // An earlier school day is ended too; another day's page never moves to the next day.
        var earlier = await For(fx.NewContext(), s.Supervisor, ClockAt(Day.AddDays(7), 8, 10)).FloorAsync(s.Floor, Day, null);
        Assert.False(earlier!.DayEnded!.IsToday);
        Assert.Equal(Day, earlier.Date);
    }

    [Fact]
    public async Task A_floor_shows_one_session_at_a_time_with_every_class_of_the_floor_and_switches_with_the_clock()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();

        var page = await For(db, s.Supervisor, ClockAt(Day, 8, 10)).FloorAsync(s.Floor, null, null);
        Assert.NotNull(page);
        Assert.Equal(P1, page.Session!.Number);
        Assert.Equal(P1, page.CurrentNumber);
        Assert.Equal(SessionTiming.Running, page.Timing);
        Assert.True(page.Live);
        Assert.True(page.CanCheck);
        Assert.Equal([P1, P2], page.Sessions.Select(x => x.Number));
        Assert.Null(page.Previous);
        Assert.Equal(P2, page.Next);
        // Every class of the floor, and only them: C3 has no lesson in this session; C4 is on the other floor.
        Assert.Equal(new[] { s.C1, s.C2, s.C3 }.Order(), page.Rows.Select(r => r.ClassId).Order());
        var c1 = page.Rows.Single(r => r.ClassId == s.C1);
        Assert.Equal("Science", c1.Subject);
        Assert.Equal([CheckState.Due, CheckState.NotYetDue, CheckState.NotYetDue], c1.Checks.Select(c => c.State));
        Assert.Equal([new TimeOnly(8, 6), new TimeOnly(8, 25), new TimeOnly(8, 40)], c1.Checks.Select(c => c.Due!.Value));
        Assert.False(page.Rows.Single(r => r.ClassId == s.C3).HasLesson);
        Assert.Equal("Maths", page.Rows.Single(r => r.ClassId == s.C2).Subject);
        Assert.Equal(3, page.Floor.ClassNames.Count);
        Assert.Equal(s.Supervisor.Name, page.Floor.Supervisor?.Name);
        Assert.Equal(s.Coordinator.Name, page.Floor.Coordinator?.Name);

        // Viewing never records anything.
        Assert.False(await db.FloorLessonSessions.AnyAsync(x => x.SchoolClassId == s.C1 || x.SchoolClassId == s.C2));

        // 8:55: session 951 is over (its lessons ended at 8:45), 952 is next; 9:10 it is running.
        var next = await For(db, s.Supervisor, ClockAt(Day, 8, 55)).FloorAsync(s.Floor, null, null);
        Assert.Equal(P2, next!.Session!.Number);
        Assert.Equal(SessionTiming.Upcoming, next.Timing);
        var running = await For(db, s.Supervisor, ClockAt(Day, 9, 10)).FloorAsync(s.Floor, null, null);
        Assert.Equal(P2, running!.Session!.Number);
        Assert.Equal(SessionTiming.Running, running.Timing);
        Assert.False(running.Rows.Single(r => r.ClassId == s.C2).HasLesson);
        Assert.Equal("English", running.Rows.Single(r => r.ClassId == s.C1).Subject);

        // Previous session by choice: shown as ended, not following the clock; its unsaved checks are missed (its lessons ended).
        var chosen = await For(db, s.Supervisor, ClockAt(Day, 9, 10)).FloorAsync(s.Floor, null, P1);
        Assert.Equal(P1, chosen!.Session!.Number);
        Assert.Equal(P2, chosen.CurrentNumber);
        Assert.Equal(SessionTiming.Ended, chosen.Timing);
        Assert.False(chosen.Live);
        Assert.All(chosen.Rows.Single(r => r.ClassId == s.C1).Checks, c => Assert.Equal(CheckState.Missed, c.State));
        Assert.Null(chosen.DayEnded);                                  // later sessions are still to come: the day has not ended

        // The other floor's page shows only its own class.
        var other = await AsSuperAdmin(db, ClockAt(Day, 8, 10)).FloorAsync(s.OtherFloor, null, null);
        Assert.Equal([s.C4], other!.Rows.Select(r => r.ClassId));
    }

    // ---------------------------------------------------------------- checks

    [Fact]
    public async Task The_first_check_validates_its_answers_saves_once_and_keeps_who_submitted_it()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var svc = For(db, s.Supervisor, ClockAt(Day, 8, 10));

        var form = await svc.CheckFormAsync(s.Floor, s.C1, Day, P1, 1);
        Assert.NotNull(form);
        Assert.False(form.ReadOnly, form.ReadOnlyReason);
        Assert.Equal(CheckState.Due, form.State);
        Assert.Equal("Science", form.Subject);

        // Nothing answered: every question is required.
        var empty = await svc.SaveCheckAsync(new CheckFormModel { FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, Check = 1 });
        Assert.Equal(new[] { "AttendanceTaken", "ClassroomReady", "MaterialsReady", "NeedsAssistance", "TeacherArrival" }, empty.Errors.Select(e => e.Key).Order());

        // Late needs the actual arrival time (after the start, not in the future); "not ready" needs the issue; assistance needs details.
        var late = First(s, s.C1);
        (late.TeacherArrival, late.ClassroomReady, late.NeedsAssistance) = (TeacherArrival.Late, false, true);
        var r = await svc.SaveCheckAsync(late);
        Assert.Equal(new[] { "AssistanceDetails", "ReadinessIssue", "TeacherArrivedAt" }, r.Errors.Select(e => e.Key).Order());
        late.TeacherArrivedAt = "08:20";
        r = await svc.SaveCheckAsync(late);
        Assert.Contains(r.Errors, e => e.Key == "TeacherArrivedAt" && e.Value.Contains("future"));
        late.TeacherArrivedAt = "07:55";
        Assert.Contains((await svc.SaveCheckAsync(late)).Errors, e => e.Key == "TeacherArrivedAt");

        late.TeacherArrivedAt = "08:07";
        late.ReadinessIssue = "  Projector not working ";
        late.NeedsAssistance = false;
        late.AssistanceDetails = "typed before switching to No";
        late.Notes = "Class waited quietly";
        r = await svc.SaveCheckAsync(late);
        Assert.True(r.Succeeded, Errors(r));

        var saved = await db.FloorLessonChecks.AsNoTracking().Include(c => c.Session).SingleAsync(c => c.Session.SchoolClassId == s.C1 && c.CheckNumber == 1);
        Assert.Equal(TeacherArrival.Late, saved.TeacherArrival);
        Assert.Equal(new TimeOnly(8, 7), saved.TeacherArrivedAt);
        Assert.Equal("Projector not working", saved.ReadinessIssue);
        Assert.Null(saved.AssistanceDetails);                     // a hidden follow-up is not kept
        Assert.Equal(2, saved.IssueCount);                        // late + not ready
        Assert.Equal(new TimeOnly(8, 6), saved.ScheduledTime);
        Assert.Equal(s.Supervisor.Id, saved.SubmittedByStaffId);
        Assert.Equal(s.Supervisor.Name, saved.SubmittedBy);
        Assert.Equal(new DateTime(2031, 3, 12, 6, 10, 0), saved.SubmittedAt); // UTC
        // The monitored lesson's snapshot.
        Assert.Equal(s.Floor, saved.Session.FloorId);
        Assert.Equal(s.FloorName, saved.Session.FloorName);
        Assert.Equal(P1, saved.Session.PeriodNumber);
        Assert.Equal("Science", saved.Session.Subject);
        Assert.Equal(new TimeOnly(8, 0), saved.Session.Start);
        Assert.Equal(new TimeOnly(8, 45), saved.Session.End);
        Assert.Equal(s.C1P1Lesson, saved.Session.TimetableAssignmentId);
        Assert.Equal(s.Supervisor.Id, saved.Session.SupervisorStaffId);

        // Completed: shown read only, never saved twice (whoever tries).
        var again = await svc.SaveCheckAsync(First(s, s.C1));
        Assert.False(again.Succeeded);
        Assert.Contains("already completed", again.Errors[0].Value);
        var coordinator = await For(fx.NewContext(), s.Coordinator, ClockAt(Day, 8, 12)).SaveCheckAsync(First(s, s.C1));
        Assert.False(coordinator.Succeeded);
        Assert.Equal(1, await db.FloorLessonChecks.CountAsync(c => c.Session.SchoolClassId == s.C1));
        var view = await svc.CheckFormAsync(s.Floor, s.C1, Day, P1, 1);
        Assert.Equal(CheckState.Completed, view!.State);
        Assert.Equal("08:07", view.TeacherArrivedAt);

        // The second check is not due yet at 8:10.
        var early = await svc.SaveCheckAsync(new CheckFormModel { FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, Check = 2,
            ClassroomStable = true, TeachingProperly = true, NeedsAssistance = false, LessonProgressing = true });
        Assert.False(early.Succeeded);
        Assert.Contains("due at 8:25", early.Errors[0].Value);

        var page = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 11)).FloorAsync(s.Floor, null, null);
        var cell = page!.Rows.Single(x => x.ClassId == s.C1).Checks[0];
        Assert.Equal(CheckState.Completed, cell.State);
        Assert.Equal(2, cell.Issues);
        Assert.Equal(s.Supervisor.Name, cell.By);
    }

    [Fact]
    public async Task The_second_and_third_checks_save_with_their_follow_ups_into_one_record_of_the_lesson()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();

        // The Stage Coordinator ("Floor Manager") may record checks of the floor too.
        var at830 = For(db, s.Coordinator, ClockAt(Day, 8, 30));
        var second = new CheckFormModel { FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, Check = 2,
            ClassroomStable = false, TeachingProperly = true, NeedsAssistance = true, LessonProgressing = false };
        var r = await at830.SaveCheckAsync(second);
        Assert.Equal(new[] { "AssistanceDetails", "ProgressNotes" }, r.Errors.Select(e => e.Key).Order());
        (second.AssistanceDetails, second.ProgressNotes) = ("Two students arguing; needs the social worker", "Lesson stopped for 10 minutes");
        r = await at830.SaveCheckAsync(second);
        Assert.True(r.Succeeded, Errors(r));

        var at841 = For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 41));
        var third = new CheckFormModel { FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, Check = 3,
            ClassroomClean = false, EverythingInOrder = true, ProblemsOccurred = true, TeacherPresent = true };
        Assert.Equal(new[] { "CleanlinessIssue", "ProblemDetails" }, (await at841.SaveCheckAsync(third)).Errors.Select(e => e.Key).Order());
        (third.CleanlinessIssue, third.ProblemDetails) = ("Paper on the floor", "A broken chair");
        r = await at841.SaveCheckAsync(third);
        Assert.True(r.Succeeded, Errors(r));

        // The first check was never recorded: it is overdue (time passing completed nothing) and can still be recorded late.
        var page = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 42)).FloorAsync(s.Floor, null, null);
        Assert.Equal([CheckState.Overdue, CheckState.Completed, CheckState.Completed], page!.Rows.Single(x => x.ClassId == s.C1).Checks.Select(c => c.State));
        r = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 42)).SaveCheckAsync(First(s, s.C1));
        Assert.True(r.Succeeded, Errors(r));

        var record = await db.FloorLessonSessions.AsNoTracking().Include(x => x.Checks).SingleAsync(x => x.SchoolClassId == s.C1 && x.Date == Day);
        Assert.Equal([1, 2, 3], record.Checks.Select(c => c.CheckNumber).Order());
        var c2 = record.Checks.Single(c => c.CheckNumber == 2);
        Assert.Equal(3, c2.IssueCount);                             // unstable, assistance, not progressing
        Assert.Equal(s.Coordinator.Id, c2.SubmittedByStaffId);
        Assert.Equal("Lesson stopped for 10 minutes", c2.ProgressNotes);
        var c3 = record.Checks.Single(c => c.CheckNumber == 3);
        Assert.Equal(2, c3.IssueCount);
        Assert.Equal("A broken chair", c3.ProblemDetails);
        Assert.Equal(new TimeOnly(8, 40), c3.ScheduledTime);
        Assert.Equal(new DateTime(2031, 3, 12, 6, 42, 0), record.Checks.Single(c => c.CheckNumber == 1).SubmittedAt);

        // A day later the other class's unrecorded checks are missed and cannot be recorded any more.
        var tomorrow = For(fx.NewContext(), s.Supervisor, ClockAt(Day.AddDays(1), 8, 10));
        var past = await tomorrow.FloorAsync(s.Floor, Day, P1);
        Assert.All(past!.Rows.Single(x => x.ClassId == s.C2).Checks, c => Assert.Equal(CheckState.Missed, c.State));
        Assert.False((await tomorrow.SaveCheckAsync(First(s, s.C2))).Succeeded);
        Assert.True((await tomorrow.CheckFormAsync(s.Floor, s.C2, Day, P1, 1))!.ReadOnly);
    }

    [Fact]
    public async Task Only_the_floor_leads_record_checks_the_team_records_exits_and_others_cannot_open_the_floor()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var clock = ClockAt(Day, 8, 10);

        var matron = For(db, s.Matron, clock);
        var page = await matron.FloorAsync(s.Floor, null, null);
        Assert.NotNull(page);
        Assert.False(page.CanCheck);
        Assert.True(page.CanRecordExits);
        Assert.True((await matron.CheckFormAsync(s.Floor, s.C1, Day, P1, 1))!.ReadOnly);
        Assert.False((await matron.SaveCheckAsync(First(s, s.C1))).Succeeded);
        Assert.Null(await matron.FloorAsync(s.OtherFloor, null, null));   // a Matron sees only her own floor

        var outsider = For(fx.NewContext(), s.Outsider, clock);
        Assert.False((await outsider.CurrentAsync()).HasAccess);
        Assert.Null(await outsider.FloorAsync(s.Floor, null, null));
        Assert.Null(await outsider.CheckFormAsync(s.Floor, s.C1, Day, P1, 1));
        Assert.Null(await outsider.ExitFormAsync(s.Floor, s.C1, Day, P1));
        Assert.Empty(await outsider.FloorsAsync());

        // A class of another floor cannot be recorded through this floor.
        Assert.Null(await For(fx.NewContext(), s.Supervisor, clock).CheckFormAsync(s.Floor, s.C4, Day, P1, 1));
        Assert.False((await For(fx.NewContext(), s.Supervisor, clock).SaveCheckAsync(First(s, s.C4))).Succeeded);

        // The Super Admin (no staff record) records under its account name.
        var r = await AsSuperAdmin(fx.NewContext(), clock).SaveCheckAsync(First(s, s.C2));
        Assert.True(r.Succeeded, Errors(r));
        var saved = await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Session.SchoolClassId == s.C2);
        Assert.Null(saved.SubmittedByStaffId);
        Assert.Equal("Super Admin", saved.SubmittedBy);

        Assert.Equal(0, await db.FloorLessonSessions.CountAsync(x => x.SchoolClassId == s.C1));
    }

    // ---------------------------------------------------------------- student exits

    [Fact]
    public async Task Student_exits_are_recorded_separately_with_totals_destinations_and_reused_custom_destinations()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var svc = For(db, s.Matron, ClockAt(Day, 8, 20));
        var custom = "Library " + DbFixture.Unique()[..4];
        ExitFormModel Exit(int? count, LessonExitDestination? dest, string? time, string? other = null, string? notes = null) => new()
        {
            FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, StudentCount = count, Destination = dest, ExitTime = time,
            CustomDestination = other, Notes = notes,
        };

        var form = await svc.ExitFormAsync(s.Floor, s.C1, Day, P1);
        Assert.True(form!.CanAdd, form.CannotAddReason);
        Assert.Equal("08:20", form.ExitTime);                      // defaults to now
        Assert.Equal(0, form.Summary.Events);

        // Validation: count, destination, custom text, time inside the lesson and not in the future.
        Assert.Contains((await svc.AddExitAsync(Exit(0, LessonExitDestination.Toilet, "08:15"))).Errors, e => e.Key == "StudentCount");
        Assert.Contains((await svc.AddExitAsync(Exit(61, LessonExitDestination.Toilet, "08:15"))).Errors, e => e.Key == "StudentCount");
        Assert.Contains((await svc.AddExitAsync(Exit(1, null, "08:15"))).Errors, e => e.Key == "Destination");
        Assert.Contains((await svc.AddExitAsync(Exit(1, LessonExitDestination.Other, "08:15", "  "))).Errors, e => e.Key == "CustomDestination");
        Assert.Contains((await svc.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "07:50"))).Errors, e => e.Key == "ExitTime");
        Assert.Contains((await svc.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "08:30"))).Errors, e => e.Key == "ExitTime");
        Assert.Contains((await svc.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "later"))).Errors, e => e.Key == "ExitTime");
        Assert.False(await db.FloorLessonSessions.AnyAsync(x => x.SchoolClassId == s.C1));

        // Several exits of the same lesson, each its own record.
        Assert.True((await svc.AddExitAsync(Exit(2, LessonExitDestination.Clinic, "08:12", notes: "Headache"))).Succeeded);
        Assert.True((await svc.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "08:15"))).Succeeded);
        Assert.True((await svc.AddExitAsync(Exit(3, LessonExitDestination.Other, "08:18", $"  {custom} "))).Succeeded);
        Assert.True((await svc.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "08:19"))).Succeeded);

        var exits = await db.FloorLessonExits.AsNoTracking().Where(e => e.Session.SchoolClassId == s.C1).OrderBy(e => e.ExitTime).ToListAsync();
        Assert.Equal(4, exits.Count);
        Assert.Equal(["Doctor / Clinic", "Toilet", custom, "Toilet"], exits.Select(e => e.DestinationName));
        Assert.Equal("Headache", exits[0].Notes);
        Assert.All(exits, e => Assert.Equal(s.Matron.Id, e.RecordedByStaffId));
        Assert.Equal(1, await db.FloorLessonSessions.CountAsync(x => x.SchoolClassId == s.C1 && x.Date == Day)); // one record of the lesson

        var after = await svc.ExitFormAsync(s.Floor, s.C1, Day, P1);
        Assert.Equal(4, after!.Summary.Events);
        Assert.Equal(7, after.Summary.Students);
        Assert.Equal([(custom, 3), ("Doctor / Clinic", 2), ("Toilet", 2)], after.Summary.Breakdown);
        Assert.Contains(custom, after.Suggestions);                // reused next time

        var page = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 21)).FloorAsync(s.Floor, null, null);
        var row = page!.Rows.Single(r => r.ClassId == s.C1);
        Assert.Equal(7, row.Exits.Students);
        Assert.Equal(4, row.Exits.Events);
        // Exits record nothing else: no check is completed by them.
        Assert.Equal(CheckState.Due, row.Checks[0].State);

        // Not before the lesson starts, not on another day.
        Assert.False((await For(fx.NewContext(), s.Matron, ClockAt(Day, 7, 50)).ExitFormAsync(s.Floor, s.C1, Day, P1))!.CanAdd);
        var tomorrow = For(fx.NewContext(), s.Matron, ClockAt(Day.AddDays(1), 8, 20));
        Assert.False((await tomorrow.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "08:15"))).Succeeded);
        Assert.Equal(4, await db.FloorLessonExits.CountAsync(e => e.Session.SchoolClassId == s.C1));
    }

    // ---------------------------------------------------------------- history

    [Fact]
    public async Task History_keeps_what_was_recorded_after_the_timetable_and_the_team_change()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var r = await For(db, s.Supervisor, ClockAt(Day, 8, 10)).SaveCheckAsync(First(s, s.C1));
        Assert.True(r.Succeeded, Errors(r));
        r = await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 11)).AddExitAsync(new ExitFormModel { FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day),
            Session = P1, StudentCount = 2, Destination = LessonExitDestination.Clinic, ExitTime = "08:11" });
        Assert.True(r.Succeeded, Errors(r));

        // The timetable changes the lesson's subject and the floor gets a new Floor Supervisor.
        await db.TimetableAssignments.Where(t => t.Id == s.C1P1Lesson).ExecuteUpdateAsync(u => u.SetProperty(t => t.Subject, "Changed subject"));
        await db.FloorStaffAssignments.Where(a => a.FloorId == s.Floor && a.Role == FloorRole.FloorSupervisor)
            .ExecuteUpdateAsync(u => u.SetProperty(a => a.IsCurrent, false).SetProperty(a => a.EndDate, Day));
        var newSupervisor = await fx.NewTeacherAsync();
        await AssignAsync(s.Floor, newSupervisor.Id, FloorRole.FloorSupervisor);

        var history = await AsSuperAdmin(fx.NewContext(), ClockAt(Day.AddDays(3), 9, 0)).HistoryAsync(s.Floor, Day.AddDays(-1), Day.AddDays(1));
        var lesson = Assert.Single(history!.Lessons);
        Assert.Equal("Science", lesson.Subject);
        Assert.Equal(s.Supervisor.Name, lesson.Supervisor);
        Assert.Equal(P1, lesson.Period);
        Assert.Equal(new TimeOnly(8, 0), lesson.Start);
        var check = Assert.Single(lesson.Checks);
        Assert.Equal(s.Supervisor.Name, check.By);
        Assert.Equal(2, lesson.Exits.Students);

        // The workflow for that date shows the lesson as recorded; the unrecorded class shows today's timetable.
        var page = await AsSuperAdmin(fx.NewContext(), ClockAt(Day.AddDays(3), 9, 0)).FloorAsync(s.Floor, Day, P1);
        var row = page!.Rows.Single(x => x.ClassId == s.C1);
        Assert.True(row.AsRecorded);
        Assert.Equal("Science", row.Subject);
        Assert.Equal(CheckState.Completed, row.Checks[0].State);
        Assert.Equal(CheckState.Missed, row.Checks[1].State);

        // History never lists another floor's records, and an empty range is empty.
        Assert.Empty((await AsSuperAdmin(fx.NewContext(), ClockAt(Day, 9, 0)).HistoryAsync(s.OtherFloor, Day, Day))!.Lessons);
        Assert.Empty((await AsSuperAdmin(fx.NewContext(), ClockAt(Day, 9, 0)).HistoryAsync(s.Floor, Day.AddDays(1), Day.AddDays(2)))!.Lessons);
    }

    // ---------------------------------------------------------------- pages and navigation

    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

    [Fact]
    public async Task The_workflow_is_reached_from_Floor_Management_and_its_pages_render()
    {
        var s = await ScenarioAsync();
        var client = fx.Factory.CreateClient();   // no "Working as": the Super Admin

        var fm = await client.GetStringAsync("/floor-management");
        Assert.Contains("href=\"/floor-management/workflow\"", fm);
        Assert.Contains("Floor Monitoring Workflow", fm);
        Assert.Contains("fm-resps", fm);                             // the redesigned Floor Management page is still there

        var index = await client.GetStringAsync("/floor-management/workflow");
        Assert.Contains(s.FloorName, index);
        Assert.Contains($"href=\"/floor-management/workflow/{s.Floor}\"", index);
        Assert.Contains("Open Floor Workflow", index);
        Assert.Contains(s.Supervisor.Name, index);
        Assert.Contains(s.Coordinator.Name, index);

        await using var db = fx.NewContext();
        var names = await db.Classes.Where(c => new[] { s.C1, s.C2, s.C3, s.C4 }.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
        var url = $"/floor-management/workflow/{s.Floor}?date={SchoolWeek.Iso(Day)}&session={P1}";
        var page = await client.GetStringAsync(url);
        Assert.Equal(1, Regex.Count(page, "class=\"card fmw-session "));   // the session header appears once
        Assert.Contains("SESSION 951", page);
        Assert.Contains("Back to Floor Management", page);
        Assert.Contains(names[s.C1], page);
        Assert.Contains(names[s.C2], page);
        Assert.Contains(names[s.C3], page);
        Assert.DoesNotContain(names[s.C4], page);
        Assert.Contains("No lesson in Session 951", page);
        Assert.Contains("Science", page);
        Assert.Equal(6, Regex.Count(page, "class=\"fmw-check "));           // three checks for each of the two lessons
        Assert.Contains("data-fa-live=", page);

        // The board alone, for the 30-second refresh.
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var partial = await (await client.SendAsync(request)).Content.ReadAsStringAsync();
        Assert.Contains("fmw-session", partial);
        Assert.DoesNotContain("<html", partial);

        // A check of a future lesson opens, read only; the exits dialog too.
        var check = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/check?classId={s.C1}&date={SchoolWeek.Iso(Day)}&session={P1}&check=1");
        Assert.Contains("First Check", check);
        Assert.Contains("has not taken place yet", check);
        Assert.DoesNotContain("Save First Check", check);
        var exits = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/exits?classId={s.C1}&date={SchoolWeek.Iso(Day)}&session={P1}");
        Assert.Contains("Student exits", exits);
        Assert.Contains("has not taken place yet", exits);

        // Posting a check for a lesson that has not happened is refused, and records nothing.
        var post = await client.PostAsync($"/floor-management/workflow/{s.Floor}/check", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ClassId"] = s.C1.ToString(), ["Date"] = SchoolWeek.Iso(Day), ["Session"] = P1.ToString(), ["Check"] = "1", ["TeacherArrival"] = "OnTime",
            ["MaterialsReady"] = "true", ["AttendanceTaken"] = "Completed", ["ClassroomReady"] = "true", ["NeedsAssistance"] = "false",
            ["__RequestVerificationToken"] = Token.Match(check).Groups[1].Value,
        }));
        Assert.True(post.IsSuccessStatusCode || post.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found, post.StatusCode.ToString());
        Assert.False(await db.FloorLessonSessions.AnyAsync(x => x.SchoolClassId == s.C1));

        var history = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/history");
        Assert.Contains("Monitoring history", history);

        // Someone not on any floor team is turned away.
        var outsider = fx.ClientAs(fx.Factory, s.Outsider.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"/floor-management/workflow/{s.Floor}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync("/floor-management/workflow")).StatusCode);
        // A floor's Matron opens her floor, not another one.
        var matron = fx.ClientAs(fx.Factory, s.Matron.Id);
        Assert.Equal(HttpStatusCode.OK, (await matron.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await matron.GetAsync($"/floor-management/workflow/{s.OtherFloor}")).StatusCode);
    }

    // ---------------------------------------------------------------- classrooms from the floor's grade range

    [Fact]
    public void A_floors_classrooms_are_its_grade_range_over_the_class_list()
    {
        var names = new[] { "PreK", "KG1A", "KG1B", "KG2A", "KG2B", "G1A", "G1B", "G2A", "G2B", "G3A", "G3B", "G4A", "G4B", "G5A", "G5B", "G6A", "G6B",
            "G7A", "G7B", "G8A", "G8B", "G9A", "G9B", "G10A", "G10B" };
        var classes = names.Select((n, i) => (Name: n, Order: (i + 1) * 10)).ToList();
        IReadOnlyList<string>? Of(string? range) => FloorClassRange.Resolve(range, classes, c => c.Name, c => c.Order)?.Select(c => c.Name).ToList();

        Assert.Equal(["PreK", "KG1A", "KG1B", "KG2A", "KG2B", "G1A", "G1B"], Of("PreK - G1B"));
        Assert.Equal(["G2A", "G2B", "G3A", "G3B", "G4A", "G4B", "G5A", "G5B", "G6A", "G6B"], Of("G2A – G6B"));
        Assert.Equal(["G7A", "G7B", "G8A", "G8B", "G9A", "G9B", "G10A", "G10B"], Of("g7a to G10B"));
        Assert.Equal(["G3A"], Of("G3A - G3A"));
        Assert.Null(Of(null));
        Assert.Null(Of("Upper school"));
        Assert.Null(Of("G2A - G99Z"));   // a class that does not exist is never invented
    }

    [Fact]
    public async Task The_grade_range_decides_the_floors_classrooms_and_a_floor_without_one_uses_its_Matrons_classes()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        // A Matron of the floor also covers C4 (another floor's range): the floor still shows only its own range.
        var extra = await fx.NewTeacherAsync();
        await AssignAsync(s.Floor, extra.Id, FloorRole.Matron, s.C4);
        var page = await AsSuperAdmin(db, ClockAt(Day, 8, 10)).FloorAsync(s.Floor, null, null);
        Assert.Equal(new[] { s.C1, s.C2, s.C3 }.Order(), page!.Rows.Select(r => r.ClassId).Order());

        // Without a grade range the Matrons' classes are used.
        var bare = await NewFloorAsync("Monitor bare " + DbFixture.Unique());
        var m = await fx.NewTeacherAsync();
        await AssignAsync(bare, m.Id, FloorRole.Matron, s.C2);
        var barePage = await AsSuperAdmin(fx.NewContext(), ClockAt(Day, 8, 10)).FloorAsync(bare, null, null);
        Assert.Equal([s.C2], barePage!.Rows.Select(r => r.ClassId));
    }

    // ---------------------------------------------------------------- editing and cancelling saved records

    [Fact]
    public async Task A_saved_check_is_edited_with_its_earlier_answers_kept_and_who_changed_it()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var late = First(s, s.C1);
        (late.TeacherArrival, late.TeacherArrivedAt) = (TeacherArrival.Late, "08:07");
        Assert.True((await For(db, s.Supervisor, ClockAt(Day, 8, 10)).SaveCheckAsync(late)).Succeeded);
        var id = await db.FloorLessonChecks.Where(c => c.Session.SchoolClassId == s.C1).Select(c => c.Id).SingleAsync();

        // The Stage Coordinator corrects it the same day.
        var coord = For(fx.NewContext(), s.Coordinator, ClockAt(Day, 8, 20));
        var form = await coord.EditCheckFormAsync(s.Floor, id);
        Assert.False(form!.ReadOnly, form.ReadOnlyReason);
        Assert.Equal(TeacherArrival.Late, form.TeacherArrival);
        Assert.Equal(TeacherArrival.Late, (await coord.CheckFormAsync(s.Floor, s.C1, Day, P1, 1))!.TeacherArrival);
        Assert.True((await coord.CheckFormAsync(s.Floor, s.C1, Day, P1, 1))!.CanChange);

        var edit = First(s, s.C1);
        edit.ChangeReason = "Arrival was on time; recorded wrongly";
        edit.Notes = "Checked again";
        // Invalid answers are refused as for a new check; an unchanged form changes nothing.
        var bad = First(s, s.C1);
        bad.ClassroomReady = false;
        Assert.Contains((await coord.EditCheckAsync(s.Floor, id, bad)).Errors, e => e.Key == "ReadinessIssue");
        var same = First(s, s.C1);
        (same.TeacherArrival, same.TeacherArrivedAt) = (TeacherArrival.Late, "08:07");
        Assert.Contains("Nothing was changed", (await coord.EditCheckAsync(s.Floor, id, same)).Errors[0].Value);
        var r = await coord.EditCheckAsync(s.Floor, id, edit);
        Assert.True(r.Succeeded, Errors(r));

        var saved = await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Id == id);
        Assert.Equal(TeacherArrival.OnTime, saved.TeacherArrival);
        Assert.Null(saved.TeacherArrivedAt);
        Assert.Equal(0, saved.IssueCount);
        Assert.Equal(s.Supervisor.Name, saved.SubmittedBy);            // the original submission is kept
        Assert.Equal(s.Coordinator.Name, saved.UpdatedBy);
        Assert.Equal(s.Coordinator.Id, saved.UpdatedByStaffId);
        Assert.Equal(1, saved.EditCount);
        var change = await db.FloorLessonChanges.AsNoTracking().SingleAsync(x => x.CheckId == id);
        Assert.Equal(FloorLessonChangeAction.Edited, change.Action);
        Assert.Contains("\"Late\"", change.Before);
        Assert.Contains("\"OnTime\"", change.After);
        Assert.Equal("Arrival was on time; recorded wrongly", change.Reason);
        var details = FloorMonitoringService.Differences(change.Before, change.After);
        Assert.Contains("Teacher arrival: Late → On time", details);
        Assert.Contains("Arrival time: 08:07 → —", details);

        var view = await coord.CheckFormAsync(s.Floor, s.C1, Day, P1, 1);
        Assert.Equal(["Recorded", "Edited"], view!.History.Select(h => h.What));
        var page = await coord.FloorAsync(s.Floor, null, null);
        Assert.True(page!.Rows.Single(x => x.ClassId == s.C1).Checks[0].Edited);

        // A Matron cannot correct checks; nobody but the Super Admin corrects an earlier day.
        Assert.False((await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 20)).EditCheckAsync(s.Floor, id, late)).Succeeded);
        Assert.True((await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 20)).EditCheckFormAsync(s.Floor, id))!.ReadOnly);
        var nextDay = await For(fx.NewContext(), s.Supervisor, ClockAt(Day.AddDays(1), 9, 0)).EditCheckAsync(s.Floor, id, late);
        Assert.Contains("Super Admin", nextDay.Errors[0].Value);
        r = await AsSuperAdmin(fx.NewContext(), ClockAt(Day.AddDays(1), 9, 0)).EditCheckAsync(s.Floor, id, late);
        Assert.True(r.Succeeded, Errors(r));
        Assert.Equal("Super Admin", (await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Id == id)).UpdatedBy);
        Assert.Equal(2, await db.FloorLessonChanges.CountAsync(x => x.CheckId == id));
    }

    [Fact]
    public async Task A_cancelled_check_is_kept_no_longer_counts_and_can_be_recorded_again()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var sup = For(db, s.Supervisor, ClockAt(Day, 8, 10));
        Assert.True((await sup.SaveCheckAsync(First(s, s.C1))).Succeeded);
        var id = await db.FloorLessonChecks.Where(c => c.Session.SchoolClassId == s.C1).Select(c => c.Id).SingleAsync();

        var cancel = For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 12));
        Assert.True((await cancel.VoidFormAsync(s.Floor, "check", id))!.CanVoid);
        Assert.Contains((await cancel.VoidAsync(s.Floor, "check", id, "  ")).Errors, e => e.Key == "Reason");   // a reason is required
        Assert.False((await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 12)).VoidAsync(s.Floor, "check", id, "no")).Succeeded);
        var r = await cancel.VoidAsync(s.Floor, "check", id, "Recorded for the wrong class");
        Assert.True(r.Succeeded, Errors(r));
        Assert.False((await cancel.VoidAsync(s.Floor, "check", id, "again")).Succeeded);

        var voided = await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Id == id);
        Assert.NotNull(voided.VoidedAt);
        Assert.Equal(s.Supervisor.Name, voided.VoidedBy);
        Assert.Equal("Recorded for the wrong class", voided.VoidReason);
        var change = await db.FloorLessonChanges.AsNoTracking().SingleAsync(x => x.CheckId == id);
        Assert.Equal(FloorLessonChangeAction.Cancelled, change.Action);

        // No longer counted: the check is due again, and can be recorded again (a new record; the cancelled one stays).
        var page = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 13)).FloorAsync(s.Floor, null, null);
        Assert.Equal(CheckState.Due, page!.Rows.Single(x => x.ClassId == s.C1).Checks[0].State);
        Assert.Equal(0, page.Floor.ChecksDone);
        r = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 14)).SaveCheckAsync(First(s, s.C1));
        Assert.True(r.Succeeded, Errors(r));
        Assert.Equal(2, await db.FloorLessonChecks.CountAsync(c => c.Session.SchoolClassId == s.C1 && c.CheckNumber == 1));
        Assert.Equal(1, await db.FloorLessonChecks.CountAsync(c => c.Session.SchoolClassId == s.C1 && c.CheckNumber == 1 && c.VoidedAt == null));
        // Two active First Checks are impossible (filtered unique index).
        await Assert.ThrowsAsync<DbUpdateException>(async () =>
        {
            var session = await db.FloorLessonSessions.SingleAsync(x => x.SchoolClassId == s.C1 && x.Date == Day);
            db.FloorLessonChecks.Add(new FloorLessonCheck { SessionId = session.Id, CheckNumber = 1, ScheduledTime = new TimeOnly(8, 6), SubmittedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        });

        var form = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 15)).CheckFormAsync(s.Floor, s.C1, Day, P1, 1);
        Assert.Equal(["Recorded", "Cancelled", "Recorded"], form!.History.Select(h => h.What));
        var history = await AsSuperAdmin(fx.NewContext(), ClockAt(Day, 15, 0)).HistoryAsync(s.Floor, Day, Day);
        var lesson = Assert.Single(history!.Lessons);
        Assert.Equal(1, lesson.CancelledChecks);
        Assert.Single(lesson.Checks);
        var logged = Assert.Single(history.Changes);
        Assert.Equal("First Check", logged.Record);
        Assert.Equal("Recorded for the wrong class", logged.Reason);
    }

    [Fact]
    public async Task Exits_are_edited_or_cancelled_by_their_recorder_or_the_floor_leads_and_cancelled_ones_are_not_counted()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        ExitFormModel Exit(int count, LessonExitDestination dest, string time, string? other = null) => new()
        {
            FloorId = s.Floor, ClassId = s.C1, Date = SchoolWeek.Iso(Day), Session = P1, StudentCount = count, Destination = dest, ExitTime = time, CustomDestination = other,
        };
        var matron = For(db, s.Matron, ClockAt(Day, 8, 20));
        Assert.True((await matron.AddExitAsync(Exit(2, LessonExitDestination.Clinic, "08:12"))).Succeeded);
        Assert.True((await matron.AddExitAsync(Exit(1, LessonExitDestination.Toilet, "08:15"))).Succeeded);
        var ids = await db.FloorLessonExits.Where(e => e.Session.SchoolClassId == s.C1).OrderBy(e => e.ExitTime).Select(e => e.Id).ToListAsync();

        // The Matron who recorded it edits her own exit; another Matron of the floor cannot.
        var other = For(fx.NewContext(), s.Matron2, ClockAt(Day, 8, 21));
        Assert.False((await other.EditExitAsync(s.Floor, ids[0], Exit(3, LessonExitDestination.Clinic, "08:12"))).Succeeded);
        Assert.False((await other.ExitFormAsync(s.Floor, s.C1, Day, P1))!.Exits[0].CanChange);
        var edit = Exit(3, LessonExitDestination.Other, "08:13", "Library");
        edit.ChangeReason = "Three students, to the library";
        var r = await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 22)).EditExitAsync(s.Floor, ids[0], edit);
        Assert.True(r.Succeeded, Errors(r));
        Assert.Contains((await For(fx.NewContext(), s.Matron, ClockAt(Day, 8, 22)).EditExitAsync(s.Floor, ids[0], Exit(3, LessonExitDestination.Clinic, "08:40"))).Errors,
            e => e.Key == "ExitTime");                                    // still validated: not in the future

        // The Floor Supervisor cancels the other one.
        r = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 23)).VoidAsync(s.Floor, "exit", ids[1], "Student did not leave");
        Assert.True(r.Succeeded, Errors(r));

        var form = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 24)).ExitFormAsync(s.Floor, s.C1, Day, P1);
        Assert.Equal(2, form!.Exits.Count);                               // both still listed
        Assert.True(form.Exits.Single(e => e.Id == ids[1]).Voided);
        Assert.Equal(1, form.Summary.Events);                             // only the one that counts
        Assert.Equal(3, form.Summary.Students);
        Assert.Equal([("Library", 3)], form.Summary.Breakdown);
        Assert.Equal(["Edited exit at 8:13 AM", "Cancelled exit at 8:15 AM"], form.History.Select(h => h.What));   // named by its time now
        Assert.Contains("Exit time: 08:12 → 08:13", form.History[0].Details);
        Assert.Contains("Students: 2 → 3", form.History[0].Details);
        Assert.Contains("Destination: Doctor / Clinic → Library", form.History[0].Details);
        var page = await For(fx.NewContext(), s.Supervisor, ClockAt(Day, 8, 24)).FloorAsync(s.Floor, null, null);
        Assert.Equal(3, page!.Rows.Single(x => x.ClassId == s.C1).Exits.Students);
        Assert.Equal(3, page.Floor.ExitStudents);

        var exit = await db.FloorLessonExits.AsNoTracking().SingleAsync(e => e.Id == ids[0]);
        Assert.Equal((s.Matron.Name, s.Matron.Name, 1), (exit.RecordedBy, exit.UpdatedBy, exit.EditCount));
        Assert.Equal(2, await db.FloorLessonChanges.CountAsync(x => ids.Contains(x.ExitId!.Value)));

        // The next day only the Super Admin can change them.
        Assert.False((await For(fx.NewContext(), s.Matron, ClockAt(Day.AddDays(1), 8, 0)).VoidAsync(s.Floor, "exit", ids[0], "late")).Succeeded);
        r = await AsSuperAdmin(fx.NewContext(), ClockAt(Day.AddDays(1), 8, 0)).VoidAsync(s.Floor, "exit", ids[0], "Duplicate of a clinic record");
        Assert.True(r.Succeeded, Errors(r));
        Assert.Equal("Super Admin", (await db.FloorLessonExits.AsNoTracking().SingleAsync(e => e.Id == ids[0])).VoidedBy);
    }

    [Fact]
    public async Task The_Super_Admin_manages_everything_without_Working_as_including_late_entries()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        var admin = AsSuperAdmin(db, ClockAt(Day.AddDays(1), 10, 0));   // the next day
        Assert.True((await admin.CurrentAsync()).IsSuperAdmin);
        Assert.Null((await admin.CurrentAsync()).StaffId);

        var form = await admin.CheckFormAsync(s.Floor, s.C2, Day, P1, 2);
        Assert.Equal(CheckState.Missed, form!.State);
        Assert.False(form.ReadOnly, form.ReadOnlyReason);
        Assert.True(form.LateEntry);
        var second = new CheckFormModel { FloorId = s.Floor, ClassId = s.C2, Date = SchoolWeek.Iso(Day), Session = P1, Check = 2,
            ClassroomStable = true, TeachingProperly = true, NeedsAssistance = false, LessonProgressing = true };
        var r = await admin.SaveCheckAsync(second);
        Assert.True(r.Succeeded, Errors(r));
        r = await admin.AddExitAsync(new ExitFormModel { FloorId = s.Floor, ClassId = s.C2, Date = SchoolWeek.Iso(Day), Session = P1, StudentCount = 1,
            Destination = LessonExitDestination.Toilet, ExitTime = "08:30" });
        Assert.True(r.Succeeded, Errors(r));
        var check = await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Session.SchoolClassId == s.C2);
        Assert.Equal(("Super Admin", (int?)null), (check.SubmittedBy, check.SubmittedByStaffId));

        // Others still follow the day's rules, and nobody records a lesson that has not taken place.
        Assert.True((await For(fx.NewContext(), s.Supervisor, ClockAt(Day.AddDays(1), 10, 0)).CheckFormAsync(s.Floor, s.C2, Day, P1, 3))!.ReadOnly);
        Assert.True((await AsSuperAdmin(fx.NewContext(), ClockAt(Day, 7, 0)).CheckFormAsync(s.Floor, s.C1, Day, P1, 1))!.ReadOnly);
    }

    [Fact]
    public async Task Edit_and_cancel_pages_work_over_http_for_the_Super_Admin()
    {
        var s = await ScenarioAsync();
        await using var db = fx.NewContext();
        Assert.True((await For(db, s.Supervisor, ClockAt(Day, 8, 10)).SaveCheckAsync(First(s, s.C1))).Succeeded);
        var id = await db.FloorLessonChecks.Where(c => c.Session.SchoolClassId == s.C1).Select(c => c.Id).SingleAsync();
        var client = fx.Factory.CreateClient();

        var view = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/check?classId={s.C1}&date={SchoolWeek.Iso(Day)}&session={P1}&check=1");
        Assert.Contains($"/floor-management/workflow/{s.Floor}/checks/{id}/edit", view);
        Assert.Contains($"/floor-management/workflow/{s.Floor}/checks/{id}/cancel", view);
        var edit = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/checks/{id}/edit");
        Assert.Contains("Save changes", edit);
        Assert.Contains("Reason for the change", edit);

        var cancel = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/checks/{id}/cancel");
        Assert.Contains("Reason for cancelling", cancel);
        var post = await client.PostAsync($"/floor-management/workflow/{s.Floor}/checks/{id}/cancel", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Reason"] = "Entered twice", ["ClassId"] = s.C1.ToString(), ["Date"] = SchoolWeek.Iso(Day), ["Session"] = P1.ToString(),
            ["__RequestVerificationToken"] = Token.Match(cancel).Groups[1].Value,
        }));
        Assert.True(post.IsSuccessStatusCode, post.StatusCode.ToString());
        var saved = await db.FloorLessonChecks.AsNoTracking().SingleAsync(c => c.Id == id);
        Assert.Equal(("Entered twice", "Super Admin"), (saved.VoidReason, saved.VoidedBy));

        var history = await client.GetStringAsync($"/floor-management/workflow/{s.Floor}/history?from={SchoolWeek.Iso(Day)}&to={SchoolWeek.Iso(Day)}");
        Assert.Contains("Edits and cancellations", history);
        Assert.Contains("Entered twice", history);
        Assert.Contains("Stage Coordinator", await client.GetStringAsync("/floor-management/workflow"));
    }
}
