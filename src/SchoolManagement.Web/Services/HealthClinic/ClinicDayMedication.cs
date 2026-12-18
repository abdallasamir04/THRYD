using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ visit medication: orders, doses, reactions

public sealed class VisitOrderForm
{
    public int? MedicineId { get; set; }
    public ClinicOrderBasis Basis { get; set; } = ClinicOrderBasis.DoctorPrescription;
    public int? StandingOrderId { get; set; }
    public int? AuthorizationId { get; set; }
    public decimal? DoseAmount { get; set; }
    public string? DoseUnit { get; set; }
    public string? Route { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
    public bool OverrideAllergy { get; set; }
    public string? OverrideReason { get; set; }
    public bool AcknowledgeDuplicate { get; set; }
    public bool AcknowledgeInteraction { get; set; }
}

public sealed class VisitDoseForm
{
    public Guid SubmissionKey { get; set; }
    public int OrderId { get; set; }
    public MedicationOutcome? Outcome { get; set; }
    public List<MedicationRights> Rights { get; set; } = [];
    public string? IdentityCheck { get; set; }
    public string? DoseGiven { get; set; }

    /// <summary>How much leaves the stock (in the batch's unit, for example 1 tablet).</summary>
    public decimal? StockQuantity { get; set; }
    public int? BatchId { get; set; }
    public string? Note { get; set; }
    public string? OverrideReason { get; set; }
    public bool ControlledStoreChecked { get; set; }
    public int? WitnessStaffId { get; set; }
}

public sealed class ReactionForm
{
    public long? AdministrationId { get; set; }
    public AdverseReactionSeverity Severity { get; set; } = AdverseReactionSeverity.Mild;
    public string? Description { get; set; }
    public string? ActionTaken { get; set; }
    public bool DoctorInformed { get; set; }
}

public sealed record VisitDoseRow(long Id, DateTime At, MedicationOutcome Outcome, string? DoseGiven, string? By, string? Note, string? IdentityCheck, decimal? Issued, string? BatchNumber,
    bool Reversed, bool Corrected, MedicationOverride Overrides);

public sealed record VisitOrderRow(int Id, string Medicine, string? Ingredient, decimal DoseAmount, string DoseUnit, string Route, string? Frequency, string? Duration,
    string? Instructions, ClinicOrderBasis Basis, string Prescriber, DateTime OrderedAt, ClinicOrderStatus Status, bool AllergyOverridden, string? OverrideReason,
    bool Controlled, bool Antibiotic, bool StockTracked, decimal Available, string? StockUnit, IReadOnlyList<VisitDoseRow> Doses, string Version);

public sealed record MedicineChoice(int Id, string Label, string? Ingredient, string? Route, string? DoseUnit, decimal? MaxSingle, decimal? MaxDaily, int? MinInterval,
    bool Controlled, bool Antibiotic, decimal Available, string? StockUnit, bool StockTracked, DateOnly? NextExpiry);

public sealed record ReactionRow(int Id, DateTime At, AdverseReactionSeverity Severity, string? Description, string? Action, string? By);

public sealed class VisitMedicationPage
{
    public required CareHeader Visit { get; init; }
    public required IReadOnlyList<VisitOrderRow> Orders { get; init; }
    public required IReadOnlyList<MedicineChoice> Medicines { get; init; }
    public required IReadOnlyList<(int Id, string Label, int? MedicineId)> StandingOrders { get; init; }
    public required IReadOnlyList<(int Id, string Label, int? MedicineId)> Authorizations { get; init; }
    public required IReadOnlyList<ReceptionAlert> Allergies { get; init; }
    public required IReadOnlyList<ReactionRow> Reactions { get; init; }
    public bool CanPrescribe { get; init; }
    public string? PrescribeProblem { get; init; }
    public bool CanAdminister { get; init; }
    public bool CanOverride { get; init; }
    public bool CanReverse { get; init; }
    public bool StandingConsent { get; init; }
    public IReadOnlyList<(int Id, string Name)> WitnessOptions { get; init; } = [];
    public bool WitnessRequired { get; init; }
    public bool ControlledEnabled { get; init; }
    public VisitOrderForm OrderForm { get; init; } = new();
    public IReadOnlyList<string> OrderWarnings { get; init; } = [];
}

public interface IClinicVisitMedicationService
{
    Task<VisitMedicationPage?> PageAsync(int visitId, VisitOrderForm? posted = null, IReadOnlyList<string>? warnings = null, CancellationToken ct = default);
    Task<(ServiceResult Result, IReadOnlyList<string> Warnings)> OrderAsync(int visitId, VisitOrderForm form, CancellationToken ct = default);
    Task<ServiceResult> EndOrderAsync(int orderId, ClinicOrderStatus status, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> GiveAsync(int visitId, VisitDoseForm form, CancellationToken ct = default);
    Task<ServiceResult> ReactionAsync(int visitId, ReactionForm form, CancellationToken ct = default);
}

public sealed class ClinicVisitMedicationService(ClinicDayKit kit, IClinicWorkflowStore workflow, IClinicNotificationService notifications) : IClinicVisitMedicationService
{
    public const string RecordType = "ClinicMedicationOrder";
    private const string OrdersTable = "ClinicMedicationOrders";
    private const string DosesTable = "MedicationAdministrations";
    private const string ReactionsTable = "ClinicAdverseReactions";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public static string Amount(decimal d) => d.ToString("0.###", CultureInfo.InvariantCulture);

    public async Task<VisitMedicationPage?> PageAsync(int visitId, VisitOrderForm? posted = null, IReadOnlyList<string>? warnings = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsPrescribe, ClinicPermission.VisitsView);
        var header = await CareHeaders.LoadAsync(kit, visitId, ct);
        if (header is null) return null;
        var today = SchoolTime.Current.Today;
        var orders = new List<VisitOrderRow>();
        var stock = await StockByMedicineAsync(ct);
        if (header.ClinicalAllowed)
        {
            var raw = await Db.ClinicMedicationOrders.AsNoTracking().Include(o => o.Medicine).Where(o => o.VisitId == visitId).OrderBy(o => o.OrderedAt).ToListAsync(ct);
            var ids = raw.Select(o => o.Id).ToList();
            var doses = await Db.MedicationAdministrations.AsNoTracking().Where(a => a.ClinicOrderId != null && ids.Contains(a.ClinicOrderId.Value)).OrderBy(a => a.GivenAt).ToListAsync(ct);
            var doseIds = doses.Select(d => d.Id).ToList();
            var issues = await Db.ClinicStockTransactions.AsNoTracking().Where(t => t.AdministrationId != null && doseIds.Contains(t.AdministrationId.Value) && t.Kind == StockTransactionKind.Issue)
                .Select(t => new { t.Id, t.AdministrationId, t.Quantity, t.Batch.BatchNumber, Reversed = Db.ClinicStockTransactions.Any(r => r.ReversesId == t.Id) }).ToListAsync(ct);
            var corrected = await Db.MedicationAdministrations.AsNoTracking().Where(a => a.CorrectsId != null && doseIds.Contains(a.CorrectsId.Value)).Select(a => a.CorrectsId!.Value).ToListAsync(ct);
            foreach (var o in raw)
            {
                var s = stock.GetValueOrDefault(o.MedicineId);
                orders.Add(new VisitOrderRow(o.Id, Label(o.Medicine), o.Medicine.ActiveIngredient, o.DoseAmount, o.DoseUnit, o.Route, o.Frequency, o.Duration,
                    kit.Open(o.Instructions, OrdersTable, nameof(o.Instructions), o.RecordKey), o.Basis, o.PrescriberName, o.OrderedAt, o.Status, o.AllergyOverridden,
                    kit.Open(o.OverrideReason, OrdersTable, nameof(o.OverrideReason), o.RecordKey), o.Medicine.IsControlled, o.Medicine.IsAntibiotic,
                    s.Tracked, s.Available, s.Unit,
                    doses.Where(d => d.ClinicOrderId == o.Id).Select(d =>
                    {
                        var i = issues.FirstOrDefault(x => x.AdministrationId == d.Id);
                        return new VisitDoseRow(d.Id, d.GivenAt, d.Outcome, d.DoseGiven, d.By, kit.Open(d.Note, DosesTable, nameof(d.Note), d.RecordKey), d.IdentityCheck,
                            i is null ? null : -i.Quantity, i?.BatchNumber, i?.Reversed ?? false, corrected.Contains(d.Id), d.Overrides);
                    }).ToList(), SaVersion.Encode(o.RowVersion)));
            }
        }
        var medicines = (await Db.ClinicMedicines.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Category).ThenBy(m => m.Name).ToListAsync(ct))
            .Select(m =>
            {
                var s = stock.GetValueOrDefault(m.Id);
                return new MedicineChoice(m.Id, Label(m), m.ActiveIngredient, m.Route, m.DoseUnit, m.MaxSingleDose, m.MaxDailyDose, m.MinIntervalMinutes, m.IsControlled, m.IsAntibiotic,
                    s.Available, s.Unit, s.Tracked, s.NextExpiry);
            }).ToList();
        var standing = (await Db.StandingOrders.AsNoTracking().Where(s => s.RevokedAt == null && s.ValidFrom <= today && s.ValidUntil >= today).OrderBy(s => s.DrugName)
            .Select(s => new { s.Id, s.DrugName, s.Strength, s.Dose, s.Route, s.Indication, s.MedicineId }).ToListAsync(ct))
            .Select(s => (s.Id, $"{s.DrugName}{(s.Strength is null ? "" : " " + s.Strength)} · {s.Dose} {s.Route} · for {s.Indication}", s.MedicineId)).ToList();
        var auths = (await Db.MedicationAuthorizations.AsNoTracking()
                .Where(a => a.StudentId == header.StudentId && a.Status == MedicationAuthorizationStatus.Active && a.StartDate <= today && a.EndDate >= today)
                .Select(a => new { a.Id, a.DrugName, a.Strength, a.Dose, a.Route, a.MedicineId }).ToListAsync(ct))
            .Select(a => (a.Id, $"{a.DrugName}{(a.Strength is null ? "" : " " + a.Strength)} · {a.Dose} {a.Route}", a.MedicineId)).ToList();
        var allergies = header.ClinicalAllowed
            ? (await Db.HealthConditions.AsNoTracking().Where(c => c.StudentId == header.StudentId && c.Active && c.Category == HealthConditionCategory.Allergy)
                .Select(c => new { c.Name, c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, c.AllergyClass }).ToListAsync(ct))
                .Select(c => new ReceptionAlert(c.AllergyClass is null ? c.Name : $"{c.Name} ({c.AllergyClass})", c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, true)).ToList()
            : [];
        var reactions = header.ClinicalAllowed
            ? (await Db.ClinicAdverseReactions.AsNoTracking().Where(r => r.VisitId == visitId).OrderBy(r => r.ObservedAt).ToListAsync(ct))
                .Select(r => new ReactionRow(r.Id, r.ObservedAt, r.Severity, kit.Open(r.Description, ReactionsTable, nameof(r.Description), r.RecordKey),
                    kit.Open(r.ActionTaken, ReactionsTable, nameof(r.ActionTaken), r.RecordKey), r.By)).ToList()
            : [];
        var canPrescribe = await kit.Clinic.HasAsync(ClinicPermission.MedicationsPrescribe, ct);
        var (_, problem) = canPrescribe ? await kit.VerifiedDoctorAsync(ct) : (null, null);
        var w = await workflow.GetAsync(ct);
        var witnesses = w.ControlledWitness == ControlledWitnessMode.StaffWitness
            ? (await Db.StaffMembers.AsNoTracking().Where(x => x.ArchivedAt == null && x.Id != kit.User.StaffId).OrderBy(x => x.FullName).Select(x => new { x.Id, x.FullName }).ToListAsync(ct))
                .Select(x => (x.Id, x.FullName)).ToList()
            : [];
        await kit.Recorder.RecordAsync(ClinicVisitService.RecordType, visitId, header.ClinicalAllowed ? "Visit medication" : "Visit medication (clinical part withheld)", SensitiveAccessAction.View, header.StudentId, ct: ct);
        return new VisitMedicationPage
        {
            Visit = header, Orders = orders, Medicines = medicines, StandingOrders = standing, Authorizations = auths, Allergies = allergies, Reactions = reactions,
            CanPrescribe = canPrescribe && problem is null && header.ClinicalAllowed && header.IsOpen, PrescribeProblem = canPrescribe ? problem : null,
            CanAdminister = header.ClinicalAllowed && header.IsOpen && await kit.Clinic.HasAsync(ClinicPermission.MedicationsAdminister, ct),
            CanOverride = await kit.Clinic.HasAsync(ClinicPermission.MedicationsOverride, ct), CanReverse = await kit.Clinic.HasAsync(ClinicPermission.StockManage, ct),
            StandingConsent = (await HealthConsentGate.CheckAsync(Db, header.StudentId, ConsentPurpose.StandingMedication, null, ct)).IsValid,
            WitnessOptions = witnesses, WitnessRequired = w.ControlledWitness == ControlledWitnessMode.StaffWitness, ControlledEnabled = w.ControlledEnabled,
            OrderForm = posted ?? new VisitOrderForm(), OrderWarnings = warnings ?? [],
        };
    }

    public static string Label(ClinicMedicine m) => $"{m.Name}{(m.Strength is null ? "" : " " + m.Strength)} · {m.Form}";

    private readonly record struct StockLine(bool Tracked, decimal Available, string? Unit, DateOnly? NextExpiry);

    private async Task<Dictionary<int, StockLine>> StockByMedicineAsync(CancellationToken ct)
    {
        var today = SchoolTime.Current.Today;
        var rows = await Db.ClinicStockBatches.AsNoTracking().Select(b => new { b.MedicineId, b.Balance, b.ExpiresOn, b.Unit }).ToListAsync(ct);
        return rows.GroupBy(r => r.MedicineId).ToDictionary(g => g.Key, g =>
        {
            var usable = g.Where(b => b.ExpiresOn >= today && b.Balance > 0).ToList();
            return new StockLine(true, usable.Sum(b => b.Balance), g.Select(b => b.Unit).FirstOrDefault(), usable.Count == 0 ? null : usable.Min(b => b.ExpiresOn));
        });
    }

    /// <summary>Whether a medicine matches one of the student's active allergies (allergy class, or the active ingredient named in the allergy).</summary>
    private async Task<bool> AllergyConflictAsync(int studentId, ClinicMedicine m, CancellationToken ct)
    {
        var allergies = await Db.HealthConditions.AsNoTracking().Where(c => c.StudentId == studentId && c.Active && c.Category == HealthConditionCategory.Allergy)
            .Select(c => new { c.Name, c.AllergyClass }).ToListAsync(ct);
        return allergies.Any(a =>
            (m.AllergyClass is not null && a.AllergyClass is not null && string.Equals(a.AllergyClass, m.AllergyClass, StringComparison.OrdinalIgnoreCase))
            || (m.ActiveIngredient is not null && a.Name.Contains(m.ActiveIngredient, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<bool> MedicineConsentAsync(ClinicVisit v, CancellationToken ct) =>
        (await HealthConsentGate.CheckAsync(Db, v.StudentId, ConsentPurpose.StandingMedication, null, ct)).IsValid
        || (v.Urgency == ClinicUrgency.Emergency && v.EmergencyBasisAt is not null);

    public async Task<(ServiceResult Result, IReadOnlyList<string> Warnings)> OrderAsync(int visitId, VisitOrderForm form, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(form.Basis)) return (ServiceResult.Fail(nameof(form.Basis), "Choose what authorizes this order."), []);
        ClinicStaffProfile? doctor = null;
        if (form.Basis == ClinicOrderBasis.DoctorPrescription)
        {
            await kit.Clinic.EnsureAsync(ClinicPermission.MedicationsPrescribe, ct);
            var (d, problem) = await kit.VerifiedDoctorAsync(ct);
            if (d is null) return (ServiceResult.Fail("", problem!), []);
            doctor = d;
        }
        else await kit.Clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);

        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return (ServiceResult.Fail("", ClinicDayKit.VisitGone), []);
        if (!await kit.ClinicalAllowedAsync(v, ct)) return (ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis), []);
        var result = new ServiceResult();
        var m = form.MedicineId is { } mid ? await Db.ClinicMedicines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == mid && x.IsActive, ct) : null;
        if (m is null) return (ServiceResult.Fail(nameof(form.MedicineId), "Choose an active medicine from the catalogue."), []);
        var today = SchoolTime.Current.Today;

        // The basis: exactly what authorizes the order; consent is never a prescription.
        StandingOrder? standing = null;
        MedicationAuthorization? auth = null;
        switch (form.Basis)
        {
            case ClinicOrderBasis.StandingOrder:
                standing = form.StandingOrderId is { } sid ? await Db.StandingOrders.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sid, ct) : null;
                if (standing is null || standing.RevokedAt is not null || standing.ValidFrom > today || standing.ValidUntil < today)
                    return (ServiceResult.Fail(nameof(form.StandingOrderId), "Choose a standing order that is valid today."), []);
                if (standing.MedicineId != m.Id) return (ServiceResult.Fail(nameof(form.StandingOrderId), "The standing order is for a different medicine."), []);
                if (m.IsAntibiotic || m.IsControlled)
                    return (ServiceResult.Fail(nameof(form.Basis), "Antibiotics and controlled medicines need a doctor's prescription: a standing order is not enough."), []);
                if (!(await HealthConsentGate.CheckAsync(Db, v.StudentId, ConsentPurpose.StandingMedication, null, ct)).IsValid)
                    return (ServiceResult.Fail("", "No valid guardian consent for medicines under standing orders: the order cannot be made."), []);
                break;
            case ClinicOrderBasis.GuardianAuthorization:
                auth = form.AuthorizationId is { } aid ? await Db.MedicationAuthorizations.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aid, ct) : null;
                if (auth is null || auth.StudentId != v.StudentId || auth.Status != MedicationAuthorizationStatus.Active || auth.StartDate > today || auth.EndDate < today)
                    return (ServiceResult.Fail(nameof(form.AuthorizationId), "Choose an active authorization of this student valid today."), []);
                if (auth.MedicineId is { } am && am != m.Id) return (ServiceResult.Fail(nameof(form.AuthorizationId), "The authorization is for a different medicine."), []);
                if ((m.IsAntibiotic || m.IsControlled) && auth.PrescriptionFileId is null && auth.PrescriberName is null)
                    return (ServiceResult.Fail(nameof(form.Basis), "Antibiotics and controlled medicines need the prescription on the authorization."), []);
                break;
            default:
                if (!await MedicineConsentAsync(v, ct))
                    return (ServiceResult.Fail("", "No valid guardian consent for medicines at school. In a declared emergency, record the emergency basis first."), []);
                break;
        }

        if (form.DoseAmount is not { } dose || dose <= 0) result.AddError(nameof(form.DoseAmount), "Enter the dose as prescribed.");
        var unit = SaText.Clean(form.DoseUnit, ClinicMedicationOrder.UnitMaxLength);
        if (unit is null) result.AddError(nameof(form.DoseUnit), "Enter the dose unit (for example mg, ml, tablet).");
        var route = SaText.Clean(form.Route, ClinicMedicine.ShortMaxLength) ?? m.Route;
        if (route is null) result.AddError(nameof(form.Route), "Enter the route.");
        if (!result.Succeeded) return (result, []);

        // Dose limits recorded by the school doctor on the catalogue entry (THRYD never sets them).
        if (m.MaxSingleDose is { } maxSingle)
        {
            if (!string.Equals(unit, m.DoseUnit, StringComparison.OrdinalIgnoreCase))
                return (ServiceResult.Fail(nameof(form.DoseUnit), $"Write the dose in {m.DoseUnit}, the unit of the catalogue's dose limits, so the limit can be checked."), []);
            if (form.DoseAmount > maxSingle)
                return (ServiceResult.Fail(nameof(form.DoseAmount), $"The dose is above the catalogue's maximum single dose ({Amount(maxSingle)} {m.DoseUnit})."), []);
        }

        var warnings = new List<string>();
        var overrideReason = SaText.Clean(form.OverrideReason, ClinicMedicationOrder.ReasonMaxLength);
        var allergy = await AllergyConflictAsync(v.StudentId, m, ct);
        if (allergy)
        {
            // Blocked; only a verified doctor with the override permission may continue, with a reason.
            if (!form.OverrideAllergy)
                return (ServiceResult.Fail(nameof(form.OverrideAllergy), "Blocked: this medicine matches one of the student's recorded allergies."), ["Allergy: this medicine matches a recorded allergy."]);
            if (doctor is null || !await kit.Clinic.HasAsync(ClinicPermission.MedicationsOverride, ct))
                return (ServiceResult.Fail(nameof(form.OverrideAllergy), "Only a verified doctor allowed to override medication warnings can order a medicine that matches a recorded allergy."), []);
            if (overrideReason is null) return (ServiceResult.Fail(nameof(form.OverrideReason), "Give the clinical reason for ordering despite the allergy."), []);
            warnings.Add("Allergy override recorded.");
        }
        var since = SchoolTime.Current.StartOfDayUtc(today);
        var others = await Db.ClinicMedicationOrders.AsNoTracking().Include(o => o.Medicine)
            .Where(o => o.StudentId == v.StudentId && o.Status == ClinicOrderStatus.Active && o.OrderedAt >= since).ToListAsync(ct);
        if (m.ActiveIngredient is { } ingredient && others.Any(o => string.Equals(o.Medicine.ActiveIngredient, ingredient, StringComparison.OrdinalIgnoreCase)))
        {
            if (!form.AcknowledgeDuplicate)
                return (ServiceResult.Fail(nameof(form.AcknowledgeDuplicate), "Another active order today has the same active ingredient: confirm to continue."),
                    [$"Duplicate active ingredient: {ingredient} is already ordered today."]);
            warnings.Add("Duplicate ingredient acknowledged.");
        }
        if (m.ActiveIngredient is { } mine)
        {
            var otherIngredients = others.Select(o => o.Medicine.ActiveIngredient).Where(i => i is not null).Select(i => i!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var pairs = await Db.ClinicMedicineInteractions.AsNoTracking().Where(x => x.IsActive && (x.IngredientA == mine || x.IngredientB == mine)).ToListAsync(ct);
            var hits = pairs.Where(p => otherIngredients.Contains(string.Equals(p.IngredientA, mine, StringComparison.OrdinalIgnoreCase) ? p.IngredientB : p.IngredientA, StringComparer.OrdinalIgnoreCase)).ToList();
            if (hits.Count > 0 && !form.AcknowledgeInteraction)
                return (ServiceResult.Fail(nameof(form.AcknowledgeInteraction), "The school's interaction list warns about this combination: confirm to continue."),
                    hits.Select(h => $"Interaction listed by the school doctor: {h.IngredientA} + {h.IngredientB}{(h.Note is null ? "" : " — " + h.Note)}").ToList());
        }

        var order = new ClinicMedicationOrder
        {
            StudentId = v.StudentId, VisitId = v.Id, MedicineId = m.Id, DoseAmount = form.DoseAmount!.Value, DoseUnit = unit!, Route = route!,
            Frequency = SaText.Clean(form.Frequency, ClinicMedicationOrder.TextMaxLength), Duration = SaText.Clean(form.Duration, ClinicMedicationOrder.TextMaxLength),
            Basis = form.Basis, StandingOrderId = standing?.Id, AuthorizationId = auth?.Id, PrescriptionFileId = auth?.PrescriptionFileId,
            PrescriberStaffId = doctor?.StaffMemberId, PrescriberName = doctor?.StaffMember.FullName ?? standing?.ApprovedByName ?? auth?.PrescriberName ?? kit.Actor() ?? "Not recorded",
            OrderedAt = SchoolTime.Current.UtcNow, AllergyOverridden = allergy, DuplicateAcknowledged = form.AcknowledgeDuplicate,
            CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
        };
        order.Instructions = kit.Seal(SaText.Clean(form.Instructions, ClinicMedicationOrder.InstructionsMaxLength), OrdersTable, nameof(order.Instructions), order.RecordKey);
        order.OverrideReason = kit.Seal(allergy ? overrideReason : null, OrdersTable, nameof(order.OverrideReason), order.RecordKey);
        Db.ClinicMedicationOrders.Add(order);
        if (v.Stage is ClinicVisitStage.WithDoctor or ClinicVisitStage.NurseAssessment or ClinicVisitStage.WaitingForDoctor) kit.SetStage(v, ClinicVisitStage.Treatment, "Medicine ordered");
        v.UpdatedBy = kit.Actor();
        await Db.SaveChangesAsync(ct);
        kit.Event(v, ClinicVisitEventKind.OrderWritten, $"Order: {Label(m)} · {ClinicDayLabels.Basis(form.Basis)}{(allergy ? " · allergy override" : "")}");
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, order.Id, "Ordered", $"{ClinicDayLabels.Basis(form.Basis)}{(allergy ? " · allergy override" : "")}");
        await Db.SaveChangesAsync(ct);
        await kit.Recorder.RecordAsync(RecordType, order.Id, "Medication order", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return (ServiceResult.Ok(order.Id), warnings);
    }

    public async Task<ServiceResult> EndOrderAsync(int orderId, ClinicOrderStatus status, string? reason, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationsPrescribe, ClinicPermission.MedicationsAdminister);
        if (status is not (ClinicOrderStatus.Completed or ClinicOrderStatus.Cancelled)) return ServiceResult.Fail("", "Choose completed or cancelled.");
        var o = await Db.ClinicMedicationOrders.FirstOrDefaultAsync(x => x.Id == orderId, ct);
        if (o is null || o.Status != ClinicOrderStatus.Active) return ServiceResult.Fail("", "This order is no longer active.");
        if (!SaVersion.Expect(Db, o, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var clean = SaText.Clean(reason, ClinicMedicationOrder.ReasonMaxLength);
        if (status == ClinicOrderStatus.Cancelled && clean is null) return ServiceResult.Fail("reason", "Give the reason the order is cancelled.");
        o.Status = status;
        o.EndedAt = SchoolTime.Current.UtcNow;
        o.EndedBy = kit.Actor();
        o.EndedReason = clean;
        o.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, o.Id, status == ClinicOrderStatus.Completed ? "Completed" : "Cancelled", clean);
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(o.Id);
    }

    public async Task<ServiceResult> GiveAsync(int visitId, VisitDoseForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
        if (form.SubmissionKey == Guid.Empty) return ServiceResult.Fail("", "Reload the page and try again.");
        if (await Db.MedicationAdministrations.AnyAsync(a => a.SubmissionKey == form.SubmissionKey, ct)) return ServiceResult.Fail("", ClinicMedicationService.DuplicateDose);
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) return ServiceResult.Fail(nameof(form.Outcome), "Choose what happened.");
        var o = await Db.ClinicMedicationOrders.Include(x => x.Medicine).FirstOrDefaultAsync(x => x.Id == form.OrderId && x.VisitId == visitId, ct);
        if (o is null) return ServiceResult.Fail("", "This order no longer exists.");
        if (o.Status != ClinicOrderStatus.Active) return ServiceResult.Fail("", "This order is no longer active.");
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!await kit.ClinicalAllowedAsync(v, ct)) return ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis);
        var given = MedicationLabels.IsGiven(outcome);
        var m = o.Medicine;
        var now = SchoolTime.Current.UtcNow;
        var today = SchoolTime.Current.Today;
        var result = new ServiceResult();

        // Consent and basis are checked again at the moment of the dose.
        if (given)
        {
            var basisOk = o.Basis switch
            {
                ClinicOrderBasis.StandingOrder => (await HealthConsentGate.CheckAsync(Db, v.StudentId, ConsentPurpose.StandingMedication, null, ct)).IsValid
                    && await Db.StandingOrders.AnyAsync(s => s.Id == o.StandingOrderId && s.RevokedAt == null && s.ValidUntil >= today, ct),
                ClinicOrderBasis.GuardianAuthorization => await Db.MedicationAuthorizations.AnyAsync(a => a.Id == o.AuthorizationId && a.Status == MedicationAuthorizationStatus.Active && a.EndDate >= today, ct),
                _ => await MedicineConsentAsync(v, ct),
            };
            if (!basisOk) return ServiceResult.Fail("", "The order's basis is no longer valid (consent, standing order or authorization): the dose cannot be given.");
        }

        int? witnessId = null;
        string? witnessName = null;
        if (given && m.IsControlled)
        {
            var w = await workflow.GetAsync(ct);
            if (!w.ControlledEnabled) return ServiceResult.Fail("", MedicationLabels.ControlledUnavailable);
            if (!await kit.Clinic.HasAsync(ClinicPermission.MedicationsControlledAdminister, ct)) return ServiceResult.Fail("", MedicationLabels.ControlledPermission);
            if (!form.ControlledStoreChecked) result.AddError(nameof(form.ControlledStoreChecked), "Confirm the dose was taken from the locked controlled-medicine store.");
            if (w.ControlledWitness == ControlledWitnessMode.StaffWitness)
            {
                if (form.WitnessStaffId is not { } wid || wid == kit.User.StaffId) result.AddError(nameof(form.WitnessStaffId), "Choose another staff member who witnessed the dose.");
                else
                {
                    witnessName = await Db.StaffMembers.AsNoTracking().Where(x => x.Id == wid && x.ArchivedAt == null).Select(x => x.FullName).FirstOrDefaultAsync(ct);
                    if (witnessName is null) result.AddError(nameof(form.WitnessStaffId), "Choose an active staff member as the witness.");
                    else witnessId = wid;
                }
            }
        }
        var rights = form.Rights.Aggregate(MedicationRights.None, (a, r) => a | r);
        var identity = SaText.Clean(form.IdentityCheck, MedicationAdministration.DoseMaxLength * 2);
        if (given && rights != MedicationRights.All) result.AddError(nameof(form.Rights), "Confirm the right student, medicine, dose, route and time before giving a dose.");
        if (given && identity is null) result.AddError(nameof(form.IdentityCheck), "Say how the student's identity was confirmed (for example: photo and name checked).");
        var note = SaText.Clean(form.Note, MedicationAdministration.NoteMaxLength);
        if (MedicationLabels.NeedsNote(outcome) && note is null) result.AddError(nameof(form.Note), "Write what happened and why.");
        if (!result.Succeeded) return result;

        // Stock: a tracked medicine is given only from an unexpired batch with enough balance (first to expire first).
        ClinicStockBatch? batch = null;
        var tracked = await Db.ClinicStockBatches.AnyAsync(b => b.MedicineId == m.Id, ct);
        if (given && tracked)
        {
            if (form.StockQuantity is not { } q || q <= 0) return ServiceResult.Fail(nameof(form.StockQuantity), "Enter how much leaves the stock for this dose (for example 1 tablet).");
            batch = form.BatchId is { } bid
                ? await Db.ClinicStockBatches.FirstOrDefaultAsync(b => b.Id == bid && b.MedicineId == m.Id, ct)
                : await Db.ClinicStockBatches.Where(b => b.MedicineId == m.Id && b.ExpiresOn >= today && b.Balance >= q).OrderBy(b => b.ExpiresOn).ThenBy(b => b.Id).FirstOrDefaultAsync(ct);
            if (batch is null) return ServiceResult.Fail(nameof(form.StockQuantity), "No unexpired stock of this medicine is enough for the dose: record the dose as unavailable.");
            if (batch.ExpiresOn < today) return ServiceResult.Fail(nameof(form.BatchId), $"Batch {batch.BatchNumber} expired on {batch.ExpiresOn:d MMM yyyy}: expired stock is never given.");
            if (batch.Balance < q) return ServiceResult.Fail(nameof(form.StockQuantity), $"Batch {batch.BatchNumber} has only {Amount(batch.Balance)} {batch.Unit} left.");
        }

        // Interval and daily total (the catalogue's values): the daily maximum is a hard stop; a short interval needs an authorized override with a reason.
        var overrides = MedicationOverride.None;
        var reason = SaText.Clean(form.OverrideReason, MedicationAdministration.ReasonMaxLength);
        if (given)
        {
            var dayStart = SchoolTime.Current.StartOfDayUtc(today);
            var sameMedicine = await Db.MedicationAdministrations.AsNoTracking()
                .Where(a => a.StudentId == v.StudentId && a.CorrectsId == null && (a.Outcome == MedicationOutcome.Given || a.Outcome == MedicationOutcome.GivenLate)
                    && a.ClinicOrder != null && (a.ClinicOrder.MedicineId == m.Id || (m.ActiveIngredient != null && a.ClinicOrder.Medicine.ActiveIngredient == m.ActiveIngredient)))
                .Where(a => !Db.MedicationAdministrations.Any(c => c.CorrectsId == a.Id))
                .Select(a => new { a.GivenAt, a.ClinicOrder!.DoseAmount, a.ClinicOrder.DoseUnit }).ToListAsync(ct);
            if (m.MinIntervalMinutes is { } minutes && sameMedicine.Any(a => a.GivenAt > now.AddMinutes(-minutes)))
            {
                if (!await kit.Clinic.HasAsync(ClinicPermission.MedicationsOverride, ct))
                    return ServiceResult.Fail("", $"The last dose was less than {minutes} minutes ago. Only someone allowed to override medication warnings can give it now.");
                if (reason is null) return ServiceResult.Fail(nameof(form.OverrideReason), $"Warning: the last dose was less than {minutes} minutes ago. Give the reason to continue, or do not give the dose.");
                overrides |= MedicationOverride.Interval;
            }
            if (m.MaxDailyDose is { } maxDaily)
            {
                var total = sameMedicine.Where(a => a.GivenAt >= dayStart && string.Equals(a.DoseUnit, m.DoseUnit, StringComparison.OrdinalIgnoreCase)).Sum(a => a.DoseAmount);
                if (string.Equals(o.DoseUnit, m.DoseUnit, StringComparison.OrdinalIgnoreCase) && total + o.DoseAmount > maxDaily)
                    return ServiceResult.Fail("", $"This dose would exceed the catalogue's daily maximum ({Amount(maxDaily)} {m.DoseUnit}; {Amount(total)} given today).");
            }
            if (o.AllergyOverridden) overrides |= MedicationOverride.AllergyConflict;
            if (o.AllergyOverridden && reason is null) reason = "Ordered by the doctor despite the allergy (reason on the order).";
        }

        var row = new MedicationAdministration
        {
            SubmissionKey = form.SubmissionKey, StudentId = v.StudentId, ClinicVisitId = v.Id, ClinicOrderId = o.Id, AuthorizationId = o.AuthorizationId, StandingOrderId = o.StandingOrderId,
            GivenAt = now, DoseGiven = given ? SaText.Clean(form.DoseGiven, MedicationAdministration.DoseMaxLength) ?? $"{Amount(o.DoseAmount)} {o.DoseUnit}" : null,
            Outcome = outcome, RightsConfirmed = rights, LabelRechecked = given, PhotoShown = false, Overrides = overrides,
            OverrideReason = overrides == MedicationOverride.None ? null : reason, OverrideByStaffId = overrides == MedicationOverride.None ? null : kit.User.StaffId,
            OverrideBy = overrides == MedicationOverride.None ? null : kit.Actor(), ByStaffId = kit.User.StaffId, By = kit.Actor(), CreatedAt = now, IdentityCheck = identity,
            ControlledStoreChecked = given && m.IsControlled && form.ControlledStoreChecked, WitnessStaffId = witnessId,
            WitnessName = witnessName is null ? null : ModuleActivityLog.Cut(witnessName, MedicationAdministration.ActorMaxLength),
        };
        row.Note = kit.Seal(note, DosesTable, nameof(row.Note), row.RecordKey);
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        try
        {
            Db.MedicationAdministrations.Add(row);
            await Db.SaveChangesAsync(ct);
            if (batch is not null)
            {
                var q = form.StockQuantity!.Value;
                // Atomic: the balance is lowered only if it still covers the dose (never negative, even with two nurses at once).
                var changed = await Db.ClinicStockBatches.Where(b => b.Id == batch.Id && b.Balance >= q)
                    .ExecuteUpdateAsync(s => s.SetProperty(b => b.Balance, b => b.Balance - q), ct);
                if (changed == 0)
                {
                    await tx.RollbackAsync(ct);
                    Db.ChangeTracker.Clear();
                    return ServiceResult.Fail(nameof(form.StockQuantity), "The stock changed while the dose was recorded and is no longer enough. Nothing was recorded.");
                }
                var after = await Db.ClinicStockBatches.AsNoTracking().Where(b => b.Id == batch.Id).Select(b => b.Balance).FirstAsync(ct);
                Db.ClinicStockTransactions.Add(new ClinicStockTransaction
                {
                    BatchId = batch.Id, MedicineId = m.Id, Kind = StockTransactionKind.Issue, Quantity = -q, BalanceAfter = after, AdministrationId = row.Id, At = now,
                    ByStaffId = kit.User.StaffId, By = kit.Actor(),
                });
            }
            kit.Event(v, ClinicVisitEventKind.DoseRecorded, $"Dose: {Label(m)} · {MedicationLabels.Outcome(outcome)}");
            kit.Activity.Add(ErpModule.HealthClinic, RecordType, o.Id, "Dose recorded", MedicationLabels.Outcome(outcome));
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            Db.ChangeTracker.Clear();
            return ServiceResult.Fail("", ClinicMedicationService.DuplicateDose);
        }
        await kit.Recorder.RecordAsync("MedicationAdministration", (int)row.Id, "Medication administration", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        if (given) await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.MedicationGiven, false, ct);
        return ServiceResult.Ok((int)row.Id);
    }

    public async Task<ServiceResult> ReactionAsync(int visitId, ReactionForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
        var v = await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!await kit.ClinicalAllowedAsync(v, ct)) return ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis);
        if (!Enum.IsDefined(form.Severity)) return ServiceResult.Fail(nameof(form.Severity), "Choose the severity.");
        var description = SaText.Clean(form.Description, ClinicAdverseReaction.TextMaxLength);
        if (description is null) return ServiceResult.Fail(nameof(form.Description), "Describe the reaction.");
        int? orderId = null;
        if (form.AdministrationId is { } aid)
        {
            var dose = await Db.MedicationAdministrations.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aid && a.ClinicVisitId == visitId, ct);
            if (dose is null) return ServiceResult.Fail(nameof(form.AdministrationId), "Choose a dose of this visit.");
            orderId = dose.ClinicOrderId;
        }
        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        var r = new ClinicAdverseReaction
        {
            StudentId = v.StudentId, VisitId = v.Id, AdministrationId = form.AdministrationId, OrderId = orderId, ObservedAt = now, Severity = form.Severity,
            DoctorInformedAt = form.DoctorInformed ? now : null, DoctorInformedBy = form.DoctorInformed ? kit.Actor() : null, ByStaffId = kit.User.StaffId, By = kit.Actor(),
            CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
        };
        r.Description = kit.Seal(description, ReactionsTable, nameof(r.Description), r.RecordKey);
        r.ActionTaken = kit.Seal(SaText.Clean(form.ActionTaken, ClinicAdverseReaction.TextMaxLength), ReactionsTable, nameof(r.ActionTaken), r.RecordKey);
        var fu = new ClinicFollowUp { StudentId = v.StudentId, VisitId = v.Id, DueOn = SchoolTime.Current.Today.AddDays(1), Source = FollowUpSource.AdverseReaction, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() };
        fu.What = kit.Seal("Review after an adverse reaction to a medicine", "ClinicFollowUps", nameof(fu.What), fu.RecordKey);
        Db.ClinicFollowUps.Add(fu);
        await Db.SaveChangesAsync(ct);
        r.FollowUpId = fu.Id;
        Db.ClinicAdverseReactions.Add(r);
        // Escalation: the urgency rises with the reaction (never lowered here).
        var urgency = form.Severity switch { AdverseReactionSeverity.Severe => ClinicUrgency.Emergency, AdverseReactionSeverity.Moderate => ClinicUrgency.Urgent, _ => ClinicUrgency.NeedsAttention };
        if (v.IsOpen && urgency > v.Urgency)
        {
            kit.SetUrgency(v, urgency, "Adverse reaction");
            if (urgency == ClinicUrgency.Emergency && v.EmergencyDeclaredAt is null) { v.EmergencyDeclaredAt = now; v.EmergencyDeclaredBy = kit.Actor(); }
        }
        kit.Event(v, ClinicVisitEventKind.DoseRecorded, $"Adverse reaction recorded ({form.Severity})");
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicAdverseReaction", v.Id, "Adverse reaction", form.Severity.ToString());
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await kit.Recorder.RecordAsync("ClinicAdverseReaction", r.Id, "Adverse reaction", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.AdverseReaction, true, ct);
        return ServiceResult.Ok(r.Id);
    }
}

// ============================================================================ medicine stock

public sealed class StockReceiptForm
{
    public int? MedicineId { get; set; }
    public string? BatchNumber { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public string? Unit { get; set; }
    public decimal? Quantity { get; set; }
    public string? Supplier { get; set; }
    public string? StorageLocation { get; set; }
    public DateOnly? ReceivedOn { get; set; }
}

public sealed record StockBatchRow(int Id, int MedicineId, string BatchNumber, DateOnly ExpiresOn, string Unit, decimal Balance, decimal Received, string? Supplier, string? Location,
    DateOnly ReceivedOn, bool Expired, bool ExpiringSoon);

public sealed record StockMedicineRow(int Id, string Label, MedicineCategory? Category, decimal Available, string? Unit, decimal? Minimum, bool Low, int ExpiredBatches,
    DateOnly? NextExpiry, IReadOnlyList<StockBatchRow> Batches);

public sealed record StockMoveRow(long Id, DateTime At, string Medicine, string BatchNumber, StockTransactionKind Kind, decimal Quantity, decimal BalanceAfter, string? Reason,
    string? By, bool Reversed, long? AdministrationId);

public sealed record InteractionRow(int Id, string A, string B, string? Note, bool IsActive);

public sealed class StockPage
{
    public required IReadOnlyList<StockMedicineRow> Medicines { get; init; }
    public required IReadOnlyList<StockMoveRow> Movements { get; init; }
    public required IReadOnlyList<(int Id, string Label)> MedicineOptions { get; init; }
    public required IReadOnlyList<InteractionRow> Interactions { get; init; }
    public bool CanManage { get; init; }
    public bool CanManageInteractions { get; init; }
    public StockReceiptForm Form { get; init; } = new();
}

public interface IClinicStockService
{
    Task<StockPage> PageAsync(StockReceiptForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> ReceiveAsync(StockReceiptForm form, CancellationToken ct = default);
    Task<ServiceResult> AdjustAsync(int batchId, StockTransactionKind kind, decimal? quantity, string? reason, CancellationToken ct = default);
    Task<ServiceResult> ReconcileAsync(int batchId, decimal? counted, string? reason, CancellationToken ct = default);
    Task<ServiceResult> ReverseAsync(long transactionId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> AddInteractionAsync(string? a, string? b, string? note, CancellationToken ct = default);
    Task<ServiceResult> SetInteractionActiveAsync(int id, bool active, CancellationToken ct = default);
}

public sealed class ClinicStockService(ClinicDayKit kit) : IClinicStockService
{
    public const string RecordType = "ClinicStock";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public async Task<StockPage> PageAsync(StockReceiptForm? posted = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.StockView, ClinicPermission.StockManage);
        var today = SchoolTime.Current.Today;
        var meds = await Db.ClinicMedicines.AsNoTracking().Where(m => m.IsActive || Db.ClinicStockBatches.Any(b => b.MedicineId == m.Id && b.Balance > 0))
            .OrderBy(m => m.Category).ThenBy(m => m.Name).ToListAsync(ct);
        var batches = await Db.ClinicStockBatches.AsNoTracking().OrderBy(b => b.ExpiresOn).ToListAsync(ct);
        var rows = meds.Select(m =>
        {
            var of = batches.Where(b => b.MedicineId == m.Id).Select(b => new StockBatchRow(b.Id, b.MedicineId, b.BatchNumber, b.ExpiresOn, b.Unit, b.Balance, b.ReceivedQuantity,
                b.Supplier, b.StorageLocation, b.ReceivedOn, b.ExpiresOn < today, b.ExpiresOn >= today && b.ExpiresOn <= today.AddDays(30))).ToList();
            var available = of.Where(b => !b.Expired).Sum(b => b.Balance);
            return new StockMedicineRow(m.Id, ClinicVisitMedicationService.Label(m), m.Category, available, of.FirstOrDefault()?.Unit, m.MinimumStock,
                m.MinimumStock is { } min && available < min, of.Count(b => b.Expired && b.Balance > 0), of.Where(b => !b.Expired && b.Balance > 0).Select(b => (DateOnly?)b.ExpiresOn).Min(), of);
        }).ToList();
        var moves = await Db.ClinicStockTransactions.AsNoTracking().OrderByDescending(t => t.At).ThenByDescending(t => t.Id).Take(100)
            .Select(t => new { t.Id, t.At, t.Batch.Medicine.Name, t.Batch.Medicine.Strength, t.Batch.BatchNumber, t.Kind, t.Quantity, t.BalanceAfter, t.Reason, t.By, t.AdministrationId,
                Reversed = Db.ClinicStockTransactions.Any(r => r.ReversesId == t.Id) }).ToListAsync(ct);
        return new StockPage
        {
            Medicines = rows,
            Movements = moves.Select(t => new StockMoveRow(t.Id, t.At, t.Name + (t.Strength is null ? "" : " " + t.Strength), t.BatchNumber, t.Kind, t.Quantity, t.BalanceAfter, t.Reason, t.By,
                t.Reversed, t.AdministrationId)).ToList(),
            MedicineOptions = meds.Where(m => m.IsActive).Select(m => (m.Id, ClinicVisitMedicationService.Label(m))).ToList(),
            Interactions = await Db.ClinicMedicineInteractions.AsNoTracking().OrderByDescending(i => i.IsActive).ThenBy(i => i.IngredientA)
                .Select(i => new InteractionRow(i.Id, i.IngredientA, i.IngredientB, i.Note, i.IsActive)).ToListAsync(ct),
            CanManage = await kit.Clinic.HasAsync(ClinicPermission.StockManage, ct),
            CanManageInteractions = await kit.Clinic.HasAnyAsync(ct, ClinicPermission.MedicationsPrescribe, ClinicPermission.StandingOrdersManage),
            Form = posted ?? new StockReceiptForm { ReceivedOn = today },
        };
    }

    public async Task<ServiceResult> ReceiveAsync(StockReceiptForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StockManage, ct);
        var result = new ServiceResult();
        var m = form.MedicineId is { } mid ? await Db.ClinicMedicines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == mid && x.IsActive, ct) : null;
        if (m is null) result.AddError(nameof(form.MedicineId), "Choose an active medicine from the catalogue.");
        var batchNo = SaText.Clean(form.BatchNumber, ClinicStockBatch.BatchMaxLength);
        if (batchNo is null) result.AddError(nameof(form.BatchNumber), "Enter the batch (lot) number on the package.");
        if (form.ExpiresOn is null) result.AddError(nameof(form.ExpiresOn), "Enter the expiry date on the package.");
        else if (form.ExpiresOn < SchoolTime.Current.Today) result.AddError(nameof(form.ExpiresOn), "This batch has already expired: it cannot be received.");
        var unit = SaText.Clean(form.Unit, ClinicMedicationOrder.UnitMaxLength);
        if (unit is null) result.AddError(nameof(form.Unit), "Enter the stock unit (for example tablet, bottle, ml).");
        if (form.Quantity is not { } q || q <= 0) result.AddError(nameof(form.Quantity), "Enter the quantity received.");
        if (!result.Succeeded) return result;
        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        var batch = await Db.ClinicStockBatches.FirstOrDefaultAsync(b => b.MedicineId == m!.Id && b.BatchNumber == batchNo, ct);
        if (batch is not null)
        {
            if (batch.ExpiresOn != form.ExpiresOn || !string.Equals(batch.Unit, unit, StringComparison.OrdinalIgnoreCase))
                return ServiceResult.Fail(nameof(form.BatchNumber), "This batch number is already recorded with another expiry date or unit: check the package.");
            batch.ReceivedQuantity += form.Quantity!.Value;
            batch.Balance += form.Quantity.Value;
            batch.UpdatedBy = kit.Actor();
        }
        else
        {
            batch = new ClinicStockBatch
            {
                MedicineId = m!.Id, BatchNumber = batchNo!, ExpiresOn = form.ExpiresOn!.Value, Unit = unit!, Supplier = SaText.Clean(form.Supplier, ClinicStockBatch.TextMaxLength),
                StorageLocation = SaText.Clean(form.StorageLocation, ClinicStockBatch.TextMaxLength), ReceivedOn = form.ReceivedOn ?? SchoolTime.Current.Today,
                ReceivedQuantity = form.Quantity!.Value, Balance = form.Quantity.Value, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
            };
            Db.ClinicStockBatches.Add(batch);
        }
        await Db.SaveChangesAsync(ct);
        Db.ClinicStockTransactions.Add(new ClinicStockTransaction
        {
            BatchId = batch.Id, MedicineId = batch.MedicineId, Kind = StockTransactionKind.Receipt, Quantity = form.Quantity!.Value, BalanceAfter = batch.Balance,
            Reason = SaText.Clean(form.Supplier, ClinicStockTransaction.ReasonMaxLength), At = now, ByStaffId = kit.User.StaffId, By = kit.Actor(),
        });
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, batch.Id, "Stock received", $"{m!.Name} · batch {batch.BatchNumber} · +{ClinicVisitMedicationService.Amount(form.Quantity.Value)} {batch.Unit}");
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(batch.Id);
    }

    /// <summary>Applies a signed change atomically (never below zero) and records the movement.</summary>
    private async Task<ServiceResult> MoveAsync(ClinicStockBatch batch, StockTransactionKind kind, decimal delta, string? reason, long? reverses, CancellationToken ct)
    {
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        var changed = await Db.ClinicStockBatches.Where(b => b.Id == batch.Id && b.Balance + delta >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Balance, b => b.Balance + delta), ct);
        if (changed == 0) return ServiceResult.Fail("quantity", "The balance cannot go below zero.");
        var after = await Db.ClinicStockBatches.AsNoTracking().Where(b => b.Id == batch.Id).Select(b => b.Balance).FirstAsync(ct);
        Db.ClinicStockTransactions.Add(new ClinicStockTransaction
        {
            BatchId = batch.Id, MedicineId = batch.MedicineId, Kind = kind, Quantity = delta, BalanceAfter = after, Reason = reason, ReversesId = reverses,
            At = SchoolTime.Current.UtcNow, ByStaffId = kit.User.StaffId, By = kit.Actor(),
        });
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, batch.Id, ClinicDayLabels.StockKind(kind), $"batch {batch.BatchNumber} · {(delta > 0 ? "+" : "")}{ClinicVisitMedicationService.Amount(delta)} {batch.Unit}");
        try
        {
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            Db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "This movement was already reversed.");
        }
        return ServiceResult.Ok(batch.Id);
    }

    public async Task<ServiceResult> AdjustAsync(int batchId, StockTransactionKind kind, decimal? quantity, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StockManage, ct);
        if (kind is not (StockTransactionKind.Adjustment or StockTransactionKind.Damaged or StockTransactionKind.Expired)) return ServiceResult.Fail("kind", "Choose adjustment, damaged or expired.");
        var batch = await Db.ClinicStockBatches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == batchId, ct);
        if (batch is null) return ServiceResult.Fail("", "This batch no longer exists.");
        if (quantity is not { } q || q == 0) return ServiceResult.Fail("quantity", "Enter the quantity.");
        var clean = SaText.Clean(reason, ClinicStockTransaction.ReasonMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason for the movement.");
        var delta = kind == StockTransactionKind.Adjustment ? q : -Math.Abs(q);
        return await MoveAsync(batch, kind, delta, clean, null, ct);
    }

    public async Task<ServiceResult> ReconcileAsync(int batchId, decimal? counted, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StockManage, ct);
        var batch = await Db.ClinicStockBatches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == batchId, ct);
        if (batch is null) return ServiceResult.Fail("", "This batch no longer exists.");
        if (counted is not { } c || c < 0) return ServiceResult.Fail("counted", "Enter the quantity counted on the shelf.");
        var delta = c - batch.Balance;
        if (delta == 0)
        {
            kit.Activity.Add(ErpModule.HealthClinic, RecordType, batch.Id, "Reconciled", $"batch {batch.BatchNumber}: count matches ({ClinicVisitMedicationService.Amount(c)} {batch.Unit})");
            await Db.SaveChangesAsync(ct);
            return ServiceResult.Ok(batch.Id);
        }
        var clean = SaText.Clean(reason, ClinicStockTransaction.ReasonMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "The count differs from the record: give the reason.");
        return await MoveAsync(batch, StockTransactionKind.Reconciliation, delta, $"Count {ClinicVisitMedicationService.Amount(c)}: {clean}", null, ct);
    }

    public async Task<ServiceResult> ReverseAsync(long transactionId, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.StockManage, ct);
        var t = await Db.ClinicStockTransactions.AsNoTracking().Include(x => x.Batch).FirstOrDefaultAsync(x => x.Id == transactionId, ct);
        if (t is null) return ServiceResult.Fail("", "This movement no longer exists.");
        if (t.Kind == StockTransactionKind.Reversal) return ServiceResult.Fail("", "A reversal is not reversed: record an adjustment instead.");
        if (await Db.ClinicStockTransactions.AnyAsync(r => r.ReversesId == t.Id, ct)) return ServiceResult.Fail("", "This movement was already reversed.");
        var clean = SaText.Clean(reason, ClinicStockTransaction.ReasonMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason for the reversal.");
        return await MoveAsync(t.Batch, StockTransactionKind.Reversal, -t.Quantity, clean, t.Id, ct);
    }

    public async Task<ServiceResult> AddInteractionAsync(string? a, string? b, string? note, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationsPrescribe, ClinicPermission.StandingOrdersManage);
        var x = SaText.Clean(a, ClinicMedicineInteraction.IngredientMaxLength);
        var y = SaText.Clean(b, ClinicMedicineInteraction.IngredientMaxLength);
        if (x is null || y is null || string.Equals(x, y, StringComparison.OrdinalIgnoreCase)) return ServiceResult.Fail("a", "Enter two different active ingredients.");
        var (first, second) = string.CompareOrdinal(x, y) < 0 ? (x, y) : (y, x);
        if (await Db.ClinicMedicineInteractions.AnyAsync(i => i.IngredientA == first && i.IngredientB == second, ct)) return ServiceResult.Fail("a", "This pair is already listed.");
        var row = new ClinicMedicineInteraction { IngredientA = first, IngredientB = second, Note = SaText.Clean(note, ClinicMedicineInteraction.NoteMaxLength), CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() };
        Db.ClinicMedicineInteractions.Add(row);
        await Db.SaveChangesAsync(ct);
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicMedicineInteraction", row.Id, "Interaction listed", $"{first} + {second}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(row.Id);
    }

    public async Task<ServiceResult> SetInteractionActiveAsync(int id, bool active, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationsPrescribe, ClinicPermission.StandingOrdersManage);
        var row = await Db.ClinicMedicineInteractions.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (row is null) return ServiceResult.Fail("", "This pair no longer exists.");
        row.IsActive = active;
        row.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicMedicineInteraction", row.Id, active ? "Interaction re-activated" : "Interaction deactivated", $"{row.IngredientA} + {row.IngredientB}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(row.Id);
    }
}
