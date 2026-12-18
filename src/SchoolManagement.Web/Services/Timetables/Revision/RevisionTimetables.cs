using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Timetables.Official;

namespace SchoolManagement.Web.Services.Timetables.Revision;

/// <summary>What a column of a revision timetable is: Breakfast, a numbered lesson period, or the Break.</summary>
public enum RevisionColumnKind { Breakfast, Period, Break }

/// <summary>A column as printed: its kind, period number (periods only) and its times (24-hour; shown as 12-hour text).</summary>
public sealed record RevisionColumn(RevisionColumnKind Kind, int? Number, TimeOnly Start, TimeOnly End)
{
    /// <summary>"Period 3", "Breakfast", "Break".</summary>
    public string Name => Kind switch { RevisionColumnKind.Period => $"Period {Number}", RevisionColumnKind.Breakfast => "Breakfast", _ => "Break" };

    /// <summary>"8:00 AM – 9:00 AM" (12-hour, Common/TimeText).</summary>
    public string Times => TimeText.Range(Start, End);

    /// <summary>The column's length in minutes, from its printed times (shown on Breakfast and Break as in the class timetable).</summary>
    public int Minutes => (int)(End - Start).TotalMinutes;

    public bool IsBreak => Kind != RevisionColumnKind.Period;
}

/// <summary>A row: the day, and its date when the PDF prints one (Grades 1–7 do; KG and Grades 8–10 do not).</summary>
public sealed record RevisionRow(DayOfWeek Day, DateOnly? Date)
{
    public string DayName => CultureInfo.InvariantCulture.DateTimeFormat.GetDayName(Day);
    public string DayShort => CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedDayName(Day);
    public string? DateText => Date?.ToString("d MMM", CultureInfo.InvariantCulture);
}

/// <summary>
/// One cell of the printed table (merged cells span <see cref="Rows"/> × <see cref="Cols"/>). <see cref="Fill"/> is its
/// background, <see cref="Strip"/> the darker band the PDF prints behind the first line of some cells; both are the PDF's
/// own colours (<see cref="RevisionPalette"/>). <see cref="Open"/> leaves the top / bottom edge undrawn where the PDF draws
/// no line inside a merged column (G7: the Breakfast column).
/// </summary>
public sealed record RevisionCell(int Row, int Col, int Rows, int Cols, IReadOnlyList<string> Lines, string? Fill, string? Strip,
    bool Regular, bool Vertical, string? Open, bool AlignEnd)
{
    public bool IsEmpty => Lines.Count == 0;
    public bool IsExam => Lines.Any(l => l == RevisionTimetables.ExamWord);

    /// <summary>Filled yellow in the PDF (#FFD966 / #FFCC00). The PDF gives no key for it, so it is shown as "highlighted" only.</summary>
    public bool IsHighlighted => RevisionPalette.Of(Fill)?.Meaning == RevisionPalette.HighlightedMeaning;

    /// <summary>The printed subject code (first line), e.g. "Math H", "F/G"; null for an empty cell or the Break label.</summary>
    public string? Subject => Lines.Count > 0 && !Vertical ? Lines[0] : null;
}

/// <summary>One class's revision timetable as printed on its page of the PDF.</summary>
public sealed record RevisionTimetable(string ClassName, int Page, IReadOnlyList<float> Widths, IReadOnlyList<RevisionColumn> Columns,
    IReadOnlyList<RevisionRow> Rows, IReadOnlyList<RevisionCell> Cells)
{
    /// <summary>URL key: the class name in lower case ("g1a", "prek").</summary>
    public string Slug => ClassName.ToLowerInvariant();

    public string PageUrl => $"/timetables/revision/{Slug}";
    public string PdfUrl => $"/timetables/revision/{Slug}/pdf";

    /// <summary>Rows with dates (the revision days); KG prints its ordinary week (no dates).</summary>
    public bool Dated => Rows.Any(r => r.Date is not null);

    public DateOnly? FirstDate => Rows.Min(r => r.Date);
    public DateOnly? LastDate => Rows.Max(r => r.Date);

    /// <summary>"14 – 21 Dec 2026", or null without dates.</summary>
    public string? DateRange => FirstDate is { } a && LastDate is { } b
        ? (a == b ? b.ToString("d MMM yyyy", CultureInfo.InvariantCulture)
            : a.Month == b.Month ? $"{a.Day} – {b.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}"
            : $"{a.ToString("d MMM", CultureInfo.InvariantCulture)} – {b.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}")
        : null;

    public int Exams => Cells.Count(c => c.IsExam);

    /// <summary>Lesson cells (a subject, not the Break label), exams included.</summary>
    public int Sessions => Cells.Count(c => c.Subject is not null);

    /// <summary>The printed subject codes in first-seen order (row by row), without "Exam".</summary>
    public IReadOnlyList<string> Subjects => Cells.OrderBy(c => c.Row).ThenBy(c => c.Col).Select(c => c.Subject).OfType<string>().Distinct().ToList();

    /// <summary>The cell whose top-left corner is at (row, col), or null when (row, col) is inside a merged cell or a gap.</summary>
    public RevisionCell? At(int row, int col) => Cells.FirstOrDefault(c => c.Row == row && c.Col == col);

    /// <summary>The cell that covers (row, col), merged or not, or null for a gap.</summary>
    public RevisionCell? Covering(int row, int col) =>
        Cells.FirstOrDefault(c => c.Row <= row && row < c.Row + c.Rows && c.Col <= col && col < c.Col + c.Cols);

    /// <summary>A Breakfast / Break column with no session in it: drawn as one bar down the week, as in the class timetable.</summary>
    public bool IsBreakBar(int col) => Columns[col].Kind != RevisionColumnKind.Period && Cells.All(c => c.Col != col || c.Subject is null);

    /// <summary>The columns a cell covers, e.g. "Periods 2–3", "Period 4", "Breakfast".</summary>
    public string ColumnsLabel(RevisionCell cell)
    {
        var cols = Columns.Skip(cell.Col).Take(cell.Cols).ToList();
        if (cols.Count == 1) return cols[0].Name;
        var periods = cols.Where(c => c.Kind == RevisionColumnKind.Period).ToList();
        return periods.Count == cols.Count ? $"Periods {periods[0].Number}–{periods[^1].Number}" : string.Join(" + ", cols.Select(c => c.Name));
    }

    /// <summary>The time a cell covers (first column's start to last column's end), 12-hour.</summary>
    public string TimesLabel(RevisionCell cell) => TimeText.Range(Columns[cell.Col].Start, Columns[cell.Col + cell.Cols - 1].End);

    /// <summary>The rows a cell covers, e.g. "Monday 14 Dec" or "Monday 14 Dec – Thursday 17 Dec".</summary>
    public string RowsLabel(RevisionCell cell) =>
        cell.Rows == 1 ? DayLabel(cell.Row) : $"{DayLabel(cell.Row)} – {DayLabel(cell.Row + cell.Rows - 1)}";

    /// <summary>
    /// The revision days are numbered when the PDF prints no dates (G8–G10: Monday comes twice); the number is only the row's
    /// place in the PDF, never a date. The weekly KG timetables (no exams) are not numbered.
    /// </summary>
    public bool NumbersDays => !Dated && Exams > 0;

    /// <summary>A row as people read it: "Monday 14 Dec", "Day 6 · Monday" (undated revision days) or "Monday".</summary>
    public string DayLabel(int row)
    {
        var r = Rows[row];
        return r.DateText is { } d ? $"{r.DayName} {d}" : NumbersDays ? $"Day {row + 1} · {r.DayName}" : r.DayName;
    }

    /// <summary>The exams on a day (row).</summary>
    public int ExamsOn(int row) => Cells.Count(c => c.Row == row && c.IsExam);

    /// <summary>How long a session lasts: its first period's start to its last period's end, in minutes.</summary>
    public int Minutes(RevisionCell cell) => (int)(Columns[cell.Col + cell.Cols - 1].End - Columns[cell.Col].Start).TotalMinutes;
}

/// <summary>A colour printed in the PDF, the name THRYD gives it and what it marks (only what the PDF itself shows).</summary>
public sealed record RevisionSwatch(string Hex, string Key, string Name, string Meaning);

/// <summary>
/// Every colour the revision PDF uses. Header blue and day orange frame each table. In the body, every green cell is marked
/// "Exam" in the PDF (one more exam cell, G7 A Wednesday period 6, is white with only the green band); yellow cells are highlighted without a
/// legend, so THRYD shows them as "Highlighted" (the PDF gives no key) and gives them no meaning of its own.
/// </summary>
public static class RevisionPalette
{
    public const string HighlightedMeaning = "Highlighted";

    public static readonly RevisionSwatch HeaderBlue = new("#9CC2E5", "head", "Blue", "Header");
    public static readonly RevisionSwatch DayOrange = new("#F4B083", "day", "Orange", "Days");

    public static readonly IReadOnlyList<RevisionSwatch> Body =
    [
        new("#A8D08D", "green", "Green", "Exam"),
        new("#92D050", "lime", "Bright green", "Exam"),
        new("#C2D69B", "sage", "Light green", "Exam"),
        new("#70AD47", "forest", "Dark green", "Exam"),
        new("#FFD966", "yellow", "Yellow", HighlightedMeaning),
        new("#FFCC00", "gold", "Deep yellow", HighlightedMeaning),
    ];

    private static readonly Dictionary<string, RevisionSwatch> ByHex = Body.ToDictionary(s => s.Hex, StringComparer.OrdinalIgnoreCase);

    public static RevisionSwatch? Of(string? hex) => hex is null ? null : ByHex.GetValueOrDefault(hex);
    public static bool Known(string hex) => ByHex.ContainsKey(hex);
}

/// <summary>
/// The school's revision timetables, transcribed from the revision PDF (23 pages, 25 tables: Pre-K, KG1 A/B and KG2 A/B as
/// weekly grids, Grades 1–10 A/B with the revision days 14–21 Dec 2026) into <c>revision-timetables.json</c>, an embedded
/// resource. They are read-only reference data kept apart from the class timetables: no database table, no lessons, no
/// teachers (the PDF names none). Read the record for every interpretation:
/// <c>docs/erp/REVISION_TIMETABLES_2026-12-17.md</c>.
/// </summary>
public static class RevisionTimetables
{
    public const string ExamWord = "Exam";
    private const string Resource = "RevisionTimetables.json";

    private static readonly Lazy<IReadOnlyList<RevisionTimetable>> Data = new(Load);

    /// <summary>The 25 timetables in PDF order.</summary>
    public static IReadOnlyList<RevisionTimetable> All => Data.Value;

    public static RevisionTimetable? Find(string? slug) =>
        string.IsNullOrWhiteSpace(slug) ? null : All.FirstOrDefault(t => string.Equals(t.Slug, slug.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A printed code's full subject name where the school has one (the official timetable's codes: CB = Character Building,
    /// Rel = Religion, F = French, G = Deutsch…); otherwise the code itself (ESS, ASS, ICT are printed as they are).
    /// </summary>
    public static string SubjectName(string code) => SchoolTimetablePdf.Codes.TryGetValue(code, out var known) ? known.Subject : code;

    /// <summary>
    /// The name a revision session shows, as the class timetables name the same code: the full name where the code is only an
    /// abbreviation (CB → Character Building, F/G → Second Language, Rel → Religion, Ai → AI), but the printed text where it
    /// adds a letter the PDF does not explain (Math H, Science M, Arabic KH stay as printed: nothing is dropped or guessed).
    /// </summary>
    public static string SubjectTitle(string code)
    {
        var name = SubjectName(code);
        return code.StartsWith(name + " ", StringComparison.Ordinal) ? code : name;
    }

    /// <summary>The department a code belongs to (the class timetables' own mapping), or the code itself.</summary>
    public static string Department(string code) => SchoolTimetablePdf.Codes.TryGetValue(code, out var known) ? known.Department : code;

    /// <summary>The subject colour of a code: its department's colour, the same as in every class timetable.</summary>
    public static string Tone(string code) => SubjectColors.For(Department(code));

    private static IReadOnlyList<RevisionTimetable> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException($"Embedded resource {Resource} is missing.");
        var file = JsonSerializer.Deserialize<FileDto>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"{Resource} is empty.");
        return file.Timetables.Select(t => new RevisionTimetable(
            t.Class, t.Page, t.Widths,
            t.Columns.Select(c => new RevisionColumn(Enum.Parse<RevisionColumnKind>(c.Kind, ignoreCase: true), c.Number,
                TimeOnly.ParseExact(c.Start, "HH:mm", CultureInfo.InvariantCulture), TimeOnly.ParseExact(c.End, "HH:mm", CultureInfo.InvariantCulture))).ToList(),
            t.Rows.Select(r => new RevisionRow(Enum.Parse<DayOfWeek>(r.Day), r.Date is null ? null : DateOnly.ParseExact(r.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture))).ToList(),
            t.Cells.Select(c => new RevisionCell(c.Row, c.Col, c.Rows ?? 1, c.Cols ?? 1, c.Text ?? [], c.Fill, c.Strip,
                c.Regular == true, c.Vertical == true, c.Open, c.Align == "end")).ToList())).ToList();
    }

    private sealed record FileDto(List<TimetableDto> Timetables);

    private sealed record TimetableDto(string Class, string Printed, int Page, List<float> Widths, List<ColumnDto> Columns, List<RowDto> Rows, List<CellDto> Cells);

    private sealed record ColumnDto(string Kind, int? Number, string Start, string End);

    private sealed record RowDto(string Day, string? Date);

    private sealed record CellDto(int Row, int Col, int? Rows, int? Cols, List<string>? Text, string? Fill, string? Strip, bool? Regular,
        bool? Vertical, string? Open, string? Align);
}
