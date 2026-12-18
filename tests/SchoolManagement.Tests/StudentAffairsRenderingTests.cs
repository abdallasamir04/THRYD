using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace SchoolManagement.Tests;

/// <summary>
/// Student Affairs views render their Razor: an "@" directly after a letter or digit (e.g. <c>View all@Ui.Icon(...)</c>) is
/// read by Razor as part of an e-mail address and printed as text, so the page showed "View all@Ui.Icon(...)" instead of the
/// label and its arrow icon. Write a space before the expression ("View all @Ui.Icon(...)"), or wrap it: @(…).
/// </summary>
[Collection("db")]
public sealed class StudentAffairsRenderingTests(DbFixture fx)
{
    private static string ViewsFolder([CallerFilePath] string sourceFile = "")
    {
        var dir = Path.GetDirectoryName(sourceFile);
        while (dir is not null && !File.Exists(Path.Combine(dir, "SchoolManagement.sln"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(dir, "src", "SchoolManagement.Web", "Views", "StudentAffairs");
    }

    [Fact]
    public void No_student_affairs_view_puts_a_razor_expression_directly_after_a_letter()
    {
        var offenders = Directory.EnumerateFiles(ViewsFolder(), "*.cshtml")
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (File: Path.GetFileName(f), Line: i + 1, Text: line)))
            // A word of markup text directly followed by "@name" (but not "@a.Name@if", where the first part is code).
            .Where(l => Regex.IsMatch(l.Text, @"(?<![\w.@])[A-Za-z0-9]\w*@[A-Za-z_]"))
            .Select(l => $"{l.File}:{l.Line}")
            .ToList();
        Assert.True(offenders.Count == 0, "Razor would print these as text: " + string.Join(", ", offenders));
    }

    [Theory]
    [InlineData("/student-affairs", "View all")]
    [InlineData("/student-affairs", "Open the board")]
    [InlineData("/student-affairs/documents", null)]
    public async Task Action_links_show_their_label_and_arrow_icon_not_razor_text(string url, string? label)
    {
        var html = await fx.Factory.CreateClient().GetStringAsync(url);
        Assert.DoesNotContain("@Ui.", html);
        Assert.DoesNotContain("@SaUi.", html);
        if (label is not null)
            Assert.Matches(new Regex(Regex.Escape(label) + @"\s*<svg[^>]*>\s*<use href=""#i-arrow-right"""), html);
    }
}
