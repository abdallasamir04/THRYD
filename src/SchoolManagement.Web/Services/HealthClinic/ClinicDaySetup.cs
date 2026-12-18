using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ the one clinic: profile, facilities, beds

public sealed record ClinicProfileView(ClinicProfile Profile, bool Saved, ClinicOperatingStatus? Status, string StatusText, string? AreaName);

public sealed class ClinicProfileForm
{
    public string? Name { get; set; }
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? RoomNote { get; set; }
    public string? Phone { get; set; }
    public List<int> Days { get; set; } = [];
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? AmbulanceNumber { get; set; }
    public string? NearestHospital { get; set; }
    public string? NearestHospitalPhone { get; set; }
    public string? EmergencyProcedure { get; set; }
    public int? WaitingPlaces { get; set; }
    public ClinicOperatingStatus? StatusOverride { get; set; }
    public string? StatusNote { get; set; }
    public int ObservationIntervalMinutes { get; set; } = ClinicProfile.DefaultObservationMinutes;
    public int WaitingAlertMinutes { get; set; } = ClinicProfile.DefaultWaitingAlertMinutes;
    public string? Version { get; set; }
}

public sealed class ClinicFacilityForm
{
    public int? Id { get; set; }
    public ClinicFacilityKind Kind { get; set; }
    public string? Name { get; set; }
    public int Quantity { get; set; } = 1;
    public ClinicEquipmentCondition Condition { get; set; } = ClinicEquipmentCondition.Good;
    public bool IsEssential { get; set; }
    public DateOnly? LastCheckedOn { get; set; }
    public DateOnly? NextCheckDue { get; set; }
    public string? Notes { get; set; }
}

public sealed record ClinicBedRow(int Id, string Label, ClinicBedStatus Status, string? Notes, string? Occupant, int? VisitId, DateTime? Since, DateTime? LastCleanedAt, string Version);

/// <summary>Alert ranges for vital signs, set by the school (no default: until set, no alert is raised and the page says so).</summary>
public sealed record VitalAlertRange(string Key, string Label, decimal? Low, decimal? High);

public sealed class ClinicSetupPage
{
    public required ClinicProfileView Profile { get; init; }
    public required ClinicProfileForm Form { get; init; }
    public required IReadOnlyList<ClinicFacility> Facilities { get; init; }
    public required IReadOnlyList<ClinicBedRow> Beds { get; init; }
    public required IReadOnlyList<VitalAlertRange> Alerts { get; init; }
    public ClinicFacilityForm FacilityForm { get; init; } = new();
}

public interface IClinicSetupService
{
    /// <summary>The clinic profile (no permission check: shown on clinic pages and the emergency panel).</summary>
    Task<ClinicProfileView> ProfileAsync(CancellationToken ct = default);
    Task<IReadOnlyList<VitalAlertRange>> AlertRangesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ClinicBedRow>> BedsAsync(CancellationToken ct = default);
    Task<ClinicSetupPage> PageAsync(ClinicProfileForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveProfileAsync(ClinicProfileForm form, CancellationToken ct = default);
    Task<ServiceResult> SaveAlertRangesAsync(IDictionary<string, string?> values, CancellationToken ct = default);
    Task<ServiceResult> SaveFacilityAsync(ClinicFacilityForm form, CancellationToken ct = default);
    Task<ServiceResult> ArchiveFacilityAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> AddBedAsync(string? label, string? notes, CancellationToken ct = default);
    Task<ServiceResult> SetBedStatusAsync(int id, ClinicBedStatus status, string? notes, string? version, CancellationToken ct = default);
    Task<ServiceResult> ArchiveBedAsync(int id, CancellationToken ct = default);
}

public sealed class ClinicSetupService(ClinicDayKit kit) : IClinicSetupService
{
    public const string RecordType = "ClinicSetup";
    public const string AlertsKey = "HealthClinic.VitalAlertRanges";

    private static readonly (string Key, string Label)[] AlertKeys =
    [
        ("TemperatureC", "Temperature (°C)"), ("Pulse", "Pulse (per minute)"), ("RespiratoryRate", "Breathing rate (per minute)"),
        ("SpO2", "Oxygen saturation (%)"), ("Systolic", "Systolic pressure"), ("Diastolic", "Diastolic pressure"), ("PainScore", "Pain score (0–10)"),
    ];

    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public async Task<ClinicProfileView> ProfileAsync(CancellationToken ct = default)
    {
        var p = await Db.ClinicProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var saved = p is not null;
        p ??= new ClinicProfile();
        var status = StatusOf(p, saved);
        var areaId = await Db.Settings.AsNoTracking().Where(s => s.Key == ClinicSettingsService.AreaKey).Select(s => s.Value).FirstOrDefaultAsync(ct);
        string? area = null;
        if (int.TryParse(areaId, NumberStyles.None, CultureInfo.InvariantCulture, out var aid))
            area = await Db.FloorAreas.AsNoTracking().Where(a => a.Id == aid).Select(a => a.Name + " (" + a.Floor.Name + ")").FirstOrDefaultAsync(ct);
        var text = status is { } s ? ClinicDayLabels.Operating(s) : "Hours not configured";
        if (p.StatusOverride is not null && p.StatusNote is { } note) text += $" · {note}";
        return new ClinicProfileView(p, saved, status, text, area);
    }

    /// <summary>The override when set; otherwise open on a working day within the hours; null when days or hours are not configured.</summary>
    public static ClinicOperatingStatus? StatusOf(ClinicProfile p, bool saved)
    {
        if (p.StatusOverride is { } o) return o;
        if (!saved || p.WorkingDays == 0 || p.OpensAt is null || p.ClosesAt is null) return null;
        var now = SchoolTime.Current.ToLocal(SchoolTime.Current.UtcNow);
        var dayOn = (p.WorkingDays & (1 << (int)now.DayOfWeek)) != 0;
        var t = TimeOnly.FromDateTime(now);
        return dayOn && t >= p.OpensAt && t < p.ClosesAt ? ClinicOperatingStatus.Open : ClinicOperatingStatus.Closed;
    }

    public async Task<IReadOnlyList<VitalAlertRange>> AlertRangesAsync(CancellationToken ct = default)
    {
        var stored = await Db.Settings.AsNoTracking().Where(s => s.Key == AlertsKey).Select(s => s.Value).FirstOrDefaultAsync(ct);
        var map = new Dictionary<string, (decimal? Low, decimal? High)>();
        foreach (var part in (stored ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=');
            if (kv.Length != 2) continue;
            var lh = kv[1].Split('|');
            decimal? low = lh.Length > 0 && decimal.TryParse(lh[0], NumberStyles.Number, CultureInfo.InvariantCulture, out var l) ? l : null;
            decimal? high = lh.Length > 1 && decimal.TryParse(lh[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var h) ? h : null;
            map[kv[0]] = (low, high);
        }
        return AlertKeys.Select(k => map.TryGetValue(k.Key, out var v) ? new VitalAlertRange(k.Key, k.Label, v.Low, v.High) : new VitalAlertRange(k.Key, k.Label, null, null)).ToList();
    }

    public async Task<ClinicSetupPage> PageAsync(ClinicProfileForm? posted = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var profile = await ProfileAsync(ct);
        var p = profile.Profile;
        var form = posted ?? new ClinicProfileForm
        {
            Name = p.Name, Code = p.Code, Description = p.Description, RoomNote = p.RoomNote, Phone = p.Phone,
            Days = Enumerable.Range(0, 7).Where(i => (p.WorkingDays & (1 << i)) != 0).ToList(), OpensAt = p.OpensAt, ClosesAt = p.ClosesAt,
            EmergencyContactName = p.EmergencyContactName, EmergencyContactPhone = p.EmergencyContactPhone, AmbulanceNumber = p.AmbulanceNumber,
            NearestHospital = p.NearestHospital, NearestHospitalPhone = p.NearestHospitalPhone, EmergencyProcedure = p.EmergencyProcedure,
            WaitingPlaces = p.WaitingPlaces, StatusOverride = p.StatusOverride, StatusNote = p.StatusNote,
            ObservationIntervalMinutes = p.ObservationIntervalMinutes, WaitingAlertMinutes = p.WaitingAlertMinutes, Version = SaVersion.Encode(p.RowVersion),
        };
        return new ClinicSetupPage
        {
            Profile = profile, Form = form,
            Facilities = await Db.ClinicFacilities.AsNoTracking().Where(f => f.ArchivedAt == null).OrderBy(f => f.Kind).ThenBy(f => f.Name).ToListAsync(ct),
            Beds = await BedsAsync(ct), Alerts = await AlertRangesAsync(ct),
        };
    }

    public async Task<IReadOnlyList<ClinicBedRow>> BedsAsync(CancellationToken ct = default)
    {
        var rows = await Db.ClinicBeds.AsNoTracking().Where(b => b.ArchivedAt == null).OrderBy(b => b.SortOrder).ThenBy(b => b.Label)
            .Select(b => new
            {
                b.Id, b.Label, b.Status, b.Notes, b.LastCleanedAt, b.RowVersion,
                Open = Db.ClinicObservationSessions.Where(s => s.BedId == b.Id && s.EndedAt == null).Select(s => new { s.VisitId, s.StartedAt, s.Visit.Student.FullName }).FirstOrDefault(),
            }).ToListAsync(ct);
        return rows.Select(b => new ClinicBedRow(b.Id, b.Label, b.Status, b.Notes, b.Open?.FullName, b.Open?.VisitId, b.Open?.StartedAt, b.LastCleanedAt, SaVersion.Encode(b.RowVersion))).ToList();
    }

    public async Task<ServiceResult> SaveProfileAsync(ClinicProfileForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var result = new ServiceResult();
        var name = SaText.Clean(form.Name, ClinicProfile.NameMaxLength);
        if (name is null) result.AddError(nameof(form.Name), "Give the clinic's name.");
        if (form.Days.Any(d => d is < 0 or > 6)) result.AddError(nameof(form.Days), "Choose working days from the list.");
        if ((form.OpensAt is null) != (form.ClosesAt is null)) result.AddError(nameof(form.ClosesAt), "Give both the opening and the closing time, or neither.");
        else if (form.OpensAt is { } o && form.ClosesAt is { } c && c <= o) result.AddError(nameof(form.ClosesAt), "The closing time must be after the opening time.");
        if (form.WaitingPlaces is < 0 or > 500) result.AddError(nameof(form.WaitingPlaces), "Waiting places must be between 0 and 500.");
        if (form.ObservationIntervalMinutes is < 1 or > 240) result.AddError(nameof(form.ObservationIntervalMinutes), "The observation interval must be between 1 and 240 minutes.");
        if (form.WaitingAlertMinutes is < 1 or > 480) result.AddError(nameof(form.WaitingAlertMinutes), "The waiting alert must be between 1 and 480 minutes.");
        if (form.StatusOverride is { } st && !Enum.IsDefined(st)) result.AddError(nameof(form.StatusOverride), "Choose a status from the list.");
        if (!result.Succeeded) return result;

        var p = await Db.ClinicProfiles.FirstOrDefaultAsync(ct);
        var isNew = p is null;
        if (p is null) { p = new ClinicProfile { Id = 1, CreatedBy = kit.Actor() }; Db.ClinicProfiles.Add(p); }
        else if (!SaVersion.Expect(Db, p, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        p.Name = name!;
        p.Code = SaText.Clean(form.Code, ClinicProfile.CodeMaxLength);
        p.Description = SaText.Clean(form.Description, ClinicProfile.TextMaxLength);
        p.RoomNote = SaText.Clean(form.RoomNote, ClinicProfile.ShortMaxLength);
        p.Phone = SaText.Clean(form.Phone, ClinicProfile.PhoneMaxLength);
        p.WorkingDays = form.Days.Distinct().Aggregate(0, (acc, d) => acc | (1 << d));
        p.OpensAt = form.OpensAt;
        p.ClosesAt = form.ClosesAt;
        p.EmergencyContactName = SaText.Clean(form.EmergencyContactName, ClinicProfile.ShortMaxLength);
        p.EmergencyContactPhone = SaText.Clean(form.EmergencyContactPhone, ClinicProfile.PhoneMaxLength);
        p.AmbulanceNumber = SaText.Clean(form.AmbulanceNumber, ClinicProfile.PhoneMaxLength);
        p.NearestHospital = SaText.Clean(form.NearestHospital, ClinicProfile.ShortMaxLength);
        p.NearestHospitalPhone = SaText.Clean(form.NearestHospitalPhone, ClinicProfile.PhoneMaxLength);
        p.EmergencyProcedure = SaText.Clean(form.EmergencyProcedure, 4000);
        p.WaitingPlaces = form.WaitingPlaces;
        p.StatusOverride = form.StatusOverride;
        p.StatusNote = SaText.Clean(form.StatusNote, ClinicProfile.ShortMaxLength);
        p.ObservationIntervalMinutes = form.ObservationIntervalMinutes;
        p.WaitingAlertMinutes = form.WaitingAlertMinutes;
        p.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, 1, isNew ? "Clinic profile created" : "Clinic profile saved", p.Name);
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "The clinic profile could not be saved. Reload the page and try again."); }
        return ServiceResult.Ok(1);
    }

    public async Task<ServiceResult> SaveAlertRangesAsync(IDictionary<string, string?> values, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var result = new ServiceResult();
        var parts = new List<string>();
        foreach (var (key, label) in AlertKeys)
        {
            decimal? Read(string suffix)
            {
                var raw = values.TryGetValue(key + suffix, out var v) ? v?.Trim() : null;
                if (string.IsNullOrEmpty(raw)) return null;
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)) return d;
                result.AddError(key + suffix, $"{label}: enter a number.");
                return null;
            }
            var low = Read("Low");
            var high = Read("High");
            if (low is { } l && high is { } h && h <= l) result.AddError(key + "High", $"{label}: the upper alert must be above the lower one.");
            if (low is not null || high is not null)
                parts.Add($"{key}={low?.ToString(CultureInfo.InvariantCulture)}|{high?.ToString(CultureInfo.InvariantCulture)}");
        }
        if (!result.Succeeded) return result;
        var row = await Db.Settings.FirstOrDefaultAsync(s => s.Key == AlertsKey, ct);
        var value = parts.Count == 0 ? null : string.Join(';', parts);
        if (value is null) { if (row is not null) Db.Settings.Remove(row); }
        else if (row is null) Db.Settings.Add(new AppSetting { Key = AlertsKey, Value = value });
        else row.Value = value;
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, 1, "Vital-sign alert ranges saved", value is null ? "No ranges" : $"{parts.Count} range(s)");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SaveFacilityAsync(ClinicFacilityForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.Kind)) result.AddError(nameof(form.Kind), "Choose what it is.");
        if (!Enum.IsDefined(form.Condition)) result.AddError(nameof(form.Condition), "Choose its condition.");
        var name = SaText.Clean(form.Name, ClinicFacility.NameMaxLength) ?? (Enum.IsDefined(form.Kind) ? ClinicDayLabels.Facility(form.Kind) : null);
        if (name is null) result.AddError(nameof(form.Name), "Give it a name.");
        if (form.Quantity is < 0 or > 10000) result.AddError(nameof(form.Quantity), "The quantity must be between 0 and 10,000.");
        if (!result.Succeeded) return result;
        if (await Db.ClinicFacilities.AnyAsync(f => f.ArchivedAt == null && f.Name == name && f.Id != (form.Id ?? 0), ct))
            return ServiceResult.Fail(nameof(form.Name), "Another facility already has this name.");
        ClinicFacility f;
        if (form.Id is { } id)
        {
            var found = await Db.ClinicFacilities.FirstOrDefaultAsync(x => x.Id == id && x.ArchivedAt == null, ct);
            if (found is null) return ServiceResult.Fail("", "This facility no longer exists.");
            f = found;
        }
        else
        {
            f = new ClinicFacility { CreatedBy = kit.Actor() };
            Db.ClinicFacilities.Add(f);
        }
        f.Kind = form.Kind;
        f.Name = name!;
        f.Quantity = form.Quantity;
        f.Condition = form.Condition;
        f.IsEssential = form.IsEssential;
        f.LastCheckedOn = form.LastCheckedOn;
        f.NextCheckDue = form.NextCheckDue;
        f.Notes = SaText.Clean(form.Notes, ClinicFacility.NoteMaxLength);
        f.UpdatedBy = kit.Actor();
        await Db.SaveChangesAsync(ct);
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, f.Id, form.Id is null ? "Facility added" : "Facility updated", $"{f.Name} · {ClinicDayLabels.Condition(f.Condition)}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(f.Id);
    }

    public async Task<ServiceResult> ArchiveFacilityAsync(int id, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var f = await Db.ClinicFacilities.FirstOrDefaultAsync(x => x.Id == id && x.ArchivedAt == null, ct);
        if (f is null) return ServiceResult.Fail("", "This facility no longer exists.");
        f.ArchivedAt = SchoolTime.Current.UtcNow;
        f.ArchivedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, f.Id, "Facility archived", f.Name);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(f.Id);
    }

    public async Task<ServiceResult> AddBedAsync(string? label, string? notes, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var clean = SaText.Clean(label, ClinicBed.LabelMaxLength);
        if (clean is null) return ServiceResult.Fail("label", "Give the bed a name or number.");
        if (await Db.ClinicBeds.AnyAsync(b => b.ArchivedAt == null && b.Label == clean, ct)) return ServiceResult.Fail("label", "Another bed already has this name.");
        var order = await Db.ClinicBeds.Where(b => b.ArchivedAt == null).Select(b => (int?)b.SortOrder).MaxAsync(ct) ?? 0;
        var bed = new ClinicBed { Label = clean, Notes = SaText.Clean(notes, ClinicBed.NoteMaxLength), SortOrder = order + 1, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() };
        Db.ClinicBeds.Add(bed);
        await Db.SaveChangesAsync(ct);
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, bed.Id, "Observation bed added", bed.Label);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(bed.Id);
    }

    public async Task<ServiceResult> SetBedStatusAsync(int id, ClinicBedStatus status, string? notes, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.SetupManage, ClinicPermission.ObservationManage);
        if (status is not (ClinicBedStatus.Free or ClinicBedStatus.OutOfService or ClinicBedStatus.Cleaning)) return ServiceResult.Fail("", "Choose Free, Needs cleaning or Out of service.");
        var bed = await Db.ClinicBeds.FirstOrDefaultAsync(b => b.Id == id && b.ArchivedAt == null, ct);
        if (bed is null) return ServiceResult.Fail("", "This bed no longer exists.");
        if (!SaVersion.Expect(Db, bed, b => b.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        if (await Db.ClinicObservationSessions.AnyAsync(s => s.BedId == id && s.EndedAt == null, ct))
            return ServiceResult.Fail("", "A student is on this bed: end the observation first.");
        var was = bed.Status;
        bed.Status = status;
        if (status == ClinicBedStatus.Free && was == ClinicBedStatus.Cleaning)
        {
            bed.LastCleanedAt = SchoolTime.Current.UtcNow;
            bed.LastCleanedBy = kit.Actor();
        }
        if (notes is not null) bed.Notes = SaText.Clean(notes, ClinicBed.NoteMaxLength);
        bed.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, bed.Id, was == ClinicBedStatus.Cleaning && status == ClinicBedStatus.Free ? "Bed cleaning confirmed" : "Bed status changed",
            $"{bed.Label}: {ClinicDayLabels.Bed(was)} → {ClinicDayLabels.Bed(status)}");
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(bed.Id);
    }

    public async Task<ServiceResult> ArchiveBedAsync(int id, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var bed = await Db.ClinicBeds.FirstOrDefaultAsync(b => b.Id == id && b.ArchivedAt == null, ct);
        if (bed is null) return ServiceResult.Fail("", "This bed no longer exists.");
        if (await Db.ClinicObservationSessions.AnyAsync(s => s.BedId == id && s.EndedAt == null, ct)) return ServiceResult.Fail("", "A student is on this bed: end the observation first.");
        bed.ArchivedAt = SchoolTime.Current.UtcNow;
        bed.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, bed.Id, "Observation bed archived", bed.Label);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(bed.Id);
    }
}

// ============================================================================ clinic staff and duty

public sealed class ClinicStaffForm
{
    public int? Id { get; set; }
    public int? StaffMemberId { get; set; }
    public ClinicStaffRole Role { get; set; }
    public string? Qualification { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
    public string? LicenseIssuer { get; set; }
    public DateOnly? LicenseExpiresOn { get; set; }
    public DateOnly? StartedOn { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Version { get; set; }
}

public sealed class ClinicShiftForm
{
    public int? StaffProfileId { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? StartsAt { get; set; }
    public TimeOnly? EndsAt { get; set; }
    public string? Note { get; set; }
}

public sealed record ClinicStaffRow(int Id, int StaffMemberId, string Name, ClinicStaffRole Role, string? Qualification, string? Specialty, string? LicenseNumber,
    string? LicenseIssuer, DateOnly? LicenseExpiresOn, CredentialVerification Verification, DateTime? VerifiedAt, string? VerifiedBy, bool IsActive, string Version)
{
    public bool IsVerified(DateOnly today) => Verification == CredentialVerification.VerifiedByDocument && (LicenseExpiresOn is null || LicenseExpiresOn >= today);
}

public sealed record ClinicShiftRow(int Id, int ProfileId, string Name, ClinicStaffRole Role, DateOnly Date, TimeOnly StartsAt, TimeOnly EndsAt, ClinicShiftStatus Status,
    bool Unplanned, string? AbsenceReason, int? ReplacesShiftId, string? ReplacedName, DateTime? CheckedInAt, DateTime? CheckedOutAt, string? Note)
{
    public bool OnDuty => Status == ClinicShiftStatus.Planned && CheckedInAt is not null && CheckedOutAt is null;
}

public sealed record OnDutyPerson(int ProfileId, int StaffMemberId, string Name, ClinicStaffRole Role, DateTime CheckedInAt, bool Verified);

public sealed class ClinicStaffPage
{
    public required IReadOnlyList<ClinicStaffRow> Staff { get; init; }
    public required IReadOnlyList<ClinicShiftRow> Shifts { get; init; }
    public required IReadOnlyList<OnDutyPerson> OnDuty { get; init; }
    public required DateOnly Date { get; init; }
    public required IReadOnlyList<(int Id, string Name)> StaffOptions { get; init; }
    public ClinicStaffRow? Me { get; init; }
    public ClinicShiftRow? MyShift { get; init; }
    public bool CanManage { get; init; }
    public bool CanVerify { get; init; }
    public bool CanCheckIn { get; init; }
    public ClinicStaffForm Form { get; init; } = new();
    public IReadOnlyList<ClinicShiftRow> History { get; init; } = [];
}

public interface IClinicStaffService
{
    Task<ClinicStaffPage> PageAsync(DateOnly? date, ClinicStaffForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveProfileAsync(ClinicStaffForm form, CancellationToken ct = default);
    Task<ServiceResult> VerifyAsync(int profileId, CredentialVerification decision, string? note, string? version, CancellationToken ct = default);
    Task<ServiceResult> AddShiftAsync(ClinicShiftForm form, CancellationToken ct = default);
    Task<ServiceResult> MarkAbsentAsync(int shiftId, string? reason, int? replacementProfileId, CancellationToken ct = default);
    Task<ServiceResult> CancelShiftAsync(int shiftId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> CheckInAsync(int? shiftId, CancellationToken ct = default);
    Task<ServiceResult> CheckOutAsync(int shiftId, CancellationToken ct = default);

    /// <summary>Who is checked in now (no permission check beyond the caller's: the board and dashboard use it).</summary>
    Task<IReadOnlyList<OnDutyPerson>> OnDutyAsync(CancellationToken ct = default);
}

public sealed class ClinicStaffService(ClinicDayKit kit) : IClinicStaffService
{
    public const string RecordType = "ClinicStaff";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public async Task<IReadOnlyList<OnDutyPerson>> OnDutyAsync(CancellationToken ct = default)
    {
        var today = SchoolTime.Current.Today;
        var rows = await Db.ClinicDutyShifts.AsNoTracking()
            .Where(s => s.CheckedInAt != null && s.CheckedOutAt == null && s.Status == ClinicShiftStatus.Planned && s.Date >= today.AddDays(-1))
            .Select(s => new { s.StaffProfileId, s.StaffProfile.StaffMemberId, s.StaffProfile.StaffMember.FullName, s.StaffProfile.Role, s.CheckedInAt,
                s.StaffProfile.Verification, s.StaffProfile.LicenseExpiresOn })
            .OrderBy(s => s.Role).ThenBy(s => s.FullName).ToListAsync(ct);
        return rows.Select(r => new OnDutyPerson(r.StaffProfileId, r.StaffMemberId, r.FullName, r.Role, r.CheckedInAt!.Value,
            r.Verification == CredentialVerification.VerifiedByDocument && (r.LicenseExpiresOn is null || r.LicenseExpiresOn >= today))).ToList();
    }

    public async Task<ClinicStaffPage> PageAsync(DateOnly? date, ClinicStaffForm? posted = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.StaffManage, ClinicPermission.DutyCheckIn, ClinicPermission.CredentialsVerify, ClinicPermission.BoardView);
        var day = date ?? SchoolTime.Current.Today;
        var staff = (await Db.ClinicStaffProfiles.AsNoTracking().OrderBy(p => !p.IsActive).ThenBy(p => p.Role).ThenBy(p => p.StaffMember.FullName)
            .Select(p => new { p.Id, p.StaffMemberId, p.StaffMember.FullName, p.Role, p.Qualification, p.Specialty, p.LicenseNumber, p.LicenseIssuer, p.LicenseExpiresOn,
                p.Verification, p.VerifiedAt, p.VerifiedBy, p.IsActive, p.RowVersion }).ToListAsync(ct))
            .Select(p => new ClinicStaffRow(p.Id, p.StaffMemberId, p.FullName, p.Role, p.Qualification, p.Specialty, p.LicenseNumber, p.LicenseIssuer, p.LicenseExpiresOn,
                p.Verification, p.VerifiedAt, p.VerifiedBy, p.IsActive, SaVersion.Encode(p.RowVersion))).ToList();
        var shifts = await ShiftsAsync(s => s.Date == day, ct);
        var me = kit.User.StaffId is { } sid ? staff.FirstOrDefault(s => s.StaffMemberId == sid && s.IsActive) : null;
        var myShift = me is null ? null : (await ShiftsAsync(s => s.StaffProfileId == me.Id && s.CheckedInAt != null && s.CheckedOutAt == null, ct)).FirstOrDefault()
            ?? shifts.FirstOrDefault(s => s.ProfileId == me.Id && s.Status == ClinicShiftStatus.Planned && s.CheckedInAt is null);
        var canManage = await kit.Clinic.HasAsync(ClinicPermission.StaffManage, ct);
        var options = canManage
            ? await Db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new ValueTuple<int, string>(s.Id, s.FullName)).ToListAsync(ct)
            : [];
        var from = SchoolTime.Current.Today.AddDays(-14);
        return new ClinicStaffPage
        {
            Staff = staff, Shifts = shifts, OnDuty = await OnDutyAsync(ct), Date = day, StaffOptions = options, Me = me, MyShift = myShift,
            CanManage = canManage, CanVerify = await kit.Clinic.HasAsync(ClinicPermission.CredentialsVerify, ct),
            CanCheckIn = await kit.Clinic.HasAsync(ClinicPermission.DutyCheckIn, ct), Form = posted ?? new ClinicStaffForm(),
            History = canManage ? await ShiftsAsync(s => s.Date >= from && s.Date < day, ct) : [],
        };
    }

    private async Task<List<ClinicShiftRow>> ShiftsAsync(System.Linq.Expressions.Expression<Func<ClinicDutyShift, bool>> where, CancellationToken ct) =>
        (await Db.ClinicDutyShifts.AsNoTracking().Where(where).OrderBy(s => s.Date).ThenBy(s => s.StartsAt).ThenBy(s => s.StaffProfile.StaffMember.FullName)
            .Select(s => new ClinicShiftRow(s.Id, s.StaffProfileId, s.StaffProfile.StaffMember.FullName, s.StaffProfile.Role, s.Date, s.StartsAt, s.EndsAt, s.Status, s.Unplanned,
                s.AbsenceReason, s.ReplacesShiftId, s.ReplacesShift != null ? s.ReplacesShift.StaffProfile.StaffMember.FullName : null, s.CheckedInAt, s.CheckedOutAt, s.Note))
            .ToListAsync(ct));

    public async Task<ServiceResult> SaveProfileAsync(ClinicStaffForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StaffManage, ct);
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.Role)) result.AddError(nameof(form.Role), "Choose the clinic role.");
        var licence = SaText.Clean(form.LicenseNumber, 60);
        if (form.Role == ClinicStaffRole.Doctor && licence is null) result.AddError(nameof(form.LicenseNumber), "A doctor's profile needs the licence (registration) number.");
        if (form.LicenseExpiresOn is { } exp && exp < new DateOnly(2000, 1, 1)) result.AddError(nameof(form.LicenseExpiresOn), "Check the licence expiry date.");
        ClinicStaffProfile? p = null;
        if (form.Id is { } id)
        {
            p = await Db.ClinicStaffProfiles.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return ServiceResult.Fail("", "This clinic profile no longer exists.");
            if (!SaVersion.Expect(Db, p, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        else
        {
            if (form.StaffMemberId is not { } sid || !await Db.StaffMembers.AnyAsync(s => s.Id == sid && s.ArchivedAt == null, ct))
                result.AddError(nameof(form.StaffMemberId), "Choose a current staff member (the clinic never creates employees).");
            else if (await Db.ClinicStaffProfiles.AnyAsync(x => x.StaffMemberId == sid, ct))
                result.AddError(nameof(form.StaffMemberId), "This staff member already has a clinic profile: edit it instead.");
        }
        if (!result.Succeeded) return result;
        var isNew = p is null;
        p ??= new ClinicStaffProfile { StaffMemberId = form.StaffMemberId!.Value, CreatedBy = kit.Actor() };
        if (isNew) Db.ClinicStaffProfiles.Add(p);
        var issuer = SaText.Clean(form.LicenseIssuer, ClinicStaffProfile.TextMaxLength);
        // What was verified changed: the verification no longer holds and must be done again.
        var credentialChanged = !isNew && (p.LicenseNumber != licence || p.LicenseIssuer != issuer || p.LicenseExpiresOn != form.LicenseExpiresOn || p.Role != form.Role);
        p.Role = form.Role;
        p.Qualification = SaText.Clean(form.Qualification, ClinicStaffProfile.TextMaxLength);
        p.Specialty = SaText.Clean(form.Specialty, ClinicStaffProfile.TextMaxLength);
        p.LicenseNumber = licence;
        p.LicenseIssuer = issuer;
        p.LicenseExpiresOn = form.LicenseExpiresOn;
        p.StartedOn = form.StartedOn;
        if (!form.IsActive && p.IsActive) p.EndedOn = SchoolTime.Current.Today;
        if (form.IsActive && !p.IsActive) p.EndedOn = null;
        p.IsActive = form.IsActive;
        if (credentialChanged && p.Verification != CredentialVerification.Unverified)
        {
            p.Verification = CredentialVerification.Unverified;
            p.VerifiedAt = null;
            p.VerifiedBy = null;
            p.VerifiedByStaffId = null;
            p.VerificationNote = "Credential details changed: verify again.";
        }
        p.UpdatedBy = kit.Actor();
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "The clinic profile could not be saved. Reload the page and try again."); }
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, p.Id, isNew ? "Clinic profile added" : "Clinic profile updated",
            $"{ClinicDayLabels.Role(p.Role)}{(credentialChanged ? " · credential changed, verification reset" : "")}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(p.Id);
    }

    public async Task<ServiceResult> VerifyAsync(int profileId, CredentialVerification decision, string? note, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.CredentialsVerify, ct);
        if (decision is not (CredentialVerification.VerifiedByDocument or CredentialVerification.Rejected)) return ServiceResult.Fail("", "Choose verified or rejected.");
        var p = await Db.ClinicStaffProfiles.FirstOrDefaultAsync(x => x.Id == profileId, ct);
        if (p is null) return ServiceResult.Fail("", "This clinic profile no longer exists.");
        if (!SaVersion.Expect(Db, p, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        if (kit.User.StaffId is { } me && me == p.StaffMemberId) return ServiceResult.Fail("", "Nobody verifies their own credential.");
        var clean = SaText.Clean(note, ClinicStaffProfile.NoteMaxLength);
        if (decision == CredentialVerification.VerifiedByDocument)
        {
            if (p.LicenseNumber is null) return ServiceResult.Fail("", "Record the licence number first.");
            if (p.LicenseExpiresOn is { } e && e < SchoolTime.Current.Today) return ServiceResult.Fail("", "The licence has expired: record the renewed licence first.");
            if (clean is null) return ServiceResult.Fail("note", "Say which document was checked (for example: syndicate card seen, number and expiry match).");
        }
        else if (clean is null) return ServiceResult.Fail("note", "Give the reason the credential is rejected.");
        p.Verification = decision;
        p.VerifiedAt = SchoolTime.Current.UtcNow;
        p.VerifiedBy = kit.Actor();
        p.VerifiedByStaffId = kit.User.StaffId;
        p.VerificationNote = clean;
        p.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, p.Id, decision == CredentialVerification.VerifiedByDocument ? "Credential verified" : "Credential rejected", clean);
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(p.Id);
    }

    public async Task<ServiceResult> AddShiftAsync(ClinicShiftForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StaffManage, ct);
        var result = new ServiceResult();
        var profile = form.StaffProfileId is { } pid ? await Db.ClinicStaffProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pid && p.IsActive, ct) : null;
        if (profile is null) result.AddError(nameof(form.StaffProfileId), "Choose an active clinic staff member.");
        if (form.Date is null) result.AddError(nameof(form.Date), "Choose the date.");
        if (form.StartsAt is null || form.EndsAt is null) result.AddError(nameof(form.EndsAt), "Give the start and end times.");
        else if (form.EndsAt <= form.StartsAt) result.AddError(nameof(form.EndsAt), "The shift must end after it starts.");
        if (!result.Succeeded) return result;
        if (await OverlapsAsync(profile!.Id, form.Date!.Value, form.StartsAt!.Value, form.EndsAt!.Value, null, ct))
            return ServiceResult.Fail(nameof(form.StartsAt), "This person already has a shift at that time.");
        var shift = new ClinicDutyShift
        {
            StaffProfileId = profile.Id, Date = form.Date.Value, StartsAt = form.StartsAt.Value, EndsAt = form.EndsAt.Value,
            Note = SaText.Clean(form.Note, ClinicDutyShift.NoteMaxLength), CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
        };
        Db.ClinicDutyShifts.Add(shift);
        await Db.SaveChangesAsync(ct);
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, shift.Id, "Shift planned", $"{shift.Date:yyyy-MM-dd} {TimeText.Range(shift.StartsAt, shift.EndsAt)}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(shift.Id);
    }

    private Task<bool> OverlapsAsync(int profileId, DateOnly date, TimeOnly start, TimeOnly end, int? except, CancellationToken ct) =>
        Db.ClinicDutyShifts.AnyAsync(s => s.StaffProfileId == profileId && s.Date == date && s.Status == ClinicShiftStatus.Planned && s.Id != (except ?? 0)
            && s.StartsAt < end && start < s.EndsAt, ct);

    public async Task<ServiceResult> MarkAbsentAsync(int shiftId, string? reason, int? replacementProfileId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StaffManage, ct);
        var s = await Db.ClinicDutyShifts.FirstOrDefaultAsync(x => x.Id == shiftId, ct);
        if (s is null || s.Status != ClinicShiftStatus.Planned) return ServiceResult.Fail("", "This shift is no longer planned.");
        if (s.CheckedInAt is not null) return ServiceResult.Fail("", "This person checked in: check them out instead.");
        var clean = SaText.Clean(reason, ClinicDutyShift.NoteMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason for the absence.");
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        s.Status = ClinicShiftStatus.Absent;
        s.AbsenceReason = clean;
        s.UpdatedBy = kit.Actor();
        await Db.SaveChangesAsync(ct);
        if (replacementProfileId is { } rid)
        {
            var r = await Db.ClinicStaffProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == rid && p.IsActive, ct);
            if (r is null || r.Id == s.StaffProfileId) return ServiceResult.Fail("replacementProfileId", "Choose another active clinic staff member as the replacement.");
            if (await OverlapsAsync(r.Id, s.Date, s.StartsAt, s.EndsAt, null, ct)) return ServiceResult.Fail("replacementProfileId", "The replacement already has a shift at that time.");
            Db.ClinicDutyShifts.Add(new ClinicDutyShift
            {
                StaffProfileId = r.Id, Date = s.Date, StartsAt = s.StartsAt, EndsAt = s.EndsAt, ReplacesShiftId = s.Id, Note = "Replacement",
                CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
            });
        }
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, s.Id, "Absence recorded", replacementProfileId is null ? "No replacement" : "Replacement planned");
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> CancelShiftAsync(int shiftId, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StaffManage, ct);
        var s = await Db.ClinicDutyShifts.FirstOrDefaultAsync(x => x.Id == shiftId, ct);
        if (s is null || s.Status != ClinicShiftStatus.Planned || s.CheckedInAt is not null) return ServiceResult.Fail("", "Only a planned shift nobody checked in to can be cancelled.");
        s.Status = ClinicShiftStatus.Cancelled;
        s.Note = SaText.Clean(reason, ClinicDutyShift.NoteMaxLength) ?? s.Note;
        s.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, s.Id, "Shift cancelled", s.Note);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> CheckInAsync(int? shiftId, CancellationToken ct = default)
    {
        var manage = await kit.Clinic.HasAsync(ClinicPermission.StaffManage, ct);
        if (!manage) await kit.Clinic.EnsureAsync(ClinicPermission.DutyCheckIn, ct);
        var now = SchoolTime.Current.UtcNow;
        var today = SchoolTime.Current.Today;
        ClinicDutyShift? s;
        if (shiftId is { } id)
        {
            s = await Db.ClinicDutyShifts.Include(x => x.StaffProfile).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (s is null || s.Status != ClinicShiftStatus.Planned || s.CheckedInAt is not null) return ServiceResult.Fail("", "This shift cannot be checked in to (absent, cancelled or already checked in).");
            if (s.Date != today) return ServiceResult.Fail("", "Only today's shifts can be checked in to.");
            if (!manage && s.StaffProfile.StaffMemberId != kit.User.StaffId) return ServiceResult.Fail("", "You can only check yourself in.");
        }
        else
        {
            var me = await kit.MyProfileAsync(ct);
            if (me is null) return ServiceResult.Fail("", "Your account has no active clinic profile: ask the clinic manager to add you on Staff & duty.");
            s = await Db.ClinicDutyShifts.Where(x => x.StaffProfileId == me.Id && x.Date == today && x.Status == ClinicShiftStatus.Planned && x.CheckedInAt == null)
                .OrderBy(x => x.StartsAt).FirstOrDefaultAsync(ct);
            if (s is null)
            {
                var local = TimeOnly.FromDateTime(SchoolTime.Current.ToLocal(now));
                var close = (await Db.ClinicProfiles.AsNoTracking().Select(p => p.ClosesAt).FirstOrDefaultAsync(ct)) is { } c && c > local ? c : new TimeOnly(23, 59);
                s = new ClinicDutyShift
                {
                    StaffProfileId = me.Id, Date = today, StartsAt = local, EndsAt = close > local ? close : local.AddMinutes(1), Unplanned = true,
                    Note = "Checked in without a planned shift", CreatedBy = kit.Actor(),
                };
                Db.ClinicDutyShifts.Add(s);
            }
        }
        if (await Db.ClinicDutyShifts.AnyAsync(x => x.StaffProfileId == s.StaffProfileId && x.CheckedInAt != null && x.CheckedOutAt == null, ct))
            return ServiceResult.Fail("", "Already checked in: check out of the open shift first.");
        s.CheckedInAt = now;
        s.CheckedInBy = kit.Actor();
        s.UpdatedBy = kit.Actor();
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Already checked in: check out of the open shift first."); }
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, s.Id, "Checked in for duty", ClinicDayKit.Time(now));
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> CheckOutAsync(int shiftId, CancellationToken ct = default)
    {
        var manage = await kit.Clinic.HasAsync(ClinicPermission.StaffManage, ct);
        if (!manage) await kit.Clinic.EnsureAsync(ClinicPermission.DutyCheckIn, ct);
        var s = await Db.ClinicDutyShifts.Include(x => x.StaffProfile).FirstOrDefaultAsync(x => x.Id == shiftId, ct);
        if (s is null || s.CheckedInAt is null || s.CheckedOutAt is not null) return ServiceResult.Fail("", "This shift is not checked in.");
        if (!manage && s.StaffProfile.StaffMemberId != kit.User.StaffId) return ServiceResult.Fail("", "You can only check yourself out.");
        var now = SchoolTime.Current.UtcNow;
        s.CheckedOutAt = now;
        s.CheckedOutBy = kit.Actor();
        s.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, s.Id, "Checked out", ClinicDayKit.Time(now));
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }
}
