using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace SchoolManagement.Web.Services.SchoolPolicies;

/// <summary>
/// Shows policy text as readable HTML without ever trusting it: the text is stored exactly as typed and every character is
/// HTML-encoded here, so markup typed into a policy shows as text and never runs. Only these plain-text conventions are read:
/// a line starting "# " is a heading, "## " a sub-heading, "- " or "* " a bullet, "1. " a numbered item; a blank line starts a
/// new paragraph; other line breaks are kept.
/// </summary>
public static class PolicyText
{
    public const string Guide = "Headings: start a line with # (or ## for a smaller one). Bullets: start lines with - . Numbered items: 1. 2. 3. A blank line starts a new paragraph.";

    public static IHtmlContent Render(string? text)
    {
        var html = new StringBuilder();
        var paragraph = new List<string>();
        string? list = null; // "ul" or "ol"

        void Flush()
        {
            if (paragraph.Count > 0)
            {
                html.Append("<p>").Append(string.Join("<br />", paragraph.Select(Encode))).Append("</p>");
                paragraph.Clear();
            }
        }
        void CloseList()
        {
            if (list is null) return;
            html.Append("</").Append(list).Append('>');
            list = null;
        }
        void Item(string kind, string value)
        {
            Flush();
            if (list != kind) { CloseList(); html.Append('<').Append(kind).Append('>'); list = kind; }
            html.Append("<li>").Append(Encode(value)).Append("</li>");
        }

        foreach (var raw in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = raw.TrimEnd();
            var t = line.TrimStart();
            if (t.Length == 0) { Flush(); CloseList(); continue; }
            if (t.StartsWith("## ", StringComparison.Ordinal)) { Flush(); CloseList(); html.Append("<h4>").Append(Encode(t[3..].Trim())).Append("</h4>"); continue; }
            if (t.StartsWith("# ", StringComparison.Ordinal)) { Flush(); CloseList(); html.Append("<h3>").Append(Encode(t[2..].Trim())).Append("</h3>"); continue; }
            if (t.StartsWith("- ", StringComparison.Ordinal) || t.StartsWith("* ", StringComparison.Ordinal)) { Item("ul", t[2..].Trim()); continue; }
            if (NumberedItem(t) is { } numbered) { Item("ol", numbered); continue; }
            CloseList();
            paragraph.Add(t);
        }
        Flush();
        CloseList();
        return new HtmlString(html.ToString());
    }

    /// <summary>"1. text" or "12) text" → "text"; otherwise null.</summary>
    private static string? NumberedItem(string line)
    {
        var i = 0;
        while (i < line.Length && i < 3 && char.IsAsciiDigit(line[i])) i++;
        if (i == 0 || i + 1 >= line.Length || (line[i] != '.' && line[i] != ')') || line[i + 1] != ' ') return null;
        return line[(i + 2)..].Trim();
    }

    private static string Encode(string s) => HtmlEncoder.Default.Encode(s);
}
