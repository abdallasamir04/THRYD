using System.Globalization;

namespace SchoolManagement.Web.Common;

/// <summary>
/// The one way THRYD shows a time of day to people: 12-hour with AM/PM and no leading zero —
/// "7:30 AM", "2:30 PM", "12:15 AM" (a quarter past midnight), "12:00 PM" (noon). Display only:
/// stored values, form values (time inputs post "HH:mm"), comparisons, sorting, audit snapshots and
/// machine-readable exports keep their own invariant 24-hour formats.
/// Always the invariant culture, so the server's regional settings can never change AM/PM.
/// </summary>
public static class TimeText
{
    public const string Pattern = "h:mm tt";
    public const string PatternWithSeconds = "h:mm:ss tt";

    /// <summary>Excel number format for the same display (the cell keeps its real date/time value).</summary>
    public const string ExcelPattern = "h:mm AM/PM";

    private static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static string Of(TimeOnly t) => t.ToString(Pattern, C);
    public static string Of(DateTime local) => local.ToString(Pattern, C);
    public static string Of(TimeSpan timeOfDay) => Of(TimeOnly.FromTimeSpan(timeOfDay));
    public static string Of(TimeOnly? t, string none) => t is { } x ? Of(x) : none;

    public static string WithSeconds(DateTime local) => local.ToString(PatternWithSeconds, C);
    public static string WithSeconds(TimeOnly t) => t.ToString(PatternWithSeconds, C);

    /// <summary>"7:30 AM – 2:30 PM": AM/PM on both ends, always.</summary>
    public static string Range(TimeOnly start, TimeOnly end) => $"{Of(start)} – {Of(end)}";
    public static string Range(TimeOnly? start, TimeOnly? end, string none) => start is { } s && end is { } e ? Range(s, e) : none;

    /// <summary>"16 Dec 2026, 2:30 PM" for a school-time (local) value.</summary>
    public static string DateAndTime(DateTime local) => local.ToString("d MMM yyyy, " + Pattern, C);

    /// <summary>A UTC instant shown in school time: "2:30 PM".</summary>
    public static string OfUtc(DateTime utc) => Of(SchoolTime.Current.ToLocal(utc));

    /// <summary>A UTC instant shown in school time: "16 Dec 2026, 2:30 PM".</summary>
    public static string DateAndTimeOfUtc(DateTime utc) => DateAndTime(SchoolTime.Current.ToLocal(utc));
}
