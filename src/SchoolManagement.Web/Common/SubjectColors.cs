namespace SchoolManagement.Web.Common;

/// <summary>
/// One colour per subject area in every timetable: a lesson takes its department's colour, so the same subject has the same
/// colour in every class and teacher timetable. The names are CSS tokens (<c>tt-subj--{tone}</c> in staff.css) built on the
/// app's avatar tones (<c>--tone-*</c>) plus a few timetable tones, each defined for the light and the dark theme.
/// </summary>
public static class SubjectColors
{
    private static readonly Dictionary<string, string> ByDepartment = new(StringComparer.OrdinalIgnoreCase)
    {
        ["English"] = "blue",
        ["Arabic"] = "green",
        ["Math"] = "orange",
        ["Science"] = "teal",
        ["ASS"] = "amber",
        ["ESS"] = "cyan",
        ["Religion"] = "violet",
        ["PE"] = "rose",
        ["Art"] = "fuchsia",
        ["ICT"] = "indigo",
        ["Music"] = "lime",
        ["Library / Reading"] = "brown",
        ["Second Language"] = "gold",
        ["WSD"] = "slate",
        ["Drama"] = "red",
    };

    /// <summary>Every tone, in legend order (also the fallback set for a department added later).</summary>
    public static readonly string[] Tones = ["blue", "green", "orange", "teal", "amber", "cyan", "violet", "rose", "fuchsia", "indigo", "lime", "brown", "gold", "slate", "red"];

    /// <summary>The tone of a department; a department without a fixed tone gets a stable one from its name.</summary>
    public static string For(string? department)
    {
        var name = (department ?? "").Trim();
        if (ByDepartment.TryGetValue(name, out var tone)) return tone;
        var hash = 0;
        foreach (var ch in name.ToUpperInvariant()) hash = unchecked(hash * 31 + ch);
        return Tones[(int)((uint)hash % (uint)Tones.Length)];
    }
}
