using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Pdf;

namespace SchoolManagement.Tests;

/// <summary>
/// Classes page → Download Summary (school / stage / class summary) and Download Students PDF (the Student Register: one A4
/// portrait page per class with No., Student Name, REL and Second Language).
/// </summary>
[Collection("db")]
public sealed partial class ClassRosterReportTests(DbFixture fx)
{
    private sealed class TestUser : ICurrentUser
    {
        public string? Name => "Report tester";
        public int? StaffId => null;
        public bool IsVerified => false;
    }

    private static ClassRosterService Service(Web.Data.SchoolDbContext db) => new(db, new ClassTeamService(db, new TestUser()));

    private static (int Pages, HashSet<string> Sizes) PdfPages(byte[] pdf)
    {
        var text = System.Text.Encoding.Latin1.GetString(pdf);
        return (PageObject().Matches(text).Count, MediaBox().Matches(text).Select(m => $"{m.Groups[1].Value}x{m.Groups[2].Value}").ToHashSet());
    }

    [Fact]
    public async Task Every_class_and_student_appears_once_under_its_class()
    {
        var classId = await fx.NewClassAsync();
        var (student, studentName) = await fx.NewStudentAsync(classId);
        await using var db = fx.NewContext();
        var roster = await Service(db).LoadAsync();

        var classes = roster.AllClasses.ToList();
        Assert.Equal(await db.Classes.CountAsync(), classes.Count);
        Assert.Equal(classes.Count, classes.Select(c => c.Id).Distinct().Count());
        var students = classes.SelectMany(c => c.Students.Select(s => (ClassId: c.Id, s.Id))).ToList();
        Assert.Equal(await db.Students.CountAsync(), students.Count);
        Assert.Equal(students.Count, students.Select(s => s.Id).Distinct().Count());
        var actual = await db.Students.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.SchoolClassId);
        Assert.All(students, s => Assert.Equal(actual[s.Id], s.ClassId));
        Assert.Contains(classes.Single(c => c.Id == classId).Students, s => s.Id == student && s.FullName == studentName);
        var capacities = await db.Classes.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Capacity);
        Assert.All(classes, c => Assert.Equal(capacities[c.Id], c.Capacity));
        Assert.All(classes, c => Assert.Equal(c.Students.OrderBy(s => s.FullName, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Id).Select(s => s.Id), c.Students.Select(s => s.Id)));
        foreach (var stage in roster.Stages)
            foreach (var g in stage.Groups)
                Assert.All(g.Classes, c => Assert.Equal(g.Title, ClassStages.Locate(c.Name)!.Value.Group.Title));
        Assert.All(roster.Other, c => Assert.Null(ClassStages.Locate(c.Name)));
    }

    [Fact]
    public async Task Students_register_prints_each_class_on_one_portrait_page_as_the_students_list_shows_it()
    {
        await using var db = fx.NewContext();
        var (kg, className) = await RegisterTestData.SeedAsync(db);
        try
        {
            // The register: every class in the Classes pages' order, each exactly the Students list of that class
            // (Students → class filter): the same rows, fields and order, and the same Second Language rule.
            var students = DbFixture.Students(db);
            var roster = await Service(db).LoadAsync();
            var register = StudentRegisters.From(roster, await students.ListAllAsync(StudentRegisters.Query()), new SchoolProfile("Test School", "2026–2027"));
            var placed = ClassRosterReports.Placed(roster).Select(x => x.Class).ToList();
            Assert.Equal(placed.Select(c => c.Name), register.Classes.Select(c => c.Name));
            foreach (var (rc, c) in register.Classes.Zip(placed))
            {
                var listQuery = new StudentListQuery { ClassId = c.Id };
                Assert.Equal(await students.ListAllAsync(listQuery), rc.Students);
                Assert.Equal(await students.AnySecondLanguageAsync(listQuery), rc.ShowSecondLanguage);
            }
            Assert.Equal(await db.Students.CountAsync(), register.TotalStudents);
            Assert.Equal(register.TotalStudents, register.Classes.SelectMany(c => c.Students).Select(s => s.Id).Distinct().Count());   // nobody twice

            // The test class's cells, exactly as the list renders them: numbers in the official order ("—" without one, last),
            // the star on its highlighted row, the blue name, the "#" mark, the second language, the parent's number.
            var mine = register.Classes.Single(c => c.Name == className);
            Assert.Equal(RegisterTestData.Order, mine.Students.Select(s => s.FullName));
            Assert.Equal(Enumerable.Range(1, mine.Students.Count - 1).Select(i => i.ToString()).Append("—"), mine.Students.Select(StudentRegisters.Number));
            var star = mine.Students.Single(s => s.FullName == RegisterTestData.StarName);
            Assert.Equal((true, "#FBE5D6", (string?)null), (StudentRegisters.IsStar(star), StudentRegisters.Highlight(star), StudentRegisters.NameColor(star)));
            var blue = mine.Students.Single(s => s.FullName == RegisterTestData.BlueName);
            Assert.Equal(("#0000FF", (string?)null, (string?)null), (StudentRegisters.NameColor(blue), StudentRegisters.Highlight(blue), StudentRegisters.Mark(blue)));
            var hash = mine.Students.Single(s => s.FullName == RegisterTestData.HashName);
            Assert.Equal(("#", false, "Deutsch", "#C5E0B3"), (StudentRegisters.Mark(hash), StudentRegisters.IsStar(hash), StudentRegisters.Language(hash), StudentRegisters.Highlight(hash)));
            var phone = mine.Students.Single(s => s.FullName == RegisterTestData.PhoneName);
            Assert.Equal(("Bus  ·  +20 100 123 4567", "CH"), (StudentRegisters.Contact(phone), StudentRegisters.Religion(phone)));
            var plain = mine.Students.Single(s => s.FullName == "Classmate Student 01");
            Assert.Equal(("—  ·  —", "—", "—", (string?)null, (string?)null, (string?)null),
                (StudentRegisters.Contact(plain), StudentRegisters.Religion(plain), StudentRegisters.Language(plain), StudentRegisters.Mark(plain), StudentRegisters.Highlight(plain), StudentRegisters.NameColor(plain)));
            Assert.True(mine.ShowSecondLanguage && mine.HasStar && mine.HasOtherMark && mine.HasColours);

            Assert.Equal(("Test School", roster.YearName ?? "2026–2027"), (register.SchoolName, register.AcademicYear));
            Assert.Null(StudentRegisters.From(roster, [], new SchoolProfile(SettingsService.DefaultSchoolName, null)).SchoolName);
            Assert.Equal(("No students", "1 Student", "15 Students"), (StudentRegisters.Count(0), StudentRegisters.Count(1), StudentRegisters.Count(15)));
            Assert.Equal("Students_2026-2027.pdf", StudentRegisters.FileName(register with { AcademicYear = "2026–2027" }, "pdf"));
            Assert.Equal("Academic Year 2026–2027", StudentRegisters.Year("2026-2027"));

            // The real PDF: A4 portrait (595 × 842 pt), exactly one page per class, in the Classes pages' order.
            var response = await fx.Factory.CreateClient().GetAsync("/classes/students-report");
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Matches(@"^Students(_[\w-]+)?\.pdf$", response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "");
            var bytes = await response.Content.ReadAsByteArrayAsync();
            var (_, sizes) = PdfPages(bytes);
            Assert.Equal(["595x842"], sizes);

            using var doc = UglyToad.PdfPig.PdfDocument.Open(bytes);
            var texts = doc.GetPages().Select(p => RegisterPdf.Squash(p.Text)).ToList();
            var freshRegister = StudentRegisters.From(await Service(db).LoadAsync(), await students.ListAllAsync(StudentRegisters.Query()), new SchoolProfile(SettingsService.DefaultSchoolName, null));
            var fresh = freshRegister.Classes;
            Assert.Equal(fresh.Count, texts.Count);
            for (var i = 0; i < fresh.Count; i++) RegisterPdf.AssertClassPage(fresh[i], texts[i], freshRegister.AcademicYear?.Trim().Replace('-', '–'));

            // The test class (28 students) on its one page at full size: the list's order, the number directly before the
            // name (no initials), the "#" mark beside its name, the language; no contact details, no legend.
            var minePage = texts[fresh.ToList().FindIndex(c => c.Name == className)];
            var positions = RegisterTestData.Order.Where(n => !IsArabic(n)).Select(n => minePage.IndexOf(RegisterPdf.Squash(n), StringComparison.Ordinal)).ToList();
            Assert.Equal(positions.Order(), positions);
            Assert.Contains("1" + RegisterPdf.Squash(RegisterTestData.StarName), minePage);
            Assert.Contains(RegisterPdf.Squash(RegisterTestData.HashName) + "#", minePage);
            Assert.Contains("Deutsch", minePage);
            Assert.DoesNotContain("+201001234567", minePage);                           // no Dismissal · Parent
            var mineWords = doc.GetPage(fresh.ToList().FindIndex(c => c.Name == className) + 1).GetWords();
            Assert.Equal([10.5], mineWords.Where(w => w.Text is "Zeina" or "Mona").Select(w => Math.Round(w.Letters[0].PointSize, 1)).Distinct());
        }
        finally
        {
            await db.Students.Where(s => s.SchoolClassId == kg).ExecuteDeleteAsync();
            await db.Classes.Where(c => c.Id == kg).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Summary_report_has_school_stage_and_class_figures_in_portrait()
    {
        await using var db = fx.NewContext();
        var roster = await Service(db).LoadAsync();
        var report = ClassRosterReports.Summary(roster, "Test School", null, null);
        var all = roster.AllClasses.ToList();

        Assert.True(report.Portrait);
        var stats = report.Sections.OfType<PdfSummary>().Single().Items.ToDictionary(i => i.Label, i => i.Value);
        Assert.Equal(all.Count.ToString(), stats["Classes"]);
        Assert.Equal(all.Count(c => c.IsActive).ToString(), stats["Active classes"]);
        Assert.Equal(all.Count(c => !c.IsActive).ToString(), stats["Inactive classes"]);
        Assert.Equal((await db.Students.CountAsync()).ToString(), stats["Students enrolled"]);
        Assert.Equal((await db.Classes.SumAsync(c => c.Capacity)).ToString(), stats["Total capacity"]);
        Assert.Equal(all.Sum(c => Math.Max(0, c.Capacity - c.Students.Count)).ToString(), stats["Available places"]);

        var stages = report.Sections.OfType<PdfTable>().Single(t => t.Title == "Academic stages");
        Assert.Equal(roster.Stages.Sum(s => s.Groups.Count) + (roster.Other.Count > 0 ? 1 : 0), stages.Rows.Count);
        Assert.Contains("Coordinator", stages.Columns.Select(c => c.Header));
        // Every class once in the class summaries, with its teachers and coordinator columns.
        var summaries = report.Sections.OfType<PdfTable>().Where(t => t.Title?.StartsWith("Class summary", StringComparison.Ordinal) == true).ToList();
        Assert.Equal(all.Select(c => c.Name).Order(), summaries.SelectMany(t => t.Rows.Select(r => r[0].Text)).Order());
        Assert.All(summaries, t => Assert.Equal(["Class", "Grade", "Students", "Capacity", "Available", "Status", "Homeroom Teacher", "Co-Teacher", "Coordinator"],
            t.Columns.Select(c => c.Header)));

        var pdf = await fx.Factory.CreateClient().GetAsync("/classes/pdf");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal(["595x842"], PdfPages(await pdf.Content.ReadAsByteArrayAsync()).Sizes);
    }

    [Fact]
    public async Task Classes_page_offers_four_downloads_and_the_students_list_the_two_students_ones()
    {
        var client = fx.Factory.CreateClient();
        var html = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/classes"));
        var start = html.IndexOf("class-downloads", StringComparison.Ordinal);
        var group = html[start..html.IndexOf("</div>", start, StringComparison.Ordinal)];
        // Summary PDF, Summary Excel, Students PDF, Students Excel — in that order, each with its own endpoint and label.
        var links = Regex.Matches(group, "href=\"([^\"]+)\"[^>]*aria-label=\"([^\"]+)\"").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToList();
        Assert.Equal(
            [("/classes/pdf", "Download Summary PDF"), ("/classes/summary-excel", "Download Summary Excel"),
             ("/classes/students-report", "Download Students PDF"), ("/classes/students-excel", "Download Students Excel")], links);
        Assert.Equal(2, Regex.Matches(group, "dl-pdf").Count);
        Assert.Equal(2, Regex.Matches(group, "dl-xlsx").Count);
        Assert.True(html.IndexOf("All classes", StringComparison.Ordinal) < start);
        foreach (var url in new[] { "/classes/stages/kg", "/classes/stages/elementary", "/classes/stages/high", "/classes/all", "/staff", "/belongings", "/students/behaviour" })
        {
            var page = await client.GetStringAsync(url);
            foreach (var endpoint in new[] { "/classes/students-report", "/classes/summary-excel", "/classes/students-excel" })
                Assert.DoesNotContain(endpoint, page);
        }

        // The Students list and the Students hub: the same two Students buttons (same markup and endpoints), not the summary ones.
        foreach (var url in new[] { "/students", "/students/hub" })
        {
            var students = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync(url));
            var at = students.IndexOf("class-downloads", StringComparison.Ordinal);
            Assert.True(at > 0);
            var own = students[at..students.IndexOf("</div>", at, StringComparison.Ordinal)];
            var studentLinks = Regex.Matches(own, "href=\"([^\"]+)\"[^>]*aria-label=\"([^\"]+)\"").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToList();
            Assert.Equal([("/classes/students-report", "Download Students PDF"), ("/classes/students-excel", "Download Students Excel")], studentLinks);
            Assert.Equal((1, 1), (Regex.Matches(own, "dl-pdf").Count, Regex.Matches(own, "dl-xlsx").Count));
            Assert.Equal(group[group.IndexOf("/classes/students-report", StringComparison.Ordinal)..].Trim()[..200], own[own.IndexOf("/classes/students-report", StringComparison.Ordinal)..].Trim()[..200]);
            Assert.DoesNotContain("/classes/summary-excel", students);
        }
    }

    private static bool IsArabic(string s) => s.Any(ch => ch is >= '؀' and <= 'ۿ');

    [GeneratedRegex(@"/Type\s*/Page(?!s)")]
    private static partial Regex PageObject();

    [GeneratedRegex(@"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)\s+([\d.]+)\s*\]")]
    private static partial Regex MediaBox();
}

/// <summary>
/// A KG2 class of a test only, holding every indicator of the official name list (removed by the test): list numbers out of
/// alphabetical order, a star on a highlighted row, a blue name, a "#" mark on a green row with a second language, a parent's
/// number with a dismissal method, an Arabic name, a student without a number, and classmates for a full page (28 in all).
/// </summary>
internal static class RegisterTestData
{
    public const string StarName = "Zeina Star Highlight";
    public const string BlueName = "Adam Blue Name";
    public const string HashName = "Mona Hash Mark";
    public const string PhoneName = "Karim Parent Phone";
    public const string ArabicName = "أحمد محمد عبد الله";
    public const string Unnumbered = "Bassem Without Number";

    /// <summary>The Students list's order in the class: by list number, the student without one last.</summary>
    public static readonly string[] Order =
        [StarName, BlueName, HashName, PhoneName, ArabicName, .. Enumerable.Range(1, 22).Select(i => $"Classmate Student {i:00}"), Unnumbered];

    private static Student With(Student s, Action<Student> set) { set(s); return s; }

    public static async Task<(int Id, string Name)> SeedAsync(SchoolManagement.Web.Data.SchoolDbContext db)
    {
        var created = await DbFixture.Classes(db).CreateInGradeAsync("KG", 2, TextNormalizer.ClassKey(DbFixture.Unique()[..3]).ToUpperInvariant(), 40, true);
        Assert.True(created.Succeeded);
        var id = created.EntityId!.Value;
        Student S(string name, int? no) => new() { FullName = name, NormalizedName = TextNormalizer.NameKey(name), SchoolClassId = id, ListNumber = no };
        db.Students.AddRange(
            S(Unnumbered, null),
            With(S(StarName, 1), s => { s.NameMarker = "*"; s.HighlightColor = "#FBE5D6"; s.Religion = "M"; }),
            With(S(BlueName, 2), s => { s.NameColor = "#0000FF"; s.Religion = "M"; }),
            With(S(HashName, 3), s => { s.NameMarker = " #"; s.HighlightColor = "#C5E0B3"; s.SecondLanguage = "G"; s.Religion = "M"; }),
            With(S(PhoneName, 4), s => { s.ParentContactNumber = "+20 100 123 4567"; s.DismissalMethod = DismissalMethod.Bus; s.Religion = "CH"; }),
            S(ArabicName, 5));
        for (var i = 1; i <= 22; i++) db.Students.Add(S($"Classmate Student {i:00}", 5 + i));
        await db.SaveChangesAsync();
        return (id, (await db.Classes.SingleAsync(c => c.Id == id)).Name);
    }
}

/// <summary>Reading the Student Register PDF back: what each class's one page must hold.</summary>
internal static class RegisterPdf
{
    /// <summary>The text without spaces and without the invisible bidi isolation marks the PDF puts around names (Iso).</summary>
    public static string Squash(string s) => System.Text.RegularExpressions.Regex.Replace(s, "[\\s\u200E\u200F\u202A-\u202E\u2066-\u2069]+", "");

    /// <summary>
    /// A class's page: the header (the class, the academic year, the student count) and the minimal footer naming the class;
    /// the headings No. · Student Name · REL (· Second Language when the class has one), nothing else; every Latin name whole.
    /// No "Student Register", no legend, no continuation.
    /// </summary>
    public static void AssertClassPage(RegisterClass c, string page, string? year = "2026–2027")
    {
        Assert.Contains(Squash(c.Name), page);
        if (year is not null) Assert.Contains(Squash($"{c.Name} · Academic Year {year}"), page);   // the footer
        Assert.Contains($"STUDENTS{c.Students.Count}", page);
        var heads = "NO.STUDENTNAMEREL";
        Assert.Contains(heads, page);
        Assert.Equal(c.ShowSecondLanguage, page.Contains("LANGUAGE"));
        foreach (var gone in new[] { "StudentRegister", "STUDENTREGISTER", "officialnamelist", "(continued)", "DISMISSAL", "PARENT", "ADDED", "StudentID" })
            Assert.DoesNotContain(gone, page);
        if (c.Students.Count == 0) Assert.Contains("Nostudentsareenrolledinthisclass.", page);
        foreach (var s in c.Students.Where(s => !s.FullName.Any(ch => ch is >= '\u0600' and <= '\u06FF')))
            Assert.Contains(Squash(s.FullName), page);
    }
}
