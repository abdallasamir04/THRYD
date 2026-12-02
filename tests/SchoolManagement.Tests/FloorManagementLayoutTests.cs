using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace SchoolManagement.Tests;

/// <summary>
/// Floor Management, Floor → responsibility → assigned staff: every floor is its own section; inside it each responsibility
/// (Stage Coordinator, Floor Supervisor, Matrons, Floating Matron, Floor Social Worker) is its own panel holding only its
/// own staff and its own action. Assign, assign another, edit, replace and end still work through those panels, and no
/// assignment is duplicated.
/// </summary>
[Collection("db")]
public class FloorManagementLayoutTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private static readonly string[] Slugs = ["stagecoordinator", "floorsupervisor", "socialworker", "matron", "floatingmatron"];

    private static async Task<HttpResponseMessage> Post(HttpClient client, string formUrl, string action, IEnumerable<(string, string)> fields)
    {
        var page = await client.GetStringAsync(formUrl);
        var all = fields.Append(("__RequestVerificationToken", Token.Match(page).Groups[1].Value)).Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2));
        var response = await client.PostAsync(action, new FormUrlEncodedContent(all));
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect or HttpStatusCode.Found, $"{action}: {response.StatusCode}");
        return response;
    }

    /// <summary>The floor's section on the page, cut into its responsibility panels (slug → panel HTML).</summary>
    private static Dictionary<string, string> Panels(string page, int floorId)
    {
        var start = page.IndexOf($"id=\"floor-{floorId}\"", StringComparison.Ordinal);
        if (start < 0) start = page.IndexOf("<div class=\"fm-resps\">", StringComparison.Ordinal); // the floor's own page
        Assert.True(start >= 0, "floor section not found");
        var end = page.IndexOf("<section class=\"card fm-section", start, StringComparison.Ordinal);
        var section = end < 0 ? page[start..] : page[start..end];
        var parts = Regex.Split(section, "<section class=\"fm-resp fm-resp--").Skip(1).ToList();
        Assert.Equal(5, parts.Count);
        return parts.ToDictionary(p => p[..p.IndexOf('"')], p => p);
    }

    [Fact]
    public async Task Each_floor_shows_its_responsibilities_with_only_their_own_staff_and_actions()
    {
        var client = fx.Factory.CreateClient();
        var u = DbFixture.Unique();
        var (sc, fs, fs2, m1, m2, fl, otherSc) = (await fx.NewTeacherAsync(), await fx.NewTeacherAsync(), await fx.NewTeacherAsync(),
            await fx.NewTeacherAsync(), await fx.NewTeacherAsync(), await fx.NewTeacherAsync(), await fx.NewTeacherAsync());
        var (c1, c2) = (await fx.NewClassAsync(), await fx.NewClassAsync());

        // Two floors, each with its own Stage Coordinator (added with the floor, as the Add Floor form does).
        async Task<int> NewFloor(string name, int coordinator)
        {
            await Post(client, "/floor-management/floors/new", "/floor-management/floors/save",
                [("Name", name), ("GradeRange", "G1A - G2B"), ("SortOrder", "90"), ("IsActive", "true"), ("StageCoordinatorId", coordinator.ToString())]);
            await using var db = fx.NewContext();
            return await db.Floors.Where(f => f.Name == name).Select(f => f.Id).SingleAsync();
        }
        var floor = await NewFloor($"Floor {u}", sc.Id);
        var other = await NewFloor($"Other {u}", otherSc.Id);
        string Assign(string role) => $"/floor-management/floors/{floor}/assign?role={role}";
        await Post(client, Assign("FloorSupervisor"), $"/floor-management/floors/{floor}/assign", [("Role", "FloorSupervisor"), ("StaffMemberId", fs.Id.ToString()), ("Coverage", "G1A - G2B")]);
        await Post(client, Assign("Matron"), $"/floor-management/floors/{floor}/assign", [("Role", "Matron"), ("StaffMemberId", m1.Id.ToString()), ("ClassIds", c1.ToString())]);
        await Post(client, Assign("FloatingMatron"), $"/floor-management/floors/{floor}/assign", [("Role", "FloatingMatron"), ("StaffMemberId", fl.Id.ToString()), ("Coverage", "G1A - G2B")]);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync("/floor-management"));
        var panels = Panels(page, floor);
        Assert.Equal(Slugs.Order(), panels.Keys.Order());

        // Every person sits in their own responsibility's panel only, never in another panel or on the other floor.
        var expected = new Dictionary<string, string[]>
        {
            ["stagecoordinator"] = [sc.Name], ["floorsupervisor"] = [fs.Name], ["matron"] = [m1.Name], ["floatingmatron"] = [fl.Name], ["socialworker"] = [],
        };
        string[] everyone = [sc.Name, fs.Name, m1.Name, fl.Name, otherSc.Name];
        foreach (var (slug, names) in expected)
            foreach (var n in everyone)
                if (names.Contains(n)) Assert.Contains($">{n}</a>", panels[slug]);
                else Assert.DoesNotContain($">{n}</a>", panels[slug]);
        Assert.Contains($">{otherSc.Name}</a>", Panels(page, other)["stagecoordinator"]);

        // Each panel: its level, whom it reports to, and its own action.
        Assert.Contains("Level 1 · Leadership", panels["stagecoordinator"]);
        Assert.Contains($"Reports to the <strong>Stage Coordinator</strong>", panels["floorsupervisor"]);
        Assert.Contains($" · {fs.Name}", panels["matron"]);
        Assert.Contains("Escalation route:", panels["floatingmatron"]);
        Assert.DoesNotContain("Escalation route:", panels["matron"]);
        Assert.Contains($"href=\"{Assign("Matron")}\"", panels["matron"]);
        Assert.Contains("Assign another Matron", panels["matron"]);
        Assert.Contains("Replace Stage Coordinator", panels["stagecoordinator"]);
        Assert.Contains("Vacant", panels["socialworker"]);
        Assert.Contains("Assign Floor Social Worker", panels["socialworker"]);
        Assert.Contains("Vacant: Floor Social Worker", page[page.IndexOf($"id=\"floor-{floor}\"", StringComparison.Ordinal)..]);

        // Assign another Matron (the panel's link opens the form with Matron chosen), then edit the first Matron's classes.
        Assert.Contains("<option value=\"Matron\" selected=\"selected\">", await client.GetStringAsync(Assign("Matron")));
        await Post(client, Assign("Matron"), $"/floor-management/floors/{floor}/assign", [("Role", "Matron"), ("StaffMemberId", m2.Id.ToString()), ("ClassIds", c2.ToString())]);
        int m1Assignment;
        string c2Name;
        await using (var db = fx.NewContext())
        {
            m1Assignment = await db.FloorStaffAssignments.Where(a => a.FloorId == floor && a.StaffMemberId == m1.Id && a.IsCurrent).Select(a => a.Id).SingleAsync();
            c2Name = await db.Classes.Where(c => c.Id == c2).Select(c => c.Name).SingleAsync();
        }
        Assert.Contains($"href=\"/floor-management/assignments/{m1Assignment}/edit\"", Panels(WebUtility.HtmlDecode(await client.GetStringAsync("/floor-management")), floor)["matron"]);
        await Post(client, $"/floor-management/assignments/{m1Assignment}/edit", $"/floor-management/assignments/{m1Assignment}/edit",
            [("ClassIds", c1.ToString()), ("ClassIds", c2.ToString())]);

        // Replace the Floor Supervisor: the panel then holds only the new one; the old one is in the floor history.
        await Post(client, Assign("FloorSupervisor"), $"/floor-management/floors/{floor}/assign", [("Role", "FloorSupervisor"), ("StaffMemberId", fs2.Id.ToString())]);

        // A duplicate assignment is refused.
        var dup = await Post(client, Assign("Matron"), $"/floor-management/floors/{floor}/assign", [("Role", "Matron"), ("StaffMemberId", m2.Id.ToString()), ("ClassIds", c2.ToString())]);
        Assert.Contains("already has this role on the floor", WebUtility.HtmlDecode(await dup.Content.ReadAsStringAsync()));

        panels = Panels(WebUtility.HtmlDecode(await client.GetStringAsync("/floor-management")), floor);
        Assert.Contains($">{m1.Name}</a>", panels["matron"]);
        Assert.Contains($">{m2.Name}</a>", panels["matron"]);
        Assert.Contains($">{c2Name}</span>", panels["matron"]);
        Assert.Contains($">{fs2.Name}</a>", panels["floorsupervisor"]);
        Assert.DoesNotContain($">{fs.Name}</a>", panels["floorsupervisor"]);
        Assert.Contains($" · {fs2.Name}", panels["floatingmatron"]);

        // The floor's own page shows the same panels, and its history keeps the replaced Floor Supervisor.
        var floorPage = WebUtility.HtmlDecode(await client.GetStringAsync($"/floor-management/floors/{floor}"));
        Assert.Contains($">{fs2.Name}</a>", Panels(floorPage, floor)["floorsupervisor"]);
        Assert.Contains($"Replaced by {fs2.Name}", floorPage);

        await using (var db = fx.NewContext())
        {
            var current = await db.FloorStaffAssignments.Where(a => a.FloorId == floor && a.IsCurrent).GroupBy(a => new { a.StaffMemberId, a.Role }).Select(g => g.Count()).ToListAsync();
            Assert.All(current, n => Assert.Equal(1, n));
            Assert.Equal(5, current.Count); // SC, FS (new), two Matrons, Floating Matron
        }
    }
}
