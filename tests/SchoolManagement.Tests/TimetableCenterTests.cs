using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services;
using UglyToad.PdfPig;

namespace SchoolManagement.Tests;

/// <summary>
/// Timetables Center: every timetable type is listed, filters depend on the category, and downloads give one
/// PDF or a ZIP of separate PDFs in category / department folders — read from the existing timetable without changing it.
/// </summary>
[Collection("db")]
public class TimetableCenterTests(DbFixture fx)
{
    private const int Arabic = 1;

    private sealed record Setup(int ClassId, string ClassName, int TeacherA, string NameA, int TeacherB, string NameB);

    /// <summary>A new class taught Arabic by two new Arabic teachers this week (through the normal timetable service).</summary>
    private async Task<Setup> ArabicLessonsAsync()
    {
        var classId = await fx.NewClassAsync();
        await using var db = fx.NewContext();
        var teachers = DbFixture.Teachers(db);
        var a = await teachers.CreateAsync("Arabic Teacher " + DbFixture.Unique(), "Teacher", null, Arabic, null, null);
        var b = await teachers.CreateAsync("Arabic Teacher " + DbFixture.Unique(), "Teacher", null, Arabic, null, null);
        Assert.True(a.Succeeded && b.Succeeded);
        var tt = DbFixture.Timetable(db);
        Assert.True((await tt.AssignAsync(new SessionInput(classId, DayOfWeek.Sunday, 1, Arabic, "Arabic", a.EntityId, null))).Succeeded);
        Assert.True((await tt.AssignAsync(new SessionInput(classId, DayOfWeek.Monday, 2, Arabic, "Arabic", b.EntityId, null))).Succeeded);
        var className = await db.Classes.Where(c => c.Id == classId).Select(c => c.Name).SingleAsync();
        var names = await db.Teachers.Where(t => t.Id == a.EntityId || t.Id == b.EntityId).ToDictionaryAsync(t => t.Id, t => t.FullName);
        return new Setup(classId, className, a.EntityId!.Value, names[a.EntityId!.Value], b.EntityId!.Value, names[b.EntityId!.Value]);
    }

    private static async Task<(string Type, string FileName, byte[] Bytes)> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode}");
        return (response.Content.Headers.ContentType?.MediaType ?? "", response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "",
            await response.Content.ReadAsByteArrayAsync());
    }

    private static string PdfText(byte[] bytes)
    {
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        using var doc = PdfDocument.Open(bytes);
        Assert.All(doc.GetPages(), p => Assert.True(p.Width > p.Height)); // landscape
        return Regex.Replace(string.Concat(doc.GetPages().Select(p => p.Text)), @"\s+", "");
    }

    private static List<string> Entries(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip));
        return archive.Entries.Select(e => e.FullName).ToList();
    }

    private static string Squash(string s) => Regex.Replace(s, @"\s+", "");

    /// <summary>Drops the academic year from links (it depends on the calendar of the test database).</summary>
    private static string NoYear(string html) => Regex.Replace(html, @"yearId=\d+&", "");

    [Fact]
    public async Task Every_existing_timetable_type_is_listed_with_category_dependent_filters()
    {
        var client = fx.Factory.CreateClient();
        var page = await client.GetStringAsync("/timetables/categories");
        foreach (var title in new[] { "Class Timetables", "Teacher Timetables", "Subject Timetables", "Department Timetables", "School-wide Timetable", "P.E. Timetable", "Duty Rotas", "Bell Schedule" })
            Assert.Contains($"<span class=\"hub-card__title\">{title}</span>", page);
        Assert.Contains("href=\"/timetables\" aria-current=\"page\"", page[..page.IndexOf("</aside>", StringComparison.Ordinal)]);
        var main = await client.GetStringAsync("/timetables");
        Assert.Contains("href=\"/timetables\" aria-current=\"page\"", main[..main.IndexOf("</aside>", StringComparison.Ordinal)]);

        // Filters follow the category.
        var teacher = await client.GetStringAsync("/timetables?category=teacher");
        foreach (var f in new[] { "name=\"departmentId\"", "name=\"subject\"", "name=\"teacherId\"", "name=\"yearId\"", "name=\"from\"", "name=\"day\"" }) Assert.Contains(f, teacher);
        Assert.DoesNotContain("name=\"classId\"", teacher);
        var cls = await client.GetStringAsync("/timetables?category=class");
        Assert.Contains("name=\"classId\"", cls);
        Assert.DoesNotContain("name=\"teacherId\"", cls);
        var bells = await client.GetStringAsync("/timetables?category=bells");
        Assert.DoesNotContain("name=\"departmentId\"", bells);
        Assert.DoesNotContain("name=\"day\"", bells);
    }

    [Fact]
    public async Task Categories_have_their_own_page_and_the_main_page_starts_with_the_filters()
    {
        var client = fx.Factory.CreateClient();

        // Main page: no category cards; the toolbar ends with Timetable Categories, then the filters, then the results.
        var main = NoYear(WebUtility.HtmlDecode(await client.GetStringAsync("/timetables?category=class&from=2026-11-29&to=2026-11-29")));
        Assert.DoesNotContain("hub-card", main);
        var toolbar = main.IndexOf("<div class=\"page-head__actions\">", StringComparison.Ordinal);
        var button = main.IndexOf(">Timetable Categories</a>", StringComparison.Ordinal);
        var filters = main.IndexOf("<form class=\"card tt-filters\"", StringComparison.Ordinal);
        var results = main.IndexOf("id=\"tt-list-title\"", StringComparison.Ordinal);
        Assert.True(toolbar > 0 && toolbar < button && button < filters && filters < results);
        Assert.True(main.IndexOf("Download entire school (ZIP)", StringComparison.Ordinal) < button);
        Assert.DoesNotContain("<nav", main[main.IndexOf("</header>", StringComparison.Ordinal)..filters]);
        Assert.Contains("href=\"/timetables/categories?category=class&from=2026-11-29&to=2026-11-29\"", main);

        // Categories page: all eight cards, each opening its category with the dates kept; Back returns to the selection.
        var page = NoYear(WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/categories?category=class&from=2026-11-29&to=2026-11-29")));
        Assert.Contains("<h1 class=\"page-title\">Timetable Categories</h1>", page);
        Assert.Contains("href=\"/timetables?category=class&from=2026-11-29&to=2026-11-29\">", page); // Back to Timetables
        Assert.Contains("data-back-fixed", page);
        var cards = Regex.Matches(page, "<a class=\"hub-card hub-card--\\w+\" href=\"(?<href>[^\"]+)\"");
        // Nine cards in the three-column grid, in this order: Revision Timetables right after Class Timetables.
        string Category(string k) => $"/timetables?category={k}&from=2026-11-29&to=2026-11-29";
        Assert.Equal(
            new[] { Category("class"), "/timetables/revision", Category("teacher"), Category("subject"), Category("department"), Category("school"), Category("pe"), Category("duty"), Category("bells") },
            cards.Select(c => c.Groups["href"].Value));
        Assert.Equal(
            new[] { "Class Timetables", "Revision Timetables", "Teacher Timetables", "Subject Timetables", "Department Timetables", "School-wide Timetable", "P.E. Timetable", "Duty Rotas", "Bell Schedule" },
            Regex.Matches(page, "<span class=\"hub-card__title\">([^<]+)</span>").Select(m => m.Groups[1].Value));
        var nav = page[page.IndexOf("<nav class=\"hub tt-cats\"", StringComparison.Ordinal)..];
        Assert.Single(Regex.Matches(nav[..nav.IndexOf("</nav>", StringComparison.Ordinal)], "aria-current=\"page\"")); // the open category

        // Every card opens its category; Revision Timetables opens its own page.
        Assert.Contains("<h1 class=\"page-title\">Revision Timetables</h1>", await client.GetStringAsync("/timetables/revision"));
        foreach (Match c in cards.Where(c => c.Groups["href"].Value != "/timetables/revision"))
        {
            var response = await client.GetAsync(c.Groups["href"].Value);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var opened = await response.Content.ReadAsStringAsync();
            var key = Regex.Match(c.Groups["href"].Value, "category=([^&]+)").Groups[1].Value;
            Assert.Contains($"<input type=\"hidden\" name=\"category\" value=\"{key}\" />", opened);
        }
    }

    [Fact]
    public async Task The_landing_page_offers_class_and_revision_timetables_and_categories_opened_from_it_go_back_to_it()
    {
        var client = fx.Factory.CreateClient();
        var home = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables"));
        Assert.Contains("<h1 class=\"page-title\">Timetables</h1>", home);
        Assert.Contains("href=\"/timetables\" aria-current=\"page\"", home[..home.IndexOf("</aside>", StringComparison.Ordinal)]);

        // Exactly two cards: Class Timetables (with the real number of class timetables) and Revision Timetables.
        var nav = home[home.IndexOf("<nav class=\"cls-stages cls-stages--pair tt-home\"", StringComparison.Ordinal)..];
        nav = nav[..nav.IndexOf("</nav>", StringComparison.Ordinal)];
        Assert.Equal(new[] { "/timetables?category=class", "/timetables/revision" },
            Regex.Matches(nav, "<a class=\"hub-card hub-card--\\w+\" href=\"([^\"]+)\"").Select(m => m.Groups[1].Value));
        Assert.Equal(new[] { "Class Timetables", "Revision Timetables" },
            Regex.Matches(nav, "<span class=\"hub-card__title\">([^<]+)</span>").Select(m => m.Groups[1].Value));
        var listed = Regex.Matches(await client.GetStringAsync("/timetables?category=class"), "data-tt-item").Count;
        Assert.Matches($"<span class=\"cls-card__value num\">{Ui.Count(listed)}</span><span class=\"cls-card__label\">Class timetables?</span>", nav);
        Assert.DoesNotContain("tt-filters", home);                                  // no class list on the landing page
        Assert.DoesNotContain("data-tt-item", home);
        Assert.Contains("href=\"/timetables/categories\"", home);

        // Revision Timetables: its own page under Timetables (its content: RevisionTimetablePagesTests).
        var revision = await client.GetStringAsync("/timetables/revision");
        Assert.Contains("<li><a href=\"/timetables\">Timetables</a></li><li><span aria-current=\"page\">Revision Timetables</span></li>", revision);
        Assert.Contains("href=\"/timetables\" aria-current=\"page\"", revision[..revision.IndexOf("</aside>", StringComparison.Ordinal)]);

        // Categories opened from the landing page: Back returns to it and no category is marked as open.
        var categories = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/categories"));
        Assert.Contains("<a class=\"btn btn--secondary\" href=\"/timetables\">", categories);
        var catNav = categories[categories.IndexOf("<nav class=\"hub tt-cats\"", StringComparison.Ordinal)..];
        Assert.DoesNotContain("aria-current=\"page\"", catNav[..catNav.IndexOf("</nav>", StringComparison.Ordinal)]);

        // A category page sits under Timetables in the breadcrumb.
        var cls = await client.GetStringAsync("/timetables?category=class");
        Assert.Contains("<li><a href=\"/timetables\">Timetables</a></li><li><span aria-current=\"page\">Class Timetables</span></li>", cls);
        Assert.Contains("<h1 class=\"page-title\">Class Timetables</h1>", cls);
    }

    [Fact]
    public async Task Class_timetables_are_cards_in_the_stages_of_the_Classes_page_each_class_once()
    {
        // New classes in four stages and one outside them (the fixture's "T…" name), through the normal class service.
        string Section() => DbFixture.Unique()[..3].ToUpperInvariant();
        var names = new Dictionary<string, string>
        {
            [$"KG1{Section()}"] = "kg", [$"G2{Section()}"] = "elementary", [$"G5{Section()}"] = "elementary",
            [$"G8{Section()}"] = "middle", [$"G10{Section()}"] = "high",
        };
        var ids = new Dictionary<string, int>();
        await using (var db = fx.NewContext())
            foreach (var name in names.Keys)
            {
                var made = await DbFixture.Classes(db).CreateAsync(name, null, true);
                Assert.True(made.Succeeded, name);
                ids[name] = made.EntityId!.Value;
            }
        var other = await fx.NewClassAsync();
        string otherName;
        await using (var db = fx.NewContext()) otherName = await db.Classes.Where(c => c.Id == other).Select(c => c.Name).SingleAsync();
        names[otherName] = "other";
        ids[otherName] = other;
        try
        {
            var client = fx.Factory.CreateClient();
            var page = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables?category=class"));
            Assert.DoesNotContain("class=\"tt-list\"", page);                     // no long list any more

            // Sections follow the Classes page's stage order; each holds its classes and says how many.
            var sections = Regex.Matches(page, "<section class=\"ttc-stage cls-tone--\\w+\" aria-labelledby=\"tt-stage-(?<slug>[\\w-]+)\" data-tt-group data-stage=\"\\k<slug>\">(?<body>.*?)</section>", RegexOptions.Singleline);
            var order = sections.Select(m => m.Groups["slug"].Value).ToList();
            Assert.Equal(new[] { "kg", "elementary", "middle", "high", "other" }.Where(order.Contains), order);
            var stageOf = new Dictionary<string, string>();
            var cardsTotal = 0;
            foreach (Match section in sections)
            {
                var body = section.Groups["body"].Value;
                var classes = Regex.Matches(body, "<li class=\"ttc-card[^\"]*\" data-class=\"([^\"]+)\">").Select(m => m.Groups[1].Value).ToList();
                Assert.Contains($"<span class=\"ttc-stage__count\" data-stage-count>{Ui.Plural(classes.Count, "class", "classes")}</span>", body);
                foreach (var c in classes) Assert.True(stageOf.TryAdd(c, section.Groups["slug"].Value), $"{c} appears twice");
                Assert.Equal(classes.Count, Regex.Matches(body, "data-tt-item").Count);
                cardsTotal += classes.Count;
            }
            Assert.Equal(Regex.Matches(page, "data-tt-item").Count, cardsTotal);       // every listed class is in a stage, once
            foreach (var (name, stage) in names) Assert.Equal(stage, stageOf[name]);
            foreach (var c in stageOf.Keys) Assert.Equal(Web.Common.ClassStages.Locate(c)?.Stage.Slug ?? "other", stageOf[c]);

            // A card: open link to the class timetable, its own checkbox (selection only) and its own PDF download.
            var g8 = names.Single(n => n.Value == "middle").Key;
            var card = Regex.Match(page, $"<li class=\"ttc-card\" data-class=\"{g8}\">(.*?)</li>", RegexOptions.Singleline).Groups[1].Value;
            Assert.Contains($"<input type=\"checkbox\" name=\"ids\" value=\"{ids[g8]}\" form=\"tt-download\" checked data-tt-item", card);
            Assert.Matches($"<a class=\"ttc-card__open\" href=\"/timetable/classes/{ids[g8]}\\?week=[\\d-]+\"", card);
            var pdf = Regex.Match(card, "<a class=\"ttc-card__pdf\" href=\"([^\"]+)\"").Groups[1].Value;
            Assert.Contains($"ids={ids[g8]}", pdf);
            Assert.Contains("<strong class=\"num\">0</strong> sessions<span class=\"visually-hidden\"> a week</span>", card);
            var file = await GetAsync(client, pdf);
            Assert.Equal("application/pdf", file.Type);
            Assert.Contains(Squash($"Class: {g8}"), PdfText(file.Bytes));
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/timetable/classes/{ids[g8]}")).StatusCode);

            // Bulk tools kept: select all, the count, Download selected, all class timetables as a ZIP, Create Table, Upload Timetable.
            foreach (var hook in new[] { "data-tt-all checked", "data-tt-count", "type=\"submit\" form=\"tt-download\"", "<form id=\"tt-download\" method=\"get\" action=\"/timetables/download\"",
                         "href=\"/timetables/download-all?category=class&", "href=\"/timetables/create\" data-modal>", "href=\"/timetables/upload\"", "Download entire school (ZIP)" })
                Assert.Contains(hook, page);

            // The class filter keeps the same layout: only that class, in its stage.
            var one = WebUtility.HtmlDecode(await client.GetStringAsync($"/timetables?category=class&classId={ids[g8]}"));
            Assert.Single(Regex.Matches(one, "data-tt-item"));
            Assert.Equal(new[] { "middle" }, Regex.Matches(one, "data-stage=\"([\\w-]+)\"").Select(m => m.Groups[1].Value));
            Assert.Contains($"<input type=\"hidden\" name=\"classId\" value=\"{ids[g8]}\" />", one);   // Download selected keeps the filter
        }
        finally
        {
            await using var db = fx.NewContext();
            var made = ids.Values.ToList();
            await db.Classes.Where(c => made.Contains(c.Id) && !c.Students.Any() && !db.TimetableAssignments.Any(t => t.SchoolClassId == c.Id)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Arabic_teachers_subjects_and_department_download_individually_or_together()
    {
        var s = await ArabicLessonsAsync();
        var client = fx.Factory.CreateClient();
        int before;
        await using (var db = fx.NewContext()) before = await db.TimetableAssignments.CountAsync();

        // The Arabic filter lists both teachers.
        var list = WebUtility.HtmlDecode(await client.GetStringAsync($"/timetables?category=teacher&departmentId={Arabic}"));
        Assert.Contains(s.NameA, list);
        Assert.Contains(s.NameB, list);
        Assert.Contains("All Arabic schedules (ZIP)", list);

        // 1. One teacher → one PDF.
        var one = await GetAsync(client, $"/timetables/download?category=teacher&departmentId={Arabic}&ids={s.TeacherA}");
        Assert.Equal("application/pdf", one.Type);
        var text = PdfText(one.Bytes);
        Assert.Contains(Squash("Teacher Timetable"), text);
        Assert.Contains(Squash(s.NameA), text);
        Assert.Contains(Squash(s.ClassName), text);
        Assert.Contains("Exported", text);

        // 2. All Arabic teachers → ZIP with a PDF each under Teacher Timetables/Arabic/.
        var all = await GetAsync(client, $"/timetables/download?category=teacher&departmentId={Arabic}");
        Assert.Equal("application/zip", all.Type);
        Assert.EndsWith(".zip", all.FileName);
        var entries = Entries(all.Bytes);
        Assert.All(entries, e => Assert.StartsWith("Teacher Timetables/Arabic/", e));
        Assert.Contains(entries, e => e.EndsWith(Web.Services.Pdf.PdfFileName.From(["Teacher Timetable", s.NameA])));
        Assert.Contains(entries, e => e.EndsWith(Web.Services.Pdf.PdfFileName.From(["Teacher Timetable", s.NameB])));

        // 3. Arabic subject across all classes → the subject PDF lists our class with both teachers.
        var subject = await GetAsync(client, $"/timetables/download?category=subject&departmentId={Arabic}&subject=Arabic");
        Assert.Equal("application/pdf", subject.Type);
        var subjectText = PdfText(subject.Bytes);
        foreach (var v in new[] { "Subject Timetable", "Subject: Arabic", s.ClassName, s.NameA, s.NameB }) Assert.Contains(Squash(v), subjectText);

        // 4. All Arabic schedules: department + subject + teacher timetables in one ZIP.
        var pack = Entries((await GetAsync(client, $"/timetables/department?departmentId={Arabic}")).Bytes);
        Assert.Contains("Department Timetables/Department_Timetable_Arabic.pdf", pack);
        Assert.Contains(pack, e => e.StartsWith("Subject Timetables/") && e.Contains("Arabic"));
        Assert.Contains(pack, e => e == "Teacher Timetables/" + Web.Services.Pdf.PdfFileName.From(["Teacher Timetable", s.NameA]));
        Assert.DoesNotContain(pack, e => e.StartsWith("Class Timetables/"));

        // The department PDF has a page per school day with the Arabic teachers.
        var dept = await GetAsync(client, $"/timetables/download?category=department&departmentId={Arabic}");
        var deptText = PdfText(dept.Bytes);
        using (var doc = PdfDocument.Open(dept.Bytes)) Assert.True(doc.NumberOfPages >= 5);
        Assert.Contains(Squash(s.NameA), deptText);

        // Nothing in the timetable changed.
        await using (var db = fx.NewContext()) Assert.Equal(before, await db.TimetableAssignments.CountAsync());
    }

    [Fact]
    public async Task Class_and_department_categories_download_all_and_the_whole_school_includes_every_type()
    {
        var s = await ArabicLessonsAsync();
        var client = fx.Factory.CreateClient();
        // The whole-school ZIP holds one PDF per class, teacher and subject of the shared test database, which the rest of the
        // suite grows to hundreds of each (far more than the school's); late in a full run it took 91–129 s, around HttpClient's
        // 100 s default. This test checks the contents, not the speed.
        client.Timeout = TimeSpan.FromMinutes(5);

        // One class.
        var cls = await GetAsync(client, $"/timetables/download?category=class&classId={s.ClassId}");
        Assert.Equal("application/pdf", cls.Type);
        Assert.Contains(Squash($"Class: {s.ClassName}"), PdfText(cls.Bytes));

        // All classes: one PDF per listed class.
        var classCount = Regex.Matches(await client.GetStringAsync("/timetables?category=class"), "data-tt-item").Count;
        var classes = Entries((await GetAsync(client, "/timetables/download-all?category=class")).Bytes);
        Assert.Equal(classCount, classes.Count);
        Assert.All(classes, e => Assert.StartsWith("Class Timetables/", e));
        Assert.Contains("Class Timetables/" + Web.Services.Pdf.PdfFileName.From(["Class Timetable", s.ClassName]), classes);

        // All departments.
        var depts = Entries((await GetAsync(client, "/timetables/download-all?category=department")).Bytes);
        Assert.Contains("Department Timetables/Department_Timetable_Arabic.pdf", depts);

        // Entire school: every registered timetable type is in the ZIP, P.E. included.
        var school = Entries((await GetAsync(client, "/timetables/download-all?category=all")).Bytes);
        foreach (var folder in new[] { "Class Timetables/", "Teacher Timetables/", "Subject Timetables/", "Department Timetables/", "School Timetable/", "PE Timetable/", "Duty Rotas/", "Bell Schedule/" })
            Assert.Contains(school, e => e.StartsWith(folder));
        Assert.Equal(school.Count, school.Distinct().Count()); // separate, uniquely named PDFs
    }

    [Fact]
    public async Task Day_filter_and_week_range_shape_the_downloads()
    {
        var s = await ArabicLessonsAsync();
        var client = fx.Factory.CreateClient();
        var week = SchoolWeek.Current;

        // Only Sunday: the class PDF shows Sunday and not Monday.
        var sunday = PdfText((await GetAsync(client, $"/timetables/download?category=class&classId={s.ClassId}&day=sunday")).Bytes);
        Assert.Contains("Sunday", sunday);
        Assert.DoesNotContain("Monday", sunday);

        // Two weeks → one PDF per week in a ZIP.
        var from = SchoolWeek.Iso(week);
        var to = SchoolWeek.Iso(week.AddDays(8));
        var two = await GetAsync(client, $"/timetables/download?category=class&classId={s.ClassId}&from={from}&to={to}");
        Assert.Equal("application/zip", two.Type);
        Assert.Equal(2, Entries(two.Bytes).Count);

        // School-wide timetable: one page per day.
        var schoolPdf = await GetAsync(client, "/timetables/download?category=school");
        using var doc = PdfDocument.Open(schoolPdf.Bytes);
        Assert.True(doc.NumberOfPages >= 5);

        // Nothing selected → a THRYD warning, no file.
        var none = await fx.Factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false })
            .GetAsync("/timetables/download?category=teacher&ids=999999999");
        Assert.Equal(HttpStatusCode.Redirect, none.StatusCode);
    }
}
