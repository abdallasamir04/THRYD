using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// <c>dotnet run -- reconcile-staff-records --folder "E:\noo\staff" --preview "…\Staff_Records_Reconciliation.xlsx" [--apply]</c>:
/// brings the stored staff records in line with the three source workbooks for the Super Admin Staff Records page.
/// Without --apply nothing is written (preview only). With --apply, in one transaction, it makes only changes the sources
/// support with certainty, each recorded in the change history:
/// <list type="number">
/// <item>Headers: the Staff List's columns D, E and F, stored on 7 Dec 2026 without a header, are headed "المؤهل", "phone"
/// and "start date" in the workbook copy of 8 Dec 2026. The stored cells get those headers and fields (values unchanged).</item>
/// <item>Qualifications: each existing record gets its degree type, the Arabic wording when an Arabic source agrees with it,
/// the corrected English terminology, and a verification status (never "Verified"). No record is created or removed.</item>
/// <item>Notes: the English translation of each Arabic note imported from the hiring report (the Arabic is not changed).</item>
/// <item>Contract: the hiring report's "Contract" value, when the person is identified and every row of theirs agrees.</item>
/// </list>
/// It never changes a source value's text, never applies a start date, phone or date of birth, never merges people and
/// never creates staff, accounts or qualifications. Running it again changes nothing.
/// </summary>
public static class StaffRecordsReconcileCommand
{
    public const string Name = "reconcile-staff-records";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        var folder = Arg("--folder");
        var preview = Arg("--preview");
        if (folder is null || preview is null)
        {
            Console.WriteLine("Usage: reconcile-staff-records --folder <workbooks folder> --preview <preview.xlsx> [--apply]");
            return 2;
        }
        using var scope = app.Services.CreateScope();
        var report = await new StaffRecordsReconciler(scope.ServiceProvider.GetRequiredService<SchoolDbContext>())
            .RunAsync(folder, preview, args.Contains("--apply"));
        foreach (var line in report.Lines) Console.WriteLine(line);
        return report.Errors.Count == 0 ? 0 : 1;
    }
}

public sealed record ReconcileDecision(string Area, int? StaffId, string Employee, string What, string? Before, string? After, string Decision, string Reason);

public sealed class StaffRecordsReconcileReport
{
    public List<string> Lines { get; } = [];
    public List<string> Errors { get; } = [];
    public List<ReconcileDecision> Decisions { get; } = [];
}

public sealed class StaffRecordsReconciler(SchoolDbContext db)
{
    public const string By = "Staff records reconciliation";
    public const string NoteTranslator = "Import translation (review recommended)";
    private const string StaffListSheet = "Sheet1";
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;

    /// <summary>
    /// The Arabic notes of the hiring report (column J) and their English translation. Papers are named with the terms of the
    /// HR Documents Center; an Arabic term that has no exact English equivalent is kept in brackets. Nothing ambiguous is added.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> NoteTranslations = new Dictionary<string, string>
    {
        ["ناقص اصل المؤهل فقط"] = "Only the original qualification certificate is missing.",
        ["تم تحضير الاوراق وتسلم يوم الحضور"] = "Papers prepared; to be handed in on the first day of attendance.",
        ["لم يتم بعد"] = "Not done yet.",
        ["تم استلام نموذج 111 + اصل شهادة الميلاد+صور للبطاقة + كعب العمل فقط"] =
            "Received only: Form 111, the original birth certificate, copies of the national ID card and the labor office work record (كعب العمل).",
        ["تم استلام اصل المؤهل + شهادة الجيش + صور البطاقة فقط"] =
            "Received only: the original qualification certificate, the military service certificate and copies of the national ID card.",
        ["جاري تحضير الاوراق"] = "Papers are being prepared.",
        ["جاري تحضي الاوراق"] = "Papers are being prepared.",
        ["جاري تجهيز الاوراق"] = "Papers are being prepared.",
        ["تم استلام الاوراق ناقص برنت التأمينات وتحليل المخدرات"] =
            "Papers received; the social insurance print-out and the drug test are missing.",
        ["ناقص تحليل المخدرات"] = "The drug test is missing.",
        ["ناقص كعب العمل والفيش وصورة البطاقة"] =
            "Missing: the labor office work record (كعب العمل), the criminal record certificate and a copy of the national ID card.",
        ["تم تسليم الاوراق لبيتر"] = "Papers handed to Peter.",
        ["سيتم تسليم اوراق التعيين عند الحضور"] = "The appointment papers will be handed in on arrival.",
        ["استلام اصل المؤهل وششهادة الميلاد والصور والفيش ناقص تحليل المخدرات"] =
            "Received the original qualification certificate, the birth certificate, the photos and the criminal record certificate; the drug test is missing.",
        ["تم"] = "Done.",
    };

    public static string? TranslateNote(string? arabic) =>
        arabic is null ? null : NoteTranslations.GetValueOrDefault(QualificationReadings.Normalize(arabic));

    /// <summary>The Staff List's header row and the fields its once-unlabelled columns hold, by the headers of the 8 Dec 2026 copy.</summary>
    private static readonly (string Column, string Header, StaffSourceField Field)[] StaffListColumns =
    [
        ("D", "المؤهل", StaffSourceField.Qualification),
        ("E", "phone", StaffSourceField.Phone),
        ("F", "start date", StaffSourceField.StartDate),
    ];

    public async Task<StaffRecordsReconcileReport> RunAsync(string folder, string previewPath, bool apply, CancellationToken ct = default)
    {
        var report = new StaffRecordsReconcileReport();
        var stamp = SchoolTime.Current.Now.ToString("d MMM yyyy", C);

        // ---- 0. the Staff List's headers, read from the workbook (never written) ----
        Dictionary<string, string> headers;
        try { headers = ReadStaffListHeaders(Path.Combine(folder, StaffSourceImporter.StaffListFile)); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            report.Errors.Add(ex.Message);
            report.Lines.Add("ERROR " + ex.Message);
            return report;
        }

        await using var tx = apply ? await db.Database.BeginTransactionAsync(ct) : null;
        var staff = await db.StaffMembers.OrderBy(s => s.Id).ToDictionaryAsync(s => s.Id, ct);
        string Name(int? id) => id is { } i && staff.TryGetValue(i, out var s) ? s.FullName : "";
        void Decide(string area, int? id, string what, string? before, string? after, string decision, string reason, string? name = null) =>
            report.Decisions.Add(new(area, id, name ?? Name(id), what, before, after, decision, reason));

        // ---- 1. headers and fields of the Staff List's once-unlabelled columns ----
        var values = await db.StaffSourceValues.ToListAsync(ct);
        foreach (var (column, expected, field) in StaffListColumns)
        {
            var header = headers.GetValueOrDefault(column);
            if (header is null || !header.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                Decide("Headers", null, $"Staff List column {column}", null, header, "Not changed",
                    $"The workbook's header is \"{header ?? "(none)"}\", not \"{expected}\": the column's meaning is not confirmed.", "");
                continue;
            }
            foreach (var v in values.Where(v => v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == StaffListSheet && v.Column == column && v.Header is null))
            {
                var oldField = v.Field;
                v.Header = header;
                v.Field = field;
                var note = $"Stored on 7 Dec 2026 without a header; the workbook copy of 8 Dec 2026 heads column {column} \"{header.Trim()}\".";
                if (field == StaffSourceField.StartDate && v.StaffMemberId is not null && v.Status == StaffSourceStatus.Informational)
                {
                    var readings = StaffRecordsService.DateReadings(v.Value);
                    if (readings.Count != 1)
                    {
                        v.Status = StaffSourceStatus.NeedsVerification;
                        note += readings.Count == 0 ? " Not a readable date." : " Day and month could be swapped. Not applied to the contract start date.";
                    }
                    else note += $" Read as {readings[0].ToString("yyyy-MM-dd", C)}. Not applied: the contract start date affects attendance and needs a Super Admin's confirmation.";
                }
                v.Note = Cut(note + (v.Note is { Length: > 0 } n ? " " + n : ""), StaffSourceValue.NoteMaxLength);
                Decide("Headers", v.StaffMemberId, $"Staff List row {v.RowNumber}, column {column}", $"(no header) · {oldField}", $"{header.Trim()} · {field}",
                    "Header recorded", "The value is unchanged; only its header and field are recorded.", v.SourceName.Trim());
            }
        }

        // ---- 2. qualifications ----
        var quals = await db.StaffQualifications.OrderBy(q => q.StaffMemberId).ThenBy(q => q.SortOrder).ToListAsync(ct);
        foreach (var q in quals)
        {
            var person = Name(q.StaffMemberId);
            if (q.UpdatedBy is { } editor && editor is not ("Excel import" or StaffQualificationCorrector.By or By) && q.CreatedBy != editor)
            {
                Decide("Qualifications", q.StaffMemberId, q.Title, null, null, "Left as it is", $"Edited by {editor} on the profile.");
                continue;
            }
            var mine = values.Where(v => v.StaffMemberId == q.StaffMemberId).ToList();
            var evidence = QualificationEvidence.For(mine);
            var plan = evidence.Plan();
            var before = Describe(q);

            q.SourceValueId ??= MatchSource(q, mine)?.Id;
            if (plan.Conflict is null && plan.Title is not null)
            {
                q.Title = Cut(plan.Title, StaffQualification.TitleMaxLength);
                q.Specialization = plan.Specialization ?? q.Specialization;
                q.Institution = plan.Institution ?? q.Institution;
                q.Grade = plan.Grade ?? q.Grade;
                q.GraduationYear ??= plan.Year;
            }
            q.DegreeType ??= plan.DegreeType;
            if (plan.Conflict is null && plan.Arabic is not null) q.ArabicText ??= Cut(plan.Arabic, StaffQualification.OriginalTextMaxLength);
            if (q.VerificationStatus != QualificationStatus.Verified)
            {
                q.VerificationStatus = plan.Status;
                q.VerificationNote = Cut(plan.Note, StaffQualification.VerificationNoteMaxLength);
            }
            var after = Describe(q);
            Decide("Qualifications", q.StaffMemberId, "Qualification #" + q.Id, before, after,
                before == after ? "Unchanged" : StatusLabel(q.VerificationStatus), plan.Note);
        }

        if (apply)
            using (StaffChangeScope.Begin(By, $"{By} · qualification terminology and verification status ({stamp})"))
                await db.SaveChangesAsync(ct);

        // staff with qualification wording in a source but no record: reported (a Super Admin records it from the editor)
        var withRecord = quals.Select(q => q.StaffMemberId).ToHashSet();
        foreach (var g in values.Where(v => v.StaffMemberId is { } id && !withRecord.Contains(id) && staff[id].ArchivedAt is null && IsQualification(v))
                     .GroupBy(v => v.StaffMemberId!.Value))
        {
            var plan = QualificationEvidence.For(g.ToList()).Plan();
            Decide("Qualifications", g.Key, "No qualification record", null, plan.Title ?? plan.Suggestion,
                "Awaiting a Super Admin (" + StatusLabel(plan.Status) + ")", plan.Note);
        }

        // ---- 3. translations of the Arabic notes ----
        var notes = await db.StaffNotes.Where(n => n.Translation == null).ToListAsync(ct);
        foreach (var n in notes.Where(n => QualificationReadings.IsArabic(n.Text)))
        {
            var english = TranslateNote(n.Text);
            if (english is null)
            {
                Decide("Notes", n.StaffMemberId, "Note #" + n.Id, n.Text, null, "Not translated", "No checked translation for this wording: kept in Arabic only.");
                continue;
            }
            n.Translation = english;
            n.TranslatedBy = NoteTranslator;
            db.StaffChangeLogs.Add(new StaffChangeLog
            {
                StaffMemberId = n.StaffMemberId, Field = "NoteTranslation", OldValue = null, NewValue = english, ChangedAt = DateTime.UtcNow,
                ChangedBy = By, Source = $"{By} · translation of the hiring report note", Entity = "Note", EntityId = n.Id,
            });
            Decide("Notes", n.StaffMemberId, "Note #" + n.Id, n.Text, english, "Translation added", "The Arabic note is unchanged; the translation is shown in the records.");
        }

        if (apply) await db.SaveChangesAsync(ct);

        // ---- 4. the hiring report's Contract column ----
        var contracts = values.Where(v => v.Workbook == StaffSourceImporter.HiringReportFile && v.Field == StaffSourceField.Contract && v.StaffMemberId is not null)
            .GroupBy(v => v.StaffMemberId!.Value);
        foreach (var g in contracts)
        {
            var s = staff[g.Key];
            var written = g.Select(v => ContractText(v.Value)).Distinct().ToList();
            var rows = string.Join(", ", g.Select(v => v.RowNumber));
            if (written.Count != 1)
            {
                Decide("Contract", s.Id, "Contract", s.ContractStatus, null, "Not applied", $"The rows ({rows}) disagree: {string.Join(" / ", g.Select(v => v.Value))}.");
                continue;
            }
            if (s.ContractStatus == written[0]) { Decide("Contract", s.Id, "Contract", s.ContractStatus, written[0], "Unchanged", "Already recorded."); continue; }
            if (s.ContractStatus is { Length: > 0 } current)
            {
                Decide("Contract", s.Id, "Contract", current, written[0], "Not applied", "THRYD already holds a different value: kept.");
                continue;
            }
            using (StaffChangeScope.Begin(By, $"{By} · hiring report row {rows} (Contract)"))
            {
                s.ContractStatus = written[0];
                if (apply) await db.SaveChangesAsync(ct);
            }
            Decide("Contract", s.Id, "Contract", null, written[0], "Recorded", $"Hiring report row {rows}, column I \"Contract\". It creates no contract dates and does not change attendance.");
        }

        if (apply)
        {
            using (StaffChangeScope.Begin(By, $"{By} · {stamp}"))
                await db.SaveChangesAsync(ct);
            await tx!.CommitAsync(ct);
        }
        WritePreview(previewPath, report, apply);
        Summarize(report, apply);
        return report;
    }

    // ------------------------------------------------------------------ helpers

    private static Dictionary<string, string> ReadStaffListHeaders(string path)
    {
        if (!File.Exists(path)) throw new IOException($"Workbook not found: {path}");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        using var wb = new XLWorkbook(copy);
        var ws = wb.Worksheet(StaffListSheet);
        if (ws.Cell(10, "B").GetString().Trim() != "Employee Name")
            throw new InvalidDataException("Staff List Sheet1 row 10 is not the header row (\"Employee Name\" in column B). Nothing was changed.");
        return new[] { "A", "B", "C", "D", "E", "F" }.ToDictionary(c => c, c => ws.Cell(10, c).GetString());
    }

    public static bool IsQualification(StaffSourceValue v) =>
        v.Field == StaffSourceField.Qualification
        || (v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == StaffListSheet && v.Column == "D");

    private static StaffSourceValue? MatchSource(StaffQualification q, List<StaffSourceValue> mine) =>
        q.OriginalText is null ? null : mine.Where(IsQualification).FirstOrDefault(v => v.Value == q.OriginalText && q.Source != null && q.Source.Contains($"row {v.RowNumber}"))
            ?? mine.Where(IsQualification).FirstOrDefault(v => v.Value == q.OriginalText);

    /// <summary>"تم" and "Done" are the same value: recorded in English.</summary>
    public static string ContractText(string value) => QualificationReadings.Normalize(value) switch
    {
        "تم" => "Done",
        var v => v,
    };

    public static string StatusLabel(QualificationStatus s) => s switch
    {
        QualificationStatus.Verified => "Verified",
        QualificationStatus.Unverified => "Unverified",
        QualificationStatus.NeedsReview => "Needs Review",
        QualificationStatus.Incomplete => "Incomplete",
        _ => s.ToString(),
    };

    private static string Describe(StaffQualification q) => string.Join(" · ", new[]
    {
        q.Title, q.DegreeType, q.Specialization, q.Institution, q.GraduationYear?.ToString(C), q.Grade, q.ArabicText,
        StatusLabel(q.VerificationStatus),
    }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;

    private static void WritePreview(string path, StaffRecordsReconcileReport report, bool apply)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var wb = new XLWorkbook();
        var summary = wb.AddWorksheet("Summary");
        summary.Cell(1, 1).Value = apply ? "Staff records reconciliation — APPLIED" : "Staff records reconciliation — PREVIEW (nothing written to the database)";
        summary.Cell(1, 1).Style.Font.Bold = true;
        var r = 3;
        foreach (var g in report.Decisions.GroupBy(d => (d.Area, d.Decision)).OrderBy(g => g.Key.Area).ThenBy(g => g.Key.Decision))
        {
            summary.Cell(r, 1).Value = g.Key.Area; summary.Cell(r, 2).Value = g.Key.Decision; summary.Cell(r, 3).Value = g.Count(); r++;
        }
        summary.Columns().AdjustToContents();
        foreach (var area in report.Decisions.Select(d => d.Area).Distinct())
        {
            var ws = wb.AddWorksheet(area);
            string[] head = ["Employee", "THRYD id", "Item", "Before", "After", "Decision", "Reason"];
            for (var i = 0; i < head.Length; i++) ws.Cell(1, i + 1).Value = head[i];
            ws.Row(1).Style.Font.Bold = true;
            var row = 2;
            foreach (var d in report.Decisions.Where(d => d.Area == area).OrderBy(d => d.Employee))
            {
                ws.Cell(row, 1).Value = d.Employee;
                if (d.StaffId is { } id) ws.Cell(row, 2).Value = id;
                ws.Cell(row, 3).Value = d.What; ws.Cell(row, 4).Value = d.Before ?? ""; ws.Cell(row, 5).Value = d.After ?? "";
                ws.Cell(row, 6).Value = d.Decision; ws.Cell(row, 7).Value = d.Reason;
                row++;
            }
            ws.SheetView.FreezeRows(1);
            if (row > 2) ws.RangeUsed()!.SetAutoFilter();
            ws.Columns().AdjustToContents(1, 200, 10, 70);
        }
        wb.SaveAs(path);
    }

    private static void Summarize(StaffRecordsReconcileReport report, bool apply)
    {
        report.Lines.Add($"Staff records reconciliation — {(apply ? "APPLIED" : "PREVIEW ONLY (nothing written)")}");
        foreach (var g in report.Decisions.GroupBy(d => (d.Area, d.Decision)).OrderBy(g => g.Key.Area).ThenBy(g => g.Key.Decision))
            report.Lines.Add($"  {g.Key.Area}: {g.Key.Decision} {g.Count()}");
    }
}

/// <summary>
/// What the source workbooks say about one person's qualification: the Staff List's Arabic wording (column D, "المؤهل"),
/// the hiring report's English wording (column F) and graduation year (column G). <see cref="Plan"/> combines them without
/// guessing: the Arabic wording gives the official English title, the other source may only add detail it agrees with,
/// and any disagreement or unclear wording is flagged instead of resolved.
/// </summary>
public sealed class QualificationEvidence
{
    public List<StaffSourceValue> Arabic { get; } = [];
    public List<StaffSourceValue> English { get; } = [];
    public List<StaffSourceValue> Years { get; } = [];

    public static QualificationEvidence For(IEnumerable<StaffSourceValue> values)
    {
        var e = new QualificationEvidence();
        foreach (var v in values.Where(v => !string.IsNullOrWhiteSpace(v.Value)))
        {
            if (v.Workbook == StaffSourceImporter.OlderReportFile) continue; // an older copy of the hiring report: never a second witness
            if (v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == "Sheet1" && v.Column == "D") e.Arabic.Add(v);
            else if (v.Workbook == StaffSourceImporter.HiringReportFile && v.Field == StaffSourceField.Qualification) e.English.Add(v);
            else if (v.Workbook == StaffSourceImporter.HiringReportFile && v.Field == StaffSourceField.GraduationYear) e.Years.Add(v);
        }
        return e;
    }

    public sealed record Result(string? Title, string? DegreeType, string? Specialization, string? Institution, string? Grade, int? Year,
        string? Arabic, QualificationStatus Status, string Note, string? Conflict, string? Suggestion);

    public Result Plan()
    {
        var arabic = Arabic.Select(v => v.Value).Distinct().ToList();
        var english = English.Select(v => v.Value).Select(QualificationReadings.Normalize).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var years = Years.Select(v => int.TryParse(v.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var y) ? y : (int?)null).Where(y => y is not null).Distinct().ToList();
        var a = arabic.Count == 1 ? QualificationReadings.Read(arabic[0]) : null;
        // Several hiring-report rows (one person listed twice) count as one witness only when they read as the same degree and
        // differ at most in detail (one names the subject, the other does not): the more detailed one is used.
        var readingsB = english.Select(QualificationReadings.Read).ToList();
        var sameB = readingsB.Count > 0 && readingsB.All(r => r is not null) && readingsB.Select(r => r!.Key).Distinct().Count() == 1
            && readingsB.Select(r => r!.Specialization).Where(x => x is not null).Distinct().Count() <= 1;
        var b = english.Count == 1 ? readingsB[0] : sameB ? readingsB.OrderByDescending(r => r!.Specialization is not null).First() : null;
        var englishShown = b is not null && english.Count > 1 ? english[readingsB.IndexOf(b)] : english.FirstOrDefault();
        int? year = years.Count == 1 ? years[0] : null;
        var notes = new List<string>();
        string? conflict = null;

        if (arabic.Count > 1) conflict = "The Staff List gives different wordings.";
        if (english.Count > 1 && !sameB) conflict = $"The hiring report gives different wordings: {string.Join(" / ", english)}.";
        if (english.Count > 1 && sameB) notes.Add($"The hiring report lists this person twice ({string.Join(" / ", english)}); both read as the same degree.");
        if (years.Count > 1) notes.Add($"The hiring report gives different graduation years ({string.Join(", ", years)}): none recorded from it.");

        var unclearA = arabic.Count == 1 && a is null ? QualificationReadings.Doubt(arabic[0]) : null;
        var unclearB = english.Count == 1 && b is null ? QualificationReadings.Doubt(english[0]) : null;
        if (a is not null && b is not null && !QualificationReadings.Compatible(a.Key, b.Key))
            conflict = $"The sources disagree: the Staff List says \"{arabic[0].Trim()}\" ({a.Title}) and the hiring report says \"{englishShown}\" ({b.Title}).";
        if (arabic.Count == 1 && english.Count == 1 && (unclearA is not null || unclearB is not null) && conflict is null)
            conflict = $"The Staff List says \"{arabic[0].Trim()}\" and the hiring report says \"{english[0]}\"; " + (unclearA ?? unclearB);

        var suggestion = arabic.Count == 1 ? QualificationReadings.Suggestion(arabic[0])?.Title : null;
        if (conflict is not null)
            return new(null, (a ?? b)?.DegreeType is { } dt && (a is null || b is null || a.DegreeType == b.DegreeType) ? dt : null, null, null, null, year,
                null, QualificationStatus.NeedsReview, conflict + " Nothing was changed: a Super Admin decides.", conflict, suggestion);
        if (unclearA is not null || unclearB is not null)
            return new(null, null, null, null, null, year, null, QualificationStatus.NeedsReview, (unclearA ?? unclearB)!, null, suggestion);

        var main = a ?? b;
        if (main is null)
            return new(null, null, null, null, null, year, null, QualificationStatus.Incomplete, "No qualification wording in the sources.", null, null);

        // The Arabic wording is the official source of the title; the English report may add a specialization it agrees with.
        var specialization = a?.Specialization ?? (a is null || a.Key == b?.Key ? b?.Specialization : null);
        var title = main.Title;
        // Same degree in both sources: the more specific English title is kept (e.g. "Business Information Systems" over "Information Systems").
        if (a is not null && b is not null && a.Key == b.Key && b.Title.Length > a.Title.Length && b.Title.Contains(a.Title, StringComparison.OrdinalIgnoreCase))
            title = b.Title;
        if (a is not null && b is not null && a.Key != b.Key && a.Key == "DIPCOM")
            notes.Add($"The hiring report's \"{english[0]}\" and the Staff List's \"{arabic[0].Trim()}\" both describe a secondary-level qualification; the Arabic names the commercial track.");
        var incomplete = main.DegreeType == QualificationReadings.NotStated || (QualificationReadings.NeedsField(main.Key) && specialization is null);
        if (main.DegreeType == QualificationReadings.NotStated) notes.Add("The degree level is not written in the sources.");
        else if (incomplete) notes.Add("The field of study is not written in the sources.");
        var arabicWording = a is not null && QualificationReadings.IsArabic(arabic[0]);
        if (a is not null && b is not null) notes.Insert(0, arabicWording ? "The Staff List (Arabic) and the hiring report (English) agree." : "The Staff List and the hiring report agree (both in English; no Arabic wording in the sources).");
        else notes.Insert(0, a is not null ? (arabicWording ? "From the Staff List's Arabic wording only." : "From the Staff List's English wording only (no Arabic wording in the sources).")
            : "From the hiring report's English wording only (no Arabic wording in the sources).");
        notes.Add("Not checked against a certificate.");
        return new(title, main.DegreeType, specialization, a?.Institution ?? b?.Institution, a?.Grade ?? b?.Grade, year,
            a is not null && QualificationReadings.IsArabic(arabic[0]) ? arabic[0].Trim() : null, incomplete ? QualificationStatus.Incomplete : QualificationStatus.Unverified, string.Join(" ", notes), null, null);
    }
}
