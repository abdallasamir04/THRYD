using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using SchoolManagement.Web.Services;
using static SchoolManagement.Web.Services.DisciplinePolicy;

namespace SchoolManagement.Tests;

/// <summary>
/// Discipline Policy (/discipline-policy): the English text of the Ministry's discipline regulation (Decree No. 150 of 2024,
/// Articles 12–16 and 19–21, from the nine photographed pages the school provided). Every provision is present with the
/// decree's own number; the page shows the supplied Ministry logo alone (no Ministry text beside it), five full-width
/// sections with their content underneath, the penalty table, every provision, and never a source label, the regulation
/// metadata block, a section navigator or the footer. Test database only; nothing is written.
/// </summary>
[Collection("db")]
public class DisciplinePolicyPageTests(DbFixture fx)
{
    private static string Enc(string s) => System.Text.Encodings.Web.HtmlEncoder.Default.Encode(s);   // as Razor writes text
    private static string Sidebar(string html) => html[..html.IndexOf("</aside>", StringComparison.Ordinal)];
    private static Article A(string id) => AllArticles.Single(a => a.Id == id);
    private static IEnumerable<string?> Codes(string id) => A(id).Items.Select(i => i.Code);

    [Fact]
    public void Every_provision_of_the_source_pages_is_present_with_its_own_number()
    {
        // Article 12: the four degrees, numbered as in the regulation's tables.
        Assert.Equal(Enumerable.Range(1, 11).Select(i => $"1.{i}"), Codes("first-degree"));
        Assert.Equal(Enumerable.Range(1, 8).Select(i => $"2.{i}"), Codes("second-degree"));
        Assert.Equal(Enumerable.Range(1, 15).Select(i => $"3.{i}"), Codes("third-degree"));
        Assert.Empty(A("fourth-degree").Items);
        Assert.Equal("Acts that constitute criminal offences punishable by law.", A("fourth-degree").Intro);
        Assert.Equal([1, 2, 3, 4], Degrees.Select(d => d.Level!.Value));

        // Articles 13, 15, 16, 19, 20: numbered 1…n as printed.
        foreach (var (id, count) in new[] { ("graduated-penalties", 13), ("penalty-scope", 6), ("parent-duties", 4), ("measure-principles", 18), ("school-values", 12) })
            Assert.Equal(Enumerable.Range(1, count).Select(i => i.ToString()), Codes(id));

        // Article 14 (three paragraphs) and Article 21's unnumbered lists (the principal's 21 duties under four headings).
        foreach (var (id, count) in new[] { ("penalty-procedures", 3), ("principal", 21), ("specialist", 10), ("teachers", 11) })
        {
            Assert.Equal(count, A(id).Items.Count());
            Assert.All(A(id).Items, i => Assert.Null(i.Code));
        }
        Assert.Equal([7, 5, 5, 4], A("principal").Groups.Select(g => g.Items.Count));

        // The penalty table's authority columns are exactly Article 15's limits: 1–5, 1–8, 1–13.
        Assert.Single(A("graduated-penalties").Groups);
        Assert.Equal([5, 8, 13], PenaltyAuthorities.Select(a => a.UpTo));
        var scope = string.Join(" ", A("penalty-scope").Items.Select(i => i.Text + " " + string.Join(" ", i.Sub ?? [])));
        foreach (var s in new[] { "Penalties 1 to 5", "Penalties 1 to 8", "Penalties 1 to 13", "(12) or (13)", "Legal Affairs Department", "end of the academic year" })
            Assert.Contains(s, scope);
        Assert.Equal(3, A("penalty-scope").Items.Count(i => i.Sub?.Contains("On repetition, the higher penalty applies.") == true));
        Assert.Equal(["Temporary suspension from school for one week.", "Temporary suspension from school for two weeks."],
            A("graduated-penalties").Items.Where(i => i.Code is "8" or "9").Select(i => i.Text));

        var all = AllArticles.ToList();
        Assert.Equal(all.Count, all.Select(a => a.Id).Distinct().Count());
        Assert.Equal(132, all.Sum(a => a.Items.Count()));                       // listed provisions (plus the fourth-degree statement)
        Assert.All(all.SelectMany(a => a.Items), i => Assert.False(string.IsNullOrWhiteSpace(i.Text)));

        // Verification mapping (never shown): each of the nine photographs is accounted for.
        Assert.Equal(9, AllSources.Count);
        Assert.Equal(AllSources.OrderBy(s => s.File), all.SelectMany(a => a.Sources).Distinct().OrderBy(s => s.File));
    }

    [Fact]
    public async Task The_page_shows_the_logo_alone_full_width_sections_and_every_provision_but_no_source_labels_or_footer()
    {
        var client = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/discipline-policy");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var body = html[html.IndexOf("</aside>", StringComparison.Ordinal)..];

        Assert.Contains("<h1 class=\"dpz-hero__title\">Discipline Policy</h1>", body);
        Assert.Contains("School Rules, Regulations &amp; Disciplinary Decisions", body);
        Assert.Contains(Enc(RegulationTitle), body);

        // The logo alone in its seal: the supplied PNG and nothing else, no Ministry name shown as text.
        var seal = Regex.Match(body, "<div class=\"dpz-seal\">(.*?)</div>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("src=\"/img/moe-logo.png?v=", seal);
        Assert.Empty(Regex.Replace(seal, "<img[^>]*>", "").Trim());
        var visible = Regex.Replace(body, "<[^>]+>", " ");
        Assert.DoesNotContain("Arab Republic of Egypt", visible);
        Assert.DoesNotContain("Ministry of Education and Technical Education", visible);

        // The metadata block, the section navigator and the footer are gone.
        foreach (var gone in new[] { "Ministerial Decree No. 150", "4 September 2024", "Included here", "Issued by", "data-dp-link", "class=\"footer\"" })
            Assert.DoesNotContain(gone, body);

        // Every section has its horizontal header, then its content; every article and provision is on the page.
        foreach (var s in Sections)
        {
            var at = body.IndexOf($"<section class=\"dpz-section\" id=\"{s.Id}\"", StringComparison.Ordinal);
            Assert.True(at > 0, s.Id);
            Assert.True(body.IndexOf("class=\"dpz-band\"", at, StringComparison.Ordinal) < body.IndexOf("class=\"dpz-body\"", at, StringComparison.Ordinal));
            Assert.Contains(Enc(s.Title), body);
            foreach (var a in s.Content)
            {
                Assert.Contains($"id=\"{a.Id}\"", body);
                Assert.Contains(Enc(a.Title), body);
                if (a.Intro is not null) Assert.Contains(Enc(a.Intro), body);
                foreach (var i in a.Items)
                {
                    Assert.Contains(Enc(i.Text), body);
                    if (i.Lead is not null) Assert.Contains(Enc(i.Lead), body);
                    foreach (var sub in i.Sub ?? []) Assert.Contains(Enc(sub), Regex.Replace(body, "<[^>]+>", ""));   // conditions open in bold
                }
            }
        }

        // No source labels, file names or page references anywhere on the page.
        Assert.DoesNotContain("Source:", html);
        Assert.DoesNotContain("WhatsApp", html);
        Assert.DoesNotContain(".jpeg", html);
        Assert.DoesNotMatch(new Regex(@"\(page \d+\)"), html);

        // Penalty table: 13 rows; the teacher may impose 5, the principal 8, the committee all 13.
        Assert.Equal(5 + 8 + 13, Regex.Matches(body, "class=\"dpz-penalties__mark\" data-label").Count);

        // Other pages keep the footer.
        Assert.Contains("class=\"footer\"", await client.GetStringAsync("/"));

        // No sidebar entry of its own: it opens from Students → Behavioural / Discipline → Discipline, so Students is active on it.
        Assert.DoesNotContain("href=\"/discipline-policy\"", Sidebar(html));
        Assert.DoesNotContain(">Discipline Policy<", Sidebar(html));
        Assert.Contains("href=\"/students/hub\" aria-current=\"page\"", Sidebar(html));
        Assert.DoesNotContain("href=\"/discipline-policy\"", Sidebar(await client.GetStringAsync("/")));
    }
}
