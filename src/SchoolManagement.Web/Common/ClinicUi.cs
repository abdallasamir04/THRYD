using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace SchoolManagement.Web.Common;

/// <summary>
/// Shared Health &amp; Clinic dashboard components (layout system of 16 Dec 2026). One figure component (<see cref="Kpi"/>) used by
/// every clinic dashboard, and a balanced-grid helper (<see cref="Widths"/>) that lays a list of cards out in full rows (no card left
/// alone on a row): see health-clinic.css "layout system".
/// </summary>
public static class ClinicUi
{
    /// <summary>
    /// One figure: the label (always two lines high, so values line up across a row) above the value. A link only for those allowed to
    /// open the page behind it (<paramref name="href"/> null otherwise). <paramref name="of"/> shows "value / of" (e.g. doses recorded
    /// of doses due). Tone: "" (neutral), "warn" or "bad"; a neutral zero is muted.
    /// </summary>
    public static IHtmlContent Kpi(string label, int value, string? href, string tone = "", int? of = null)
    {
        var e = HtmlEncoder.Default;
        var cls = "hc-kpi" + (tone.Length > 0 ? $" hc-kpi--{tone}" : "") + (value == 0 && tone.Length == 0 && of is null ? " hc-kpi--zero" : "");
        var number = of is { } total ? $"{value}<small> / {total}</small>" : value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var inner = $"<span class=\"hc-kpi__label\">{e.Encode(label)}</span><span class=\"hc-kpi__value\">{number}</span>";
        return new HtmlString(href is null ? $"<div class=\"{cls}\">{inner}</div>" : $"<a class=\"{cls}\" href=\"{e.Encode(href)}\">{inner}</a>");
    }

    /// <summary>
    /// The width class of each of <paramref name="count"/> cards in a balanced 12-column grid (.hc-balanced): at most
    /// <paramref name="perRow"/> cards a row, rows as even as possible and always full (4 → 2 + 2, 5 → 3 + 2, 7 → 3 + 2 + 2).
    /// </summary>
    public static IReadOnlyList<string> Widths(int count, int perRow = 3)
    {
        var result = new List<string>(count);
        if (count <= 0) return result;
        var rows = (count + perRow - 1) / perRow;
        var size = count / rows;
        var extra = count % rows;
        for (var r = 0; r < rows; r++)
        {
            var inRow = size + (r < extra ? 1 : 0);
            for (var i = 0; i < inRow; i++) result.Add($"hc-w{12 / inRow}");
        }
        return result;
    }
}
