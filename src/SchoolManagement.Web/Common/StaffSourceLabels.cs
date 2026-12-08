using System.Globalization;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.StaffRecords;

namespace SchoolManagement.Web.Common;

/// <summary>How source workbook values and profile tabs are labelled on the staff profile pages.</summary>
public static class StaffSourceLabels
{
    /// <summary>The column as the source names it: its header verbatim, or "Column D (no header)" when it has none.</summary>
    public static string Column(StaffSourceValue v) => v.Header is { } h && !string.IsNullOrWhiteSpace(h)
        ? $"{h.Trim()} (column {v.Column})"
        : $"Column {v.Column} (no header)";

    public static string Status(StaffSourceStatus s) => s switch
    {
        StaffSourceStatus.Imported => "Imported",
        StaffSourceStatus.Matches => "Same as THRYD",
        StaffSourceStatus.Conflict => "Conflict",
        StaffSourceStatus.NeedsVerification => "Needs verification",
        StaffSourceStatus.Informational => "Source information",
        StaffSourceStatus.Unmatched => "Unmatched",
        StaffSourceStatus.Duplicate => "Duplicate",
        _ => s.ToString(),
    };

    public static string Tone(StaffSourceStatus s) => s switch
    {
        StaffSourceStatus.Imported => "success",
        StaffSourceStatus.Conflict => "error",
        StaffSourceStatus.NeedsVerification => "warning",
        StaffSourceStatus.Informational => "primary",
        _ => "neutral",
    };

    /// <summary>A value as stored, with the "Excel date" form also read for the eye (both readings when day and month could be swapped).</summary>
    public static string? DateHint(StaffSourceValue v)
    {
        if (v.Field is not (StaffSourceField.DateOfBirth or StaffSourceField.StartDate) && !(v.Field == StaffSourceField.Unlabelled && v.Value.Contains('/'))) return null;
        var readings = StaffRecordsService.DateReadings(v.Value);
        return readings.Count switch
        {
            0 => null,
            1 => "Reads as " + readings[0].ToString("d MMMM yyyy", CultureInfo.InvariantCulture),
            _ => "Could be " + string.Join(" or ", readings.Select(d => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture))),
        };
    }

    public static string Workbook(string workbook, string worksheet) => StaffRecordsService.SourceDescription(workbook, worksheet);

    public static string TabName(StaffTab t) => t switch
    {
        StaffTab.Overview => "Overview",
        StaffTab.Personal => "Personal & Contact",
        StaffTab.Employment => "Employment",
        StaffTab.Qualifications => "Qualifications",
        StaffTab.Organization => "Organization",
        StaffTab.Documents => "Documents",
        StaffTab.Tasks => "Tasks",
        StaffTab.Duties => "Duties & Performance",
        StaffTab.Notes => "HR Notes & History",
        StaffTab.Source => "Source Information",
        _ => t.ToString(),
    };

    public static string TabIcon(StaffTab t) => t switch
    {
        StaffTab.Overview => "grid",
        StaffTab.Personal => "user",
        StaffTab.Employment => "briefcase",
        StaffTab.Qualifications => "graduation-cap",
        StaffTab.Organization => "network",
        StaffTab.Documents => "file-text",
        StaffTab.Tasks => "clipboard-check",
        StaffTab.Duties => "shield-check",
        StaffTab.Notes => "clock",
        StaffTab.Source => "database",
        _ => "grid",
    };

    public static string Category(StaffNoteCategory c) => c switch
    {
        StaffNoteCategory.HiringPaperwork => "Hiring paperwork",
        StaffNoteCategory.RecordNote => "Staff Records note",
        _ => "General",
    };
}
