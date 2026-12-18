using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ visit header shared by the care screens

public sealed record CareHeader(int VisitId, string Number, int StudentId, string StudentName, string? ClassName, ClinicVisitStatus Status, ClinicVisitStage Stage,
    ClinicUrgency Urgency, DateTime ArrivedAt, string? Reasons, bool ClinicalAllowed, bool EmergencyBasis, string? Nurse, string? Doctor, string Version)
{
    public bool IsOpen => Status is ClinicVisitStatus.EnRoute or ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation or ClinicVisitStatus.AwaitingPickup;
}

public static class CareHeaders
{
    public static async Task<CareHeader?> LoadAsync(ClinicDayKit kit, int visitId, CancellationToken ct)
    {
        var v = await kit.Db.ClinicVisits.AsNoTracking().Include(x => x.Student).Include(x => x.SchoolClass)
            .FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return null;
        var allowed = await kit.ClinicalAllowedAsync(v, ct);
        return new CareHeader(v.Id, v.Number, v.StudentId, v.Student.FullName, v.SchoolClass?.Name, v.Status, v.Stage, v.Urgency, v.ArrivedAt,
            allowed ? ClinicReasons.Text(v.Reasons) : null, allowed, v.EmergencyBasisAt is not null, v.AssignedNurseName, v.AssignedDoctorName, SaVersion.Encode(v.RowVersion));
    }
}

// ============================================================================ nurse assessment

public sealed class AssessmentForm
{
    public string? MainComplaint { get; set; }
    public string? Symptoms { get; set; }
    public string? Onset { get; set; }
    public decimal? TemperatureC { get; set; }
    public int? Pulse { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? SpO2 { get; set; }
    public decimal? WeightKg { get; set; }
    public int? PainScore { get; set; }
    public AvpuLevel? Avpu { get; set; }
    public bool VisibleInjury { get; set; }
    public string? InjuryDescription { get; set; }
    public string? Observations { get; set; }
    public ClinicUrgency Urgency { get; set; } = ClinicUrgency.Routine;
    public AssessmentDecision Decision { get; set; } = AssessmentDecision.ToDoctor;

    /// <summary>The nurse saw the out-of-range warning and confirms the readings.</summary>
    public bool ConfirmOutOfRange { get; set; }
    public string? Version { get; set; }
}

public sealed record AssessmentRow(int Id, DateTime At, string? By, string? Complaint, string? Symptoms, string? Onset, AvpuLevel? Avpu, bool VisibleInjury, string? Injury,
    string? Observations, ClinicUrgency Urgency, AssessmentDecision Decision, VitalsRow? Vitals, decimal? WeightKg, bool OutOfRangeConfirmed);

public sealed class AssessmentPage
{
    public required CareHeader Visit { get; init; }
    public required IReadOnlyList<AssessmentRow> Assessments { get; init; }
    public required IReadOnlyList<VitalAlertRange> Alerts { get; init; }
    public required ClinicProfileView Clinic { get; init; }
    public required AssessmentForm Form { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public bool CanRecord { get; init; }
    public IReadOnlyList<ReceptionAlert> HealthAlerts { get; init; } = [];
}

// ============================================================================ doctor consultation

public sealed class ConsultationForm
{
    public string? Observations { get; set; }
    public string? Findings { get; set; }
    public string? PreliminaryAssessment { get; set; }
    public string? Diagnosis { get; set; }
    public string? Plan { get; set; }
    public string? Recommendations { get; set; }
    public string? FollowUp { get; set; }
    public DateOnly? FollowUpOn { get; set; }
    public ReferralDecision? Referral { get; set; }
    public bool? CanReturnToClass { get; set; }
    public bool? GuardianCollectionRequired { get; set; }

    /// <summary>Required for an amendment of a finalized consultation.</summary>
    public string? Reason { get; set; }
    public string? Version { get; set; }
}

public sealed record RevisionRow(int Revision, DateTime At, string? By, string? ChangedFields, string? Reason, IReadOnlyDictionary<string, string?> Values);

public sealed class ConsultationPage
{
    public required CareHeader Visit { get; init; }
    public int? ConsultationId { get; init; }
    public ConsultationStatus? Status { get; init; }
    public int Revision { get; init; }
    public string? Doctor { get; init; }
    public DateTime? FinalizedAt { get; init; }
    public required ConsultationForm Form { get; init; }
    public required IReadOnlyList<RevisionRow> Revisions { get; init; }
    public required IReadOnlyList<AssessmentRow> Assessments { get; init; }
    public bool CanWrite { get; init; }
    public bool CanAmend { get; init; }
    public string? DoctorProblem { get; init; }
    public IReadOnlyList<ReceptionAlert> HealthAlerts { get; init; } = [];
}

public interface IClinicCareService
{
    Task<AssessmentPage?> AssessmentAsync(int visitId, AssessmentForm? posted = null, IReadOnlyList<string>? warnings = null, CancellationToken ct = default);
    Task<(ServiceResult Result, IReadOnlyList<string> Warnings)> RecordAssessmentAsync(int visitId, AssessmentForm form, CancellationToken ct = default);
    Task<ConsultationPage?> ConsultationAsync(int visitId, ConsultationForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveConsultationAsync(int visitId, ConsultationForm form, bool finalize, CancellationToken ct = default);
    Task<ServiceResult> AmendConsultationAsync(int visitId, ConsultationForm form, CancellationToken ct = default);

    /// <summary>The out-of-range readings against the school's alert ranges (empty when none is configured).</summary>
    Task<IReadOnlyList<string>> OutOfRangeAsync(AssessmentForm form, CancellationToken ct = default);
}

public sealed class ClinicCareService(ClinicDayKit kit, IClinicSetupService setup) : IClinicCareService
{
    private const string AssessTable = "NurseAssessments";
    private const string ConsultTable = "DoctorConsultations";
    private const string RevisionTable = "ConsultationRevisions";
    private const string FollowTable = "ClinicFollowUps";
    public const string RecordType = ClinicVisitService.RecordType;
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    private static readonly string[] ConsultFields =
        [nameof(ConsultationForm.Observations), nameof(ConsultationForm.Findings), nameof(ConsultationForm.PreliminaryAssessment), nameof(ConsultationForm.Diagnosis),
         nameof(ConsultationForm.Plan), nameof(ConsultationForm.Recommendations), nameof(ConsultationForm.FollowUp), nameof(ConsultationForm.FollowUpOn),
         nameof(ConsultationForm.Referral), nameof(ConsultationForm.CanReturnToClass), nameof(ConsultationForm.GuardianCollectionRequired)];

    public static string FieldLabel(string f) => f switch
    {
        nameof(ConsultationForm.Observations) => "Observations",
        nameof(ConsultationForm.Findings) => "Examination findings",
        nameof(ConsultationForm.PreliminaryAssessment) => "Preliminary assessment",
        nameof(ConsultationForm.Diagnosis) => "Diagnosis",
        nameof(ConsultationForm.Plan) => "Treatment plan",
        nameof(ConsultationForm.Recommendations) => "Recommendations",
        nameof(ConsultationForm.FollowUp) => "Follow-up",
        nameof(ConsultationForm.FollowUpOn) => "Follow-up date",
        nameof(ConsultationForm.Referral) => "Referral decision",
        nameof(ConsultationForm.CanReturnToClass) => "Can return to class",
        nameof(ConsultationForm.GuardianCollectionRequired) => "Guardian collection required",
        _ => f,
    };

    // ------------------------------------------------------------------ assessment

    private async Task<IReadOnlyList<ReceptionAlert>> HealthAlertsAsync(int studentId, bool allowed, CancellationToken ct)
    {
        if (!allowed || !await kit.Clinic.HasAsync(ClinicPermission.ProfilesView, ct)) return [];
        return (await Db.HealthConditions.AsNoTracking().Where(c => c.StudentId == studentId && c.Active).OrderByDescending(c => c.Severity).ThenBy(c => c.Name)
            .Select(c => new { c.Name, c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, c.Category }).ToListAsync(ct))
            .Select(c => new ReceptionAlert(c.Name, c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, c.Category == HealthConditionCategory.Allergy)).ToList();
    }

    private async Task<List<AssessmentRow>> AssessmentsAsync(int visitId, CancellationToken ct)
    {
        var rows = await Db.NurseAssessments.AsNoTracking().Include(a => a.VitalSign).Where(a => a.VisitId == visitId).OrderByDescending(a => a.AssessedAt).ToListAsync(ct);
        return rows.Select(a => new AssessmentRow(a.Id, a.AssessedAt, a.By,
            kit.Open(a.MainComplaint, AssessTable, nameof(a.MainComplaint), a.RecordKey), kit.Open(a.Symptoms, AssessTable, nameof(a.Symptoms), a.RecordKey),
            kit.Open(a.Onset, AssessTable, nameof(a.Onset), a.RecordKey), a.Avpu, a.VisibleInjury, kit.Open(a.InjuryDescription, AssessTable, nameof(a.InjuryDescription), a.RecordKey),
            kit.Open(a.Observations, AssessTable, nameof(a.Observations), a.RecordKey), a.Urgency, a.Decision,
            a.VitalSign is { } v ? new VitalsRow(v.Id, v.RecordedAt, v.TemperatureC, v.Systolic, v.Diastolic, v.Pulse, v.RespiratoryRate, v.SpO2, v.GlucoseMgDl, v.PainScore, v.By, v.StruckAt, v.StruckReason) : null,
            a.VitalSign?.WeightKg, a.OutOfRangeConfirmed)).ToList();
    }

    public async Task<AssessmentPage?> AssessmentAsync(int visitId, AssessmentForm? posted = null, IReadOnlyList<string>? warnings = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.AssessmentRecord, ClinicPermission.VisitsView);
        var header = await CareHeaders.LoadAsync(kit, visitId, ct);
        if (header is null) return null;
        var list = header.ClinicalAllowed ? await AssessmentsAsync(visitId, ct) : [];
        await kit.Recorder.RecordAsync(RecordType, visitId, header.ClinicalAllowed ? "Nurse assessment" : "Nurse assessment (clinical part withheld)", SensitiveAccessAction.View, header.StudentId, ct: ct);
        return new AssessmentPage
        {
            Visit = header, Assessments = list, Alerts = await setup.AlertRangesAsync(ct), Clinic = await setup.ProfileAsync(ct),
            Form = posted ?? new AssessmentForm { Urgency = header.Urgency, Version = header.Version }, Warnings = warnings ?? [],
            CanRecord = header.IsOpen && header.ClinicalAllowed && await kit.Clinic.HasAsync(ClinicPermission.AssessmentRecord, ct),
            HealthAlerts = await HealthAlertsAsync(header.StudentId, header.ClinicalAllowed, ct),
        };
    }

    public async Task<IReadOnlyList<string>> OutOfRangeAsync(AssessmentForm form, CancellationToken ct = default)
    {
        var ranges = await setup.AlertRangesAsync(ct);
        var values = new Dictionary<string, decimal?>
        {
            ["TemperatureC"] = form.TemperatureC, ["Pulse"] = form.Pulse, ["RespiratoryRate"] = form.RespiratoryRate, ["SpO2"] = form.SpO2,
            ["Systolic"] = form.Systolic, ["Diastolic"] = form.Diastolic, ["PainScore"] = form.PainScore,
        };
        var list = new List<string>();
        foreach (var r in ranges)
        {
            if (values.GetValueOrDefault(r.Key) is not { } x) continue;
            if (r.Low is { } l && x < l) list.Add($"{r.Label}: {x.ToString(CultureInfo.InvariantCulture)} is below the school's alert value {l.ToString(CultureInfo.InvariantCulture)}.");
            if (r.High is { } h && x > h) list.Add($"{r.Label}: {x.ToString(CultureInfo.InvariantCulture)} is above the school's alert value {h.ToString(CultureInfo.InvariantCulture)}.");
        }
        return list;
    }

    public async Task<(ServiceResult Result, IReadOnlyList<string> Warnings)> RecordAssessmentAsync(int visitId, AssessmentForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.AssessmentRecord, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return (ServiceResult.Fail("", ClinicDayKit.VisitGone), []);
        if (v.Status == ClinicVisitStatus.EnRoute) return (ServiceResult.Fail("", "The student has not arrived yet."), []);
        if (!await kit.ClinicalAllowedAsync(v, ct)) return (ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis), []);
        if (!SaVersion.Expect(Db, v, x => x.RowVersion, form.Version)) return (ServiceResult.Fail("", SaVersion.StaleMessage), []);
        var result = new ServiceResult();
        var vitals = new VitalsForm
        {
            TemperatureC = form.TemperatureC, Systolic = form.Systolic, Diastolic = form.Diastolic, Pulse = form.Pulse, RespiratoryRate = form.RespiratoryRate,
            SpO2 = form.SpO2, PainScore = form.PainScore,
        };
        var anyVital = form.TemperatureC is not null || form.Systolic is not null || form.Diastolic is not null || form.Pulse is not null || form.RespiratoryRate is not null
            || form.SpO2 is not null || form.PainScore is not null;
        if (anyVital) foreach (var e in ClinicVisitService.ValidateVitals(vitals).Errors) result.AddError(e.Key, e.Value);
        if (form.WeightKg is { } w && (w < 2 || w > 250)) result.AddError(nameof(form.WeightKg), "Weight must be between 2 and 250 kg: check for a typing error.");
        if (form.Avpu is { } avpu && !Enum.IsDefined(avpu)) result.AddError(nameof(form.Avpu), "Choose the responsiveness level.");
        if (!Enum.IsDefined(form.Urgency)) result.AddError(nameof(form.Urgency), "Choose the urgency.");
        if (!Enum.IsDefined(form.Decision)) result.AddError(nameof(form.Decision), "Choose what happens next.");
        var complaint = SaText.Clean(form.MainComplaint, NurseAssessment.TextMaxLength);
        if (complaint is null) result.AddError(nameof(form.MainComplaint), "Record the main complaint as the student describes it.");
        var injury = SaText.Clean(form.InjuryDescription, NurseAssessment.TextMaxLength);
        if (form.VisibleInjury && injury is null) result.AddError(nameof(form.InjuryDescription), "Describe the visible injury.");
        if (!result.Succeeded) return (result, []);
        var warnings = await OutOfRangeAsync(form, ct);
        if (warnings.Count > 0 && !form.ConfirmOutOfRange)
            return (ServiceResult.Fail(nameof(form.ConfirmOutOfRange), "Some readings are outside the school's alert values: check them, then confirm to save."), warnings);

        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        ClinicVitalSign? sign = null;
        if (anyVital || form.WeightKg is not null)
        {
            sign = new ClinicVitalSign
            {
                VisitId = v.Id, StudentId = v.StudentId, RecordedAt = now, TemperatureC = form.TemperatureC, Systolic = form.Systolic, Diastolic = form.Diastolic,
                Pulse = form.Pulse, RespiratoryRate = form.RespiratoryRate, SpO2 = form.SpO2, PainScore = form.PainScore, WeightKg = form.WeightKg,
                ByStaffId = kit.User.StaffId, By = kit.Actor(),
            };
            Db.ClinicVitalSigns.Add(sign);
        }
        if (sign is not null) await Db.SaveChangesAsync(ct);
        var a = new NurseAssessment
        {
            VisitId = v.Id, StudentId = v.StudentId, AssessedAt = now, Avpu = form.Avpu, VisibleInjury = form.VisibleInjury, Urgency = form.Urgency, Decision = form.Decision,
            VitalSignId = sign?.Id, OutOfRangeConfirmed = warnings.Count > 0, ByStaffId = kit.User.StaffId, By = kit.Actor(),
        };
        a.MainComplaint = kit.Seal(complaint, AssessTable, nameof(a.MainComplaint), a.RecordKey);
        a.Symptoms = kit.Seal(SaText.Clean(form.Symptoms, NurseAssessment.TextMaxLength), AssessTable, nameof(a.Symptoms), a.RecordKey);
        a.Onset = kit.Seal(SaText.Clean(form.Onset, NurseAssessment.TextMaxLength), AssessTable, nameof(a.Onset), a.RecordKey);
        a.InjuryDescription = kit.Seal(form.VisibleInjury ? injury : null, AssessTable, nameof(a.InjuryDescription), a.RecordKey);
        a.Observations = kit.Seal(SaText.Clean(form.Observations, NurseAssessment.TextMaxLength), AssessTable, nameof(a.Observations), a.RecordKey);
        Db.NurseAssessments.Add(a);

        if (v.AssignedNurseStaffId is null && await kit.MyProfileAsync(ct) is { } me)
        {
            v.AssignedNurseStaffId = me.StaffMemberId;
            v.AssignedNurseName = me.StaffMember.FullName;
            kit.Step(v, ClinicStepKind.NurseAssigned, null, me.StaffMemberId, "Recorded the assessment");
        }
        if (v.Stage == ClinicVisitStage.Waiting) kit.SetStage(v, ClinicVisitStage.NurseAssessment, "Assessment started");
        var urgency = form.Decision == AssessmentDecision.Emergency ? ClinicUrgency.Emergency : form.Urgency;
        kit.SetUrgency(v, urgency, "Nurse assessment");
        if (urgency == ClinicUrgency.Emergency && v.EmergencyDeclaredAt is null)
        {
            v.EmergencyDeclaredAt = now;
            v.EmergencyDeclaredBy = kit.Actor();
            kit.Event(v, ClinicVisitEventKind.EmergencyDeclared, "Emergency declared at the assessment");
        }
        if (v.Stage is ClinicVisitStage.NurseAssessment or ClinicVisitStage.Treatment or ClinicVisitStage.WaitingForDoctor)
        {
            var next = form.Decision switch
            {
                AssessmentDecision.ToDoctor => ClinicVisitStage.WaitingForDoctor,
                AssessmentDecision.SimpleCare => ClinicVisitStage.Treatment,
                AssessmentDecision.ReadyToReturn => ClinicVisitStage.ReadyForDischarge,
                AssessmentDecision.Emergency => ClinicVisitStage.WaitingForDoctor,
                _ => v.Stage,
            };
            kit.SetStage(v, next, $"Assessment: {ClinicDayLabels.Decision(form.Decision)}");
        }
        if (v.RecordedWithoutConsent) v.RecordedWithoutConsent = false;
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.AssessmentRecorded, $"Nurse assessment · {ClinicDayLabels.Urgency(urgency)} · {ClinicDayLabels.Decision(form.Decision)}");
        try
        {
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return (ServiceResult.Fail("", SaVersion.StaleMessage), []); }
        await kit.Recorder.RecordAsync(RecordType, v.Id, "Nurse assessment", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return (ServiceResult.Ok(v.Id), warnings);
    }

    // ------------------------------------------------------------------ consultation

    public async Task<ConsultationPage?> ConsultationAsync(int visitId, ConsultationForm? posted = null, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.ConsultationRecord, ClinicPermission.VisitsView);
        var header = await CareHeaders.LoadAsync(kit, visitId, ct);
        if (header is null) return null;
        var c = await Db.DoctorConsultations.AsNoTracking().FirstOrDefaultAsync(x => x.VisitId == visitId, ct);
        var form = posted ?? (c is not null && header.ClinicalAllowed ? ToForm(c) : new ConsultationForm());
        if (posted is null) form.Version = c is null ? header.Version : SaVersion.Encode(c.RowVersion);
        var revisions = new List<RevisionRow>();
        if (c is not null && header.ClinicalAllowed)
            foreach (var r in await Db.ConsultationRevisions.AsNoTracking().Where(r => r.ConsultationId == c.Id).OrderByDescending(r => r.Revision).ToListAsync(ct))
            {
                var json = kit.Open(r.Snapshot, RevisionTable, nameof(r.Snapshot), r.RecordKey);
                var values = json is null ? new Dictionary<string, string?>() : JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? [];
                revisions.Add(new RevisionRow(r.Revision, r.At, r.By, r.ChangedFields, kit.Open(r.Reason, RevisionTable, nameof(r.Reason), r.RecordKey), values));
            }
        var canRecord = await kit.Clinic.HasAsync(ClinicPermission.ConsultationRecord, ct);
        var (doctor, problem) = canRecord ? await kit.VerifiedDoctorAsync(ct) : (null, null);
        // Writing a consultation needs an active Doctor profile; the licence check is enforced for prescribing (Medication).
        var me = canRecord ? await kit.MyProfileAsync(ct) : null;
        var isDoctor = me is { Role: ClinicStaffRole.Doctor };
        await kit.Recorder.RecordAsync(RecordType, visitId, header.ClinicalAllowed ? "Doctor consultation" : "Doctor consultation (clinical part withheld)", SensitiveAccessAction.View, header.StudentId, ct: ct);
        return new ConsultationPage
        {
            Visit = header, ConsultationId = c?.Id, Status = c?.Status, Revision = c?.Revision ?? 0, Doctor = c?.DoctorName, FinalizedAt = c?.FinalizedAt, Form = form,
            Revisions = revisions, Assessments = header.ClinicalAllowed ? await AssessmentsAsync(visitId, ct) : [],
            CanWrite = canRecord && isDoctor && header.ClinicalAllowed && header.IsOpen && c?.Status != ConsultationStatus.Finalized,
            CanAmend = isDoctor && header.ClinicalAllowed && c?.Status == ConsultationStatus.Finalized && await kit.Clinic.HasAsync(ClinicPermission.ConsultationAmend, ct),
            DoctorProblem = canRecord && !isDoctor ? "Only a doctor with an active clinic profile linked to this account can write a consultation." : (isDoctor ? problem : null),
            HealthAlerts = await HealthAlertsAsync(header.StudentId, header.ClinicalAllowed, ct),
        };
    }

    private ConsultationForm ToForm(DoctorConsultation c) => new()
    {
        Observations = kit.Open(c.Observations, ConsultTable, nameof(c.Observations), c.RecordKey), Findings = kit.Open(c.Findings, ConsultTable, nameof(c.Findings), c.RecordKey),
        PreliminaryAssessment = kit.Open(c.PreliminaryAssessment, ConsultTable, nameof(c.PreliminaryAssessment), c.RecordKey),
        Diagnosis = kit.Open(c.Diagnosis, ConsultTable, nameof(c.Diagnosis), c.RecordKey), Plan = kit.Open(c.Plan, ConsultTable, nameof(c.Plan), c.RecordKey),
        Recommendations = kit.Open(c.Recommendations, ConsultTable, nameof(c.Recommendations), c.RecordKey), FollowUp = kit.Open(c.FollowUp, ConsultTable, nameof(c.FollowUp), c.RecordKey),
        FollowUpOn = c.FollowUpOn, Referral = c.Referral, CanReturnToClass = c.CanReturnToClass, GuardianCollectionRequired = c.GuardianCollectionRequired,
    };

    private static Dictionary<string, string?> Values(ConsultationForm f) => new()
    {
        [nameof(f.Observations)] = f.Observations, [nameof(f.Findings)] = f.Findings, [nameof(f.PreliminaryAssessment)] = f.PreliminaryAssessment,
        [nameof(f.Diagnosis)] = f.Diagnosis, [nameof(f.Plan)] = f.Plan, [nameof(f.Recommendations)] = f.Recommendations, [nameof(f.FollowUp)] = f.FollowUp,
        [nameof(f.FollowUpOn)] = f.FollowUpOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), [nameof(f.Referral)] = f.Referral is { } r ? ClinicDayLabels.Referral(r) : null,
        [nameof(f.CanReturnToClass)] = f.CanReturnToClass is { } b ? (b ? "Yes" : "No") : null,
        [nameof(f.GuardianCollectionRequired)] = f.GuardianCollectionRequired is { } g ? (g ? "Yes" : "No") : null,
    };

    private static ConsultationForm Clean(ConsultationForm f) => new()
    {
        Observations = SaText.Clean(f.Observations, DoctorConsultation.TextMaxLength), Findings = SaText.Clean(f.Findings, DoctorConsultation.TextMaxLength),
        PreliminaryAssessment = SaText.Clean(f.PreliminaryAssessment, DoctorConsultation.TextMaxLength), Diagnosis = SaText.Clean(f.Diagnosis, DoctorConsultation.TextMaxLength),
        Plan = SaText.Clean(f.Plan, DoctorConsultation.TextMaxLength), Recommendations = SaText.Clean(f.Recommendations, DoctorConsultation.TextMaxLength),
        FollowUp = SaText.Clean(f.FollowUp, DoctorConsultation.TextMaxLength), FollowUpOn = f.FollowUpOn, Referral = f.Referral, CanReturnToClass = f.CanReturnToClass,
        GuardianCollectionRequired = f.GuardianCollectionRequired, Reason = SaText.Clean(f.Reason, 300), Version = f.Version,
    };

    private void Apply(DoctorConsultation c, ConsultationForm f)
    {
        c.Observations = kit.Seal(f.Observations, ConsultTable, nameof(c.Observations), c.RecordKey);
        c.Findings = kit.Seal(f.Findings, ConsultTable, nameof(c.Findings), c.RecordKey);
        c.PreliminaryAssessment = kit.Seal(f.PreliminaryAssessment, ConsultTable, nameof(c.PreliminaryAssessment), c.RecordKey);
        c.Diagnosis = kit.Seal(f.Diagnosis, ConsultTable, nameof(c.Diagnosis), c.RecordKey);
        c.Plan = kit.Seal(f.Plan, ConsultTable, nameof(c.Plan), c.RecordKey);
        c.Recommendations = kit.Seal(f.Recommendations, ConsultTable, nameof(c.Recommendations), c.RecordKey);
        c.FollowUp = kit.Seal(f.FollowUp, ConsultTable, nameof(c.FollowUp), c.RecordKey);
        c.FollowUpOn = f.FollowUpOn;
        c.Referral = f.Referral;
        c.CanReturnToClass = f.CanReturnToClass;
        c.GuardianCollectionRequired = f.GuardianCollectionRequired;
        c.UpdatedBy = kit.Actor();
    }

    private ServiceResult Validate(ConsultationForm f, bool finalize)
    {
        var r = new ServiceResult();
        if (f.Referral is { } rd && !Enum.IsDefined(rd)) r.AddError(nameof(f.Referral), "Choose the referral decision from the list.");
        if (f.FollowUpOn is { } d && d < SchoolTime.Current.Today) r.AddError(nameof(f.FollowUpOn), "The follow-up date cannot be in the past.");
        if (finalize)
        {
            if (f.Findings is null && f.PreliminaryAssessment is null && f.Observations is null)
                r.AddError(nameof(f.Findings), "Record at least the observations, findings or preliminary assessment before finalizing.");
            if (f.Plan is null) r.AddError(nameof(f.Plan), "Record the plan before finalizing.");
            if (f.Referral is null) r.AddError(nameof(f.Referral), "Record the referral decision (\"No referral\" when none).");
            if (f.CanReturnToClass is null) r.AddError(nameof(f.CanReturnToClass), "Say whether the student can return to class.");
        }
        return r;
    }

    private async Task<(ClinicVisit? Visit, ClinicStaffProfile? Doctor, ServiceResult? Fail)> DoctorContextAsync(int visitId, CancellationToken ct)
    {
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return (null, null, ServiceResult.Fail("", ClinicDayKit.VisitGone));
        if (!await kit.ClinicalAllowedAsync(v, ct)) return (null, null, ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis));
        var me = await kit.MyProfileAsync(ct);
        if (me is not { Role: ClinicStaffRole.Doctor }) return (null, null, ServiceResult.Fail("", "Only a doctor with an active clinic profile linked to this account can write a consultation."));
        return (v, me, null);
    }

    public async Task<ServiceResult> SaveConsultationAsync(int visitId, ConsultationForm form, bool finalize, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ConsultationRecord, ct);
        var (v, doctor, fail) = await DoctorContextAsync(visitId, ct);
        if (fail is not null) return fail;
        var f = Clean(form);
        var check = Validate(f, finalize);
        if (!check.Succeeded) return check;
        var now = SchoolTime.Current.UtcNow;
        var c = await Db.DoctorConsultations.FirstOrDefaultAsync(x => x.VisitId == visitId, ct);
        if (c is not null)
        {
            if (c.Status == ConsultationStatus.Finalized) return ServiceResult.Fail("", "This consultation is finalized: amend it with a reason.");
            if (!SaVersion.Expect(Db, c, x => x.RowVersion, f.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        if (c is null)
        {
            c = new DoctorConsultation
            {
                VisitId = v!.Id, StudentId = v.StudentId, DoctorStaffId = doctor!.StaffMemberId, DoctorName = doctor.StaffMember.FullName, StartedAt = now, CreatedBy = kit.Actor(),
            };
            Db.DoctorConsultations.Add(c);
        }
        Apply(c, f);
        if (v!.AssignedDoctorStaffId is null)
        {
            v.AssignedDoctorStaffId = doctor!.StaffMemberId;
            v.AssignedDoctorName = doctor.StaffMember.FullName;
            kit.Step(v, ClinicStepKind.DoctorAssigned, null, doctor.StaffMemberId, "Wrote the consultation");
        }
        if (v.Stage is ClinicVisitStage.Waiting or ClinicVisitStage.NurseAssessment or ClinicVisitStage.WaitingForDoctor) kit.SetStage(v, ClinicVisitStage.WithDoctor, "Consultation started");
        if (finalize)
        {
            c.Status = ConsultationStatus.Finalized;
            c.FinalizedAt = now;
            c.Revision = 1;
            await Db.SaveChangesAsync(ct);
            AddRevision(c, f, null, null);
            if (f.FollowUpOn is { } due) AddFollowUp(v, due, f.FollowUp, FollowUpSource.Consultation);
            if (v.Stage == ClinicVisitStage.WithDoctor)
                kit.SetStage(v, f.Referral == ReferralDecision.Hospital ? ClinicVisitStage.WithDoctor
                    : f.CanReturnToClass == true ? ClinicVisitStage.ReadyForDischarge : ClinicVisitStage.Treatment, "Consultation finalized");
            kit.Event(v, ClinicVisitEventKind.ConsultationFinalized, $"Consultation finalized · {ClinicDayLabels.Referral(f.Referral)}");
        }
        else kit.Event(v, ClinicVisitEventKind.ConsultationSaved, "Consultation draft saved");
        if (v.RecordedWithoutConsent) v.RecordedWithoutConsent = false;
        v.UpdatedBy = kit.Actor();
        try
        {
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "The consultation could not be saved (someone may have started it at the same time). Reload the page."); }
        await kit.Recorder.RecordAsync(RecordType, v.Id, finalize ? "Doctor consultation (finalized)" : "Doctor consultation (draft)", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return ServiceResult.Ok(c.Id);
    }

    private void AddRevision(DoctorConsultation c, ConsultationForm f, string? changed, string? reason)
    {
        var r = new ConsultationRevision { ConsultationId = c.Id, Revision = c.Revision, At = SchoolTime.Current.UtcNow, ByStaffId = kit.User.StaffId, By = kit.Actor(), ChangedFields = changed };
        r.Snapshot = kit.Seal(JsonSerializer.Serialize(Values(f)), RevisionTable, nameof(r.Snapshot), r.RecordKey)!;
        r.Reason = kit.Seal(reason, RevisionTable, nameof(r.Reason), r.RecordKey);
        Db.ConsultationRevisions.Add(r);
    }

    private void AddFollowUp(ClinicVisit v, DateOnly due, string? what, FollowUpSource source)
    {
        var fu = new ClinicFollowUp { StudentId = v.StudentId, VisitId = v.Id, DueOn = due, Source = source, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() };
        fu.What = kit.Seal(what ?? "Follow-up after the clinic visit", FollowTable, nameof(fu.What), fu.RecordKey);
        Db.ClinicFollowUps.Add(fu);
    }

    public async Task<ServiceResult> AmendConsultationAsync(int visitId, ConsultationForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ConsultationAmend, ct);
        var c = await Db.DoctorConsultations.FirstOrDefaultAsync(x => x.VisitId == visitId, ct);
        if (c is null || c.Status != ConsultationStatus.Finalized) return ServiceResult.Fail("", "Only a finalized consultation is amended.");
        var v = await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!await kit.ClinicalAllowedAsync(v, ct)) return ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis);
        if (await kit.MyProfileAsync(ct) is not { Role: ClinicStaffRole.Doctor })
            return ServiceResult.Fail("", "Only a doctor with an active clinic profile linked to this account can amend a consultation.");
        var f = Clean(form);
        if (f.Reason is null) return ServiceResult.Fail(nameof(form.Reason), "Give the reason for the change: the earlier version is kept.");
        var check = Validate(f, true);
        if (!check.Succeeded) return check;
        if (!SaVersion.Expect(Db, c, x => x.RowVersion, f.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var before = Values(ToForm(c));
        var after = Values(f);
        var changed = ConsultFields.Where(k => before.GetValueOrDefault(k) != after.GetValueOrDefault(k)).ToList();
        if (changed.Count == 0) return ServiceResult.Fail("", "Nothing was changed.");
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        Apply(c, f);
        c.Revision += 1;
        AddRevision(c, f, string.Join(", ", changed.Select(FieldLabel)), f.Reason);
        if (f.FollowUpOn is { } due && before[nameof(f.FollowUpOn)] != after[nameof(f.FollowUpOn)]) AddFollowUp(v, due, f.FollowUp, FollowUpSource.Consultation);
        kit.Event(v, ClinicVisitEventKind.ConsultationFinalized, $"Consultation amended (revision {c.Revision}): {string.Join(", ", changed.Select(FieldLabel))}");
        try
        {
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        await kit.Recorder.RecordAsync(RecordType, v.Id, $"Doctor consultation (revision {c.Revision})", SensitiveAccessAction.Edit, v.StudentId, reason: f.Reason, ct: ct);
        return ServiceResult.Ok(c.Id);
    }
}
