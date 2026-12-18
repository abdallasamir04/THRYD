using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// The clinic's own settings (blueprint §8 Settings), kept in AppSettings. Nothing has a default value: until the school
/// enters a value the clinic shows "Not configured" and the dependent feature stays restricted. The clinic area is exactly one
/// existing Floor Management facility area of type Nurse room (owner decision: a single configured area; no area is created
/// or chosen automatically).
/// </summary>
public sealed record ClinicSettingsView(int? ClinicAreaId, string? ClinicAreaName, bool ClinicAreaValid, IReadOnlyList<string> ComplaintCategories,
    IReadOnlyList<CertificateIssuerType> AcceptedIssuers, int? SickLeaveDeadlineDays, string? EmergencyNumbers)
{
    public bool IssuersConfigured => AcceptedIssuers.Count > 0;
}

public sealed record ClinicAreaOption(int Id, string Name, string FloorName, bool IsActive);

public sealed class ClinicSettingsForm
{
    public int? ClinicAreaId { get; set; }

    /// <summary>One complaint label per line.</summary>
    public string? ComplaintCategories { get; set; }
    public List<CertificateIssuerType> AcceptedIssuers { get; set; } = [];
    public int? SickLeaveDeadlineDays { get; set; }
    public string? EmergencyNumbers { get; set; }
}

public sealed class ClinicSettingsPage
{
    public required ClinicSettingsView Current { get; init; }
    public required IReadOnlyList<ClinicAreaOption> Areas { get; init; }
    public required ClinicSettingsForm Form { get; init; }
}

public interface IClinicSettingsService
{
    /// <summary>The current values (no permission check: other clinic services read them).</summary>
    Task<ClinicSettingsView> GetAsync(CancellationToken ct = default);

    Task<ClinicSettingsPage> PageAsync(ClinicSettingsForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(ClinicSettingsForm form, CancellationToken ct = default);
}

public sealed class ClinicSettingsService(SchoolDbContext db, IClinicAccess clinic, IModuleActivityLog activity) : IClinicSettingsService
{
    public const string AreaKey = "HealthClinic.ClinicAreaId";
    public const string ComplaintsKey = "HealthClinic.ComplaintCategories";
    public const string IssuersKey = "HealthClinic.SickLeave.AcceptedIssuers";
    public const string DeadlineKey = "HealthClinic.SickLeave.DeadlineDays";
    public const string EmergencyKey = "HealthClinic.EmergencyNumbers";
    public const string RecordType = "ClinicSettings";
    public const int MaxComplaints = 30;
    public const int MaxDeadlineDays = 60;

    private static readonly string[] Keys = [AreaKey, ComplaintsKey, IssuersKey, DeadlineKey, EmergencyKey];

    public async Task<ClinicSettingsView> GetAsync(CancellationToken ct = default)
    {
        var values = await db.Settings.AsNoTracking().Where(s => Keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        int? areaId = int.TryParse(values.GetValueOrDefault(AreaKey), NumberStyles.None, CultureInfo.InvariantCulture, out var a) ? a : null;
        string? areaName = null;
        var valid = false;
        if (areaId is { } id)
        {
            var area = await db.FloorAreas.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new { x.Name, x.IsActive, x.Kind, x.FacilityType, Floor = x.Floor.Name }).FirstOrDefaultAsync(ct);
            if (area is not null)
            {
                areaName = $"{area.Name} ({area.Floor})";
                valid = area.IsActive && area.Kind == FloorAreaKind.Facility && area.FacilityType == FacilityType.NurseRoom;
            }
        }
        var issuers = (values.GetValueOrDefault(IssuersKey) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => byte.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var b) ? (CertificateIssuerType)b : (CertificateIssuerType?)null)
            .Where(v => v is { } x && Enum.IsDefined(x)).Select(v => v!.Value).Distinct().ToList();
        int? deadline = int.TryParse(values.GetValueOrDefault(DeadlineKey), NumberStyles.None, CultureInfo.InvariantCulture, out var d) && d is >= 1 and <= MaxDeadlineDays ? d : null;
        return new ClinicSettingsView(areaId, areaName, valid, SplitComplaints(values.GetValueOrDefault(ComplaintsKey)), issuers, deadline,
            string.IsNullOrWhiteSpace(values.GetValueOrDefault(EmergencyKey)) ? null : values[EmergencyKey]);
    }

    public async Task<ClinicSettingsPage> PageAsync(ClinicSettingsForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var current = await GetAsync(ct);
        var areas = await db.FloorAreas.AsNoTracking().Where(x => x.Kind == FloorAreaKind.Facility && x.FacilityType == FacilityType.NurseRoom)
            .OrderBy(x => x.Floor.SortOrder).ThenBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(x => new ClinicAreaOption(x.Id, x.Name ?? "Nurse room", x.Floor.Name, x.IsActive)).ToListAsync(ct);
        return new ClinicSettingsPage
        {
            Current = current, Areas = areas,
            Form = posted ?? new ClinicSettingsForm
            {
                ClinicAreaId = current.ClinicAreaId, ComplaintCategories = string.Join("\n", current.ComplaintCategories),
                AcceptedIssuers = current.AcceptedIssuers.ToList(), SickLeaveDeadlineDays = current.SickLeaveDeadlineDays, EmergencyNumbers = current.EmergencyNumbers,
            },
        };
    }

    public async Task<ServiceResult> SaveAsync(ClinicSettingsForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var result = new ServiceResult();
        if (form.ClinicAreaId is { } areaId &&
            !await db.FloorAreas.AnyAsync(x => x.Id == areaId && x.IsActive && x.Kind == FloorAreaKind.Facility && x.FacilityType == FacilityType.NurseRoom, ct))
            result.AddError(nameof(form.ClinicAreaId), "Choose an active Floor Management area of type Nurse room.");
        var complaints = SplitComplaints(form.ComplaintCategories);
        if (complaints.Count > MaxComplaints) result.AddError(nameof(form.ComplaintCategories), $"List at most {MaxComplaints} complaint categories.");
        if (complaints.Any(c => c.Length > ClinicVisit.ComplaintCategoryMaxLength))
            result.AddError(nameof(form.ComplaintCategories), $"Keep each complaint category to {ClinicVisit.ComplaintCategoryMaxLength} characters.");
        var complaintsText = complaints.Count == 0 ? null : string.Join("\n", complaints);
        if (complaintsText?.Length > AppSetting.ValueMaxLength) result.AddError(nameof(form.ComplaintCategories), "The complaint list is too long.");
        if (form.AcceptedIssuers.Any(i => !Enum.IsDefined(i))) result.AddError(nameof(form.AcceptedIssuers), "Choose issuers from the list.");
        if (form.SickLeaveDeadlineDays is { } days && days is < 1 or > MaxDeadlineDays)
            result.AddError(nameof(form.SickLeaveDeadlineDays), $"Enter a number of days from 1 to {MaxDeadlineDays}, or leave it empty.");
        var emergency = ClinicText.Lines(form.EmergencyNumbers);
        if (emergency?.Length > AppSetting.ValueMaxLength) result.AddError(nameof(form.EmergencyNumbers), $"Keep the emergency numbers to {AppSetting.ValueMaxLength} characters.");
        if (!result.Succeeded) return result;

        var values = new Dictionary<string, string?>
        {
            [AreaKey] = form.ClinicAreaId?.ToString(CultureInfo.InvariantCulture),
            [ComplaintsKey] = complaintsText,
            [IssuersKey] = form.AcceptedIssuers.Count == 0 ? null : string.Join(",", form.AcceptedIssuers.Distinct().OrderBy(i => i).Select(i => ((byte)i).ToString(CultureInfo.InvariantCulture))),
            [DeadlineKey] = form.SickLeaveDeadlineDays?.ToString(CultureInfo.InvariantCulture),
            [EmergencyKey] = string.IsNullOrWhiteSpace(emergency) ? null : emergency,
        };
        var rows = await db.Settings.Where(s => Keys.Contains(s.Key)).ToListAsync(ct);
        var changed = new List<string>();
        foreach (var (key, value) in values)
        {
            var row = rows.FirstOrDefault(r => r.Key == key);
            if ((row?.Value ?? null) == value) continue;
            changed.Add(key.Replace("HealthClinic.", "", StringComparison.Ordinal));
            if (row is null) db.Settings.Add(new AppSetting { Key = key, Value = value, UpdatedAt = SchoolTime.Current.UtcNow });
            else { row.Value = value; row.UpdatedAt = SchoolTime.Current.UtcNow; }
        }
        if (changed.Count == 0) return ServiceResult.Ok();
        activity.Add(ErpModule.HealthClinic, RecordType, 0, "Settings changed", string.Join(", ", changed));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    private static List<string> SplitComplaints(string? text) =>
        (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => TextNormalizer.CleanText(c)).Where(c => c.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}

/// <summary>Text helpers for clinic forms.</summary>
public static class ClinicText
{
    /// <summary>Each line cleaned (spaces collapsed), empty lines dropped, joined by "\n"; null when nothing is left.</summary>
    public static string? Lines(string? text, int? max = null)
    {
        var lines = (text ?? "").Replace("\r", "", StringComparison.Ordinal).Split('\n').Select(l => TextNormalizer.CleanText(l)).Where(l => l.Length > 0).ToList();
        if (lines.Count == 0) return null;
        var joined = string.Join("\n", lines);
        return max is { } m && joined.Length > m ? joined[..m] : joined;
    }
}

public static class SickLeaveLabels
{
    public static string Issuer(CertificateIssuerType t) => t switch
    {
        CertificateIssuerType.HealthInsurance => "Health insurance",
        CertificateIssuerType.GovernmentHospital => "Government hospital",
        CertificateIssuerType.UniversityHospital => "University hospital",
        CertificateIssuerType.PrivateLicensed => "Licensed private clinic or doctor",
        CertificateIssuerType.SchoolDoctor => "School doctor",
        _ => "Other",
    };
}
