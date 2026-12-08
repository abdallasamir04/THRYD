using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// <c>dotnet run -- import-staff-sources --folder "E:\noo\staff" --preview "…\Staff_Import_Preview.xlsx" [--apply]</c>:
/// reads the three staff workbooks (never writes to them), ties each row to a staff member only when the identity is reliable,
/// and keeps EVERY source cell verbatim in StaffSourceValues with its workbook / worksheet / row / column and the decision taken.
/// Without --apply nothing is written to the database (preview only). With --apply, in one transaction, it adds only:
/// phone numbers where THRYD has none and every source agrees, dates of birth that can be read with certainty, the hiring
/// report's qualifications and notes. It never creates staff or accounts, never overwrites a THRYD value, never merges people,
/// and never writes a start date into the contract (attendance) fields.
/// </summary>
public static class StaffSourceImportCommand
{
    public const string Name = "import-staff-sources";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        var folder = Arg("--folder");
        var preview = Arg("--preview");
        var apply = args.Contains("--apply");
        if (folder is null || preview is null)
        {
            Console.WriteLine("Usage: import-staff-sources --folder <workbooks folder> --preview <preview.xlsx> [--apply]");
            return 2;
        }
        using var scope = app.Services.CreateScope();
        var importer = new StaffSourceImporter(scope.ServiceProvider.GetRequiredService<SchoolDbContext>());
        var report = await importer.RunAsync(folder, preview, apply);
        foreach (var line in report.Lines) Console.WriteLine(line);
        // No manual review queue (owner, 8 Dec 2026): every value the import leaves open is settled automatically.
        if (apply && report.Errors.Count == 0)
            foreach (var line in (await new StaffSourceAutoResolver(scope.ServiceProvider.GetRequiredService<SchoolDbContext>()).RunAsync(true)).Lines.Take(1))
                Console.WriteLine(line);
        return report.Errors.Count == 0 ? 0 : 1;
    }
}

public sealed class StaffSourceImportReport
{
    public List<string> Lines { get; } = [];
    public List<string> Errors { get; } = [];
    public Dictionary<StaffSourceStatus, int> Statuses { get; } = [];
    public int StaffUpdated { get; set; }
    public int PhonesAdded { get; set; }
    public int BirthDatesAdded { get; set; }
    public int QualificationsAdded { get; set; }
    public int NotesAdded { get; set; }
    public int ValuesStored { get; set; }
}

public sealed partial class StaffSourceImporter(SchoolDbContext db)
{
    // ------------------------------------------------------------------ the three workbooks (layouts checked before reading)

    public const string StaffListFile = "Staff List (1).xlsx";
    public const string HiringReportFile = "موظفين حديثة تقرير- Copy.xlsx";
    public const string OlderReportFile = "موظفين حديثة.xlsx";

    private enum Source { StaffList, OlderList, HiringReport, OlderReport }

    private sealed record Cell(string Column, string? Header, string Value, XLDataType Type, DateTime? Date, double? Number, string? Text);

    private sealed class Row
    {
        public required Source Source { get; init; }
        public required string Workbook { get; init; }
        public required string Worksheet { get; init; }
        public required int Number { get; init; }
        public required string Name { get; init; }
        public required List<Cell> Cells { get; init; }
        public StaffMember? Staff { get; set; }
        public string Evidence { get; set; } = "";
        public Row? LaterCopy { get; set; }
        public Cell? At(string column) => Cells.FirstOrDefault(c => c.Column == column);
        public string Label => $"{Workbook} · {Worksheet} · row {Number}";
    }

    private sealed class Decision
    {
        public required Row Row { get; init; }
        public required Cell Cell { get; init; }
        public required StaffSourceField Field { get; init; }
        public StaffSourceStatus Status { get; set; }
        public string Note { get; set; } = "";
        public string? Existing { get; set; }
        public string? Proposed { get; set; }
        public Func<Task>? Apply { get; set; }
    }

    /// <summary>Hiring-report names that differ from the THRYD name, tied by the evidence given (reviewed matching report, 2026-12-07).</summary>
    private static readonly (string Source, string Staff, string Evidence)[] ReviewedNameVariants =
    [
        ("Bassant Mamdouh Moawad", "Bassant Mamdouh Moaawad", "Name variant + same phone as THRYD"),
        ("Rawan Ehab Abdelsalam", "Rawan Ehab", "Name variant + phone of row 32 = Staff List phone + same job (German)"),
        ("Rawan Mahmoud Ibrahim", "Rawan Mahmoud", "Name variant + same phone as THRYD"),
        ("Mahmoud Ahmady Mohamed Mohamed", "Mahmoud Ahmady", "Name variant + same phone as the Staff List"),
        ("Ester HanySaid", "Estar Hany Said", "Name variant + same phone as the Staff List"),
        ("Aliaa Aboraia Nagah", "Aliaa Aboraia", "Name variant + same job (Matron); phones differ"),
        ("Rania Ahmed Ahmed Mohamed", "Rania Ahmed Ahmed", "Name variant + same phone as the Staff List"),
        ("Rana Nabil Abdo Mohamed", "Rana Nabil", "Name variant + same job; phone differs from the Staff List"),
        ("Shaimaa ahaussien Yahia", "Shaima Hussien Yahia", "Name variant + same phone as the Staff List"),
        ("Fatma Rezk Esmael Abdelfatah", "Fatma Rezk", "Name variant + same phone as the Staff List"),
        ("Nour Tarek Mohamed", "Nour Tarek", "Name variant + same phone as THRYD"),
        ("Amira Fouad Mohamed", "Amira Fouad", "Name variant + same job (French); phone differs by one digit"),
        ("Nourhan Waleed Elsayed Elsayed", "Nourhan Waleed Sayed", "Name variant + same job (Nurse)"),
        ("Nadia Waheed Ali Elkhouly", "Nadia Waheed Ali Elkhouley", "Name variant + same phone as the Staff List"),
        ("Mohamed Morsy Farahat", "Mohamed Morsy Frarahat", "Name variant + same phone as the Staff List"),
        ("Hager Mohamed Abdelzaher", "Hager Mohamed Abdezaher", "Name variant + same phone as the Staff List"),
        ("Saga Ahmed Mhamed", "Saga Ahmed", "Name variant + same phone as THRYD"),
        ("Huda Mohamed Mahmoud", "Huda Mohamed", "Name variant + same phone as THRYD"),
        ("Nourhan Ahmed Awad MOSTAFA", "Nourhan Ahmed Awaad", "Name variant + same phone as THRYD"),
        ("Aya Abdelmoniem Rashad", "Aya Abdelmoniem Rashad Abozid", "Name variant + same phone as THRYD"),
        ("Malak Khaled Ismail Hassan", "Malak Khaled Ismail", "Name variant + same job (E.S.S)"),
        ("Nourhan Shawky Mahmoud", "Nourhan Shawkky Mahmoud", "Name variant + same phone as the Staff List"),
        ("Esraa Farid Mahdy", "Esraa Farid Mahdy Ali", "Name variant + same phone as the Staff List"),
        ("Engy Salah eldin Mohamed", "Engy Salaheldine", "Name variant + same job (French); phone differs by one digit"),
        ("Islam Saber Abdelfattah Youssef", "Islam Saber Abdelfatah", "Name variant + same phone as the Staff List"),
        ("Manar Ehab Mostafa Abdelzaher", "Manar Ehab Mostafa", "Name variant + same phone as THRYD"),
        ("Eman Abdelaal Gooda", "Eman Gooda", "Name variant + same job; phone differs by one digit"),
    ];

    /// <summary>Rows deliberately left unattached, with the reason (identity not confirmed).</summary>
    private static readonly (string Source, string Reason)[] IdentityNotConfirmed =
    [
        ("Ashraf Ahmed Madboli Sultan", "Not attached: the name matches Ashraf Ahmed Madboli, but the phone 01102277491 is Mr. Ashraf Sultan's. They are different people (earlier decision) and the identity is not confirmed."),
    ];

    private readonly List<Decision> _decisions = [];
    private readonly StaffSourceImportReport _report = new();
    private List<StaffMember> _staff = [];
    private string _batch = "";
    private DateTime _now;

    public async Task<StaffSourceImportReport> RunAsync(string folder, string previewPath, bool apply, CancellationToken ct = default)
    {
        _now = DateTime.UtcNow;
        _batch = "staff-sources-" + SchoolTime.Current.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        _staff = await db.StaffMembers.OrderBy(s => s.Id).ToListAsync(ct);

        var rows = new List<Row>();
        try
        {
            rows.AddRange(ReadStaffList(Path.Combine(folder, StaffListFile)));
            rows.AddRange(ReadReport(Path.Combine(folder, HiringReportFile), Source.HiringReport, headerRow: 10, contractHeaderRow: 11));
            rows.AddRange(ReadReport(Path.Combine(folder, OlderReportFile), Source.OlderReport, headerRow: 10, contractHeaderRow: null));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _report.Errors.Add(ex.Message);
            _report.Lines.Add("ERROR " + ex.Message);
            return _report;
        }

        Identify(rows);
        var existing = await db.StaffSourceValues.Select(v => new { v.Workbook, v.Worksheet, v.RowNumber, v.Column }).ToListAsync(ct);
        var known = existing.Select(v => (v.Workbook, v.Worksheet, v.RowNumber, v.Column)).ToHashSet();
        var qualifications = await db.StaffQualifications.Select(q => new { q.StaffMemberId, q.OriginalText }).ToListAsync(ct);
        var notes = await db.StaffNotes.Select(n => new { n.StaffMemberId, n.Text, n.Source }).ToListAsync(ct);

        Decide(rows,
            (id, text) => qualifications.Any(q => q.StaffMemberId == id && q.OriginalText == text),
            (id, text, source) => notes.Any(n => n.StaffMemberId == id && n.Text == text && n.Source == source));

        foreach (var g in _decisions.GroupBy(d => d.Status)) _report.Statuses[g.Key] = g.Count();
        WritePreview(previewPath, rows, apply);

        if (apply)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var touched = new HashSet<int>();
            foreach (var d in _decisions.Where(d => d.Apply is not null))
            {
                using (StaffChangeScope.Begin("Excel import", $"Excel import · {d.Row.Label} · column {d.Cell.Column}"))
                {
                    await d.Apply!();
                    await db.SaveChangesAsync(ct);
                }
                touched.Add(d.Row.Staff!.Id);
            }
            var stored = 0;
            foreach (var d in _decisions)
            {
                if (known.Contains((d.Row.Workbook, d.Row.Worksheet, d.Row.Number, d.Cell.Column))) continue;
                db.StaffSourceValues.Add(new StaffSourceValue
                {
                    StaffMemberId = d.Row.Staff?.Id, Workbook = d.Row.Workbook, Worksheet = d.Row.Worksheet, RowNumber = d.Row.Number,
                    Column = d.Cell.Column, Header = d.Cell.Header, Value = Cut(d.Cell.Value, StaffSourceValue.ValueMaxLength), SourceName = Cut(d.Row.Name, StaffSourceValue.NameMaxLength),
                    Field = d.Field, Status = d.Status, Note = NullIfEmpty(Cut(d.Note, StaffSourceValue.NoteMaxLength)),
                    MatchEvidence = NullIfEmpty(Cut(d.Row.Evidence, StaffSourceValue.MatchMaxLength)), ImportBatch = _batch, ImportedAt = _now,
                });
                stored++;
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            _report.ValuesStored = stored;
            _report.StaffUpdated = touched.Count;
        }

        Summarize(rows, apply);
        return _report;
    }

    // ------------------------------------------------------------------ reading (read-only; the files are never written)

    private static XLWorkbook Open(string path)
    {
        if (!File.Exists(path)) throw new IOException($"Workbook not found: {path}");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        return new XLWorkbook(copy);
    }

    private IEnumerable<Row> ReadStaffList(string path)
    {
        using var wb = Open(path);
        var sheet1 = wb.Worksheet("Sheet1");
        Expect(sheet1, 10, ("A", "M"), ("B", "Employee Name"), ("C", "Position"));
        foreach (var row in ReadRows(sheet1, Source.StaffList, StaffListFile, 10, null, 11)) yield return row;

        // Sheet2 is an empty attendance template (no names): nothing to keep. Sheet3 is an older teacher list.
        var sheet3 = wb.Worksheet("Sheet3");
        Expect(sheet3, 1, ("A", "M"), ("B", "Employee Name"), ("C", "Position"));
        foreach (var row in ReadRows(sheet3, Source.OlderList, StaffListFile, 1, null, 2)) yield return row;
    }

    private IEnumerable<Row> ReadReport(string path, Source source, int headerRow, int? contractHeaderRow)
    {
        using var wb = Open(path);
        var ws = wb.Worksheet("Sheet1");
        Expect(ws, headerRow, ("B", "Employee Name"), ("C", "Jop"), ("D", "Birth Day"), ("E", "Start Day"), ("F", "Educational qualification"),
            ("G", "Year of Graduation"), ("H", "Phone  number"));
        foreach (var row in ReadRows(ws, source, source == Source.HiringReport ? HiringReportFile : OlderReportFile, headerRow, contractHeaderRow, headerRow + 2))
            yield return row;
    }

    private static void Expect(IXLWorksheet ws, int row, params (string Column, string Header)[] headers)
    {
        foreach (var (column, header) in headers)
        {
            var actual = ws.Cell(row, column).GetString().Trim();
            if (!actual.Equals(header, StringComparison.Ordinal))
                throw new InvalidDataException($"{ws.Name} row {row} column {column}: expected \"{header}\", found \"{actual}\". The workbook layout changed; nothing was imported.");
        }
    }

    private static IEnumerable<Row> ReadRows(IXLWorksheet ws, Source source, string workbook, int headerRow, int? secondHeaderRow, int firstRow)
    {
        var last = ws.LastRowUsed()?.RowNumber() ?? 0;
        // Only the columns of the data area (beyond it a copied header fills a whole row in the older report).
        var lastColumn = Math.Min(ws.LastColumnUsed()?.ColumnNumber() ?? 1, 26);
        for (var r = firstRow; r <= last; r++)
        {
            var name = ws.Cell(r, 2).GetString();
            if (string.IsNullOrWhiteSpace(name)) continue;                                        // numbered blank rows
            if (name.Trim() == "Employee Name" || ws.Cell(r, 1).GetString().Trim() == "Employee Name") continue; // repeated header rows
            var cells = new List<Cell>();
            for (var c = 1; c <= lastColumn; c++)
            {
                var cell = ws.Cell(r, c);
                if (cell.IsEmpty()) continue;
                var column = XLHelper.GetColumnLetterFromNumber(c);
                var header = Header(ws, headerRow, c) ?? (secondHeaderRow is { } h2 ? Header(ws, h2, c) : null);
                cells.Add(Read(cell, column, header));
            }
            yield return new Row { Source = source, Workbook = workbook, Worksheet = ws.Name, Number = r, Name = name, Cells = cells };
        }
    }

    private static string? Header(IXLWorksheet ws, int row, int column)
    {
        var text = ws.Cell(row, column).GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static Cell Read(IXLCell cell, string column, string? header)
    {
        var value = cell.HasFormula ? cell.CachedValue : cell.Value;
        string shown;
        DateTime? date = null; double? number = null; string? text = null;
        switch (value.Type)
        {
            case XLDataType.DateTime:
                date = value.GetDateTime();
                shown = "Excel date " + date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                break;
            case XLDataType.Number:
                number = value.GetNumber();
                shown = number.Value.ToString("0.############", CultureInfo.InvariantCulture);
                break;
            case XLDataType.Text:
                text = value.GetText();
                shown = text;
                break;
            default:
                shown = value.ToString(CultureInfo.InvariantCulture);
                break;
        }
        if (cell.HasFormula) shown += $" (formula ={cell.FormulaA1})";
        return new Cell(column, header, shown, value.Type, date, number, text);
    }

    // ------------------------------------------------------------------ identity

    private static string MatchKey(string? name)
    {
        var key = TextNormalizer.NameKey((name ?? "").Replace('.', ' '));
        var parts = key.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t is not ("DR" or "MR" or "MRS" or "MS" or "MISS"));
        return string.Join(' ', parts);
    }

    private void Identify(List<Row> rows)
    {
        var active = _staff.Where(s => !s.IsArchived).ToList();
        StaffMember? Exact(string name, out string evidence)
        {
            var key = MatchKey(name);
            var hits = active.Where(s => MatchKey(s.FullName) == key).ToList();
            evidence = "Exact name";
            if (hits.Count == 1) return hits[0];
            if (hits.Count > 1) { evidence = "Several THRYD records have this name"; return null; }
            var compact = key.Replace(" ", "");
            hits = active.Where(s => MatchKey(s.FullName).Replace(" ", "") == compact).ToList();
            evidence = "Exact name (spacing differs)";
            return hits.Count == 1 ? hits[0] : null;
        }

        var hiring = rows.Where(r => r.Source == Source.HiringReport).ToList();
        foreach (var row in rows)
        {
            if (row.Source == Source.OlderReport)
            {
                row.LaterCopy = hiring.FirstOrDefault(h => TextNormalizer.CleanText(h.Name) == TextNormalizer.CleanText(row.Name));
                continue; // tied after the hiring report
            }
            var reason = IdentityNotConfirmed.FirstOrDefault(x => TextNormalizer.CleanText(x.Source) == TextNormalizer.CleanText(row.Name)).Reason;
            if (reason is not null) { row.Evidence = reason; continue; }

            var staff = Exact(row.Name, out var evidence);
            if (staff is null && row.Source == Source.HiringReport)
            {
                var variant = ReviewedNameVariants.FirstOrDefault(v => TextNormalizer.CleanText(v.Source) == TextNormalizer.CleanText(row.Name));
                if (variant.Staff is not null)
                {
                    staff = active.SingleOrDefault(s => MatchKey(s.FullName) == MatchKey(variant.Staff));
                    evidence = variant.Evidence;
                }
            }
            if (staff is not null)
            {
                row.Staff = staff;
                row.Evidence = row.Source == Source.OlderList ? evidence + " (older teacher list; not a roster source)" : evidence;
                continue;
            }
            row.Evidence = row.Source switch
            {
                Source.StaffList => "Not in THRYD: on the Staff List but no staff record. No record or account was created.",
                Source.OlderList => "Older teacher list (not a roster source): no exact name match in THRYD.",
                _ => rows.Any(r => r.Source == Source.StaffList && MatchKey(r.Name) == MatchKey(row.Name))
                    ? "On the Staff List but not in THRYD."
                    : "Not in THRYD and not on the Staff List roster. No record or account was created.",
            };
        }
        foreach (var row in rows.Where(r => r.Source == Source.OlderReport))
        {
            row.Staff = row.LaterCopy?.Staff;
            row.Evidence = row.LaterCopy is null ? "Older copy of the hiring report; row not found in the later copy."
                : $"Older copy of {HiringReportFile} row {row.LaterCopy.Number}" + (row.Staff is null ? $" — {row.LaterCopy.Evidence}" : $" ({row.LaterCopy.Evidence})");
        }
    }

    // ------------------------------------------------------------------ decisions

    /// <summary>Digits only, with the leading 0 that Excel drops from numbers and without the +20 country code.</summary>
    public static string PhoneKey(string? value)
    {
        var digits = TextNormalizer.PhoneKey(value);
        if (digits.Length == 12 && digits.StartsWith("20", StringComparison.Ordinal)) digits = "0" + digits[2..];
        if (digits.Length == 10 && digits[0] == '1') digits = "0" + digits;
        return digits;
    }

    /// <summary>
    /// Reads a date cell. Text written d/m/yyyy is read day first; an Excel date is read as stored. Either is AMBIGUOUS when day
    /// and month are both 12 or less and differ (the sources mix both orders), and is then never applied.
    /// </summary>
    public static (DateOnly? Date, bool Ambiguous, string? Problem) ReadDate(DateTime? excel, string? text)
    {
        int day, month, year;
        if (excel is { } d) { day = d.Day; month = d.Month; year = d.Year; }
        else if (text is not null && DayFirst().Match(text) is { Success: true } m)
        {
            day = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            month = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            year = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
        }
        else return (null, false, "Not a readable date");
        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)) return (null, false, "Not a valid date");
        // Typed text is dd/MM/yyyy and is not ambiguous; only an Excel-stored date may have had day and month swapped.
        var ambiguous = excel is not null && day <= 12 && month <= 12 && day != month;
        return (new DateOnly(year, month, day), ambiguous, ambiguous ? "Day and month could be swapped" : null);
    }

    [GeneratedRegex(@"^\s*(\d{1,2})[/|](\d{1,2})[/|](\d{4})\s*$")]
    private static partial Regex DayFirst();

    private void Decide(List<Row> rows, Func<int, string, bool> hasQualification, Func<int, string, string, bool> hasNote)
    {
        var today = SchoolTime.Current.LocalDate(_now);
        foreach (var row in rows)
        foreach (var cell in row.Cells)
        {
            var d = new Decision { Row = row, Cell = cell, Field = FieldOf(row, cell) };
            _decisions.Add(d);
            if (row.Staff is null) { d.Status = StaffSourceStatus.Unmatched; d.Note = row.Evidence; continue; }
            d.Existing = Existing(row.Staff, d.Field);
            if (row.Source == Source.OlderReport)
            {
                var later = row.LaterCopy?.At(cell.Column);
                d.Status = later?.Value == cell.Value ? StaffSourceStatus.Duplicate : StaffSourceStatus.Informational;
                d.Note = later?.Value == cell.Value ? $"Same as the later copy ({HiringReportFile} row {row.LaterCopy!.Number})."
                    : $"Differs from the later copy ({HiringReportFile} row {row.LaterCopy?.Number}): \"{later?.Value ?? "(empty)"}\". Kept as written.";
                continue;
            }
            d.Status = StaffSourceStatus.Informational;
            switch (d.Field)
            {
                case StaffSourceField.RowNumber:
                    d.Note = "The sheet's running number (a formula), not an employee number.";
                    break;
                case StaffSourceField.Name:
                    if (MatchKey(cell.Value) == MatchKey(row.Staff.FullName)) { d.Status = StaffSourceStatus.Matches; d.Note = "Same name as THRYD."; }
                    else d.Note = "The name as written in this source. THRYD's name is not changed.";
                    break;
                case StaffSourceField.JobTitle:
                    if (TextNormalizer.NameKey(cell.Value) == TextNormalizer.NameKey(row.Staff.JobTitle)) { d.Status = StaffSourceStatus.Matches; d.Note = "Same job title as THRYD."; }
                    else d.Note = "The title as written in this source. THRYD's title follows the primary organizational position and is not changed.";
                    break;
                case StaffSourceField.Unlabelled:
                    d.Note = "Column without a header: kept exactly as written; its meaning is not confirmed.";
                    break;
                case StaffSourceField.Contract:
                    d.Note = "Source value only. Its meaning (contract signed? paper received?) is not confirmed, so it is not treated as a signed contract.";
                    break;
                case StaffSourceField.StartDate:
                    var (start, startAmbiguous, startProblem) = ReadDate(cell.Date, cell.Text);
                    if (start is null || startAmbiguous)
                    {
                        d.Status = StaffSourceStatus.NeedsVerification;
                        d.Note = (startProblem ?? "Unreadable") + ". Not applied to the contract start date.";
                    }
                    else d.Note = $"Read as {Iso(start.Value)}. Not applied: the contract start date affects attendance expectations and needs a Super Admin's confirmation.";
                    break;
            }
        }

        if (rows.Count == 0) return;
        foreach (var group in rows.Where(r => r.Staff is not null && r.Source is Source.StaffList or Source.HiringReport).GroupBy(r => r.Staff!.Id))
        {
            var staff = group.First().Staff!;
            DecidePhones(staff, group.ToList(), rows.Where(r => r.Source == Source.OlderReport && r.Staff?.Id == staff.Id).ToList());
            var hiringRows = group.Where(r => r.Source == Source.HiringReport).ToList();
            if (hiringRows.Count > 1)
            {
                foreach (var d in _decisions.Where(d => hiringRows.Contains(d.Row) && d.Field is StaffSourceField.DateOfBirth or StaffSourceField.StartDate
                             or StaffSourceField.Qualification or StaffSourceField.GraduationYear or StaffSourceField.Notes or StaffSourceField.Contract))
                {
                    d.Status = StaffSourceStatus.Duplicate;
                    d.Note = $"This person has {hiringRows.Count} rows in this workbook (rows {string.Join(", ", hiringRows.Select(r => r.Number))}) with different values: nothing applied from either.";
                }
                continue;
            }
            if (hiringRows.Count == 1) DecideHiringRow(staff, hiringRows[0], today, hasQualification, hasNote);
        }
    }

    private static StaffSourceField FieldOf(Row row, Cell cell) => (row.Source, cell.Column) switch
    {
        (_, "A") => StaffSourceField.RowNumber,
        (_, "B") => StaffSourceField.Name,
        (_, "C") => StaffSourceField.JobTitle,
        // Columns D–F had no header until the workbook copy of 8 Dec 2026 headed them "المؤهل", "phone" and "start date".
        (Source.StaffList, "D") => StaffSourceField.Qualification,
        (Source.StaffList, "E") => StaffSourceField.Phone,
        (Source.StaffList, "F") => StaffSourceField.StartDate,
        (Source.StaffList or Source.OlderList, _) => StaffSourceField.Unlabelled,
        (_, "D") => StaffSourceField.DateOfBirth,
        (_, "E") => StaffSourceField.StartDate,
        (_, "F") => StaffSourceField.Qualification,
        (_, "G") => StaffSourceField.GraduationYear,
        (_, "H") => StaffSourceField.Phone,
        (_, "I") => StaffSourceField.Contract,
        (_, "J") => StaffSourceField.Notes,
        _ => StaffSourceField.Unlabelled,
    };

    private static string? Existing(StaffMember s, StaffSourceField field) => field switch
    {
        StaffSourceField.Name => s.FullName,
        StaffSourceField.JobTitle => s.JobTitle,
        StaffSourceField.Phone => s.ContactNumber,
        StaffSourceField.DateOfBirth => s.DateOfBirth is { } dob ? Iso(dob) : null,
        StaffSourceField.StartDate => s.ContractStartDate is { } start ? Iso(start) : null,
        _ => null,
    };

    private void DecidePhones(StaffMember staff, List<Row> rows, List<Row> olderRows)
    {
        var phoneDecisions = _decisions.Where(d => d.Field == StaffSourceField.Phone && (rows.Contains(d.Row))).ToList();
        if (phoneDecisions.Count == 0) return;
        var thryd = PhoneKey(staff.ContactNumber);
        var secondary = PhoneKey(staff.SecondaryContactNumber);
        var keys = phoneDecisions.Select(d => PhoneKey(d.Cell.Value)).Where(k => k.Length > 0).Distinct().ToList();
        var listing = string.Join("; ", phoneDecisions.Select(d => $"{d.Cell.Value} ({SourceShort(d.Row)})"));

        if (thryd.Length == 0 && keys.Count == 1)
        {
            var number = keys[0];
            var owner = _staff.FirstOrDefault(o => o.Id != staff.Id && (PhoneKey(o.ContactNumber) == number || PhoneKey(o.SecondaryContactNumber) == number));
            if (owner is not null && !owner.IsArchived)
            {
                foreach (var d in phoneDecisions)
                {
                    d.Status = StaffSourceStatus.Conflict;
                    d.Note = $"THRYD has no number for this person, but {number} already belongs to #{owner.Id} {owner.FullName}. Not added.";
                }
                return;
            }
            var first = true;
            foreach (var d in phoneDecisions)
            {
                d.Proposed = number;
                if (first)
                {
                    d.Status = StaffSourceStatus.Imported;
                    d.Note = $"THRYD had no number and every source agrees ({listing}). Added as {number}."
                        + (owner is null ? "" : $" The same number is on archived record #{owner.Id} \"{owner.FullName}\"; the records are not merged.");
                    d.Apply = () =>
                    {
                        staff.ContactNumber = number;
                        staff.NormalizedContact = TextNormalizer.PhoneKey(number);
                        _report.PhonesAdded++;
                        return Task.CompletedTask;
                    };
                    first = false;
                }
                else
                {
                    d.Status = StaffSourceStatus.Matches;
                    d.Note = $"The same number as the one added ({number}).";
                }
            }
            return;
        }
        foreach (var d in phoneDecisions)
        {
            var key = PhoneKey(d.Cell.Value);
            if (thryd.Length > 0 && (key == thryd || key == secondary) && keys.All(k => k == thryd || k == secondary))
            {
                d.Status = StaffSourceStatus.Matches;
                d.Note = "The same number as THRYD.";
                continue;
            }
            d.Status = StaffSourceStatus.Conflict;
            d.Note = thryd.Length > 0
                ? $"THRYD's number {staff.ContactNumber} is kept. The sources give: {listing}."
                : $"THRYD has no number and the sources disagree: {listing}. Nothing added.";
        }
    }

    private void DecideHiringRow(StaffMember staff, Row row, DateOnly today, Func<int, string, bool> hasQualification, Func<int, string, string, bool> hasNote)
    {
        Decision? Of(StaffSourceField f) => _decisions.FirstOrDefault(d => d.Row == row && d.Field == f);
        var source = row.Label;

        if (Of(StaffSourceField.DateOfBirth) is { } dob)
        {
            var (date, ambiguous, problem) = ReadDate(dob.Cell.Date, dob.Cell.Text);
            var age = date is { } dd ? today.Year - dd.Year - (today < dd.AddYears(today.Year - dd.Year) ? 1 : 0) : 0;
            if (date is null || ambiguous)
            {
                dob.Status = StaffSourceStatus.NeedsVerification;
                dob.Note = (problem ?? "Unreadable") + ". Kept for verification; no date of birth recorded.";
            }
            else if (age is < 16 or > 80)
            {
                dob.Status = StaffSourceStatus.NeedsVerification;
                dob.Note = $"Read as {Iso(date.Value)}, an implausible age ({age}). Kept for verification.";
            }
            else if (date.Value.Day == 1 && date.Value.Month == 1)
            {
                dob.Status = StaffSourceStatus.NeedsVerification;
                dob.Note = $"Read as {Iso(date.Value)} (1 January), which may be a placeholder. Kept for verification.";
            }
            else if (staff.DateOfBirth is { } current)
            {
                dob.Status = current == date ? StaffSourceStatus.Matches : StaffSourceStatus.Conflict;
                dob.Note = current == date ? "Same date as THRYD." : $"THRYD's date {Iso(current)} is kept.";
            }
            else
            {
                dob.Status = StaffSourceStatus.Imported;
                dob.Proposed = Iso(date.Value);
                dob.Note = Written(dob.Cell) + $" Read with certainty as {Iso(date.Value)}.";
                dob.Apply = () => { staff.DateOfBirth = date; _report.BirthDatesAdded++; return Task.CompletedTask; };
            }
        }

        var qualification = Of(StaffSourceField.Qualification);
        var year = Of(StaffSourceField.GraduationYear);
        int? graduation = year?.Cell.Number is { } n && n == Math.Floor(n) && n is >= StaffQualification.MinYear and <= StaffQualification.MaxYear ? (int)n : null;
        if (qualification is not null && !string.IsNullOrWhiteSpace(qualification.Cell.Value))
        {
            var original = qualification.Cell.Value;
            if (hasQualification(staff.Id, original))
            {
                qualification.Status = StaffSourceStatus.Matches;
                qualification.Note = "Already recorded as a qualification.";
            }
            else
            {
                qualification.Status = StaffSourceStatus.Imported;
                // The checked English wording when there is one (QualificationReadings); the original text is always kept.
                var reading = QualificationReadings.Read(original);
                qualification.Proposed = (reading?.Title ?? TextNormalizer.CleanText(original)) + (graduation is { } gy ? $" ({gy})" : "");
                qualification.Note = "Added as a qualification; the original text is kept verbatim.";
                qualification.Apply = () =>
                {
                    db.StaffQualifications.Add(new StaffQualification
                    {
                        StaffMemberId = staff.Id, Title = Cut(reading?.Title ?? TextNormalizer.CleanText(original), StaffQualification.TitleMaxLength),
                        Specialization = reading?.Specialization, Institution = reading?.Institution, Grade = reading?.Grade,
                        OriginalText = Cut(original, StaffQualification.OriginalTextMaxLength), GraduationYear = graduation,
                        Source = Cut(source + " (Educational qualification / Year of Graduation)", StaffQualification.SourceMaxLength), CreatedBy = "Excel import",
                    });
                    _report.QualificationsAdded++;
                    return Task.CompletedTask;
                };
            }
            if (year is not null)
            {
                year.Status = graduation is null ? StaffSourceStatus.NeedsVerification : qualification.Status;
                year.Note = graduation is null ? "Not a year; kept as written." : "Recorded with the qualification.";
            }
        }
        else if (year is not null) year.Note = "A graduation year without a qualification: kept as source information.";

        if (Of(StaffSourceField.Notes) is { } note && !string.IsNullOrWhiteSpace(note.Cell.Value))
        {
            var text = note.Cell.Value;
            if (hasNote(staff.Id, text, Cut(source + " (Notes)", StaffNote.SourceMaxLength)))
            {
                note.Status = StaffSourceStatus.Matches;
                note.Note = "Already recorded as an HR note.";
            }
            else
            {
                note.Status = StaffSourceStatus.Imported;
                note.Proposed = "HR note (hiring paperwork)";
                note.Note = "Added verbatim as a restricted HR note (hiring paperwork). It is not a document.";
                note.Apply = () =>
                {
                    db.StaffNotes.Add(new StaffNote
                    {
                        StaffMemberId = staff.Id, Category = StaffNoteCategory.HiringPaperwork, Text = Cut(text, StaffNote.TextMaxLength),
                        Source = Cut(source + " (Notes)", StaffNote.SourceMaxLength), CreatedAt = _now, CreatedBy = "Excel import",
                    });
                    _report.NotesAdded++;
                    return Task.CompletedTask;
                };
            }
        }

        static string Written(Cell c) => c.Date is null ? $"Written \"{c.Value}\" (day first)." : "Stored as an Excel date.";
    }

    private static string SourceShort(Row r) => r.Source switch
    {
        Source.StaffList => $"Staff List row {r.Number}, column E (no header)",
        Source.HiringReport => $"hiring report row {r.Number}",
        Source.OlderReport => $"older hiring report row {r.Number}",
        _ => $"row {r.Number}",
    };

    // ------------------------------------------------------------------ preview and summary

    private void WritePreview(string path, List<Row> rows, bool apply)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var wb = new XLWorkbook();
        var summary = wb.AddWorksheet("Summary");
        summary.Cell(1, 1).Value = apply ? "Staff source import — APPLIED" : "Staff source import — PREVIEW (nothing written to the database)";
        summary.Cell(1, 1).Style.Font.Bold = true;
        var line = 3;
        void Put(string label, object value) { summary.Cell(line, 1).Value = label; summary.Cell(line, 2).Value = value is int i ? i : value.ToString(); line++; }
        Put("Batch", _batch);
        Put("Rows read", rows.Count);
        Put("Rows tied to a staff member", rows.Count(r => r.Staff is not null));
        Put("Rows kept unmatched (no record created)", rows.Count(r => r.Staff is null));
        Put("Source values", _decisions.Count);
        foreach (var s in Enum.GetValues<StaffSourceStatus>()) Put("  " + StatusLabel(s), _decisions.Count(d => d.Status == s));
        Put("Phone numbers to add", _decisions.Count(d => d.Field == StaffSourceField.Phone && d.Status == StaffSourceStatus.Imported));
        Put("Dates of birth to add", _decisions.Count(d => d.Field == StaffSourceField.DateOfBirth && d.Status == StaffSourceStatus.Imported));
        Put("Qualifications to add", _decisions.Count(d => d.Field == StaffSourceField.Qualification && d.Status == StaffSourceStatus.Imported));
        Put("HR notes to add", _decisions.Count(d => d.Field == StaffSourceField.Notes && d.Status == StaffSourceStatus.Imported));
        Put("Start dates applied to contracts", 0);
        summary.Columns().AdjustToContents();

        var ws = wb.AddWorksheet("Preview");
        string[] headers = ["Employee", "THRYD id", "Field", "Existing value", "Proposed value", "Source workbook", "Source worksheet", "Row", "Column",
            "Original header", "Source value (verbatim)", "Decision", "Reason", "Identity evidence"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
        ws.Row(1).Style.Font.Bold = true;
        var r = 2;
        foreach (var d in _decisions.OrderBy(d => d.Row.Staff is null).ThenBy(d => d.Row.Staff?.FullName ?? d.Row.Name).ThenBy(d => d.Row.Workbook).ThenBy(d => d.Row.Number).ThenBy(d => d.Cell.Column))
        {
            ws.Cell(r, 1).Value = d.Row.Staff?.FullName ?? d.Row.Name;
            if (d.Row.Staff is { } s) ws.Cell(r, 2).Value = s.Id;
            ws.Cell(r, 3).Value = FieldLabel(d.Field, d.Cell.Header);
            ws.Cell(r, 4).Value = d.Existing ?? "";
            ws.Cell(r, 5).Value = d.Proposed ?? "";
            ws.Cell(r, 6).Value = d.Row.Workbook;
            ws.Cell(r, 7).Value = d.Row.Worksheet;
            ws.Cell(r, 8).Value = d.Row.Number;
            ws.Cell(r, 9).Value = d.Cell.Column;
            ws.Cell(r, 10).Value = d.Cell.Header ?? "(no header)";
            ws.Cell(r, 11).Value = d.Cell.Value;
            ws.Cell(r, 12).Value = StatusLabel(d.Status);
            ws.Cell(r, 13).Value = d.Note;
            ws.Cell(r, 14).Value = d.Row.Evidence;
            var tone = d.Status switch
            {
                StaffSourceStatus.Imported => XLColor.FromHtml("#E8F5E9"), StaffSourceStatus.Conflict => XLColor.FromHtml("#FFEBEE"),
                StaffSourceStatus.NeedsVerification => XLColor.FromHtml("#FFF8E1"), StaffSourceStatus.Unmatched => XLColor.FromHtml("#ECEFF1"),
                _ => XLColor.NoColor,
            };
            if (tone != XLColor.NoColor) ws.Range(r, 1, r, headers.Length).Style.Fill.BackgroundColor = tone;
            r++;
        }
        ws.SheetView.FreezeRows(1);
        ws.RangeUsed()!.SetAutoFilter();
        ws.Columns().AdjustToContents(1, 200, 10, 60);
        wb.SaveAs(path);
    }

    private void Summarize(List<Row> rows, bool apply)
    {
        var l = _report.Lines;
        l.Add($"Staff source import — {(apply ? "APPLIED" : "PREVIEW ONLY (nothing written)")} · batch {_batch}");
        foreach (var g in rows.GroupBy(r => (r.Workbook, r.Worksheet)))
            l.Add($"  {g.Key.Workbook} · {g.Key.Worksheet}: {g.Count()} rows, {g.Count(r => r.Staff is not null)} tied to staff ({g.Where(r => r.Staff is not null).Select(r => r.Staff!.Id).Distinct().Count()} people), {g.Count(r => r.Staff is null)} unmatched");
        l.Add($"  Source values: {_decisions.Count} — " + string.Join(", ", Enum.GetValues<StaffSourceStatus>().Select(s => $"{StatusLabel(s)} {_decisions.Count(d => d.Status == s)}")));
        l.Add($"  Phones to add {_decisions.Count(d => d.Field == StaffSourceField.Phone && d.Status == StaffSourceStatus.Imported)}, phone conflicts {_decisions.Count(d => d.Field == StaffSourceField.Phone && d.Status == StaffSourceStatus.Conflict)} values");
        l.Add($"  Dates of birth to add {_decisions.Count(d => d.Field == StaffSourceField.DateOfBirth && d.Status == StaffSourceStatus.Imported)}; dates needing verification {_decisions.Count(d => d.Field is StaffSourceField.DateOfBirth or StaffSourceField.StartDate && d.Status == StaffSourceStatus.NeedsVerification)}");
        l.Add($"  Qualifications to add {_decisions.Count(d => d.Field == StaffSourceField.Qualification && d.Status == StaffSourceStatus.Imported)}; HR notes to add {_decisions.Count(d => d.Field == StaffSourceField.Notes && d.Status == StaffSourceStatus.Imported)}; start dates applied 0");
        l.Add("  Unmatched people: " + string.Join("; ", rows.Where(r => r.Staff is null && r.Source != Source.OlderList).Select(r => $"{r.Name.Trim()} ({r.Workbook} row {r.Number})")));
        if (apply) l.Add($"  Applied: {_report.StaffUpdated} staff records updated; phones {_report.PhonesAdded}, dates of birth {_report.BirthDatesAdded}, qualifications {_report.QualificationsAdded}, notes {_report.NotesAdded}; source values stored {_report.ValuesStored}");
    }

    public static string StatusLabel(StaffSourceStatus s) => s switch
    {
        StaffSourceStatus.Imported => "Imported",
        StaffSourceStatus.Matches => "Same as THRYD",
        StaffSourceStatus.Conflict => "Conflict (kept, not applied)",
        StaffSourceStatus.NeedsVerification => "Needs verification",
        StaffSourceStatus.Informational => "Source information",
        StaffSourceStatus.Unmatched => "Unmatched (kept for review)",
        StaffSourceStatus.Duplicate => "Duplicate",
        _ => s.ToString(),
    };

    public static string FieldLabel(StaffSourceField f, string? header) => header is null
        ? "(no header)"
        : f switch
        {
            StaffSourceField.Unlabelled => header.Trim(),
            _ => header.Trim(),
        };

    private static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
