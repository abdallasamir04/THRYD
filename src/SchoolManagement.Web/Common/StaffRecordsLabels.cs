using System.Globalization;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.StaffRecords;

namespace SchoolManagement.Web.Common;

/// <summary>The English labels and tones of the Super Admin Staff Records pages.</summary>
public static class StaffRecordsLabels
{
    public static readonly QualificationStatus[] Statuses = [QualificationStatus.Verified, QualificationStatus.Unverified, QualificationStatus.NeedsReview, QualificationStatus.Incomplete];

    public static string Status(QualificationStatus? s) => s is { } v ? StaffRecordsReconciler.StatusLabel(v) : "Not Available";

    /// <summary>The filter key of a qualification cell (also used by the table's status filter).</summary>
    public static string StatusKey(QualificationCell q) => q.IsMissing ? "missing" : q.Status switch
    {
        QualificationStatus.Verified => "verified",
        QualificationStatus.Unverified => "unverified",
        QualificationStatus.NeedsReview => "review",
        QualificationStatus.Incomplete => "incomplete",
        _ => "missing",
    };

    public static string Tone(QualificationStatus? s) => s switch
    {
        QualificationStatus.Verified => "success",
        QualificationStatus.Unverified => "neutral",
        QualificationStatus.NeedsReview => "warning",
        QualificationStatus.Incomplete => "info",
        _ => "muted",
    };

    public static string StatusHint(QualificationStatus? s) => s switch
    {
        QualificationStatus.Verified => "Checked by the Super Admin against a document.",
        QualificationStatus.Unverified => "Recorded from the source workbooks; not yet checked against a certificate.",
        QualificationStatus.NeedsReview => "The sources disagree or the wording is unclear: a decision is needed.",
        QualificationStatus.Incomplete => "The sources leave out the degree level or the field of study.",
        _ => "No qualification in THRYD or in the source workbooks.",
    };

    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    public static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A source value as a person reads it: "Excel date 2026-01-08" → "8 Jan 2026 (Excel date)"; text stays as written.</summary>
    public static string Value(StaffSourceValue v) => v.Value.StartsWith("Excel date ", StringComparison.Ordinal)
        && DateOnly.TryParseExact(v.Value["Excel date ".Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
        ? $"{Day(d)} (Excel date)" : v.Value;

    public static string SourceStatus(StaffSourceStatus s) => StaffSourceLabels.Status(s);

    /// <summary>Stored notes and match evidence with the workbook file names replaced by plain descriptions (no file names in the UI).</summary>
    public static string? Readable(string? text) => text is null ? null : text
        .Replace(StaffSourceImporter.StaffListFile, "the Staff List", StringComparison.Ordinal)
        .Replace(StaffSourceImporter.HiringReportFile, "the hiring report", StringComparison.Ordinal)
        .Replace(StaffSourceImporter.OlderReportFile, "the older hiring report", StringComparison.Ordinal)
        .Replace("Older copy of the hiring report", "Older hiring report", StringComparison.Ordinal);
}
