using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// <c>dotnet run -- correct-staff-qualifications --preview "…\Qualification_Correction_Preview.xlsx" [--apply]</c>:
/// reviews every active staff member's qualification data already imported from the staff workbooks and
/// (1) gives the imported qualification records their checked English wording (the original text is kept),
/// (2) records the Staff List's column-D qualification for people who have no qualification record yet, when its meaning is
/// certain and no other source disagrees, and (3) flags every other column-D value for review: unclear wording, or a value
/// that differs from the recorded qualification. Without --apply nothing is written. It never deletes a record or a source
/// value, never changes a source value's text, never touches a record edited on the profile, and running it again adds nothing.
/// </summary>
public static class StaffQualificationCorrectionCommand
{
    public const string Name = "correct-staff-qualifications";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        var i = Array.IndexOf(args, "--preview");
        var preview = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        if (preview is null)
        {
            Console.WriteLine("Usage: correct-staff-qualifications --preview <preview.xlsx> [--apply]");
            return 2;
        }
        using var scope = app.Services.CreateScope();
        var report = await new StaffQualificationCorrector(scope.ServiceProvider.GetRequiredService<SchoolDbContext>())
            .RunAsync(preview, args.Contains("--apply"));
        foreach (var line in report.Lines) Console.WriteLine(line);
        return 0;
    }
}

public sealed class StaffQualificationCorrectionReport
{
    public List<string> Lines { get; } = [];
    public List<StaffQualificationDecision> Decisions { get; } = [];
    public int StaffWithQualificationsBefore { get; set; }
    public int StaffWithQualificationsAfter { get; set; }
    public int StaffWithQualificationData { get; set; }
    public int RecordsReworded { get; set; }
    public int RecordsRecovered { get; set; }
    public int ArabicTranslated { get; set; }
    public int SameAsRecord { get; set; }
    public int FlaggedForReview { get; set; }
    public int Unchanged { get; set; }
}

public sealed record StaffQualificationDecision(int StaffId, string Employee, string What, string Original, string? Existing, string? Proposed,
    string Workbook, string Worksheet, int? Row, string? Column, string Decision, string Reason);

public sealed class StaffQualificationCorrector(SchoolDbContext db)
{
    public const string By = "Qualification correction";
    private const string ColumnD = "D";
    private const string StaffListSheet = "Sheet1";

    public async Task<StaffQualificationCorrectionReport> RunAsync(string previewPath, bool apply, CancellationToken ct = default)
    {
        var report = new StaffQualificationCorrectionReport();
        var staff = await db.StaffMembers.Where(s => s.ArchivedAt == null).Select(s => new { s.Id, s.FullName }).ToDictionaryAsync(s => s.Id, s => s.FullName, ct);
        var ids = staff.Keys.ToList();
        var quals = await db.StaffQualifications.Where(q => ids.Contains(q.StaffMemberId)).OrderBy(q => q.SortOrder).ToListAsync(ct);
        var values = await db.StaffSourceValues
            .Where(v => v.StaffMemberId != null && ids.Contains(v.StaffMemberId.Value)
                && (v.Field == StaffSourceField.Qualification || v.Field == StaffSourceField.GraduationYear
                    || (v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == StaffListSheet && v.Column == ColumnD)))
            .ToListAsync(ct);
        report.StaffWithQualificationsBefore = quals.Select(q => q.StaffMemberId).Distinct().Count();
        report.StaffWithQualificationData = values.Where(v => v.Field != StaffSourceField.GraduationYear && !string.IsNullOrWhiteSpace(v.Value))
            .Select(v => v.StaffMemberId!.Value).Union(quals.Select(q => q.StaffMemberId)).Distinct().Count();

        void Decide(int id, string what, string original, string? existing, string? proposed, StaffSourceValue? v, string decision, string reason, string? workbook = null) =>
            report.Decisions.Add(new(id, staff[id], what, original, existing, proposed, v?.Workbook ?? workbook ?? "", v?.Worksheet ?? "", v?.RowNumber, v?.Column, decision, reason));

        // ---- 1. Imported qualification records: the checked English wording, the original kept ----
        foreach (var q in quals.Where(q => q.OriginalText is not null))
        {
            var r = QualificationReadings.Read(q.OriginalText);
            var existing = Describe(q.Title, q.Specialization, q.Institution, q.GraduationYear, q.Grade);
            if (r is null)
            {
                report.Unchanged++;
                Decide(q.StaffMemberId, "Qualification record", q.OriginalText!, existing, null, null, "Kept as written", QualificationReadings.Doubt(q.OriginalText)!, q.Source);
                continue;
            }
            if (q.UpdatedBy is { } by && by != "Excel import" && by != By)
            {
                report.Unchanged++;
                Decide(q.StaffMemberId, "Qualification record", q.OriginalText!, existing, null, null, "Left as it is", $"Edited on the profile by {by}.", q.Source);
                continue;
            }
            var (title, spec, inst, grade) = (r.Title, q.Specialization ?? r.Specialization, q.Institution ?? r.Institution, q.Grade ?? r.Grade);
            if (q.Title == title && q.Specialization == spec && q.Institution == inst && q.Grade == grade)
            {
                report.Unchanged++;
                Decide(q.StaffMemberId, "Qualification record", q.OriginalText!, existing, null, null, "Already correct", "The English wording is already recorded.", q.Source);
                continue;
            }
            Decide(q.StaffMemberId, "Qualification record", q.OriginalText!, existing, Describe(title, spec, inst, q.GraduationYear, grade), null,
                QualificationReadings.IsArabic(q.OriginalText) ? "Translated" : "Wording standardized",
                "The original text stays recorded with the qualification.", q.Source);
            (q.Title, q.Specialization, q.Institution, q.Grade, q.UpdatedBy) = (title, spec, inst, grade, By);
            report.RecordsReworded++;
            if (QualificationReadings.IsArabic(q.OriginalText)) report.ArabicTranslated++;
        }

        // ---- 2. The Staff List's column D (no header): recover, confirm, or flag ----
        var columnD = values.Where(v => v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == StaffListSheet && v.Column == ColumnD
            && !string.IsNullOrWhiteSpace(v.Value)).OrderBy(v => v.StaffMemberId).ThenBy(v => v.RowNumber).ToList();
        foreach (var d in columnD)
        {
            var id = d.StaffMemberId!.Value;
            var mine = quals.Where(q => q.StaffMemberId == id).ToList();
            var reading = QualificationReadings.Read(d.Value);
            var recorded = string.Join("; ", mine.Select(q => Describe(q.Title, q.Specialization, q.Institution, q.GraduationYear, q.Grade)));

            if (d.ReviewedAt is not null)
            {
                report.Unchanged++;
                Decide(id, "Staff List column D", d.Value, recorded, null, d, "Already decided", $"Reviewed by {d.ReviewedBy}: {d.Resolution}");
                continue;
            }
            if (mine.Any(q => QualificationReadings.Normalize(q.OriginalText) == QualificationReadings.Normalize(d.Value)))
            {
                report.Unchanged++;
                Decide(id, "Staff List column D", d.Value, recorded, null, d, "Already recorded", "This value is already a qualification record.");
                if (d.Status == StaffSourceStatus.Informational)
                    (d.Status, d.Note) = (StaffSourceStatus.Matches, "Same text as the recorded qualification.");
                continue;
            }

            // The hiring report's own qualification values for this person (including rows that were not imported).
            var hiring = values.Where(v => v.StaffMemberId == id && v.Field == StaffSourceField.Qualification && !string.IsNullOrWhiteSpace(v.Value)).ToList();
            string decision, reason;
            StaffSourceStatus status;
            if (mine.Count == 0 && reading is not null && hiring.All(h => QualificationReadings.Read(h.Value)?.Key == reading.Key))
            {
                var year = ConfirmedYear(hiring, values);
                var source = $"{d.Workbook} · {d.Worksheet} · row {d.RowNumber} · column D (no header)"
                    + (year is { } y ? $"; graduation year {y} from {string.Join(", ", hiring.Select(h => $"{h.Workbook} row {h.RowNumber}"))}" : "");
                var q = new StaffQualification
                {
                    StaffMemberId = id, Title = reading.Title, Specialization = reading.Specialization, Institution = reading.Institution, Grade = reading.Grade,
                    GraduationYear = year, OriginalText = Cut(d.Value, StaffQualification.OriginalTextMaxLength), Source = Cut(source, StaffQualification.SourceMaxLength),
                    SortOrder = 1, CreatedBy = By, UpdatedBy = By,
                };
                db.StaffQualifications.Add(q);
                quals.Add(q);
                report.RecordsRecovered++;
                if (QualificationReadings.IsArabic(d.Value)) report.ArabicTranslated++;
                (status, decision) = (StaffSourceStatus.Imported, "Recorded as a qualification");
                reason = $"No qualification was recorded. English: {Describe(q.Title, q.Specialization, q.Institution, year, q.Grade)}; the original text is kept"
                    + (hiring.Count > 0 ? $"; the hiring report agrees ({string.Join("; ", hiring.Select(h => h.Value.Trim()))})." : ".");
                Decide(id, "Staff List column D", d.Value, null, Describe(q.Title, q.Specialization, q.Institution, year, q.Grade), d, decision, reason);
            }
            else if (reading is not null && mine.Any(q => QualificationReadings.Read(q.OriginalText)?.Key == reading.Key))
            {
                report.SameAsRecord++;
                (status, decision) = (StaffSourceStatus.Matches, "Same as the recorded qualification");
                reason = $"Means the same qualification as the recorded one ({recorded}).";
                Decide(id, "Staff List column D", d.Value, recorded, null, d, decision, reason);
            }
            else
            {
                report.FlaggedForReview++;
                (status, decision) = (StaffSourceStatus.NeedsVerification, "Flagged for review");
                reason = reading is null ? QualificationReadings.Doubt(d.Value)!
                    : mine.Count > 0 ? $"Differs from the recorded qualification ({recorded}): kept for review, nothing added."
                    : $"Differs from the hiring report ({string.Join("; ", hiring.Select(h => h.Value.Trim()))}): kept for review, nothing added.";
                Decide(id, "Staff List column D", d.Value, recorded.Length == 0 ? null : recorded, reading?.Title, d, decision, reason);
            }
            // The cell's text, position and header stay exactly as imported; only what was done with it is recorded.
            if (d.Status == StaffSourceStatus.Informational)
            {
                d.Status = status;
                d.Note = Cut(reason, StaffSourceValue.NoteMaxLength);
            }
        }

        report.StaffWithQualificationsAfter = quals.Select(q => q.StaffMemberId).Distinct().Count();
        if (apply)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            using (StaffChangeScope.Begin(By, "Qualification correction · staff workbooks (English wording, Staff List column D)"))
                await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        Summarize(report, apply);
        WritePreview(previewPath, report, apply);
        return report;
    }

    /// <summary>The graduation year when every hiring-report row of the same qualification gives the same valid year.</summary>
    private static int? ConfirmedYear(List<StaffSourceValue> hiring, List<StaffSourceValue> values)
    {
        if (hiring.Count == 0) return null;
        var years = hiring.Select(h => values.FirstOrDefault(g => g.StaffMemberId == h.StaffMemberId && g.Workbook == h.Workbook
            && g.Worksheet == h.Worksheet && g.RowNumber == h.RowNumber && g.Field == StaffSourceField.GraduationYear)?.Value?.Trim()).ToList();
        if (years.Any(y => y is null)) return null;
        var distinct = years.Distinct().ToList();
        return distinct.Count == 1 && int.TryParse(distinct[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            && year is >= StaffQualification.MinYear and <= StaffQualification.MaxYear ? year : null;
    }

    private static string Describe(string title, string? spec, string? inst, int? year, string? grade) =>
        string.Join(" · ", new[] { title, spec, inst, year?.ToString(CultureInfo.InvariantCulture), grade }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static string? Cut(string? s, int max) => s is { Length: > 0 } v && v.Length > max ? v[..max] : s;

    private static void Summarize(StaffQualificationCorrectionReport r, bool apply)
    {
        r.Lines.Add($"Staff qualification correction — {(apply ? "APPLIED" : "PREVIEW ONLY (nothing written)")}");
        r.Lines.Add($"  Active staff with qualification data in THRYD or the workbooks: {r.StaffWithQualificationData}");
        r.Lines.Add($"  Staff with a qualification record: {r.StaffWithQualificationsBefore} before, {r.StaffWithQualificationsAfter} after");
        r.Lines.Add($"  Records given their English wording: {r.RecordsReworded}; recovered from Staff List column D: {r.RecordsRecovered}; Arabic values translated: {r.ArabicTranslated}");
        r.Lines.Add($"  Column D same as the recorded qualification: {r.SameAsRecord}; flagged for review: {r.FlaggedForReview}; unchanged / already done: {r.Unchanged}");
    }

    private static void WritePreview(string path, StaffQualificationCorrectionReport r, bool apply)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Decisions");
        string[] head = ["Employee", "Staff ID", "Value", "Original (as written)", "Existing", "Proposed", "Workbook", "Worksheet", "Row", "Column", "Decision", "Reason"];
        for (var c = 0; c < head.Length; c++) ws.Cell(1, c + 1).Value = head[c];
        var row = 2;
        foreach (var d in r.Decisions.OrderBy(d => d.Employee).ThenBy(d => d.What))
        {
            object?[] cells = [d.Employee, d.StaffId, d.What, d.Original, d.Existing, d.Proposed, d.Workbook, d.Worksheet, d.Row, d.Column, d.Decision, d.Reason];
            for (var c = 0; c < cells.Length; c++) ws.Cell(row, c + 1).Value = cells[c] switch { null => "", int i => i, var o => o.ToString() };
            row++;
        }
        ws.Row(1).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, 200, 8, 60);
        var s = wb.AddWorksheet("Summary");
        s.Cell(1, 1).Value = apply ? "Applied" : "Preview only — nothing was written";
        var line = 3;
        foreach (var l in r.Lines) s.Cell(line++, 1).Value = l;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        wb.SaveAs(path);
    }
}
