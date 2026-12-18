using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ Phase 1f: owner control (15 Dec 2026)
//
// The owner's directive of 15 December 2026 makes the school's own Super Admin the final business decision-maker for Health &
// Clinic. These services turn the decisions that were open (O6, O7, O9, the controlled-medicine procedure) into settings the
// Super Admin controls, give the Super Admin a secure, audited way to hold explicit clinical permissions, and add the medicine
// catalogue. Security controls (verified sign-in, explicit permissions, consent checks, encryption, logging) are unchanged.

/// <summary>A part of the clinic the school can switch off (Settings → Workflows). Numbers are stored: never reuse one.</summary>
public enum ClinicFeature
{
    Medications = 1,
    StandingOrders = 2,
    Injuries = 3,
    SickLeave = 4,
    EmergencyCards = 5,
    StaffNotices = 6,
    Reports = 7,
}

/// <summary>O6, decided by the owner: what accepting a medical certificate does to its attendance excuse. Numbers are stored.</summary>
public enum ExcuseApprovalMode
{
    /// <summary>The excuse waits; the Super Admin approves or rejects it on Attendance → Excuses (a second step the school can choose).</summary>
    SuperAdminReview = 1,

    /// <summary>Accepting the certificate approves the excuse at once, recorded as decided by the certificate's reviewer (the default).</summary>
    ApproveOnAcceptance = 2,
}

/// <summary>Who must take part when a controlled medicine is given (owner's setting). Numbers are stored.</summary>
public enum ControlledWitnessMode
{
    /// <summary>The giver alone, with the locked-store check.</summary>
    None = 1,

    /// <summary>A second staff member witnesses the dose and is named on the record.</summary>
    StaffWitness = 2,
}

/// <summary>The school's clinic workflow settings (Settings → Workflows). Absent values take the defaults below.</summary>
public sealed record ClinicWorkflow(
    ExcuseApprovalMode ExcuseMode,
    bool ControlledEnabled,
    ControlledWitnessMode ControlledWitness,
    bool CatalogueOnly,
    IReadOnlySet<ClinicFeature> FeaturesOff,
    IReadOnlySet<ClinicAlert> AlertsOff,
    int BoardRefreshSeconds,
    bool VisitClearsLessonAlerts = true)
{
    public const int DefaultBoardRefreshSeconds = 30;
    public const int MinBoardRefreshSeconds = 10;
    public const int MaxBoardRefreshSeconds = 300;

    /// <summary>
    /// The defaults (owner directive, 15 Dec 2026: efficient by default, no second-person step unless the school chooses one): an
    /// accepted certificate approves its excuse; controlled medicines can be given by holders of permission 36 with the store check.
    /// </summary>
    public static readonly ClinicWorkflow Default = new(ExcuseApprovalMode.ApproveOnAcceptance, true, ControlledWitnessMode.None, false,
        new HashSet<ClinicFeature>(), new HashSet<ClinicAlert>(), DefaultBoardRefreshSeconds);

    public bool IsOn(ClinicFeature feature) => !FeaturesOff.Contains(feature);
    public bool AlertOn(ClinicAlert alert) => !AlertsOff.Contains(alert);
}

/// <summary>The in-app attention notices on the clinic overview (THRYD sends no e-mail or SMS). Numbers are stored.</summary>
public enum ClinicAlert
{
    MedicationErrorsOpen = 1,
    InjuriesToReview = 2,
    CertificatesToReview = 3,
    AwaitingPickup = 4,
    ExcusesWaiting = 5,
    DosesDue = 6,
}

public static class ClinicWorkflowLabels
{
    public static string Feature(ClinicFeature f) => f switch
    {
        ClinicFeature.Medications => "Medicines (orders, doses, medication errors)",
        ClinicFeature.StandingOrders => "Standing orders",
        ClinicFeature.Injuries => "Injury reports",
        ClinicFeature.SickLeave => "Sick-leave certificates",
        ClinicFeature.EmergencyCards => "Emergency cards",
        ClinicFeature.StaffNotices => "Staff safety notices",
        ClinicFeature.Reports => "Reports",
        _ => f.ToString(),
    };

    public static string Alert(ClinicAlert a) => a switch
    {
        ClinicAlert.MedicationErrorsOpen => "Medication errors open",
        ClinicAlert.InjuriesToReview => "Injury reports to review",
        ClinicAlert.CertificatesToReview => "Certificates to review",
        ClinicAlert.AwaitingPickup => "Students waiting for collection",
        ClinicAlert.ExcusesWaiting => "Attendance excuses waiting (Super Admin)",
        ClinicAlert.DosesDue => "Scheduled doses not yet recorded",
        _ => a.ToString(),
    };

    public static string ExcuseMode(ExcuseApprovalMode m) => m switch
    {
        ExcuseApprovalMode.ApproveOnAcceptance => "Accepting a certificate approves its excuse",
        _ => "The Super Admin approves each excuse",
    };

    public static string Witness(ControlledWitnessMode m) => m switch
    {
        ControlledWitnessMode.StaffWitness => "A second staff member witnesses each dose",
        _ => "The giver alone, with the locked-store check",
    };

    public static string FeatureOff(ClinicFeature f) =>
        $"{Feature(f)} is switched off for this school. A clinic setup manager can switch it on in Health & Clinic → Settings → Workflows.";
}

/// <summary>Which feature a permission belongs to (core permissions such as visits and profiles belong to none and cannot be switched off).</summary>
public static class ClinicFeatureMap
{
    public static IEnumerable<ClinicFeature> FeaturesOf(ClinicPermission p) => p switch
    {
        ClinicPermission.MedicationsAdminister or ClinicPermission.MedicationsAuthorize or ClinicPermission.MedicationsOverride
            or ClinicPermission.MedicationErrorsReport or ClinicPermission.MedicationErrorsReview or ClinicPermission.MedicationsControlledAdminister
            => [ClinicFeature.Medications],
        ClinicPermission.StandingOrdersManage => [ClinicFeature.Medications, ClinicFeature.StandingOrders],
        ClinicPermission.InjuriesReport or ClinicPermission.InjuriesReview => [ClinicFeature.Injuries],
        ClinicPermission.SickLeaveReceive or ClinicPermission.SickLeaveReview => [ClinicFeature.SickLeave],
        ClinicPermission.EmergencyCardsPrint => [ClinicFeature.EmergencyCards],
        ClinicPermission.StaffNoticesManage => [ClinicFeature.StaffNotices],
        ClinicPermission.ReportsView or ClinicPermission.ReportsExport => [ClinicFeature.Reports],
        _ => [],
    };

    /// <summary>The first switched-off feature the permission needs, or null when it is available.</summary>
    public static ClinicFeature? OffFeature(ClinicPermission p, ClinicWorkflow w) =>
        FeaturesOf(p).Cast<ClinicFeature?>().FirstOrDefault(f => !w.IsOn(f!.Value));
}

/// <summary>Reads the workflow settings once per request (no permission check: the clinic's own services read them).</summary>
public interface IClinicWorkflowStore
{
    Task<ClinicWorkflow> GetAsync(CancellationToken ct = default);
}

public sealed class ClinicWorkflowStore(SchoolDbContext db) : IClinicWorkflowStore
{
    public const string ExcuseModeKey = "HealthClinic.Workflow.ExcuseMode";
    public const string ControlledKey = "HealthClinic.Workflow.Controlled";
    public const string WitnessKey = "HealthClinic.Workflow.ControlledWitness";
    public const string CatalogueOnlyKey = "HealthClinic.Workflow.CatalogueOnly";
    public const string FeaturesOffKey = "HealthClinic.Workflow.FeaturesOff";
    public const string AlertsOffKey = "HealthClinic.Workflow.AlertsOff";
    public const string BoardRefreshKey = "HealthClinic.Workflow.BoardRefreshSeconds";

    /// <summary>"off" stops a clinic visit from clearing lesson-absence alerts (blueprint §7 E.3; on by default). Read by AttendanceAlertService.</summary>
    public const string LessonAlertsKey = "HealthClinic.Workflow.VisitClearsLessonAlerts";
    public const string Off = "off";
    public const string On = "on";

    public static readonly string[] Keys = [ExcuseModeKey, ControlledKey, WitnessKey, CatalogueOnlyKey, FeaturesOffKey, AlertsOffKey, BoardRefreshKey, LessonAlertsKey];

    private ClinicWorkflow? _cached;

    public async Task<ClinicWorkflow> GetAsync(CancellationToken ct = default)
    {
        if (_cached is not null) return _cached;
        var values = await db.Settings.AsNoTracking().Where(s => Keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        var excuse = Parse<ExcuseApprovalMode>(values.GetValueOrDefault(ExcuseModeKey)) ?? ClinicWorkflow.Default.ExcuseMode;
        var witness = Parse<ControlledWitnessMode>(values.GetValueOrDefault(WitnessKey)) ?? ControlledWitnessMode.None;
        var refresh = int.TryParse(values.GetValueOrDefault(BoardRefreshKey), NumberStyles.None, CultureInfo.InvariantCulture, out var r)
            && r is >= ClinicWorkflow.MinBoardRefreshSeconds and <= ClinicWorkflow.MaxBoardRefreshSeconds ? r : ClinicWorkflow.DefaultBoardRefreshSeconds;
        // Controlled medicines: on unless switched off ("off"); "on" from an earlier save also means on.
        return _cached = new ClinicWorkflow(excuse, values.GetValueOrDefault(ControlledKey) != Off, witness, values.GetValueOrDefault(CatalogueOnlyKey) == On,
            ParseSet<ClinicFeature>(values.GetValueOrDefault(FeaturesOffKey)), ParseSet<ClinicAlert>(values.GetValueOrDefault(AlertsOffKey)), refresh,
            values.GetValueOrDefault(LessonAlertsKey) != Off);
    }

    /// <summary>Forget the cached values (after a save in the same request).</summary>
    public void Reset() => _cached = null;

    private static T? Parse<T>(string? v) where T : struct, Enum =>
        int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && Enum.IsDefined(typeof(T), n) ? (T)Enum.ToObject(typeof(T), n) : null;

    private static HashSet<T> ParseSet<T>(string? v) where T : struct, Enum =>
        (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse<T>).Where(x => x is not null).Select(x => x!.Value).ToHashSet();

    public static string? Join<T>(IEnumerable<T> values) where T : struct, Enum
    {
        var list = values.Distinct().Select(v => Convert.ToInt32(v, CultureInfo.InvariantCulture)).OrderBy(v => v).ToList();
        return list.Count == 0 ? null : string.Join(",", list.Select(v => v.ToString(CultureInfo.InvariantCulture)));
    }
}

// ============================================================================ the Super Admin's own explicit clinical permissions

public sealed record OwnerGrantRow(int Id, int Permission, string Name, string Group, string Reason, DateTime GrantedAt, string GrantedBy,
    DateTime? RevokedAt, string? RevokedBy, string? RevokedReason, string Account);

public interface IClinicOwnerAccessService
{
    /// <summary>
    /// The own-access grants Super Admin accounts gave themselves before 16 Dec 2026, newest first (the access log's oversight
    /// list; empty without AccessLogView). They are kept as history only: since the owner decision of 16 Dec 2026 the Super Admin
    /// holds every clinic permission automatically (<see cref="ClinicAccess"/>), so these rows no longer give or take anything.
    /// </summary>
    Task<IReadOnlyList<OwnerGrantRow>> OversightAsync(int take = 100, CancellationToken ct = default);
}

/// <summary>
/// History of the former "your own clinical access" grants (<see cref="ClinicAccountGrant"/>, Phase 1f, 15–16 Dec 2026). Nothing is
/// granted or removed here any more: the Super Admin role itself holds every clinic permission, and the rows are never deleted.
/// </summary>
public sealed class ClinicOwnerAccessService(SchoolDbContext db, IClinicAccess clinic) : IClinicOwnerAccessService
{
    public const string RecordType = "ClinicAccountGrant";

    public async Task<IReadOnlyList<OwnerGrantRow>> OversightAsync(int take = 100, CancellationToken ct = default)
    {
        if (!await clinic.HasAsync(ClinicPermission.AccessLogView, ct)) return [];
        var rows = await db.ClinicAccountGrants.AsNoTracking().OrderByDescending(g => g.RevokedAt ?? g.GrantedAt).Take(take)
            .Select(g => new { g, Account = db.Users.Where(u => u.Id == g.AccountId).Select(u => u.Email ?? u.UserName).FirstOrDefault() }).ToListAsync(ct);
        return rows.Select(r =>
        {
            var info = ClinicCatalog.Catalog.Find(r.g.Permission);
            return new OwnerGrantRow(r.g.Id, r.g.Permission, info?.Name ?? $"Permission {r.g.Permission}", info?.Group ?? "", r.g.Reason, r.g.GrantedAt, r.g.GrantedBy,
                r.g.RevokedAt, r.g.RevokedBy, r.g.RevokedReason, r.Account ?? "Removed account");
        }).ToList();
    }
}

// ============================================================================ workflow settings page

public sealed class ClinicWorkflowForm
{
    public ExcuseApprovalMode ExcuseMode { get; set; } = ClinicWorkflow.Default.ExcuseMode;
    public bool ControlledEnabled { get; set; } = ClinicWorkflow.Default.ControlledEnabled;
    public ControlledWitnessMode ControlledWitness { get; set; } = ControlledWitnessMode.None;
    public bool CatalogueOnly { get; set; }

    /// <summary>The features that stay on (unticked = switched off).</summary>
    public List<ClinicFeature> FeaturesOn { get; set; } = [];

    /// <summary>The overview notices that are shown.</summary>
    public List<ClinicAlert> AlertsOn { get; set; } = [];
    public int? BoardRefreshSeconds { get; set; }

    /// <summary>A lesson absence that overlaps the student's clinic visit raises no "absent from a lesson" alert.</summary>
    public bool VisitClearsLessonAlerts { get; set; }
}

public sealed record ClinicPermissionHolders(string Permission, int Count);

public sealed class ClinicWorkflowPage
{
    public required ClinicWorkflow Current { get; init; }
    public required ClinicWorkflowForm Form { get; init; }
    public required int ActiveMedicines { get; init; }
    public required int ControlledMedicines { get; init; }

    /// <summary>Report access at a glance: how many people hold each report permission (staff grants and Super Admin accounts).</summary>
    public required IReadOnlyList<ClinicPermissionHolders> ReportAccess { get; init; }
}

public interface IClinicWorkflowSettingsService
{
    Task<ClinicWorkflowPage> PageAsync(ClinicWorkflowForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(ClinicWorkflowForm form, CancellationToken ct = default);
}

/// <summary>
/// Health &amp; Clinic → Settings → Workflows (SetupManage, which the verified Super Admin always holds). The owner's choices for
/// attendance excuses (O6), controlled medicines, the medicine catalogue, which parts of the clinic are switched on, the overview's
/// attention notices and the board's refresh. Every change is written to the module activity log (setting names only).
/// </summary>
public sealed class ClinicWorkflowSettingsService(SchoolDbContext db, IClinicAccess clinic, IClinicWorkflowStore store, IModuleActivityLog activity)
    : IClinicWorkflowSettingsService
{
    public const string RecordType = "ClinicWorkflow";

    public async Task<ClinicWorkflowPage> PageAsync(ClinicWorkflowForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var w = await store.GetAsync(ct);
        var meds = await db.ClinicMedicines.AsNoTracking().Where(m => m.IsActive).Select(m => m.IsControlled).ToListAsync(ct);
        var reportPermissions = new[] { (int)ClinicPermission.ReportsView, (int)ClinicPermission.ReportsExport };
        var staff = await db.ModuleAccessGrants.AsNoTracking().Where(g => g.Module == ErpModule.HealthClinic && g.RevokedAt == null && reportPermissions.Contains(g.Permission))
            .GroupBy(g => g.Permission).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var owners = await db.ClinicAccountGrants.AsNoTracking().Where(g => g.RevokedAt == null && reportPermissions.Contains(g.Permission))
            .GroupBy(g => g.Permission).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var access = reportPermissions.Select(p => new ClinicPermissionHolders(ClinicCatalog.Catalog.Find(p)!.Name,
            (staff.FirstOrDefault(s => s.Key == p)?.Count ?? 0) + (owners.FirstOrDefault(s => s.Key == p)?.Count ?? 0))).ToList();
        return new ClinicWorkflowPage
        {
            Current = w,
            ActiveMedicines = meds.Count,
            ControlledMedicines = meds.Count(c => c),
            ReportAccess = access,
            Form = posted ?? new ClinicWorkflowForm
            {
                ExcuseMode = w.ExcuseMode, ControlledEnabled = w.ControlledEnabled, ControlledWitness = w.ControlledWitness, CatalogueOnly = w.CatalogueOnly,
                FeaturesOn = Enum.GetValues<ClinicFeature>().Where(w.IsOn).ToList(), AlertsOn = Enum.GetValues<ClinicAlert>().Where(w.AlertOn).ToList(),
                BoardRefreshSeconds = w.BoardRefreshSeconds, VisitClearsLessonAlerts = w.VisitClearsLessonAlerts,
            },
        };
    }

    public async Task<ServiceResult> SaveAsync(ClinicWorkflowForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.ExcuseMode)) result.AddError(nameof(form.ExcuseMode), "Choose how attendance excuses are approved.");
        if (!Enum.IsDefined(form.ControlledWitness)) result.AddError(nameof(form.ControlledWitness), "Choose who takes part when a controlled medicine is given.");
        if (form.FeaturesOn.Any(f => !Enum.IsDefined(f)) || form.AlertsOn.Any(a => !Enum.IsDefined(a))) result.AddError("", "Choose from the lists.");
        if (form.BoardRefreshSeconds is { } s && s is < ClinicWorkflow.MinBoardRefreshSeconds or > ClinicWorkflow.MaxBoardRefreshSeconds)
            result.AddError(nameof(form.BoardRefreshSeconds), $"Enter {ClinicWorkflow.MinBoardRefreshSeconds}–{ClinicWorkflow.MaxBoardRefreshSeconds} seconds, or leave it empty for {ClinicWorkflow.DefaultBoardRefreshSeconds}.");
        if (form.CatalogueOnly && !await db.ClinicMedicines.AnyAsync(m => m.IsActive, ct))
            result.AddError(nameof(form.CatalogueOnly), "Add at least one medicine to the catalogue before requiring it for every order.");
        if (!result.Succeeded) return result;

        var values = new Dictionary<string, string?>
        {
            [ClinicWorkflowStore.ExcuseModeKey] = form.ExcuseMode == ClinicWorkflow.Default.ExcuseMode ? null : ((int)form.ExcuseMode).ToString(CultureInfo.InvariantCulture),
            [ClinicWorkflowStore.ControlledKey] = form.ControlledEnabled ? null : ClinicWorkflowStore.Off,
            [ClinicWorkflowStore.WitnessKey] = form.ControlledWitness == ControlledWitnessMode.None ? null : ((int)form.ControlledWitness).ToString(CultureInfo.InvariantCulture),
            [ClinicWorkflowStore.CatalogueOnlyKey] = form.CatalogueOnly ? ClinicWorkflowStore.On : null,
            [ClinicWorkflowStore.FeaturesOffKey] = ClinicWorkflowStore.Join(Enum.GetValues<ClinicFeature>().Except(form.FeaturesOn)),
            [ClinicWorkflowStore.AlertsOffKey] = ClinicWorkflowStore.Join(Enum.GetValues<ClinicAlert>().Except(form.AlertsOn)),
            [ClinicWorkflowStore.BoardRefreshKey] = form.BoardRefreshSeconds is { } r && r != ClinicWorkflow.DefaultBoardRefreshSeconds ? r.ToString(CultureInfo.InvariantCulture) : null,
            [ClinicWorkflowStore.LessonAlertsKey] = form.VisitClearsLessonAlerts ? null : ClinicWorkflowStore.Off,
        };
        var rows = await db.Settings.Where(x => ClinicWorkflowStore.Keys.Contains(x.Key)).ToListAsync(ct);
        var changed = new List<string>();
        foreach (var (key, value) in values)
        {
            var row = rows.FirstOrDefault(r => r.Key == key);
            if (row?.Value == value) continue;
            changed.Add(key.Replace("HealthClinic.Workflow.", "", StringComparison.Ordinal));
            if (row is null) db.Settings.Add(new AppSetting { Key = key, Value = value, UpdatedAt = SchoolTime.Current.UtcNow });
            else { row.Value = value; row.UpdatedAt = SchoolTime.Current.UtcNow; }
        }
        if (changed.Count == 0) return ServiceResult.Ok();
        activity.Add(ErpModule.HealthClinic, RecordType, 0, "Workflow settings changed", string.Join(", ", changed));
        await db.SaveChangesAsync(ct);
        (store as ClinicWorkflowStore)?.Reset();
        return ServiceResult.Ok();
    }
}

// ============================================================================ the medicine catalogue

public sealed class ClinicMedicineForm
{
    public int? Id { get; set; }
    [StringLength(ClinicMedicine.NameMaxLength)] public string? Name { get; set; }
    [StringLength(ClinicMedicine.ShortMaxLength)] public string? Strength { get; set; }
    [StringLength(ClinicMedicine.ShortMaxLength)] public string? Form { get; set; }
    [StringLength(ClinicMedicine.ShortMaxLength)] public string? Route { get; set; }
    [StringLength(ClinicMedicine.ShortMaxLength)] public string? AllergyClass { get; set; }
    public bool IsControlled { get; set; }
    [StringLength(ClinicMedicine.NoteMaxLength)] public string? Note { get; set; }

    // Phase 2: product details and the school doctor's limits (never filled by THRYD).
    [StringLength(ClinicMedicine.NameMaxLength)] public string? BrandName { get; set; }
    [StringLength(ClinicMedicine.NameMaxLength)] public string? ActiveIngredient { get; set; }
    public MedicineCategory? Category { get; set; }
    public MedicationStorage? Storage { get; set; }
    public bool IsAntibiotic { get; set; }
    [StringLength(ClinicMedicationOrder.UnitMaxLength)] public string? DoseUnit { get; set; }
    public decimal? MaxSingleDose { get; set; }
    public decimal? MaxDailyDose { get; set; }
    public int? MinIntervalMinutes { get; set; }
    public decimal? MinimumStock { get; set; }
}

public sealed record ClinicMedicineRow(int Id, string Name, string? Strength, string Form, string? Route, string? AllergyClass, bool IsControlled, bool IsActive, string? Note,
    int Orders, int StandingOrders)
{
    public ClinicMedicine? Entity { get; init; }

    public string Label => $"{Name}{(Strength is null ? "" : " " + Strength)} · {Form}{(IsControlled ? " · controlled" : "")}";
}

public sealed class ClinicMedicinesPage
{
    public required IReadOnlyList<ClinicMedicineRow> Medicines { get; init; }
    public required ClinicMedicineForm Form { get; init; }
    public required bool CanManage { get; init; }
    public required bool CatalogueOnly { get; init; }
}

public interface IClinicMedicineCatalog
{
    Task<ClinicMedicinesPage> PageAsync(ClinicMedicineForm? posted = null, int? editId = null, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(ClinicMedicineForm form, CancellationToken ct = default);
    Task<ServiceResult> SetActiveAsync(int id, bool active, CancellationToken ct = default);

    /// <summary>The active entries for an order form (callers check their own permission first).</summary>
    Task<IReadOnlyList<ClinicMedicineRow>> ActiveAsync(CancellationToken ct = default);
}

/// <summary>
/// Health &amp; Clinic → Settings → Medicine catalogue. The school's approved medicines (product only: no dose, protocol or stock).
/// Managed with SetupManage or StandingOrdersManage; read by anyone who records orders. Deactivated, never deleted; an entry already
/// used by an order keeps its name, strength and form so the orders stay true to what was chosen.
/// </summary>
public sealed class ClinicMedicineCatalog(SchoolDbContext db, IClinicAccess clinic, IClinicWorkflowStore workflow, ICurrentUser user, IModuleActivityLog activity)
    : IClinicMedicineCatalog
{
    public const string RecordType = "ClinicMedicine";
    private static readonly ClinicPermission[] Managers = [ClinicPermission.SetupManage, ClinicPermission.StandingOrdersManage];
    private static readonly ClinicPermission[] Readers =
        [ClinicPermission.SetupManage, ClinicPermission.StandingOrdersManage, ClinicPermission.MedicationsAuthorize, ClinicPermission.MedicationsAdminister];

    public async Task<ClinicMedicinesPage> PageAsync(ClinicMedicineForm? posted = null, int? editId = null, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Readers);
        var rows = await RowsAsync(false, ct);
        var form = posted;
        if (form is null && editId is { } id && rows.FirstOrDefault(r => r.Id == id) is { } r)
            form = new ClinicMedicineForm
            {
                Id = r.Id, Name = r.Name, Strength = r.Strength, Form = r.Form, Route = r.Route, AllergyClass = r.AllergyClass, IsControlled = r.IsControlled, Note = r.Note,
                BrandName = r.Entity?.BrandName, ActiveIngredient = r.Entity?.ActiveIngredient, Category = r.Entity?.Category, Storage = r.Entity?.Storage,
                IsAntibiotic = r.Entity?.IsAntibiotic ?? false, DoseUnit = r.Entity?.DoseUnit, MaxSingleDose = r.Entity?.MaxSingleDose, MaxDailyDose = r.Entity?.MaxDailyDose,
                MinIntervalMinutes = r.Entity?.MinIntervalMinutes, MinimumStock = r.Entity?.MinimumStock,
            };
        return new ClinicMedicinesPage
        {
            Medicines = rows, Form = form ?? new ClinicMedicineForm(), CanManage = await clinic.HasAnyAsync(ct, Managers),
            CatalogueOnly = (await workflow.GetAsync(ct)).CatalogueOnly,
        };
    }

    public async Task<IReadOnlyList<ClinicMedicineRow>> ActiveAsync(CancellationToken ct = default) => await RowsAsync(true, ct);

    private async Task<List<ClinicMedicineRow>> RowsAsync(bool activeOnly, CancellationToken ct)
    {
        var q = db.ClinicMedicines.AsNoTracking();
        if (activeOnly) q = q.Where(m => m.IsActive);
        var rows = await q.OrderByDescending(m => m.IsActive).ThenBy(m => m.Name).ThenBy(m => m.Strength)
            .Select(m => new { m, Orders = db.MedicationAuthorizations.Count(o => o.MedicineId == m.Id) + db.ClinicMedicationOrders.Count(o => o.MedicineId == m.Id),
                Standing = db.StandingOrders.Count(s => s.MedicineId == m.Id) }).ToListAsync(ct);
        return rows.Select(x => new ClinicMedicineRow(x.m.Id, x.m.Name, x.m.Strength, x.m.Form, x.m.Route, x.m.AllergyClass, x.m.IsControlled, x.m.IsActive, x.m.Note,
            x.Orders, x.Standing) { Entity = x.m }).ToList();
    }

    public async Task<ServiceResult> SaveAsync(ClinicMedicineForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Managers);
        var result = new ServiceResult();
        var name = SaText.Clean(form.Name, ClinicMedicine.NameMaxLength);
        var dosageForm = SaText.Clean(form.Form, ClinicMedicine.ShortMaxLength);
        var strength = SaText.Clean(form.Strength, ClinicMedicine.ShortMaxLength);
        if (name is null) result.AddError(nameof(form.Name), "Enter the medicine's name (generic or brand, as the school buys it).");
        if (dosageForm is null) result.AddError(nameof(form.Form), "Enter the form (for example tablet, syrup, inhaler).");
        if (form.Category is { } cat && !Enum.IsDefined(cat)) result.AddError(nameof(form.Category), "Choose the category from the list.");
        if (form.Storage is { } st && !Enum.IsDefined(st)) result.AddError(nameof(form.Storage), "Choose the storage from the list.");
        var unit = SaText.Clean(form.DoseUnit, ClinicMedicationOrder.UnitMaxLength);
        if ((form.MaxSingleDose is not null || form.MaxDailyDose is not null) && unit is null)
            result.AddError(nameof(form.DoseUnit), "Give the unit the dose limits are written in (for example mg or ml).");
        if (form.MaxSingleDose is <= 0) result.AddError(nameof(form.MaxSingleDose), "A maximum single dose must be above zero, or left empty.");
        if (form.MaxDailyDose is <= 0) result.AddError(nameof(form.MaxDailyDose), "A maximum daily dose must be above zero, or left empty.");
        if (form.MaxSingleDose is { } ms && form.MaxDailyDose is { } md && md < ms) result.AddError(nameof(form.MaxDailyDose), "The daily maximum cannot be below the single maximum.");
        if (form.MinIntervalMinutes is < 1 or > 10080) result.AddError(nameof(form.MinIntervalMinutes), "The minimum interval must be between 1 and 10,080 minutes, or left empty.");
        if (form.MinimumStock is < 0) result.AddError(nameof(form.MinimumStock), "The minimum stock cannot be negative.");
        if (!result.Succeeded) return result;
        if (await db.ClinicMedicines.AnyAsync(m => m.Id != form.Id && m.Name == name && m.Strength == strength && m.Form == dosageForm, ct))
            return ServiceResult.Fail(nameof(form.Name), "This medicine, strength and form is already on the list.");

        ClinicMedicine? m;
        if (form.Id is { } id)
        {
            m = await db.ClinicMedicines.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (m is null) return ServiceResult.Fail("", "This medicine is no longer on the list.");
            var used = await db.MedicationAuthorizations.AnyAsync(o => o.MedicineId == id, ct) || await db.StandingOrders.AnyAsync(s => s.MedicineId == id, ct)
                || await db.ClinicMedicationOrders.AnyAsync(o => o.MedicineId == id, ct);
            // What orders were written for stays as chosen: name, strength and form are fixed once an order uses the entry.
            if (used && (m.Name != name || m.Strength != strength || m.Form != dosageForm))
                return ServiceResult.Fail(nameof(form.Name), "Orders already use this entry, so its name, strength and form cannot change. Deactivate it and add a new entry.");
            if (used && m.IsControlled && !form.IsControlled)
                return ServiceResult.Fail(nameof(form.IsControlled), "Orders already use this entry as a controlled medicine. Deactivate it and add a new entry instead.");
        }
        else
        {
            m = new ClinicMedicine { CreatedBy = Actor() };
            db.ClinicMedicines.Add(m);
        }
        m.Name = name!;
        m.Strength = strength;
        m.Form = dosageForm!;
        m.Route = SaText.Clean(form.Route, ClinicMedicine.ShortMaxLength);
        m.AllergyClass = SaText.Clean(form.AllergyClass, ClinicMedicine.ShortMaxLength);
        m.IsControlled = form.IsControlled;
        m.Note = SaText.Clean(form.Note, ClinicMedicine.NoteMaxLength);
        m.BrandName = SaText.Clean(form.BrandName, ClinicMedicine.NameMaxLength);
        m.ActiveIngredient = SaText.Clean(form.ActiveIngredient, ClinicMedicine.NameMaxLength);
        m.Category = form.Category;
        m.Storage = form.Storage;
        m.IsAntibiotic = form.IsAntibiotic || form.Category == MedicineCategory.Antibiotic;
        m.DoseUnit = unit;
        m.MaxSingleDose = form.MaxSingleDose;
        m.MaxDailyDose = form.MaxDailyDose;
        m.MinIntervalMinutes = form.MinIntervalMinutes;
        m.MinimumStock = form.MinimumStock;
        m.UpdatedBy = Actor();
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail(nameof(form.Name), "This medicine, strength and form is already on the list."); }
        activity.Add(ErpModule.HealthClinic, RecordType, m.Id, form.Id is null ? "Medicine added" : "Medicine changed", m.Name);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(m.Id);
    }

    public async Task<ServiceResult> SetActiveAsync(int id, bool active, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Managers);
        var m = await db.ClinicMedicines.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m is null) return ServiceResult.Fail("", "This medicine is no longer on the list.");
        if (m.IsActive == active) return ServiceResult.Ok(id);
        if (!active && (await workflow.GetAsync(ct)).CatalogueOnly && !await db.ClinicMedicines.AnyAsync(x => x.Id != id && x.IsActive, ct))
            return ServiceResult.Fail("", "This is the last active medicine while orders must come from the catalogue. Switch that setting off first.");
        m.IsActive = active;
        m.UpdatedBy = Actor();
        activity.Add(ErpModule.HealthClinic, RecordType, m.Id, active ? "Medicine reactivated" : "Medicine deactivated", m.Name);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(id);
    }

    private string? Actor() => ModuleActivityLog.Cut(user.AccountName(), ClinicMedicine.ActorMaxLength);
}

// ============================================================================ real-data readiness (technical checks and legal items)

public enum ReadinessState { Done = 1, Open = 2, Owner = 3 }

public sealed record ReadinessItem(string Code, string Title, ReadinessState State, string Detail, string? Link = null, string? LinkText = null);

public sealed class ClinicReadinessPage
{
    public required bool RecordsLocked { get; init; }
    public required bool RealDataApproved { get; init; }
    /// <summary>Real data is approved, but this server has no production key: records are locked for that reason.</summary>
    public bool KeysMissing { get; init; }
    public required bool Synthetic { get; init; }
    public required IReadOnlyList<ReadinessItem> Technical { get; init; }
    public required IReadOnlyList<ReadinessItem> Legal { get; init; }
    /// <summary>The clinic day's operational setup: what is configured, and what a named person (school, doctor, provider) must still enter.</summary>
    public IReadOnlyList<ReadinessItem> Operational { get; init; } = [];
}

public interface IClinicReadinessService
{
    Task<ClinicReadinessPage> PageAsync(CancellationToken ct = default);
}

/// <summary>
/// Health &amp; Clinic → Settings → Readiness (SetupManage). What THRYD checks itself for real medical data (key ring, sign-in,
/// Data Protection keys, individual Super Admin accounts, clinic area, document classification) and the legal and governance items
/// it cannot check, which are the school's responsibility and are never shown as done. It changes nothing: real data is a
/// configuration step (<c>HealthClinic:RealDataApproved</c>), which the application refuses without the production key ring.
/// </summary>
public sealed class ClinicReadinessService(SchoolDbContext db, IClinicAccess clinic, IOptionsMonitor<HealthClinicOptions> options,
    IOptionsMonitor<AccountOptions> accounts, IClinicKeyRing keys, IConfiguration configuration, IClinicSettingsService settings,
    IEnumerable<IGuardianMessageProvider> providers) : IClinicReadinessService
{
    public async Task<ClinicReadinessPage> PageAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var o = options.CurrentValue;
        var shared = accounts.CurrentValue.SuperAdminEmail.Trim().ToUpperInvariant();
        var individualSuperAdmins = await (from u in db.Users
                                           join ur in db.UserRoles on u.Id equals ur.UserId
                                           join r in db.Roles on ur.RoleId equals r.Id
                                           where r.Name == AppRoles.SuperAdmin && !u.IsDisabled && u.StaffMemberId != null && u.StudentId == null
                                                 && u.NormalizedEmail != shared && u.NormalizedUserName != shared
                                                 && db.StaffMembers.Any(s => s.Id == u.StaffMemberId && s.ArchivedAt == null)
                                           select u.Id).Distinct().CountAsync(ct);
        var unassessed = await db.StudentDocumentTypes.CountAsync(t => t.IsHealthDocument == null, ct);
        var area = await settings.GetAsync(ct);
        var keyState = keys switch
        {
            _ when o.RealDataApproved && o.ProductionKeysMissing => (ReadinessState.Open, "Real data is approved, but no production key is installed on this server (HealthClinic:KeyRing is not configured or its folder holds no key): records stay locked and nothing is encrypted or stored. Install the key ring and restart. Never run clinic-keyring init where encrypted values exist (docs/erp/sql/HealthClinic_encrypted_values_scan.sql)."),
            ProductionClinicKeyRing => (ReadinessState.Done, "The certificate-wrapped production key ring is configured and was read at startup."),
            UnavailableClinicKeyRing => (ReadinessState.Open, "No clinic key is loaded (records locked). Configure HealthClinic:KeyRing and run clinic-keyring init (checklist §3.2)."),
            _ when keys.IsDevelopmentKey => (ReadinessState.Open, "The development key is in use (synthetic databases only). Real data needs the production key ring."),
            _ => (ReadinessState.Open, "Not configured."),
        };
        var dataProtection = !string.IsNullOrWhiteSpace(configuration["DataProtection:KeyDirectory"]);
        var technical = new List<ReadinessItem>
        {
            new("G9", "Sign-in required", accounts.CurrentValue.RequireAuthentication ? ReadinessState.Done : ReadinessState.Open,
                accounts.CurrentValue.RequireAuthentication ? "Authentication:Enabled is true; the clinic refuses every unverified request." : "Set Authentication:Enabled=true."),
            new("G6", "Production clinic key ring", keyState.Item1, keyState.Item2),
            new("D14", "Data Protection key ring", dataProtection || OperatingSystem.IsWindows() ? ReadinessState.Done : ReadinessState.Open,
                dataProtection ? "DataProtection:KeyDirectory is set."
                : OperatingSystem.IsWindows() ? "The default key store is used: on this Windows server the sign-in keys persist in the account's profile, protected by DPAPI. Set DataProtection:KeyDirectory only when moving to another host (checklist §3.1)."
                : "Not set: sign-in cookies use the default key store (checklist §3.1)."),
            new("G15", "Individual Super Admin account", individualSuperAdmins > 0 ? ReadinessState.Done : ReadinessState.Open,
                individualSuperAdmins > 0 ? $"{individualSuperAdmins} Super Admin account(s) belong to one person." :
                "Only the shared Super Admin account exists. The Super Admin role holds every clinic permission, so the clinic works with it; break-glass on real data needs a personal account: give your own staff account the Super Admin role on the Accounts page."),
            new("G7", "Document types classified", unassessed == 0 ? ReadinessState.Done : ReadinessState.Open,
                unassessed == 0 ? "Every document type has a health classification." : $"{unassessed} document type(s) are not assessed: their uploads are refused until classified (Settings)."),
            new("Setup", "Clinic area", area.ClinicAreaValid ? ReadinessState.Done : ReadinessState.Open,
                area.ClinicAreaValid ? $"{area.ClinicAreaName}." : "Choose an active Floor Management Nurse room (Settings → Clinic settings)."),
            new("G14", "Independent cryptographic review", ReadinessState.Owner, "Recommended, not a lock: a reviewer independent of the implementer reviews ClinicCrypto, ClinicKeyRings and the key procedures (checklist §3.3). Not done."),
        };
        var legal = new List<ReadinessItem>
        {
            new("G2", "Licence for sensitive health data", ReadinessState.Owner,
                "Egypt's Personal Data Protection Law 151/2020 and its executive regulations (reported as Prime Ministerial Decree 816/2025, November 2025) treat health data and children's data as sensitive: processing needs the licence or permit of the Personal Data Protection Centre. The regulations' one-year compliance period ended around 1 November 2026, so this applies now. For students under 15 the guardian's explicit written consent is required. A lawyer confirms what applies and the school obtains it; THRYD cannot check it."),
            new("G3", "Data Protection Officer", ReadinessState.Owner, "Law 151/2020 requires a data protection officer registered with the Centre (the lawyer confirms the conditions). Name the person and grant them the DPO template."),
            new("G4", "Consent wording and forms", ReadinessState.Owner, "Lawyer-approved wording for purposes 6 and 7 and their scopes; paper forms signed by guardians. THRYD records consent, it never creates it."),
            new("G1", "Hosting and backups", ReadinessState.Owner, "Where production runs, and database and backup encryption. A host outside Egypt needs the cross-border transfer licence."),
            new("G10", "Breach procedure", ReadinessState.Owner, "A written procedure and its owner, following the notification deadlines of Law 151/2020 (checklist G10: the Centre immediately for sensitive data, the people affected within 3 working days). The lawyer confirms the exact deadlines."),
            new("G12", "Retention periods", ReadinessState.Owner, "How long each kind of clinic record is kept."),
            new("G11", "Medication policy and signed orders", ReadinessState.Owner, "The school doctor signs standing orders on paper; prescriptions and guardian medicine consents are collected. THRYD copies them, it never authorises a medicine by itself."),
        };
        return new ClinicReadinessPage
        {
            RecordsLocked = o.RecordsLocked, RealDataApproved = o.RealDataApproved, KeysMissing = o.RealDataApproved && o.ProductionKeysMissing, Synthetic = o.SyntheticDataOnly, Technical = technical, Legal = legal,
            Operational = await OperationalAsync(ct),
        };
    }

    /// <summary>
    /// The clinic day's setup, read from the data. Facts only the school knows (rooms, beds, equipment, contacts) and clinical values
    /// only the school doctor may set (alert ranges, dose limits, emergency procedure) are never filled in by THRYD: each open item
    /// names who completes it and links to the page where it is done.
    /// </summary>
    private async Task<IReadOnlyList<ReadinessItem>> OperationalAsync(CancellationToken ct)
    {
        var p = await db.ClinicProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var today = SchoolTime.Current.Today;
        var team = await db.ClinicStaffProfiles.AsNoTracking().Where(x => x.IsActive)
            .Select(x => new { x.Role, x.Verification, x.LicenseExpiresOn }).ToListAsync(ct);
        bool Verified(CredentialVerification v, DateOnly? exp) => v == CredentialVerification.VerifiedByDocument && (exp is null || exp >= today);
        var nurses = team.Count(x => x.Role == ClinicStaffRole.Nurse);
        var doctors = team.Count(x => x.Role == ClinicStaffRole.Doctor);
        var verifiedDoctors = team.Count(x => x.Role == ClinicStaffRole.Doctor && Verified(x.Verification, x.LicenseExpiresOn));
        var unverified = team.Count(x => x.Role is ClinicStaffRole.Doctor or ClinicStaffRole.Nurse && !Verified(x.Verification, x.LicenseExpiresOn));
        var beds = await db.ClinicBeds.CountAsync(b => b.ArchivedAt == null, ct);
        var equipment = await db.ClinicFacilities.CountAsync(f => f.ArchivedAt == null, ct);
        var alerts = await db.Settings.AnyAsync(s => s.Key == ClinicSetupService.AlertsKey && s.Value != null && s.Value != "", ct);
        var medicines = await db.ClinicMedicines.CountAsync(m => m.IsActive, ct);
        var withLimits = await db.ClinicMedicines.CountAsync(m => m.IsActive && m.MaxSingleDose != null && m.MaxDailyDose != null, ct);
        var stocked = await db.ClinicStockBatches.Select(b => b.MedicineId).Distinct().CountAsync(ct);
        var configured = providers.Where(x => x.Configured).Select(x => x.Name).ToList();
        string Hours() => p is { WorkingDays: > 0, OpensAt: { } a, ClosesAt: { } c }
            ? $"{ClinicDayLabels.Days(p.WorkingDays)}, {TimeText.Range(a, c)}." : "";
        return
        [
            new("Day-1", "Clinic profile and hours", p is { WorkingDays: > 0, OpensAt: not null, ClosesAt: not null } ? ReadinessState.Done : ReadinessState.Open,
                p is null ? "Not set up: enter the clinic's name, working days and hours." : p.WorkingDays == 0 || p.OpensAt is null || p.ClosesAt is null
                    ? "Working days or hours are missing." : $"{p.Name}: {Hours()} Edit them when the clinic's real hours differ.", "/clinic/setup", "Setup"),
            new("Day-2", "Emergency numbers", p?.AmbulanceNumber is { Length: > 0 } ? ReadinessState.Done : ReadinessState.Open,
                p?.AmbulanceNumber is { Length: > 0 } amb ? $"Ambulance {amb}. The emergency page always shows a call link." : "No ambulance number: the emergency page falls back to 123.",
                "/clinic/setup", "Setup"),
            new("Day-3", "School emergency contact and nearest hospital", p is { EmergencyContactPhone.Length: > 0, NearestHospital.Length: > 0 } ? ReadinessState.Done : ReadinessState.Owner,
                p is { EmergencyContactPhone.Length: > 0, NearestHospital.Length: > 0 } ? $"{p.EmergencyContactName ?? "Contact"} · {p.NearestHospital}."
                : "The school enters who is called in an emergency and the nearest hospital with its phone number (THRYD does not guess them).", "/clinic/setup", "Setup"),
            new("Day-4", "Emergency procedure", p?.EmergencyProcedure is { Length: > 0 } ? ReadinessState.Done : ReadinessState.Owner,
                p?.EmergencyProcedure is { Length: > 0 } ? "Written." : "The school doctor writes the clinic's emergency procedure. Until then the emergency page shows the call link and the student's emergency card.",
                "/clinic/setup", "Setup"),
            new("Day-5", "Observation beds", beds > 0 ? ReadinessState.Done : ReadinessState.Owner,
                beds > 0 ? $"{beds} bed(s)." : "Record each real bed in the clinic room. Observation needs at least one bed.", "/clinic/setup#beds", "Beds"),
            new("Day-6", "Equipment and supplies", equipment > 0 ? ReadinessState.Done : ReadinessState.Owner,
                equipment > 0 ? $"{equipment} item(s) recorded." : "Record the clinic's real equipment (mark the essential items) so the dashboard can warn when one is out of service.",
                "/clinic/setup#facilities", "Equipment"),
            new("Day-7", "Clinic team", nurses > 0 && doctors > 0 ? ReadinessState.Done : ReadinessState.Owner,
                $"{nurses} nurse(s), {doctors} doctor(s). Add a clinic profile for each existing staff member who works in the clinic, then plan duty shifts; \"On duty\" comes only from check-ins.",
                "/clinic/staff", "Staff & duty"),
            new("Day-8", "Verified doctor (prescribing)", verifiedDoctors > 0 ? ReadinessState.Done : ReadinessState.Owner,
                verifiedDoctors > 0 ? $"{verifiedDoctors} doctor(s) with a verified, unexpired licence can prescribe."
                : "Nobody can prescribe or record a consultation until a doctor's licence is checked against the original document by someone other than the doctor (Staff & duty → Verify)."
                  + (unverified > 0 ? $" {unverified} licence(s) await that check." : ""), "/clinic/staff", "Staff & duty"),
            new("Day-9", "Vital-sign alert ranges", alerts ? ReadinessState.Done : ReadinessState.Owner,
                alerts ? "Entered." : "The school doctor enters the ranges that raise an alert. THRYD ships none and shows no alert until then.", "/clinic/setup#alerts", "Alert ranges"),
            new("Day-10", "Medicine catalogue and dose limits", medicines > 0 && withLimits == medicines ? ReadinessState.Done : ReadinessState.Owner,
                medicines == 0 ? "No medicines: the school doctor adds the clinic's medicines with the single and daily maximum for each (THRYD never suggests a dose)."
                : $"{medicines} medicine(s), {withLimits} with both dose limits. A medicine without limits can still be given only within a doctor's order.", "/clinic/settings/medicines", "Medicines"),
            new("Day-11", "Stock", stocked > 0 ? ReadinessState.Done : ReadinessState.Owner,
                stocked > 0 ? $"{stocked} medicine(s) have stock batches." : "Receive the clinic's real stock (batch, expiry, quantity). Medicines with no stock cannot be given from the clinic.",
                "/clinic/stock", "Stock"),
            new("Day-12", "Guardian message provider", configured.Count > 0 ? ReadinessState.Done : ReadinessState.Owner,
                configured.Count > 0 ? $"Configured: {string.Join(", ", configured)}. \"Delivered\" is shown only when the provider confirms it."
                : "No provider is configured, so guardian messages wait as Pending and the clinic calls the guardian (the call is recorded). E-mail needs the school's SMTP server (HealthClinic:Notifications:Email); SMS, WhatsApp and a guardian portal need a contracted provider.",
                "/clinic/notifications", "Guardian messages"),
        ];
    }
}
