using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Controllers;
using SchoolManagement.Web.Services;
using static SchoolManagement.Tests.TaskImportExportTests;

namespace SchoolManagement.Tests;

/// <summary>
/// Grade 11 and Grade 12: real grades of High School from the start (a <c>SchoolGrades</c> row each), locked until the
/// school activates each one on its own page, then open to Add class like any grade. Activation is stored, server-side,
/// permission-checked, repeat-safe and creates no class; a locked grade takes no class from any entry point and counts in
/// no dashboard figure. Every test that activates a grade locks it again and removes its own classes (shared test DB).
/// </summary>
[Collection("db")]
public sealed partial class GradeActivationTests(DbFixture fx)
{
    private static readonly string[] Codes = ["PREK", "KG1", "KG2", "G1", "G2", "G3", "G4", "G5", "G6", "G7", "G8", "G9", "G10", "G11", "G12"];

    private static string Token(string html) => TokenPattern().Match(html).Groups[1].Value;

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string url, string token, Dictionary<string, string>? fields = null, bool ajax = false)
    {
        fields ??= [];
        fields["__RequestVerificationToken"] = token;
        var r = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(fields) };
        if (ajax) r.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(r);
    }

    private async Task<Web.Entities.SchoolGrade> GradeRowAsync(string code)
    {
        await using var db = fx.NewContext();
        return await db.SchoolGrades.AsNoTracking().SingleAsync(g => g.Code == code);
    }

    private async Task<List<(int Id, string Name, int Capacity, bool IsActive, int Students)>> ClassesAsync()
    {
        await using var db = fx.NewContext();
        return (await db.Classes.AsNoTracking().OrderBy(c => c.Id)
                .Select(c => new { c.Id, c.Name, c.Capacity, c.IsActive, Students = c.Students.Count }).ToListAsync())
            .Select(c => (c.Id, c.Name, c.Capacity, c.IsActive, c.Students)).ToList();
    }

    private async Task RestoreAsync(params string[] codes)
    {
        await using var db = fx.NewContext();
        foreach (var code in codes)
        {
            var prefix = code;   // "G11" → G11A, G11B… (never a G1 class: G1 has no letter-free prefix match below)
            var names = (await db.Classes.AsNoTracking().Select(c => c.Name).ToListAsync())
                .Where(n => ClassStages.GradeOf(n) is { } g && g.Key == prefix).ToList();
            await db.Classes.Where(c => names.Contains(c.Name)).ExecuteDeleteAsync();
            await fx.SetGradeAsync(code, false);
        }
    }

    // ---------- the structure ----------

    [Fact]
    public async Task Every_grade_of_the_structure_has_one_row_with_only_Grade_11_and_Grade_12_locked()
    {
        await using var db = fx.NewContext();
        var rows = await db.SchoolGrades.AsNoTracking().OrderBy(g => g.Id).ToListAsync();
        Assert.Equal(Codes, rows.Select(r => r.Code));
        Assert.Equal(Codes, ClassStages.Grades.Select(g => g.Grade.Key));
        Assert.All(rows.Where(r => r.Code is not ("G11" or "G12")), r => Assert.True(r.IsActive, r.Code));
        Assert.All(rows.Where(r => r.Code is "G11" or "G12"), r =>
        {
            Assert.False(r.IsActive);
            Assert.Null(r.ActivatedAt);
            Assert.Null(r.ActivatedBy);
            Assert.Null(r.ActivatedByStaffId);
        });
        // No row is an activation by the school: the seed is the structure, not a decision.
        Assert.All(rows, r => Assert.Null(r.ActivatedAt));
        // Nothing was created for them: no G11 / G12 class, and Grade 10 still has G10A and G10B (as seeded).
        var names = await db.Classes.AsNoTracking().Select(c => c.Name).ToListAsync();
        Assert.DoesNotContain(names, n => ClassStages.GradeOf(n) is { Code: "G", Number: >= 11 });
        Assert.Contains("G10A", names);
        Assert.Contains("G10B", names);
    }

    [Fact]
    public void High_School_is_Grades_10_to_12_and_grade_keys_resolve_in_any_case()
    {
        var (stage, group) = ClassStages.FindGroup("high")!.Value;
        Assert.Equal((10, 12), (group.MinGrade, group.MaxGrade));
        Assert.Equal("Grades 10–12", group.Grades);
        Assert.Equal([10, 11, 12], ClassStages.ShownGrades(group, ["G10A", "G10B"]));
        Assert.Equal("Grade 11", ClassStages.FindGrade("g11")!.Value.Grade.Title);
        Assert.Equal("G12", ClassStages.FindGrade("G12")!.Value.Grade.Key);
        Assert.Equal(stage, ClassStages.FindGrade("g11")!.Value.Stage);
        Assert.Equal("prek", ClassStages.FindGrade("PreK")!.Value.Grade.Slug);
        foreach (var bad in new[] { null, "", "g13", "g0", "kg3", "11", "grade-11", "g11a" })
            Assert.Null(ClassStages.FindGrade(bad));
    }

    // ---------- pages ----------

    [Fact]
    public async Task High_School_shows_Grade_10_with_its_classes_and_Grades_11_and_12_locked_without_figures()
    {
        var html = WebUtility.HtmlDecode(await fx.Factory.CreateClient().GetStringAsync("/classes/stages/high"));
        // Three grade sections, same shell.
        Assert.Equal(3, Regex.Matches(html, "<section class=\"cls-grade stage-block").Count);
        foreach (var id in new[] { "block-g10", "block-g11", "block-g12" }) Assert.Contains($"id=\"{id}\"", html);
        Assert.Equal(2, Regex.Matches(html, "cls-grade--locked").Count);

        var g10 = Section(html, "g10");
        Assert.DoesNotContain("cls-grade--locked", g10);
        Assert.Contains("G10A", g10);
        Assert.Contains("G10B", g10);
        Assert.Contains("/classes/create?group=high&grade=10", g10);
        foreach (var n in new[] { "11", "12" })
        {
            var block = Section(html, "g" + n);
            Assert.Contains("Not activated", block);
            Assert.Contains($"href=\"/classes/grades/g{n}\"", block);
            Assert.Contains("<div class=\"stage-block__actions\">", block);
            // No figures, no meter, no class cards, no Add class.
            Assert.DoesNotContain("cls-grade__stats", block);
            Assert.DoesNotContain("Seats free", block);
            Assert.DoesNotContain("cls-meter", block);
            Assert.DoesNotContain("class-card", block);
            Assert.DoesNotContain("/classes/create", block);
        }
        // The page's own totals are Grade 10's only (the only classes in High School).
        Assert.DoesNotContain("(new grade)", html);
    }

    private static string Section(string html, string grade) =>
        Regex.Match(html, $"<section class=\"cls-grade stage-block[^\"]*\" aria-labelledby=\"block-{grade}\">.*?</section>", RegexOptions.Singleline).Value;

    [Theory]
    [InlineData("g11", "Grade 11")]
    [InlineData("G12", "Grade 12")]
    public async Task A_locked_grade_page_explains_its_state_and_offers_Activate_with_a_confirmation(string slug, string title)
    {
        var response = await fx.Factory.CreateClient().GetAsync($"/classes/grades/{slug}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains($"<h1 class=\"page-title\">{title}</h1>", html);
        Assert.Contains("Not activated", html);
        Assert.Contains($"{title} is not activated", html);
        Assert.Contains("No class is created automatically.", html);
        var key = slug.ToLowerInvariant();
        var form = Regex.Match(html, $"<form class=\"cls-activate__form\" action=\"/classes/grades/{key}/activate\" method=\"post\"[^>]*>", RegexOptions.Singleline).Value;
        Assert.NotEmpty(form);
        Assert.Contains("data-confirm=", form);
        Assert.Contains($"data-confirm-title=\"Activate {title}?\"", form);
        Assert.Contains($"Activate {title}</button>", html);
        // Breadcrumbs back to High School; no classes, no figures, no Add class.
        Assert.Contains("href=\"/classes/stages/high\"", html);
        Assert.DoesNotContain("class-card", html);
        Assert.DoesNotContain("/classes/create", html);
        Assert.DoesNotContain("Seats free", html);
    }

    [Fact]
    public async Task Grade_10_has_its_own_page_with_its_classes_and_unknown_grades_are_not_found()
    {
        var client = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/classes/grades/g10"));
        Assert.Contains("<h1 class=\"page-title\">Grade 10</h1>", html);
        Assert.Contains("badge--success badge--dot\">Active", html);
        Assert.Contains("G10A", html);
        Assert.Contains("G10B", html);
        Assert.DoesNotContain("cls-activate", html);
        Assert.Contains("/classes/create?group=high&grade=10", html);

        foreach (var bad in new[] { "g13", "g0", "kg3", "grade11", "11", "g11a", "high" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/classes/grades/{bad}")).StatusCode);
        var token = Token(await client.GetStringAsync("/classes/grades/g11"));
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(client, "/classes/grades/g13/activate", token)).StatusCode);
        // Without the anti-forgery token nothing happens.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/classes/grades/g11/activate", new FormUrlEncodedContent([]))).StatusCode);
        Assert.False((await GradeRowAsync("G11")).IsActive);
    }

    // ---------- activation ----------

    [Fact]
    public async Task Activating_Grade_11_opens_it_alone_persists_and_creates_no_class_and_a_repeat_changes_nothing()
    {
        var before = await ClassesAsync();
        var client = fx.Factory.CreateClient();
        try
        {
            var token = Token(await client.GetStringAsync("/classes/grades/g11"));
            var response = await PostAsync(client, "/classes/grades/g11/activate", token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.EndsWith("/classes/grades/g11", response.RequestMessage!.RequestUri!.AbsolutePath);   // back on its page
            var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.Contains("badge--success badge--dot\">Active", page);
            Assert.DoesNotContain("cls-activate", page);
            Assert.Contains("/classes/create?group=high&grade=11", page);        // Add class, preselected for Grade 11
            Assert.Contains("Activated ", page);

            var g11 = await GradeRowAsync("G11");
            Assert.True(g11.IsActive);
            Assert.NotNull(g11.ActivatedAt);
            Assert.False(string.IsNullOrWhiteSpace(g11.ActivatedBy));
            Assert.InRange(g11.ActivatedAt!.Value, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
            // Grade 12 is independent; no class was created or changed.
            Assert.False((await GradeRowAsync("G12")).IsActive);
            Assert.Equal(before, await ClassesAsync());

            // A repeat (double click, second tab) changes nothing: same activation time, reported as already active.
            var again = await PostAsync(client, "/classes/grades/g11/activate", token, ajax: true);
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            Assert.Contains("Grade 11 is already active.", await again.Content.ReadAsStringAsync());
            var after = await GradeRowAsync("G11");
            Assert.Equal(g11.ActivatedAt, after.ActivatedAt);
            Assert.Equal(g11.ActivatedBy, after.ActivatedBy);
            Assert.Equal(before, await ClassesAsync());

            // On High School, Grade 11 is now an open grade (no classes yet) and Grade 12 is still locked.
            var high = WebUtility.HtmlDecode(await client.GetStringAsync("/classes/stages/high"));
            Assert.DoesNotContain("cls-grade--locked", Section(high, "g11"));
            Assert.Contains("/classes/create?group=high&grade=11", Section(high, "g11"));
            Assert.Contains("cls-grade--locked", Section(high, "g12"));
        }
        finally { await RestoreAsync("G11"); }
    }

    [Fact]
    public async Task Grades_11_and_12_activate_independently_and_concurrent_requests_activate_once()
    {
        var before = await ClassesAsync();
        try
        {
            var client = fx.Factory.CreateClient();
            var token = Token(await client.GetStringAsync("/classes/grades/g12"));
            // Several simultaneous requests: exactly one activation, the others see it already active.
            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => PostAsync(client, "/classes/grades/g12/activate", token, ajax: true)));
            Assert.All(results, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
            var bodies = await Task.WhenAll(results.Select(r => r.Content.ReadAsStringAsync()));
            Assert.Single(bodies, b => b.Contains("Grade 12 is activated."));
            Assert.Equal(3, bodies.Count(b => b.Contains("Grade 12 is already active.")));
            Assert.True((await GradeRowAsync("G12")).IsActive);
            Assert.False((await GradeRowAsync("G11")).IsActive);

            Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/classes/grades/g11/activate", token)).StatusCode);
            Assert.True((await GradeRowAsync("G11")).IsActive);
            Assert.Equal(before, await ClassesAsync());
            await using var db = fx.NewContext();
            Assert.Equal(15, await db.SchoolGrades.CountAsync());                  // never a duplicate grade row
        }
        finally { await RestoreAsync("G11", "G12"); }
    }

    [Fact]
    public async Task Only_staff_with_the_class_management_permission_can_activate_a_grade()
    {
        var (allowed, _) = await fx.NewTeacherAsync("Registrar");
        var (other, _) = await fx.NewTeacherAsync("Teacher");
        await using var restricted = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StudentRecords:AuthorizedStaffIds:0"] = allowed.ToString(CultureInfo.InvariantCulture),
        })));
        try
        {
            // Not authorized: their grade page has no Activate (a note says who may), and a posted activation is refused
            // in the action itself (403, with or without AJAX), whatever token it carries. Nothing changes.
            var deniedPage = WebUtility.HtmlDecode(await fx.ClientAs(restricted, other).GetStringAsync("/classes/grades/g11"));
            Assert.DoesNotContain("Activate Grade 11</button>", deniedPage);
            Assert.DoesNotContain("cls-activate__form", deniedPage);
            Assert.Contains(ClassesController.GradeDeniedMessage, deniedPage);

            // One cookie jar: a valid token taken as the authorized person, then the request sent as the other one.
            var cookies = new CookieContainer();
            var jar = restricted.CreateDefaultClient(new Uri("http://localhost"), new CookieContainerHandler(cookies));
            void As(int staff) => cookies.Add(new Uri("http://localhost"), new Cookie(HttpCurrentUser.OperatorCookie, staff.ToString(CultureInfo.InvariantCulture)));
            As(allowed);
            var token = Token(await jar.GetStringAsync("/classes/grades/g11"));
            Assert.NotEmpty(token);
            As(other);
            var refused = await PostAsync(jar, "/classes/grades/g11/activate", token);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Contains(ClassesController.GradeDeniedMessage, WebUtility.HtmlDecode(await refused.Content.ReadAsStringAsync()));
            var ajax = await PostAsync(jar, "/classes/grades/g11/activate", token, ajax: true);
            Assert.Equal(HttpStatusCode.Forbidden, ajax.StatusCode);
            Assert.Contains("\"success\":false", await ajax.Content.ReadAsStringAsync());
            Assert.False((await GradeRowAsync("G11")).IsActive);
            Assert.Null((await GradeRowAsync("G11")).ActivatedAt);

            // Authorized for student records: the page offers Activate and it works, recorded against them.
            var ok = fx.ClientAs(restricted, allowed);
            var page = WebUtility.HtmlDecode(await ok.GetStringAsync("/classes/grades/g11"));
            Assert.Contains("Activate Grade 11</button>", page);
            Assert.Equal(HttpStatusCode.OK, (await PostAsync(ok, "/classes/grades/g11/activate", Token(page))).StatusCode);
            var row = await GradeRowAsync("G11");
            Assert.True(row.IsActive);
            Assert.Equal(allowed, row.ActivatedByStaffId);
        }
        finally { await RestoreAsync("G11"); }
    }

    [Fact]
    public void The_refusal_message_names_who_may_activate() =>
        Assert.Equal("Only the Super Admin and staff authorized for student records can activate a grade.", ClassesController.GradeDeniedMessage);

    // ---------- classes ----------

    [Fact]
    public async Task A_locked_grade_takes_no_class_from_any_entry_point()
    {
        var before = await ClassesAsync();
        var client = fx.Factory.CreateClient();
        // Add class (group form): Grade 10 only; a posted 11 or 12 is refused with the grade's message.
        var form = await client.GetStringAsync("/classes/create?group=high");
        var list = Regex.Match(form, "<select[^>]*GradeNumber[\\s\\S]*?</select>").Value;
        Assert.Contains("value=\"10\"", list);
        Assert.DoesNotContain("value=\"11\"", list);
        Assert.DoesNotContain("value=\"12\"", list);
        var token = Token(form);
        foreach (var n in new[] { "11", "12" })
        {
            var r = await PostAsync(client, "/classes/create", token, new() { ["Group"] = "high", ["GradeNumber"] = n, ["Capacity"] = "25", ["IsActive"] = "true" }, ajax: true);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
            Assert.Contains($"Grade {n} is not activated.", WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }
        // All-grades form: no High School 11 / 12 option, and a posted key is refused.
        var all = await client.GetStringAsync("/classes/create");
        Assert.DoesNotContain("value=\"high:11\"", all);
        Assert.DoesNotContain("value=\"high:12\"", all);
        Assert.Contains("value=\"high:10\"", all);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostAsync(client, "/classes/create", Token(all),
            new() { ["GradeKey"] = "high:12", ["Capacity"] = "25", ["IsActive"] = "true" }, ajax: true)).StatusCode);

        // The services: by name, by section and by grade; and a rename of G10B into Grade 11.
        await using var db = fx.NewContext();
        var classes = DbFixture.Classes(db);
        var byName = await classes.CreateAsync("G11A", null, 25, true);
        Assert.False(byName.Succeeded);
        Assert.Equal("Grade 11 is not activated. Open Grade 11 under Classes → High School and activate it before adding classes.", byName.Errors.Single(e => e.Key == "Name").Value);
        Assert.False((await classes.CreateAsync("g12 c", null, 25, true)).Succeeded);
        Assert.False((await classes.CreateInGradeAsync("G", 12, null, 25, true)).Succeeded);
        var g10b = await db.Classes.AsNoTracking().SingleAsync(c => c.Name == "G10B");
        var rename = await classes.UpdateAsync(g10b.Id, "G11B", null, g10b.Capacity, g10b.IsActive);
        Assert.False(rename.Succeeded);
        Assert.Equal(before, await ClassesAsync());
    }

    [Fact]
    public async Task After_activation_Add_class_creates_G11A_then_G11B_under_High_School_and_Grade_10_is_unchanged()
    {
        var before = await ClassesAsync();
        var client = fx.Factory.CreateClient();
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/classes/grades/g11/activate", Token(await client.GetStringAsync("/classes/grades/g11")))).StatusCode);
            var form = await client.GetStringAsync("/classes/create?group=high&grade=11");
            Assert.Contains("next class G11A", WebUtility.HtmlDecode(form));
            var token = Token(form);
            foreach (var expected in new[] { "G11A", "G11B" })
            {
                var r = await PostAsync(client, "/classes/create", token, new() { ["Group"] = "high", ["GradeNumber"] = "11", ["Capacity"] = "28", ["IsActive"] = "true" }, ajax: true);
                Assert.Equal(HttpStatusCode.OK, r.StatusCode);
                await using var db = fx.NewContext();
                var made = await db.Classes.AsNoTracking().SingleAsync(c => c.Name == expected);
                Assert.Equal((28, true), (made.Capacity, made.IsActive));
                Assert.Equal(new ClassGrade("G", 11), ClassStages.GradeOf(made.Name));
                Assert.Equal("high", ClassStages.Locate(made.Name)!.Value.Group.Slug);
            }
            // They show on the grade page and on High School, under Grade 11; Grade 12 is still locked and takes none.
            var gradePage = WebUtility.HtmlDecode(await client.GetStringAsync("/classes/grades/g11"));
            Assert.Contains("G11A", gradePage);
            Assert.Contains("G11B", gradePage);
            var high = WebUtility.HtmlDecode(await client.GetStringAsync("/classes/stages/high"));
            Assert.Contains("G11A", Section(high, "g11"));
            Assert.DoesNotContain("G11A", Section(high, "g10"));
            Assert.Contains("cls-grade--locked", Section(high, "g12"));
            // Every class that existed is exactly as it was (G10A / G10B included), and exactly two were added.
            var after = await ClassesAsync();
            Assert.Equal(before.Count + 2, after.Count);
            Assert.All(before, b => Assert.Contains(b, after));
            // They are real classes everywhere: the Students class filter and the class list.
            Assert.Contains("G11A", await client.GetStringAsync("/classes/all"));
            Assert.Contains("G11A", await client.GetStringAsync("/students"));
            // Class Timetables: a card under High School.
            var timetables = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables?category=class"));
            var highSection = Regex.Match(timetables, "<section class=\"ttc-stage[^\"]*\" aria-labelledby=\"tt-stage-high\".*?</section>", RegexOptions.Singleline).Value;
            Assert.Contains("data-class=\"G11A\"", highSection);
        }
        finally { await RestoreAsync("G11"); }
    }

    [Fact]
    public async Task The_class_import_refuses_rows_of_a_locked_grade_and_takes_them_once_it_is_activated()
    {
        var client = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var csv = Encoding.UTF8.GetBytes("Class,Grade,Capacity\r\nG12A,Grade 12,20\r\n");
        var token = await UploadAndMatchAsync(client, "Classes", "classes.csv", csv);
        var (_, rows) = await PreviewAsync(client, token);
        var row = Assert.Single(rows);
        Assert.Equal("Invalid", row.Status);
        Assert.Contains("Grade 12 is not activated, so its classes cannot be imported yet.", WebUtility.HtmlDecode(row.Text));

        await fx.SetGradeAsync("G12", true);
        try
        {
            var again = await UploadAndMatchAsync(client, "Classes", "classes.csv", csv);
            var (html, ready) = await PreviewAsync(client, again);
            Assert.Equal("Ready", Assert.Single(ready).Status);
            await ConfirmAsync(client, again, html);
            await using var db = fx.NewContext();
            Assert.Equal(20, (await db.Classes.AsNoTracking().SingleAsync(c => c.Name == "G12A")).Capacity);
        }
        finally { await RestoreAsync("G12"); }
    }

    // ---------- dashboard ----------

    private static int Figure(string html, string label) =>
        int.Parse(Regex.Match(html, $"<span class=\"cap-totals__value num\">([\\d,]+)</span><span class=\"cap-totals__label\">{label}</span>").Groups[1].Value.Replace(",", ""), CultureInfo.InvariantCulture);

    private static (int Students, int Capacity, int Available, int Over) Totals(string html) =>
        (Figure(html, "Total students"), Figure(html, "Total capacity"), Figure(html, "Available seats"), Figure(html, "Over capacity"));

    private static int Columns(string html) => int.Parse(Regex.Match(html, "data-cap-chart style=\"--cols:(\\d+)\"").Groups[1].Value, CultureInfo.InvariantCulture);

    [Fact]
    public async Task The_dashboard_shows_locked_grades_at_the_end_of_the_chart_without_counting_them_and_real_values_once_they_have_classes()
    {
        var client = fx.Factory.CreateClient();
        try
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
            var points = Regex.Matches(html, "<li class=\"cap-pt cap-pt--").Count;          // the class columns
            var totals = Totals(html);
            Assert.Equal(points + 2, Columns(html));
            Assert.Equal(2, Regex.Matches(html, "cap-slot--locked").Count);
            Assert.Contains("Grade 11: not activated. It has no classes or students.", html);
            Assert.Contains("href=\"/classes/grades/g12\"", html);
            Assert.Contains("Grade not activated", html);                                   // its legend item
            // Grade 11 and Grade 12 come after the last class column.
            Assert.True(html.LastIndexOf("cap-pt__name\">G10B", StringComparison.Ordinal) < html.IndexOf("cap-slot--locked", StringComparison.Ordinal));
            // The line stops at the last class (it covers the class columns only).
            Assert.Contains("class=\"cap-line\"", html);
            Assert.Matches("focusable=\"false\" style=\"width:[\\d.]+%\"", html);

            // Activated without classes: the same column, empty, not locked; the figures do not move.
            await fx.SetGradeAsync("G11", true);
            html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
            Assert.Equal(totals, Totals(html));
            Assert.Equal(points + 2, Columns(html));
            Assert.Equal(1, Regex.Matches(html, "cap-slot--locked").Count);
            Assert.Equal(1, Regex.Matches(html, "cap-slot--empty").Count);
            Assert.Contains("Grade 11: activated, no classes yet.", html);

            // With a real class, Grade 11 is that class's column, with its real figures.
            await using (var db = fx.NewContext())
                Assert.True((await DbFixture.Classes(db).CreateInGradeAsync("G", 11, null, 30, true)).Succeeded);
            html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
            Assert.Equal(0, Regex.Matches(html, "cap-slot--empty").Count);
            Assert.Equal(points + 1 + 1, Columns(html));                                        // + G11A, + Grade 12's slot
            Assert.Contains("cap-pt__name\">G11A", html);
            Assert.Contains("G11A: 0 of 30 students", html);
            var now = Totals(html);
            Assert.Equal((totals.Students, totals.Capacity + 30, totals.Available + 30, totals.Over), now);
        }
        finally { await RestoreAsync("G11"); }

        // Locked again: the chart is as it was.
        var back = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
        Assert.Equal(2, Regex.Matches(back, "cap-slot--locked").Count);
    }

    [Fact]
    public async Task Dashboard_data_lists_the_school_opened_grades_without_counting_them()
    {
        await using var db = fx.NewContext();
        var data = await new DashboardService(db).GetAsync();
        Assert.Equal(["G11", "G12"], data.Grades.Select(g => g.Grade.Key));
        Assert.All(data.Grades, g => Assert.False(g.IsActive));
        Assert.DoesNotContain(data.Distribution, d => ClassStages.GradeOf(d.Name) is { Code: "G", Number: >= 11 });
        Assert.Equal("/classes/grades/g11", data.Grades[0].Href);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
