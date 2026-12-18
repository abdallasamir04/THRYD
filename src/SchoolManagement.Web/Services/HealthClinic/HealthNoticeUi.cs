using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// The staff-notice icon of a student row (blueprint D8, §7 H). The icon carries nothing but the student id and the place:
/// the notice text is fetched on demand (logged) by health-notices.js. When the batch does not include the student nothing
/// is rendered, so pages look exactly as before for viewers without reach, without an approved notice or without consent.
/// </summary>
public static class HealthNoticeUi
{
    public const string ButtonLabel = "Show health notice";

    public static IHtmlContent Icon(HealthNoticeBatch batch, int studentId, string studentName)
    {
        if (!batch.Has(studentId)) return HtmlString.Empty;
        var name = HtmlEncoder.Default.Encode(studentName);
        return new HtmlString(
            $"<button type=\"button\" class=\"hn-icon\" data-hn-student=\"{studentId}\" data-hn-location=\"{(int)batch.Location}\" " +
            $"aria-label=\"{ButtonLabel}: {name}\" title=\"{ButtonLabel}\" aria-haspopup=\"dialog\">" +
            "<svg class=\"icon icon--sm\" aria-hidden=\"true\" focusable=\"false\"><use href=\"#i-alert-triangle\"></use></svg></button>");
    }
}
