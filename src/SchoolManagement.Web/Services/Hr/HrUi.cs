namespace SchoolManagement.Web.Services.Hr;

/// <summary>Tone names (success, warning, danger, info, neutral) → the app's badge classes, for the HR views.</summary>
public static class HrUi
{
    public static string Badge(string? tone) => tone switch
    {
        "success" => "badge badge--success",
        "warning" => "badge badge--warning",
        "danger" => "badge badge--error",
        "info" => "badge badge--primary",
        _ => "badge badge--neutral",
    };

    public static string Tile(string? tone) => tone is "success" or "warning" or "danger" or "info" ? $"hr-tile hr-tile--{tone}" : "hr-tile";

    public static string Date(DateOnly? d) => d is { } v ? v.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : "—";

    /// <summary>A UTC instant in school time (Cairo).</summary>
    public static string When(DateTime? utc) => utc is { } u
        ? Common.SchoolTime.Current.ToLocal(u).ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "—";
}
