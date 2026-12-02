using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Timetables.Import;

namespace SchoolManagement.Web.Services.Timetables.Official;

/// <summary>What the official timetable import did (or, in a dry run, would do).</summary>
public sealed class OfficialTimetableReport
{
    public bool Applied { get; set; }
    public List<string> Errors { get; } = [];
    public List<string> Lines { get; } = [];
    public List<string> Verification { get; } = [];
    public int SchoolPeriodsChanged { get; set; }
    public int SchoolPeriodsRemoved { get; set; }
    public int ClassPeriodsAdded { get; set; }
    public int BreaksAdded { get; set; }
    public int ClassesUpdated { get; set; }
    public int ClassesUnchanged { get; set; }
    public int LessonsCreated { get; set; }
    public int LessonsEnded { get; set; }
    public int TeachersAssigned { get; set; }
}

/// <summary>
/// Updates the existing timetable to <see cref="SchoolTimetablePdf"/>: the school-wide periods get the PDF's times, each
/// class gets its own version of a period whose time differs and its own Break, and every class's lessons are replaced by
/// the PDF's — all WITHOUT a teacher (teacher distribution has not happened). Everything goes through the existing
/// <see cref="PeriodService"/> and <see cref="TimetableService"/> (same validation, overlap and order checks, history),
/// inside ONE transaction: a dry run (the default) or any failure rolls everything back. Previous lessons are ended from
/// this week (history kept), never deleted. A class whose current lessons already have teachers is refused, so the
/// import can never undo a later teacher distribution. Running it again changes nothing that already matches.
/// </summary>
public sealed class OfficialTimetableImporter(SchoolDbContext db, IClassTeamService years, ILoggerFactory logs)
{
    public const string ImportedBy = "Official timetable import (PDF)";
    public const string EndReason = "Replaced by the official school timetable (PDF)";

    private sealed class ImportUser : ICurrentUser
    {
        public string? Name => ImportedBy;
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    public async Task<OfficialTimetableReport> RunAsync(bool apply, CancellationToken ct = default)
    {
        var user = new ImportUser();
        var workload = new WorkloadService(db, user, logs.CreateLogger<WorkloadService>());
        var timetable = new TimetableService(db, workload, user);
        var periods = new PeriodService(db, user);
        var report = new OfficialTimetableReport();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var classes = await CheckAsync(timetable, report, ct);
            if (report.Errors.Count == 0) await SchoolPeriodsAsync(periods, report, ct);
            if (report.Errors.Count == 0) await ClassPeriodsAsync(periods, classes, report, ct);
            if (report.Errors.Count == 0) await LessonsAsync(timetable, periods, classes, report, ct);
            if (report.Errors.Count == 0) await VerifyAsync(periods, classes, report, ct);

            if (report.Errors.Count == 0 && apply)
            {
                await tx.CommitAsync(ct);
                report.Applied = true;
            }
            else await tx.RollbackAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
        return report;
    }

    // ------------------------------------------------------------------ 0. preconditions

    private sealed record ClassRef(int Id, string Name, OfficialClassTimetable Table);

    private async Task<List<ClassRef>> CheckAsync(TimetableService timetable, OfficialTimetableReport report, CancellationToken ct)
    {
        var classes = await db.Classes.AsNoTracking().Select(c => new { c.Id, c.Name, c.IsActive }).ToListAsync(ct);
        var result = new List<ClassRef>();
        foreach (var t in SchoolTimetablePdf.Classes)
        {
            var c = classes.SingleOrDefault(x => x.Name == t.ClassName);
            if (c is null) { report.Errors.Add($"{t.ClassName} (PDF page {t.Page}) is not a class of the school."); continue; }
            if (!c.IsActive) { report.Errors.Add($"{t.ClassName} is inactive."); continue; }
            result.Add(new ClassRef(c.Id, c.Name, t));
        }
        var missing = classes.Where(c => c.IsActive && SchoolTimetablePdf.Classes.All(t => t.ClassName != c.Name)).Select(c => c.Name).ToList();
        if (missing.Count > 0) report.Lines.Add($"Active classes not in the PDF (left unchanged): {string.Join(", ", missing)}.");

        // Every printed code must be a subject of an existing department (nothing is created).
        var departments = await db.Departments.AsNoTracking().Select(d => new { d.Id, d.Name }).ToListAsync(ct);
        foreach (var (code, map) in SchoolTimetablePdf.Codes)
        {
            var dept = departments.SingleOrDefault(d => d.Name == map.Department);
            if (dept is null) { report.Errors.Add($"“{code}”: department {map.Department} does not exist."); continue; }
            var subjects = await timetable.SubjectsAsync(dept.Id, ct);
            if (!subjects.Contains(map.Subject, StringComparer.Ordinal)) report.Errors.Add($"“{code}”: {map.Subject} is not a subject of {map.Department}.");
        }
        foreach (var t in SchoolTimetablePdf.Classes)
            for (var d = 0; d < ScheduleRules.Days.Length; d++)
                for (var p = 1; p <= SchoolTimetablePdf.Periods; p++)
                    if (t.Cell(d, p) is { } code && !SchoolTimetablePdf.Codes.ContainsKey(code))
                        report.Errors.Add($"{t.ClassName} {ScheduleRules.DayName(ScheduleRules.Days[d])} P{p}: unknown code “{code}”.");
        return result;
    }

    // ------------------------------------------------------------------ 1. school-wide periods

    private async Task SchoolPeriodsAsync(PeriodService periods, OfficialTimetableReport report, CancellationToken ct)
    {
        var map = await periods.MapAsync(ct);
        // School lesson periods beyond the PDF's eight (sample times, no lessons): removed (archived if ever used).
        foreach (var p in map.SchoolWide.Where(s => s.Number > SchoolTimetablePdf.Periods && s.IsActive && string.IsNullOrEmpty(s.Name)).OrderByDescending(s => s.Number).ToList())
        {
            if (!await ConfirmedAsync(c => periods.DeleteAsync(p.Id, PeriodScope.AllClasses, null, endLessons: false, c, ct), report, $"remove {p.Label}")) return;
            report.SchoolPeriodsRemoved++;
            report.Lines.Add($"School period {p.Label} ({p.Times}) removed: the PDF has {SchoolTimetablePdf.Periods} periods.");
        }

        // P8 … P1 (latest first, so a period never overlaps the next one's old times while it moves).
        for (var n = SchoolTimetablePdf.Periods; n >= 1; n--)
        {
            map = await periods.MapAsync(ct);
            var (start, end) = SchoolTimetablePdf.SchoolWide[n - 1];
            var p = map.SchoolWide.FirstOrDefault(s => s.Number == n && s.IsActive && string.IsNullOrEmpty(s.Name));
            if (p is not null && p.Start == start && p.End == end && p.AllDays) continue;
            var input = new PeriodInput(null, start, end, n, true, true, null);
            var what = p is null ? $"add school Period {n}" : $"set school {p.Label} to {ScheduleRules.Times(start, end)}";
            if (!await ConfirmedAsync(c => p is null ? periods.AddAsync(input, PeriodScope.AllClasses, null, c, ct) : periods.EditAsync(p.Id, input, PeriodScope.AllClasses, null, c, ct), report, what)) return;
            report.SchoolPeriodsChanged++;
            report.Lines.Add(p is null ? $"School Period {n} added ({ScheduleRules.Times(start, end)})." : $"School Period {n}: {p.Times} → {ScheduleRules.Times(start, end)}.");
        }

        // Breakfast 07:30–07:50: the same for every class — a school-wide, named, disabled period (a break, never a lesson).
        map = await periods.MapAsync(ct);
        if (!map.SchoolWide.Any(s => s.Name == SchoolTimetablePdf.BreakfastName && s.Start == SchoolTimetablePdf.BreakfastStart && s.End == SchoolTimetablePdf.BreakfastEnd))
        {
            var input = new PeriodInput(SchoolTimetablePdf.BreakfastName, SchoolTimetablePdf.BreakfastStart, SchoolTimetablePdf.BreakfastEnd, 1, false, true, null);
            if (!await ConfirmedAsync(c => periods.AddAsync(input, PeriodScope.AllClasses, null, c, ct), report, "add Breakfast")) return;
            report.BreaksAdded++;
            report.Lines.Add($"Breakfast ({ScheduleRules.Times(SchoolTimetablePdf.BreakfastStart, SchoolTimetablePdf.BreakfastEnd)}) added for every class.");
        }
    }

    // ------------------------------------------------------------------ 2. each class's own periods and Break

    private async Task ClassPeriodsAsync(PeriodService periods, IReadOnlyList<ClassRef> classes, OfficialTimetableReport report, CancellationToken ct)
    {
        foreach (var cls in classes)
        {
            var st = SchoolTimetablePdf.Structures[cls.Table.Structure];
            for (var n = SchoolTimetablePdf.Periods; n >= 1; n--)
            {
                var map = await periods.MapAsync(ct);
                var (start, end) = st.Periods[n - 1];
                var p = map.ForClass(cls.Id).FirstOrDefault(s => s.IsActive && s.Number == n);
                if (p is null) { report.Errors.Add($"{cls.Name} has no Period {n}."); return; }
                if (p.Start == start && p.End == end && p.AllDays) continue;
                // A school period with other times for this class: the class gets its own version (Edit → this class only).
                var input = new PeriodInput(p.Name, start, end, n, true, true, null);
                if (!await ConfirmedAsync(c => periods.EditAsync(p.Id, input, PeriodScope.ThisClass, cls.Id, c, ct), report, $"{cls.Name} Period {n}")) return;
                report.ClassPeriodsAdded++;
                report.Lines.Add($"{cls.Name}: own Period {n} {ScheduleRules.Times(start, end)} (school period {p.Times}).");
            }

            var after = await periods.MapAsync(ct);
            if (!after.ForClass(cls.Id).Any(s => s.ClassId == cls.Id && !s.IsActive && s.Name == SchoolTimetablePdf.BreakName && s.Start == st.BreakStart && s.End == st.BreakEnd))
            {
                var input = new PeriodInput(SchoolTimetablePdf.BreakName, st.BreakStart, st.BreakEnd, st.BreakAfter, false, true, null);
                if (!await ConfirmedAsync(c => periods.AddAsync(input, PeriodScope.ThisClass, cls.Id, c, ct), report, $"{cls.Name} Break")) return;
                report.BreaksAdded++;
                report.Lines.Add($"{cls.Name}: Break {ScheduleRules.Times(st.BreakStart, st.BreakEnd)} after Period {st.BreakAfter}.");
            }
        }
    }

    // ------------------------------------------------------------------ 3. lessons (no teacher)

    private sealed record Wanted(DayOfWeek Day, int SlotId, int DepartmentId, string Subject, string? Notes);

    private async Task LessonsAsync(TimetableService timetable, PeriodService periods, IReadOnlyList<ClassRef> classes, OfficialTimetableReport report, CancellationToken ct)
    {
        var departments = await db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Name, d => d.Id, ct);
        var yearId = (await years.YearsAsync(ct)).FirstOrDefault(y => y.IsCurrent)?.Id;
        foreach (var cls in classes)
        {
            var map = await periods.MapAsync(ct);
            var wanted = new List<Wanted>();
            for (var d = 0; d < ScheduleRules.Days.Length; d++)
            {
                var day = ScheduleRules.Days[d];
                for (var n = 1; n <= SchoolTimetablePdf.Periods; n++)
                {
                    if (cls.Table.Cell(d, n) is not { } code) continue;
                    var slot = map.ForClassDay(cls.Id, day).SingleOrDefault(s => s.Number == n);
                    if (slot is null) { report.Errors.Add($"{cls.Name} {ScheduleRules.DayName(day)}: no enabled Period {n}."); return; }
                    var subject = SchoolTimetablePdf.Codes[code];
                    wanted.Add(new Wanted(day, slot.Id, departments[subject.Department], subject.Subject, subject.Note));
                }
            }

            var current = await db.TimetableAssignments.AsNoTracking().Where(t => t.SchoolClassId == cls.Id && t.EndedOn == null)
                .Select(t => new { t.Id, t.Day, t.TimeSlotId, t.DepartmentId, t.Subject, t.Notes, t.TeacherId }).ToListAsync(ct);
            var same = current.Count == wanted.Count && current.All(c => c.TeacherId is null)
                && current.Select(c => new Wanted(c.Day, c.TimeSlotId, c.DepartmentId, c.Subject, c.Notes)).ToHashSet().SetEquals(wanted);
            if (same) { report.ClassesUnchanged++; continue; }
            if (current.Any(c => c.TeacherId is not null))
            {
                report.Errors.Add($"{cls.Name} already has {current.Count(c => c.TeacherId is not null)} lessons with teachers. The import never replaces assigned lessons; change them in the timetable instead.");
                return;
            }

            // The class's previous lessons end from this week (kept as history), then the PDF's lessons are added.
            foreach (var old in current)
            {
                var ended = await timetable.RemoveSessionAsync(old.Id, EndReason, ct);
                if (!ended.Succeeded) { report.Errors.Add($"{cls.Name}: {string.Join(" ", ended.Errors.Select(e => e.Value))}"); return; }
                report.LessonsEnded++;
            }
            foreach (var w in wanted)
            {
                var saved = await timetable.AssignAsync(new SessionInput(cls.Id, w.Day, w.SlotId, w.DepartmentId, w.Subject, TeacherId: null, w.Notes), ct);
                if (!saved.Succeeded)
                {
                    report.Errors.Add($"{cls.Name} {ScheduleRules.DayName(w.Day)} {w.Subject}: {string.Join(" ", saved.Errors.Select(e => e.Value))}");
                    return;
                }
                report.LessonsCreated++;
            }

            // The record of the import (as Timetables → Upload keeps one): what it created; the lessons wait for teachers.
            var notes = wanted.Where(w => w.Notes is not null).GroupBy(w => w.Notes!).Select(g => $"{g.Key} × {g.Count()}").ToList();
            db.TimetableImports.Add(new TimetableImport
            {
                SchoolClassId = cls.Id, AcademicYearId = yearId, FileName = SchoolTimetablePdf.SourceFile,
                SheetName = $"Page {cls.Table.Page.ToString(CultureInfo.InvariantCulture)}", Days = ScheduleRules.Days.Length, Periods = SchoolTimetablePdf.Periods,
                SubjectAssignments = wanted.Count, TeacherAssignments = 0, UnassignedTeachers = wanted.Count,
                Breaks = ScheduleRules.Days.Length * 2, Warnings = notes.Count, ReplacedLessons = current.Count,
                Details = JsonSerializer.Serialize(new TimetableImportDetails([],
                    [$"Imported from the official timetable PDF without teachers: teachers have not been distributed to classes yet ({wanted.Count} lessons unassigned).", .. notes]),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                ImportedBy = ImportedBy, ImportedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync(ct);
            report.ClassesUpdated++;
            report.Lines.Add($"{cls.Name} (page {cls.Table.Page}): {wanted.Count} lessons{(current.Count == 0 ? "" : $", {current.Count} previous lessons ended")}.");
        }
    }

    // ------------------------------------------------------------------ 4. verification against the PDF (inside the transaction)

    private async Task VerifyAsync(PeriodService periods, IReadOnlyList<ClassRef> classes, OfficialTimetableReport report, CancellationToken ct)
    {
        var map = await periods.MapAsync(ct);
        var lessons = await db.TimetableAssignments.AsNoTracking().Where(t => t.EndedOn == null)
            .Select(t => new { t.SchoolClassId, t.Day, t.TimeSlotId, Department = t.Department.Name, t.Subject, t.TeacherId }).ToListAsync(ct);
        report.TeachersAssigned = lessons.Count(l => l.TeacherId is not null && classes.Any(c => c.Id == l.SchoolClassId));
        var ok = 0;
        foreach (var cls in classes)
        {
            var st = SchoolTimetablePdf.Structures[cls.Table.Structure];
            var problems = new List<string>();
            var structure = map.ForClass(cls.Id);
            var active = structure.Where(s => s.IsActive).ToList();
            if (active.Count != SchoolTimetablePdf.Periods) problems.Add($"{active.Count} lesson periods (PDF: {SchoolTimetablePdf.Periods})");
            for (var n = 1; n <= SchoolTimetablePdf.Periods; n++)
            {
                var p = active.SingleOrDefault(s => s.Number == n);
                if (p is null || p.Start != st.Periods[n - 1].Start || p.End != st.Periods[n - 1].End || !p.AllDays)
                    problems.Add($"Period {n} is {p?.Times ?? "missing"} (PDF {ScheduleRules.Times(st.Periods[n - 1].Start, st.Periods[n - 1].End)})");
            }
            var breaks = structure.Where(s => !s.IsActive).ToList();
            if (!breaks.Any(b => b.Name == SchoolTimetablePdf.BreakfastName && b.Start == SchoolTimetablePdf.BreakfastStart && b.End == SchoolTimetablePdf.BreakfastEnd))
                problems.Add("no Breakfast 07:30–07:50");
            var brk = breaks.Where(b => b.Name == SchoolTimetablePdf.BreakName).ToList();
            if (brk.Count != 1 || brk[0].Start != st.BreakStart || brk[0].End != st.BreakEnd)
                problems.Add($"Break is {(brk.Count == 0 ? "missing" : string.Join(", ", brk.Select(b => b.Times)))} (PDF {ScheduleRules.Times(st.BreakStart, st.BreakEnd)})");
            // Its position: between the period it follows and the next one.
            else if (active.Single(s => s.Number == st.BreakAfter).End != st.BreakStart || active.Single(s => s.Number == st.BreakAfter + 1).Start != st.BreakEnd)
                problems.Add("the Break is not between the right periods");

            var mine = lessons.Where(l => l.SchoolClassId == cls.Id).ToList();
            var expected = 0;
            for (var d = 0; d < ScheduleRules.Days.Length; d++)
                for (var n = 1; n <= SchoolTimetablePdf.Periods; n++)
                {
                    var day = ScheduleRules.Days[d];
                    var code = cls.Table.Cell(d, n);
                    var here = mine.Where(l => l.Day == day && map.Get(l.TimeSlotId)?.Number == n && map.Get(l.TimeSlotId)?.IsActive == true).ToList();
                    if (code is null) { if (here.Count > 0) problems.Add($"{ScheduleRules.DayShort(day)} P{n} should be empty"); continue; }
                    expected++;
                    var want = SchoolTimetablePdf.Codes[code];
                    if (here.Count != 1 || here[0].Department != want.Department || here[0].Subject != want.Subject)
                        problems.Add($"{ScheduleRules.DayShort(day)} P{n}: {(here.Count == 0 ? "missing" : string.Join("/", here.Select(h => h.Subject)))} (PDF {code})");
                }
            if (mine.Count != expected) problems.Add($"{mine.Count} current lessons (PDF: {expected})");
            if (mine.Any(l => l.TeacherId is not null)) problems.Add($"{mine.Count(l => l.TeacherId is not null)} lessons have a teacher");
            if (mine.GroupBy(l => (l.Day, l.TimeSlotId)).Any(g => g.Count() > 1)) problems.Add("duplicate lessons in one period");

            if (problems.Count == 0) ok++;
            else report.Errors.Add($"Verification {cls.Name}: {string.Join("; ", problems)}.");
            report.Verification.Add($"{cls.Name,-5} page {cls.Table.Page,2}  structure {cls.Table.Structure}  lessons {mine.Count,2}/{expected,2}  "
                + $"break {ScheduleRules.Times(st.BreakStart, st.BreakEnd)} after P{st.BreakAfter}  teachers {mine.Count(l => l.TeacherId is not null)}  {(problems.Count == 0 ? "OK" : "MISMATCH")}");
        }
        report.Lines.Add($"Verified against the PDF: {ok} of {classes.Count} classes match exactly.");
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Runs a period change; when the service asks to confirm its plan (changes to every class), confirms exactly that plan.</summary>
    private static async Task<bool> ConfirmedAsync(Func<string?, Task<PeriodOutcome>> run, OfficialTimetableReport report, string what)
    {
        var outcome = await run(null);
        if (outcome.NeedsConfirmation) outcome = await run(outcome.Plan!.Fingerprint);
        if (outcome.Result.Succeeded) return true;
        report.Errors.Add($"Could not {what}: {string.Join(" ", outcome.Result.Errors.Select(e => e.Value))}");
        return false;
    }
}
