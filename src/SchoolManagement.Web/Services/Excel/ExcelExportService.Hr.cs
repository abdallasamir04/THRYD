using ClosedXML.Excel;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Hr;

namespace SchoolManagement.Web.Services.Excel;

public sealed partial class ExcelExportService
{
    /// <summary>HR → Reports → Download Excel: a summary sheet (scope, period, figures, notes) and one sheet per table.</summary>
    public byte[] HrReport(HrReport report, string schoolName)
    {
        using var wb = new XLWorkbook();
        var summary = wb.Worksheets.Add("Summary");
        var items = new List<(string, object?)> { ("Report", report.Title), ("Scope", report.Scope) };
        if (report.Query.UsesDates) items.Add(("Period", Period(report.From, report.To)));
        items.AddRange(report.Tiles.Select(t => (t.Label, (object?)(t.Note is null ? t.Value : $"{t.Value} ({t.Note})"))));
        var r = SummarySheet(summary, schoolName, $"HR · {report.Title}", items);
        // SummarySheet's attendance rules line does not apply to every report: the report's own notes replace it.
        summary.Cell(r - 2, 1).Value = "Notes";
        summary.Cell(r - 2, 2).Value = string.Join(" ", report.Notes.Append(report.Unavailable ?? "").Where(n => n.Length > 0));
        summary.Cell(r - 2, 2).Style.Alignment.WrapText = true;

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Summary" };
        foreach (var table in report.Tables)
        {
            var name = SheetName(table.Title, used);
            var ws = wb.Worksheets.Add(name);
            WriteHeader(ws, table.Columns);
            for (var i = 0; i < table.Rows.Count; i++)
                for (var c = 0; c < table.Columns.Count; c++)
                {
                    var cell = ws.Cell(i + 2, c + 1);
                    var value = c < table.Rows[i].Count ? table.Rows[i][c] : null;
                    if (table.IsPercent(c)) { PercentCell(cell, value as double?); continue; }
                    switch (value)
                    {
                        case null: cell.Value = ""; break;
                        case int n: cell.Value = n; break;
                        case double d: cell.Value = d; break;
                        case DateOnly date: cell.Value = date.ToDateTime(TimeOnly.MinValue); cell.Style.DateFormat.Format = "d mmm yyyy"; break;
                        case TimeOnly time: cell.Value = time.ToString("HH:mm"); break;
                        default: cell.Value = value.ToString(); break;
                    }
                }
            FinishTable(ws, table.Rows.Count, table.Columns.Count);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string SheetName(string title, HashSet<string> used)
    {
        var clean = new string(title.Where(ch => "[]:*?/\\".IndexOf(ch) < 0).ToArray()).Trim();
        if (clean.Length > 31) clean = clean[..31];
        var name = clean;
        for (var i = 2; !used.Add(name); i++) name = $"{clean[..Math.Min(clean.Length, 28)]} {i}";
        return name;
    }
}
