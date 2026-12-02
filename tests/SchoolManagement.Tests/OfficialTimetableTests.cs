using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Ptc;
using SchoolManagement.Web.Services.Timetables.Official;

namespace SchoolManagement.Tests;

/// <summary>
/// The official timetable PDF (data integrity, periods and breaks), lessons without a teacher (teachers not distributed yet)
/// through the existing timetable workflows (create, edit, assign, move, remove), and PTC with unassigned lessons.
/// Test database only.
/// </summary>
[Collection("db")]
public class OfficialTimetableTests(DbFixture fx)
{
    private const int Math = 3, Science = 4, SecondLanguage = 13;

    private static int Ok(ServiceResult r)
    {
        Assert.True(r.Succeeded, string.Join(" | ", r.Errors.Select(e => e.Value)));
        return r.EntityId ?? 0;
    }

    // ================================================================== the PDF data

    [Fact]
    public void Pdf_data_has_every_class_once_with_five_days_of_eight_periods()
    {
        string[] expected = ["PreK", "KG1A", "KG1B", "KG2A", "KG2B", "G1A", "G1B", "G2A", "G2B", "G3A", "G3B", "G4A", "G4B", "G5A", "G5B",
            "G6A", "G6B", "G7A", "G7B", "G8A", "G8B", "G9A", "G9B", "G10A", "G10B"];
        Assert.Equal(expected, SchoolTimetablePdf.Classes.Select(c => c.ClassName));
        Assert.Equal(13, SchoolTimetablePdf.PdfPages);
        Assert.Equal(Enumerable.Range(1, 13), SchoolTimetablePdf.Classes.Select(c => c.Page).Distinct().Order());
        var lessons = 0;
        foreach (var c in SchoolTimetablePdf.Classes)
        {
            Assert.Equal(5, c.Days.Count);
            for (var d = 0; d < 5; d++)
            {
                Assert.Equal(SchoolTimetablePdf.Periods, c.Days[d].Split('|').Length);
                Assert.Null(c.Cell(d, 8)); // period 8 is empty for every class in the PDF
                for (var p = 1; p <= 7; p++)
                {
                    var code = c.Cell(d, p);
                    Assert.NotNull(code);
                    Assert.True(SchoolTimetablePdf.Codes.ContainsKey(code!), $"{c.ClassName}: unmapped code {code}");
                    lessons++;
                }
            }
        }
        Assert.Equal(875, lessons);
        // Spot checks against the PDF pages.
        var prek = SchoolTimetablePdf.Classes[0];
        Assert.Equal("English|English|Arabic|Arabic|Music|Math|CB|", prek.Days[0]);
        var g10b = SchoolTimetablePdf.Classes.Single(c => c.ClassName == "G10B");
        Assert.Equal("PE|Science|F/G|Math|Arabic KH|English|AI|", g10b.Days[4]);
        Assert.Equal("Science", SchoolTimetablePdf.Classes.Single(c => c.ClassName == "G6A").Cell(3, 7)); // "cience" in the first PDF, corrected in the revision
        var g8a = SchoolTimetablePdf.Classes.Single(c => c.ClassName == "G8A");
        Assert.Equal("Arabic|Science|Science|English|ASS|Math|CB|", g8a.Days[0]); // revised PDF (2026-12-02)
    }

    [Fact]
    public void Day_structures_are_ordered_with_the_break_between_the_right_periods()
    {
        var byClass = SchoolTimetablePdf.Classes.ToDictionary(c => c.ClassName, c => c.Structure);
        Assert.Equal(DayStructure.A, byClass["PreK"]);
        Assert.Equal(DayStructure.A, byClass["KG1B"]);
        Assert.Equal(DayStructure.B, byClass["KG2A"]);
        Assert.Equal(DayStructure.B, byClass["G3B"]);
        Assert.Equal(DayStructure.C, byClass["G4A"]);
        Assert.Equal(DayStructure.C, byClass["G6B"]);
        Assert.Equal(DayStructure.D, byClass["G7A"]);
        Assert.Equal(DayStructure.D, byClass["G10B"]);

        foreach (var st in SchoolTimetablePdf.Structures.Values)
        {
            Assert.Equal(8, st.Periods.Count);
            Assert.Equal(new TimeOnly(8, 0), st.Periods[0].Start);
            Assert.Equal(new TimeOnly(14, 45), st.Periods[7].End);
            for (var i = 0; i < 8; i++)
            {
                Assert.True(st.Periods[i].End > st.Periods[i].Start);
                if (i > 0) Assert.True(st.Periods[i].Start >= st.Periods[i - 1].End, $"{st.Key}: P{i + 1} overlaps P{i}");
            }
            // The 30-minute Break fills exactly the gap after its period; every other period follows on directly.
            Assert.Equal(30, (int)(st.BreakEnd - st.BreakStart).TotalMinutes);
            Assert.Equal(st.BreakStart, st.Periods[st.BreakAfter - 1].End);
            Assert.Equal(st.BreakEnd, st.Periods[st.BreakAfter].Start);
            for (var i = 1; i < 8; i++)
                if (i != st.BreakAfter) Assert.Equal(st.Periods[i - 1].End, st.Periods[i].Start);
        }
        Assert.Equal((new TimeOnly(7, 30), new TimeOnly(7, 50)), (SchoolTimetablePdf.BreakfastStart, SchoolTimetablePdf.BreakfastEnd));
        Assert.Equal(new TimeOnly(9, 45), SchoolTimetablePdf.Structures[DayStructure.A].BreakStart);
        Assert.Equal(new TimeOnly(10, 30), SchoolTimetablePdf.Structures[DayStructure.B].BreakStart);
        Assert.Equal(new TimeOnly(11, 15), SchoolTimetablePdf.Structures[DayStructure.C].BreakStart);
        Assert.Equal(new TimeOnly(12, 0), SchoolTimetablePdf.Structures[DayStructure.D].BreakStart);
    }

    [Fact]
    public void Codes_map_to_existing_departments_and_keep_unexplained_letters_in_notes()
    {
        Assert.Equal(("Second Language", "Second Language"), (SchoolTimetablePdf.Codes["F/G"].Department, SchoolTimetablePdf.Codes["F/G"].Subject));
        Assert.Equal("French", SchoolTimetablePdf.Codes["F"].Subject);
        Assert.Equal("Deutsch", SchoolTimetablePdf.Codes["G"].Subject);
        Assert.Equal(("WSD", "Character Building"), (SchoolTimetablePdf.Codes["CB"].Department, SchoolTimetablePdf.Codes["CB"].Subject));
        Assert.Equal(("Math", "Math", "PDF: Math H"), (SchoolTimetablePdf.Codes["Math H"].Department, SchoolTimetablePdf.Codes["Math H"].Subject, SchoolTimetablePdf.Codes["Math H"].Note));
        Assert.Null(SchoolTimetablePdf.Codes["English"].Note);
    }

    [Theory]
    [InlineData(8, 0, 9, 0, "08:00 AM – 09:00 AM")]
    [InlineData(9, 45, 10, 30, "09:45 AM – 10:30 AM")]
    [InlineData(11, 0, 11, 45, "11:00 AM – 11:45 AM")]
    [InlineData(12, 30, 13, 15, "12:30 PM – 01:15 PM")]
    [InlineData(14, 0, 14, 45, "02:00 PM – 02:45 PM")]
    [InlineData(11, 30, 12, 0, "11:30 AM – 12:00 PM")]   // noon is PM
    [InlineData(23, 30, 0, 0, "11:30 PM – 12:00 AM")]    // midnight is AM
    [InlineData(0, 0, 0, 45, "12:00 AM – 12:45 AM")]
    public void Timetable_times_show_12_hour_with_AM_PM(int h1, int m1, int h2, int m2, string expected)
    {
        Assert.Equal(expected, ScheduleRules.TimesAmPm(new TimeOnly(h1, m1), new TimeOnly(h2, m2)));
        Assert.Equal(expected, new SlotView(1, 1, null, new TimeOnly(h1, m1), new TimeOnly(h2, m2), true).Times);
        Assert.Equal("time not set", ScheduleRules.TimesAmPm(null, new TimeOnly(h2, m2)));
    }

    [Fact]
    public void Subject_colours_are_the_same_for_a_department_everywhere()
    {
        Assert.Equal("blue", SubjectColors.For("English"));
        Assert.Equal(SubjectColors.For("Math"), SubjectColors.For("math"));
        Assert.Equal(SubjectColors.For("A new department"), SubjectColors.For("A new department"));
        Assert.Contains(SubjectColors.For("A new department"), SubjectColors.Tones);
    }

    // ================================================================== the import (dry run: checked, then rolled back)

    [Fact]
    public async Task Import_dry_run_builds_and_verifies_every_class_without_teachers_then_rolls_back()
    {
        await using var db = fx.NewContext();
        var before = (Lessons: await db.TimetableAssignments.CountAsync(), Slots: await db.TimeSlots.CountAsync(), Imports: await db.TimetableImports.CountAsync());
        var importer = new OfficialTimetableImporter(db, new ClassTeamService(db, new TestUser()), NullLoggerFactory.Instance);
        var report = await importer.RunAsync(apply: false);

        Assert.True(report.Errors.Count == 0, string.Join("\n", report.Errors));
        Assert.False(report.Applied);
        Assert.Equal(25, report.ClassesUpdated + report.ClassesUnchanged);
        Assert.Equal(875, report.LessonsCreated);
        Assert.Equal(0, report.TeachersAssigned);
        Assert.Equal(25, report.Verification.Count(v => v.EndsWith("OK", StringComparison.Ordinal)));
        Assert.Contains(report.Lines, l => l.Contains("25 of 25 classes match exactly"));

        // Rolled back: nothing changed.
        await using var after = fx.NewContext();
        Assert.Equal(before, (await after.TimetableAssignments.CountAsync(), await after.TimeSlots.CountAsync(), await after.TimetableImports.CountAsync()));
    }

    // ================================================================== unassigned lessons through the existing workflows

    [Fact]
    public async Task Unassigned_lessons_can_be_created_edited_assigned_moved_and_removed()
    {
        var cls = await fx.NewClassAsync();
        var other = await fx.NewClassAsync();
        await using var db = fx.NewContext();
        var tt = DbFixture.Timetable(db);

        // Create without a teacher.
        var id = Ok(await tt.AssignAsync(new SessionInput(cls, DayOfWeek.Sunday, 1, Math, "Math", null, "PDF: Math H")));
        var s = (await tt.GetSessionAsync(id))!;
        Assert.True(s.IsUnassigned);
        Assert.Null(s.TeacherName);
        Assert.Equal("Unassigned", s.TeacherLabel);
        // Two classes may both have an unassigned lesson in the same period (no teacher to clash).
        Ok(await tt.AssignAsync(new SessionInput(other, DayOfWeek.Sunday, 1, Science, "Science", null, null)));
        // The class still has one lesson per period.
        Assert.False((await tt.AssignAsync(new SessionInput(cls, DayOfWeek.Sunday, 1, Science, "Science", null, null))).Succeeded);

        // Edit the subject, still unassigned: changed in place.
        Assert.Equal(id, Ok(await tt.UpdateSessionAsync(id, new SessionInput(cls, DayOfWeek.Sunday, 1, Science, "Science", null, null))));
        Assert.Equal("Science", (await tt.GetSessionAsync(id))!.Subject);

        // Assign the teacher (teacher distribution): the unassigned row ends, the lesson continues with the teacher and counts in their workload.
        var (teacher, _) = await NewTeacherAsync(db, Science);
        var before = (await DbFixture.Workload(db).SummaryAsync(teacher, SchoolWeek.Current))!.Total;
        var assigned = Ok(await tt.UpdateSessionAsync(id, new SessionInput(cls, DayOfWeek.Sunday, 1, Science, "Science", teacher, null)));
        Assert.NotEqual(id, assigned);
        Assert.Equal(teacher, (await tt.GetSessionAsync(assigned))!.TeacherId);
        Assert.Equal(before + 1, (await DbFixture.Workload(db).SummaryAsync(teacher, SchoolWeek.Current))!.Total);
        Assert.NotNull((await db.TimetableAssignments.AsNoTracking().SingleAsync(t => t.Id == id)).EndedOn);

        // Back to unassigned: the teacher's workload drops again.
        var unassigned = Ok(await tt.UpdateSessionAsync(assigned, new SessionInput(cls, DayOfWeek.Sunday, 1, Science, "Science", null, null)));
        Assert.True((await tt.GetSessionAsync(unassigned))!.IsUnassigned);
        Assert.Equal(before, (await DbFixture.Workload(db).SummaryAsync(teacher, SchoolWeek.Current))!.Total);

        // Move (rearrange) and remove.
        var target = (await tt.MoveTargetsAsync(unassigned)).First(t => t.Day == DayOfWeek.Monday);
        var moved = Ok(await tt.MoveSessionAsync(unassigned, target.Day, target.Slot.Id));
        var m = (await tt.GetSessionAsync(moved))!;
        Assert.Equal((DayOfWeek.Monday, target.Slot.Id, true), (m.Day, m.SlotId, m.IsUnassigned));
        Ok(await tt.RemoveSessionAsync(moved));
        Assert.Empty((await tt.ClassGridAsync(cls, SchoolWeek.Current)).Sessions);
    }

    [Fact]
    public async Task Second_Language_department_lessons_and_existing_subjects_are_offered()
    {
        await using var db = fx.NewContext();
        var tt = DbFixture.Timetable(db);
        var subjects = await tt.SubjectsAsync(SecondLanguage);
        Assert.Equal("Second Language", subjects[0]);
        Assert.Contains("French", subjects);
        Assert.Contains("Deutsch", subjects);
        Assert.Equal(["Math"], await tt.SubjectsAsync(Math)); // departments without subcategories are unchanged
        var cls = await fx.NewClassAsync();
        Ok(await tt.AssignAsync(new SessionInput(cls, DayOfWeek.Tuesday, 2, SecondLanguage, "Second Language", null, "PDF: F/G (French / German groups)")));
    }

    // ================================================================== PTC

    [Fact]
    public async Task Ptc_offers_no_teacher_for_unassigned_lessons_and_reports_them()
    {
        var cls = await fx.NewClassAsync();
        await using var db = fx.NewContext();
        var tt = DbFixture.Timetable(db);
        var today = SchoolWeek.Today;
        var lesson = Ok(await tt.AssignAsync(new SessionInput(cls, DayOfWeek.Sunday, 2, Math, "Math", null, null)));
        Ok(await tt.AssignAsync(new SessionInput(cls, DayOfWeek.Monday, 2, Science, "Science", null, null)));

        Assert.Empty(await PtcSchedulingRules.ClassSubjectsAsync(db, cls, today, default));
        var unassigned = (await PtcSchedulingRules.UnassignedLessonsAsync(db, [(cls, today)], default))[cls];
        Assert.Equal(2, unassigned.Lessons);
        Assert.Equal(["Math", "Science"], unassigned.Subjects);

        // Readiness reports the missing teachers instead of treating the class as ready.
        var dashboard = await new PtcAdminService(db, new Admin(), DbFixture.Settings(db), new ClassTeamService(db, new TestUser())).DashboardAsync();
        var missing = dashboard.Indicators.Single(i => i.Title == "Missing timetable assignments");
        Assert.NotEqual(PtcReadiness.Ready, missing.Status);
        Assert.Contains("No teacher assigned yet", missing.Detail);

        // Once a teacher is assigned, PTC resolves that subject to that actual teacher (and only that one).
        var (teacher, name) = await NewTeacherAsync(db, Math);
        Ok(await tt.UpdateSessionAsync(lesson, new SessionInput(cls, DayOfWeek.Sunday, 2, Math, "Math", teacher, null)));
        var options = await PtcSchedulingRules.ClassSubjectsAsync(db, cls, today, default);
        var only = Assert.Single(options);
        Assert.Equal((teacher, name, "Math"), (only.TeacherId, only.TeacherName, only.Subject));
        Assert.Equal(1, (await PtcSchedulingRules.UnassignedLessonsAsync(db, [(cls, today)], default))[cls].Lessons);
    }

    // ================================================================== the class timetable page

    [Fact]
    public async Task Class_timetable_shows_breaks_subject_colours_and_unassigned_lessons()
    {
        var cls = await fx.NewClassAsync();
        await using (var db = fx.NewContext())
        {
            var periods = DbFixture.Periods(db);
            // This class's own P1 / P2 and Break at the PDF's Pre-K times (so the class never blocks the school's PDF times).
            Ok((await periods.EditAsync(1, new PeriodInput(null, new(8, 0), new(9, 0), 1, true, true, null), PeriodScope.ThisClass, cls, null)).Result);
            Ok((await periods.EditAsync(2, new PeriodInput(null, new(9, 0), new(9, 45), 2, true, true, null), PeriodScope.ThisClass, cls, null)).Result);
            Ok((await periods.AddAsync(new PeriodInput("Break", new(9, 45), new(10, 15), 2, false, true, null), PeriodScope.ThisClass, cls, null)).Result);
            var map = await periods.MapAsync();
            var p1 = map.ForClass(cls).Single(s => s.IsActive && s.Number == 1);
            Ok(await DbFixture.Timetable(db).AssignAsync(new SessionInput(cls, DayOfWeek.Sunday, p1.Id, Math, "Math", null, "PDF: Math H")));
            Assert.True(map.ForClass(cls).Single(s => s.Name == "Break").IsBreak);
            Assert.False(p1.IsBreak);
        }
        var html = await fx.Factory.CreateClient().GetStringAsync($"/timetable/classes/{cls}");
        Assert.Contains("tt-break__label", html);
        Assert.Contains("tt-subj--orange", html);       // Math's colour
        Assert.Contains("tt-cell__line--unassigned", html);
        Assert.DoesNotContain("PDF: Math H", html);      // lesson notes are not shown on the timetable cards
        Assert.Contains("No teachers assigned yet.", html);

        // The lesson panel says it has no teacher and offers no substitute.
        await using var read = fx.NewContext();
        var id = await read.TimetableAssignments.Where(t => t.SchoolClassId == cls && t.EndedOn == null).Select(t => t.Id).SingleAsync();
        var slot = await read.TimetableAssignments.Where(t => t.Id == id).Select(t => t.TimeSlotId).SingleAsync();
        var panel = await fx.Factory.CreateClient().GetStringAsync($"/timetable/assign?classId={cls}&day=Sunday&slotId={slot}");
        Assert.Contains("Unassigned", panel);
        Assert.Contains("PDF: Math H", panel);           // …but are kept on the lesson and shown in its panel
        Assert.Equal("PDF: Math H", await read.TimetableAssignments.Where(t => t.Id == id).Select(t => t.Notes).SingleAsync());
        Assert.DoesNotContain("Substitute this week", panel);
        var form = await fx.Factory.CreateClient().GetStringAsync($"/timetable/sessions/{id}/edit");
        Assert.Contains("Unassigned &#x2014; ", form); // the "Unassigned" choice (Razor encodes the dash)
        Assert.DoesNotContain("data-val-required=\"Choose the teacher.\"", form);
    }

    // ================================================================== helpers

    private static async Task<(int Id, string Name)> NewTeacherAsync(SchoolManagement.Web.Data.SchoolDbContext db, int department)
    {
        var name = "Teacher " + DbFixture.Unique();
        var r = await DbFixture.Teachers(db).CreateAsync(name, "Teacher", null, department, null, null);
        return (Ok(r), name);
    }

    private sealed class Admin : IPtcAccess { public bool CanManage => true; }

    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Test runner";
        public int? StaffId => null;
        public bool IsVerified => false;
    }
}
