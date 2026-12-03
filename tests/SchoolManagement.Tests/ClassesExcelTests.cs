using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Pdf;
using Microsoft.Extensions.DependencyInjection;

namespace SchoolManagement.Tests;

/// <summary>
/// Classes page → Download Summary Excel / Download Students Excel: valid workbooks, read back with ClosedXML, with the same
/// data and rules as the PDFs (counts, order, grades, places, teaching team), no student ids, and names intact.
/// </summary>
[Collection("db")]
public sealed class ClassesExcelTests(DbFixture fx)
{
    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Excel tester";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private static string V(IXLCell c) => c.GetFormattedString().Trim();

    private async Task<(XLWorkbook Book, string FileName)> DownloadAsync(string url)
    {
        var response = await fx.Factory.CreateClient().GetAsync(url);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("PK", System.Text.Encoding.ASCII.GetString(bytes, 0, 2));
        return (new XLWorkbook(new MemoryStream(bytes)), response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "");
    }

    [Fact]
    public async Task Summary_workbook_has_overview_stage_and_class_sheets_matching_the_database()
    {
        await using var db = fx.NewContext();
        var (book, fileName) = await DownloadAsync("/classes/summary-excel");
        using var _ = book;
        Assert.Matches(@"^Classes_Summary(_\w+)?\.xlsx$", fileName);
        Assert.Equal(["Overview", "Stage Summary", "Class Summary"], book.Worksheets.Select(w => w.Name));

        var classes = await db.Classes.AsNoTracking().Select(c => new { c.Id, c.Name, c.Capacity, c.IsActive, Students = c.Students.Count }).ToListAsync();
        var overview = book.Worksheet("Overview").RangeUsed()!.Rows().Where(r => !r.Cell(1).IsEmpty()).ToDictionary(r => V(r.Cell(1)), r => V(r.Cell(2)).Replace(",", ""));
        Assert.Equal(classes.Count.ToString(), overview["Total classes"]);
        Assert.Equal(classes.Count(c => c.IsActive).ToString(), overview["Active classes"]);
        Assert.Equal(classes.Count(c => !c.IsActive).ToString(), overview["Inactive classes"]);
        Assert.Equal(classes.Sum(c => c.Students).ToString(), overview["Total enrolled students"]);
        Assert.Equal(classes.Sum(c => c.Capacity).ToString(), overview["Total capacity"]);
        Assert.Equal(classes.Sum(c => Math.Max(0, c.Capacity - c.Students)).ToString(), overview["Available places"]);
        foreach (var key in new[] { "School", "Academic Year", "Exported" }) Assert.True(overview.ContainsKey(key), key);

        var stage = book.Worksheet("Stage Summary").Tables.Single();
        Assert.Equal(["Stage Name", "Grade", "Number of Classes", "Enrolled Students", "Total Capacity", "Available Places", "Coordinator"], stage.Fields.Select(f => f.Name));
        Assert.True(stage.ShowAutoFilter);
        Assert.True(stage.ShowTotalsRow);
        Assert.Equal(classes.Count, stage.DataRange.Rows().Sum(r => r.Cell(3).GetValue<int>()));
        Assert.Equal(classes.Sum(c => c.Students), stage.DataRange.Rows().Sum(r => r.Cell(4).GetValue<int>()));

        var cs = book.Worksheet("Class Summary");
        var table = cs.Tables.Single();
        Assert.Equal(["Class Name", "Academic Stage", "Grade", "Enrolled Students", "Class Capacity", "Available Places", "Capacity Status", "Status",
            "Homeroom Teacher", "Co-Teacher", "Stage Coordinator"], table.Fields.Select(f => f.Name));
        Assert.Equal(4, cs.SheetView.SplitRow);                                  // header row frozen
        var rows = table.DataRange.Rows().ToList();
        Assert.Equal(classes.Count, rows.Count);
        foreach (var row in rows)
        {
            var c = classes.Single(x => x.Name == V(row.Cell(1)));
            Assert.Equal((c.Students, c.Capacity, Math.Max(0, c.Capacity - c.Students)),
                (row.Cell(4).GetValue<int>(), row.Cell(5).GetValue<int>(), row.Cell(6).GetValue<int>()));
            Assert.Equal(c.IsActive ? "Active" : "Inactive", V(row.Cell(8)));
            Assert.False(string.IsNullOrWhiteSpace(V(row.Cell(9))));            // a name or "Not Assigned"
        }
        // Same order and grades as the PDFs (ClassRosterReports.Placed).
        var roster = await new ClassRosterService(db, new ClassTeamService(db, new TestUser())).LoadAsync();
        Assert.Equal(ClassRosterReports.Placed(roster).Select(x => (x.Class.Name, ClassRosterReports.Grade(x.Class))),
            rows.Select(r => (V(r.Cell(1)), V(r.Cell(3)))));
    }

    [Fact]
    public async Task Students_workbook_has_one_sheet_per_class_as_the_students_list_shows_it()
    {
        await using var db = fx.NewContext();
        var (kg, className) = await RegisterTestData.SeedAsync(db);
        try
        {
            var (book, fileName) = await DownloadAsync("/classes/students-excel");
            using var _ = book;
            Assert.Matches(@"^Students(_[\w-]+)?\.xlsx$", fileName);

            // One workbook; exactly one worksheet per class, named after it, in the PDF's order — nothing else. Each sheet is
            // the Students list of its class: the same rows in the same order (ListAllAsync with the class filter).
            var students = DbFixture.Students(db);
            var roster = await new ClassRosterService(db, new ClassTeamService(db, new TestUser())).LoadAsync();
            var placed = ClassRosterReports.Placed(roster).Select(x => x.Class).ToList();
            var sheets = book.Worksheets.ToList();
            Assert.Equal(placed.Select(c => c.Name), sheets.Select(s => s.Name));

            var listed = 0;
            foreach (var (ws, c) in sheets.Zip(placed))
            {
                var listQuery = new StudentListQuery { ClassId = c.Id };
                var rows = await students.ListAllAsync(listQuery);
                var lang = await students.AnySecondLanguageAsync(listQuery);
                // The header like the PDF's: the class, then the academic year and the student count; no "Student Register".
                Assert.Equal(c.Name, V(ws.Cell(3, 2)));
                Assert.Matches($@"^(ACADEMIC YEAR +.+? +)?STUDENTS +{rows.Count}$", V(ws.Cell(4, 2)));   // the year only when one is set
                Assert.DoesNotContain(ws.CellsUsed(), cell => V(cell).Contains("Student Register") || V(cell).Contains("official name list"));
                // The list's headings, in its order (Second Language only when the class has one), upper-case like the PDF's.
                string[] heads = ["NO.", "STUDENT NAME", "REL", .. lang ? new[] { "SECOND LANGUAGE" } : [], "DISMISSAL · PARENT", "ADDED"];
                Assert.Equal(heads, Enumerable.Range(2, heads.Length).Select(col => V(ws.Cell(6, col))));
                Assert.True(ws.Cell(6, 2 + heads.Length).IsEmpty());
                int Col(string h) => 2 + Array.IndexOf(heads, h);
                for (var i = 0; i < rows.Count; i++)
                {
                    var s = rows[i];
                    var r = 7 + i;
                    Assert.Equal(StudentRegisters.Number(s), V(ws.Cell(r, 2)));
                    // The name, then its mark as printed (★ for a star), in the list's colours; the row's colour on every cell.
                    var runs = ws.Cell(r, Col("STUDENT NAME")).GetRichText().ToList();
                    Assert.Equal(s.FullName, runs[0].Text);
                    Assert.Equal(StudentRegisters.NameColor(s) ?? (StudentRegisters.Highlight(s) is null ? StudentRegisters.Site.Name : StudentRegisters.Site.HighlightName),
                        Hex(runs[0].FontColor));
                    Assert.Equal(StudentRegisters.IsStar(s) ? ["★"] : StudentRegisters.Mark(s) is { } m ? [m] : Array.Empty<string>(), runs.Skip(1).Select(x => x.Text.Trim()));
                    if (StudentRegisters.IsStar(s)) Assert.Equal(StudentRegisters.Site.Star, Hex(runs[1].FontColor));
                    foreach (var col in Enumerable.Range(2, heads.Length))
                    {
                        var fill = ws.Cell(r, col).Style.Fill;
                        Assert.Equal(StudentRegisters.Highlight(s), fill.PatternType == XLFillPatternValues.None ? null : Hex(fill.BackgroundColor));
                    }
                    Assert.Equal(StudentRegisters.Religion(s), V(ws.Cell(r, Col("REL"))));
                    if (lang) Assert.Equal(StudentRegisters.Language(s), V(ws.Cell(r, Col("SECOND LANGUAGE"))));
                    Assert.Equal(StudentRegisters.Contact(s), V(ws.Cell(r, Col("DISMISSAL · PARENT"))));
                    Assert.Equal(StudentRegisters.Added(s), V(ws.Cell(r, Col("ADDED"))));
                }
                if (rows.Count > 0)
                {
                    var table = ws.Tables.Single();
                    Assert.True(table.ShowAutoFilter);
                    Assert.Equal(heads, table.Fields.Select(f => f.Name));
                    Assert.Equal(rows.Count, table.DataRange.RowCount());
                    Assert.True(ws.Cell(7 + rows.Count, 3).IsEmpty());
                }
                else Assert.Equal(StudentRegisters.EmptyText, V(ws.Cell(7, 3)));
                Assert.Empty(ws.ConditionalFormats);                            // no banding: a coloured row is always the list's
                Assert.Equal(6, ws.SheetView.SplitRow);
                Assert.Equal((XLPaperSize.A4Paper, XLPageOrientation.Portrait), (ws.PageSetup.PaperSize, ws.PageSetup.PageOrientation));
                Assert.Equal((1, 1), (ws.PageSetup.PagesWide, ws.PageSetup.PagesTall));
                // No student-id column (the headings; other tests' generated names may happen to contain "Student id…").
                Assert.DoesNotContain(ws.Row(6).CellsUsed(), cell => V(cell).Contains("ID", StringComparison.Ordinal));
                listed += rows.Count;
            }
            Assert.Equal(await db.Students.CountAsync(), listed);

            // The test class: every indicator, the Arabic name stored exactly, nothing under the table.
            var mine = book.Worksheet(className);
            Assert.Equal(RegisterTestData.Order, Enumerable.Range(7, RegisterTestData.Order.Length).Select(r => mine.Cell(r, 3).GetRichText().First().Text));
            Assert.Equal("Zeina Star Highlight ★", V(mine.Cell(7, 3)));
            Assert.Equal("Mona Hash Mark #", V(mine.Cell(9, 3)));
            Assert.Equal("Deutsch", V(mine.Cell(9, 5)));
            Assert.Equal("Bus  ·  +20 100 123 4567", V(mine.Cell(10, 6)));
            Assert.Equal("—", V(mine.Cell(6 + RegisterTestData.Order.Length, 2)));
            Assert.Equal(6 + RegisterTestData.Order.Length, mine.LastRowUsed()!.RowNumber());
        }
        finally
        {
            await db.Students.Where(s => s.SchoolClassId == kg).ExecuteDeleteAsync();
            await db.Classes.Where(c => c.Id == kg).ExecuteDeleteAsync();
        }
    }

    private static string Hex(XLColor c) => "#" + (c.Color.ToArgb() & 0xFFFFFF).ToString("X6");

    /// <summary>
    /// Edge cases without the database: an empty class, very long and Arabic names with every indicator, a class of 31 and one
    /// of 90 — in the PDF each on exactly one portrait page (the 90 in two halves side by side); in the workbook each on its
    /// own worksheet. Set STUDENT_REGISTER_PREVIEW to a folder to keep the two files.
    /// </summary>
    [Fact]
    public async Task Register_keeps_every_class_on_one_page_and_one_sheet_for_any_size()
    {
        var added = new DateTime(2026, 11, 19, 8, 0, 0, DateTimeKind.Utc);
        StudentRow Row(string name, int? no, string? marker = null, string? highlight = null, string? nameColor = null, string? lang = null,
            string? phone = null, DismissalMethod? dismissal = null) =>
            new(0, name, 0, "", true, added, added, marker, highlight, nameColor, "M", lang, null, null, dismissal, phone, no);
        static IEnumerable<int> Upto(int n) => Enumerable.Range(1, n);
        var register = new StudentRegister("Royal Test School", "2026–2027",
        [
            new("EMPTY", []),
            new("LONG",
            [
                Row("Abdelrahman Mohamed Abdelaziz Abdelhamid Elshennawy Mostafa", 1, " *", "#FBE5D6", lang: "F", phone: "+20 100 123 4567", dismissal: DismissalMethod.Car),
                Row("مريم أحمد السيد عبد الرحمن", 2, " (*)", "#FFFF00", lang: "G"),
                Row("Ali Omar", 3, nameColor: "#0000FF"),
                Row("Nour Hany", null, " #", phone: "0100 123 4567"),
            ]),
            new("FULL", Upto(31).Select(i => Row($"Full Class Student {i:00}", i, i % 7 == 0 ? "*" : null, i % 5 == 0 ? "#FBE5D6" : null, lang: "F")).ToList()),
            new("HUGE", Upto(90).Select(i => Row($"Huge Class Student {i:00}", i)).ToList()),
        ]);
        using var scope = fx.Factory.Services.CreateScope();
        var pdf = await scope.ServiceProvider.GetRequiredService<IPdfExportService>().RenderStudentRegisterAsync(register);
        var xlsx = new Web.Services.Excel.ExcelExportService().ClassesStudents(register, null);
        if (Environment.GetEnvironmentVariable("STUDENT_REGISTER_PREVIEW") is { Length: > 0 } preview)
        {
            Directory.CreateDirectory(preview);
            await File.WriteAllBytesAsync(Path.Combine(preview, "edge-cases.pdf"), pdf);
            await File.WriteAllBytesAsync(Path.Combine(preview, "edge-cases.xlsx"), xlsx);
        }

        // PDF: exactly one A4 portrait page per class, whatever its size; the text stays readable.
        using var doc = UglyToad.PdfPig.PdfDocument.Open(pdf);
        var texts = doc.GetPages().Select(p => RegisterPdf.Squash(p.Text)).ToList();
        Assert.All(doc.GetPages(), p => Assert.Equal((595, 842), ((int)Math.Round(p.Width), (int)Math.Round(p.Height))));
        Assert.Equal(register.Classes.Count, texts.Count);
        foreach (var (c, page) in register.Classes.Zip(texts)) RegisterPdf.AssertClassPage(c, page);
        Assert.Contains("AbdelrahmanMohamedAbdelazizAbdelhamidElshennawyMostafa", texts[1]);
        Assert.Contains("NourHany#", texts[1]);
        double Size(int page, string word) => doc.GetPage(page).GetWords().Where(w => w.Text == word).Select(w => Math.Round(w.Letters[0].PointSize, 1)).Distinct().Single();
        Assert.Equal(10.5, Size(2, "Ali"));                                          // a small class at full size
        Assert.Equal(10, Size(3, "Full"));                                           // 31 students: one column, rows a little tighter
        // 90 students: two halves side by side, each with its own heading band; names still at least 8 pt.
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(texts[3], "NO\\.STUDENTNAMEREL").Count);
        Assert.InRange(Size(4, "Huge"), 8, 9.5);

        using var book = new XLWorkbook(new MemoryStream(xlsx));
        Assert.Equal(["EMPTY", "LONG", "FULL", "HUGE"], book.Worksheets.Select(w => w.Name));
        Assert.Empty(book.Worksheet("EMPTY").Tables);
        Assert.Equal(90, book.Worksheet("HUGE").Tables.Single().DataRange.RowCount());
        Assert.Equal(["NO.", "STUDENT NAME", "REL", "DISMISSAL · PARENT", "ADDED"], book.Worksheet("HUGE").Tables.Single().Fields.Select(f => f.Name));
        Assert.Equal("LONG", V(book.Worksheet("LONG").Cell(3, 2)));
        Assert.Equal("مريم أحمد السيد عبد الرحمن ★", V(book.Worksheet("LONG").Cell(8, 3)));
        Assert.Equal("#FFFF00", Hex(book.Worksheet("LONG").Cell(8, 4).Style.Fill.BackgroundColor));
    }

    [Fact]
    public async Task Pdf_downloads_still_work_beside_the_workbooks()
    {
        var client = fx.Factory.CreateClient();
        foreach (var url in new[] { "/classes/pdf", "/classes/students-report" })
        {
            var response = await client.GetAsync(url);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString((await response.Content.ReadAsByteArrayAsync())[..4]));
        }
    }
}
