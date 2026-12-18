using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Timetables.Revision;

namespace SchoolManagement.Web.Services.Pdf;

/// <summary>
/// Revision timetable PDFs on the THRYD timetable grid (<see cref="PdfGrid"/>, as the class timetable PDF: days down the side,
/// Breakfast, periods and Break across the top), with what a revision schedule needs: a session the school's PDF merges over
/// several periods is one cell over those columns (<see cref="PdfGrid.Spans"/>) that says which periods and how long; an exam
/// is labelled "Exam" in the success tone (the school's PDF marks exams green); a session the school's PDF fills yellow is in
/// the warning tone, named in the legend (the PDF gives no key). Data: <see cref="RevisionTimetables"/>.
/// </summary>
public static class RevisionTimetableReports
{
    public const string Title = "Revision Timetable";
    public const string AllTitle = "Revision Timetables";

    /// <summary>One class's revision timetable.</summary>
    public static PdfReport One(RevisionTimetable t) => new()
    {
        Title = Title,
        Subtitle = $"Class: {t.ClassName}",
        Meta = [new("Revision days", t.DateRange ?? "Not recorded")],
        Sections = [Grid(t)],
        FileNameParts = [Title, t.ClassName],
    };

    /// <summary>Every revision timetable, one page each, in the order of the school's PDF.</summary>
    public static PdfReport All(IReadOnlyList<RevisionTimetable> all) => new()
    {
        Title = AllTitle,
        Subtitle = $"{all.Count} classes",
        Sections = [],
        Pages = all.Select(t => new PdfPage($"Class: {t.ClassName} · Revision days: {t.DateRange ?? "Not recorded"}", [Grid(t)])).ToList(),
        CompactHeader = true,
        FileNameParts = [AllTitle],
    };

    /// <summary>The class timetable grid, filled with the revision sessions.</summary>
    public static PdfGrid Grid(RevisionTimetable t)
    {
        var cells = new List<IReadOnlyList<IReadOnlyList<PdfGridEntry>>>();
        var spans = new List<IReadOnlyList<int>>();
        for (var r = 0; r < t.Rows.Count; r++)
        {
            var row = new List<IReadOnlyList<PdfGridEntry>>();
            var rowSpans = new List<int>();
            for (var c = 0; c < t.Columns.Count; c++)
            {
                var col = t.Columns[c];
                var cell = t.Covering(r, c);
                if (cell?.Subject is { } code)
                {
                    var first = cell.Col == c;
                    var lines = new List<string>();
                    if (cell.IsExam) lines.Add(RevisionTimetables.ExamWord);
                    if (cell.Cols > 1) lines.Add($"{t.ColumnsLabel(cell)} · {t.Minutes(cell)} min");
                    var tone = cell.IsExam ? PdfTone.Success : cell.IsHighlighted ? PdfTone.Warning : PdfTone.Primary;
                    row.Add(first ? [new PdfGridEntry(RevisionTimetables.SubjectTitle(code), lines, tone)] : []);
                    rowSpans.Add(first ? cell.Cols : 0);
                }
                else
                {
                    // As the class timetable PDF: a break shows its name and length on every day; a free period is empty.
                    row.Add(col.IsBreak ? [new PdfGridEntry(col.Name, [$"{col.Minutes} min"], PdfTone.Muted)] : []);
                    rowSpans.Add(1);
                }
            }
            cells.Add(row);
            spans.Add(rowSpans);
        }
        return new PdfGrid
        {
            Corner = "Day / Period",
            Columns = t.Columns.Select(c => new PdfAxis(c.Name, c.Times)).ToList(),
            Rows = t.Rows.Select((r, i) => new PdfAxis(r.DayName, r.DateText ?? (t.NumbersDays ? $"Day {i + 1}" : null), r.Date is { } d && d == SchoolWeek.Today)).ToList(),
            Cells = cells,
            Spans = spans,
            Legend =
            [
                ("Lesson", PdfTone.Primary),
                .. t.Exams > 0 ? new[] { ("Exam", PdfTone.Success) } : [],
                .. t.Cells.Any(c => c.IsHighlighted) ? new[] { ("Highlighted in the school's timetable (no key given)", PdfTone.Warning) } : [],
                ("Break", PdfTone.Muted),
            ],
        };
    }
}
