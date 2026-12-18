using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.HealthClinic;

public sealed record ClinicStatusAction(string Href, string Icon, string Label);

public sealed record ClinicStatusMetric(string Icon, string Label, int Value, int? Of, bool Warn, string? Href = null);

/// <summary>Where each figure leads, for those allowed to open it (null = shown as plain information).</summary>
public sealed record ClinicStatusLinks(string? Beds = null, string? Staff = null, string? InClinic = null);

/// <summary>
/// The School Clinic card at the top of Overview and Today (Views/HealthClinic/_ClinicStatus.cshtml), three areas:
/// identity and status (name once, live Open / Closed with what it means now, the opening hours), four equal
/// figures (available beds, nurses and doctors on duty, students in the clinic now), then the emergency number and the
/// actions. Everything comes from the clinic profile and today's recorded figures; nothing is assumed when it is not set.
/// </summary>
public sealed class ClinicStatusCard
{
    public required string HeadingId { get; init; }
    public required string Name { get; init; }
    /// <summary>open, limited, closed or unset (no days or hours configured).</summary>
    public required string Tone { get; init; }
    public required string StatusLabel { get; init; }
    public required string StatusDetail { get; init; }
    /// <summary>"7:30 AM – 3:00 PM", or null when not set.</summary>
    public string? Hours { get; init; }
    /// <summary>"Sun–Thu", or null when the hours are not set.</summary>
    public string? Days { get; init; }
    public required IReadOnlyList<ClinicStatusMetric> Metrics { get; init; }
    public string? Ambulance { get; init; }
    public bool ShowSetup { get; init; }
    /// <summary>The prominent action (Overview: Receive a student, for those who can), or null.</summary>
    public ClinicStatusAction? Primary { get; init; }
    public required IReadOnlyList<ClinicStatusAction> Actions { get; init; }

    private static readonly string[] DayNames = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    public static ClinicStatusCard From(ClinicDashboard d, string headingId, bool canSetup, IReadOnlyList<ClinicStatusAction> actions, ClinicStatusAction? primary = null, ClinicStatusLinks? links = null)
    {
        var c = d.Clinic;
        var p = c.Profile;
        var nurses = d.OnDuty.Count(x => x.Role == ClinicStaffRole.Nurse);
        var doctors = d.OnDuty.Count(x => x.Role == ClinicStaffRole.Doctor);
        var unverified = d.OnDuty.Count(x => x.Role == ClinicStaffRole.Doctor && !x.Verified);
        var hours = p.OpensAt is { } oa && p.ClosesAt is { } ca ? TimeText.Range(oa, ca) : null;
        // Staffing and beds are only a concern while the clinic is open: nobody on duty after hours is normal.
        var active = c.Status is ClinicOperatingStatus.Open or ClinicOperatingStatus.Limited;

        return new ClinicStatusCard
        {
            HeadingId = headingId,
            Name = c.Saved && p.Name.Length > 0 ? p.Name : "School clinic",
            Tone = c.Status switch
            {
                ClinicOperatingStatus.Open => "open",
                ClinicOperatingStatus.Limited => "limited",
                ClinicOperatingStatus.Closed => "closed",
                _ => "unset",
            },
            StatusLabel = c.Status switch
            {
                ClinicOperatingStatus.Open => "Open now",
                ClinicOperatingStatus.Limited => "Limited service",
                ClinicOperatingStatus.Closed => "Closed now",
                _ => "Hours not set",
            },
            StatusDetail = Detail(p, c.Status, c.Saved),
            Hours = hours,
            Days = hours is null ? null : CompactDays(p.WorkingDays),
            Metrics =
            [
                new("bed", "Beds available", d.BedsFree, d.BedsTotal > 0 ? d.BedsTotal : null, active && d.BedsTotal > 0 && d.BedsFree == 0, links?.Beds),
                new("heart-pulse", "Nurses on duty", nurses, null, active && nurses == 0, links?.Staff),
                new("stethoscope", "Doctors on duty", doctors, null, (active && doctors == 0) || unverified > 0, links?.Staff),
                new("users", "Students in the clinic", d.InClinicNow, null, false, links?.InClinic),
            ],
            Ambulance = string.IsNullOrWhiteSpace(p.AmbulanceNumber) ? null : p.AmbulanceNumber.Trim(),
            ShowSetup = canSetup && !c.Saved,
            Primary = primary,
            Actions = actions,
        };
    }

    /// <summary>What the status means now: the closing time, the next opening, or the note set with a manual status.</summary>
    private static string Detail(ClinicProfile p, ClinicOperatingStatus? status, bool saved)
    {
        if (p.StatusOverride is not null)
            return string.IsNullOrWhiteSpace(p.StatusNote) ? "Set by the clinic on clinic setup" : p.StatusNote!;
        if (status is null || p.OpensAt is not { } opens || p.ClosesAt is not { } closes)
            return saved ? "Set the days and hours on clinic setup" : "The clinic profile is not set up yet";
        if (status == ClinicOperatingStatus.Open) return $"Until {TimeText.Of(closes)}";

        var now = SchoolTime.Current.Now;
        var time = TimeOnly.FromDateTime(now);
        for (var i = 0; i < 8; i++)
        {
            var day = now.Date.AddDays(i);
            if ((p.WorkingDays & (1 << (int)day.DayOfWeek)) == 0) continue;
            if (i == 0 && time >= opens) continue;
            var when = i switch { 0 => "today", 1 => "tomorrow", _ => System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetDayName(day.DayOfWeek) };
            return $"Opens {when} at {TimeText.Of(opens)}";
        }
        return "No opening day is set";
    }

    /// <summary>"Sun–Thu" for a run of three or more days in a row; otherwise "Sun, Tue, Thu".</summary>
    public static string CompactDays(int flags)
    {
        var on = Enumerable.Range(0, 7).Where(i => (flags & (1 << i)) != 0).ToList();
        if (on.Count == 0) return "Days not set";
        if (on.Count == 7) return "Every day";
        var run = on.Count >= 3 && on[^1] - on[0] == on.Count - 1;
        return run ? $"{DayNames[on[0]]}–{DayNames[on[^1]]}" : string.Join(", ", on.Select(i => DayNames[i]));
    }
}
