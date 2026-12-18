using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// What every Phase 2 (clinic day) service shares: the database, the clinic's access policy, the access recorder, the activity
/// log, field encryption, the signed-in person and their clinic profile, the clinical gate (consent or the emergency basis) and
/// the visit timeline. One per request.
/// </summary>
public sealed class ClinicDayKit(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicFieldCipher cipher, ICurrentUser user)
{
    public SchoolDbContext Db => db;
    public IClinicAccess Clinic => clinic;
    public ClinicAccessRecorder Recorder => recorder;
    public IModuleActivityLog Activity => activity;
    public ICurrentUser User => user;

    public const string NoClinicalBasis =
        "This student has no valid clinic-records consent: only operational facts can be recorded. In an emergency, record the emergency basis on the visit first.";
    public const string VisitGone = "This visit no longer exists or was voided.";
    public const string VisitClosed = "This visit is closed.";

    public string? Actor() => ModuleActivityLog.Cut(user.AccountName(), 150);

    public string? Seal(string? plain, string table, string column, Guid key) =>
        plain is null ? null : cipher.Encrypt(plain, new ClinicFieldContext(table, column, key.ToString("N")));

    public string? Open(string? stored, string table, string column, Guid key) =>
        stored is null ? null : cipher.Decrypt(stored, new ClinicFieldContext(table, column, key.ToString("N")));

    /// <summary>The signed-in person's active clinic profile, if any.</summary>
    public async Task<ClinicStaffProfile?> MyProfileAsync(CancellationToken ct) =>
        user.StaffId is { } sid && clinic.StaffId is not null
            ? await db.ClinicStaffProfiles.AsNoTracking().Include(p => p.StaffMember).FirstOrDefaultAsync(p => p.StaffMemberId == sid && p.IsActive, ct)
            : null;

    /// <summary>
    /// The verified, unexpired Doctor profile of the signed-in person, or the reason there is none. The Super Admin role never
    /// counts: only a doctor's own clinic profile does.
    /// </summary>
    public async Task<(ClinicStaffProfile? Doctor, string? Problem)> VerifiedDoctorAsync(CancellationToken ct)
    {
        var p = await MyProfileAsync(ct);
        if (p is null || p.Role != ClinicStaffRole.Doctor)
            return (null, "Only a doctor with an active clinic profile linked to this account can do this (Health & Clinic → Staff & duty).");
        if (!p.IsVerifiedOn(SchoolTime.Current.Today))
            return (null, p.Verification == CredentialVerification.VerifiedByDocument
                ? "The doctor's licence on the clinic profile has expired: it must be renewed and verified again."
                : "The doctor's licence on the clinic profile has not been verified against a document yet.");
        return (p, null);
    }

    /// <summary>Clinical recording is allowed on this visit: a valid ClinicRecords consent, or the visit's recorded emergency basis.</summary>
    public async Task<bool> ClinicalAllowedAsync(ClinicVisit v, CancellationToken ct) =>
        v.EmergencyBasisAt is not null || (await HealthConsentGate.ClinicRecordsAsync(db, v.StudentId, ct)).IsValid;

    /// <summary>An open, not voided visit (tracked), or null.</summary>
    public Task<ClinicVisit?> OpenVisitAsync(int id, CancellationToken ct) =>
        db.ClinicVisits.FirstOrDefaultAsync(v => v.Id == id && v.Status != ClinicVisitStatus.Voided && v.Status != ClinicVisitStatus.Closed, ct);

    public void Event(ClinicVisit v, ClinicVisitEventKind kind, string summary) =>
        db.ClinicVisitEvents.Add(new ClinicVisitEvent
        {
            VisitId = v.Id, StudentId = v.StudentId, Kind = kind, Summary = ModuleActivityLog.Cut(summary, ClinicVisitEvent.SummaryMaxLength) ?? "",
            At = SchoolTime.Current.UtcNow, By = Actor(), ByStaffId = user.StaffId,
        });

    public void Step(ClinicVisit v, ClinicStepKind kind, int? from, int? to, string? reason) =>
        db.ClinicVisitStepLogs.Add(new ClinicVisitStepLog
        {
            VisitId = v.Id, StudentId = v.StudentId, Kind = kind, FromValue = from, ToValue = to,
            Reason = ModuleActivityLog.Cut(reason, ClinicVisitStepLog.ReasonMaxLength), At = SchoolTime.Current.UtcNow, ByStaffId = user.StaffId, By = Actor(),
        });

    /// <summary>Moves a visit to a queue stage (no validation: the caller decides) and logs it.</summary>
    public void SetStage(ClinicVisit v, ClinicVisitStage stage, string? reason = null)
    {
        if (v.Stage == stage) return;
        Step(v, ClinicStepKind.Stage, (int)v.Stage, (int)stage, reason);
        v.Stage = stage;
        v.StageChangedAt = SchoolTime.Current.UtcNow;
    }

    /// <summary>Sets the urgency (logged with the reason).</summary>
    public void SetUrgency(ClinicVisit v, ClinicUrgency urgency, string? reason)
    {
        if (v.Urgency == urgency) return;
        Step(v, ClinicStepKind.Urgency, (int)v.Urgency, (int)urgency, reason);
        v.Urgency = urgency;
    }

    public static string Minutes(DateTime fromUtc, DateTime? toUtc = null)
    {
        var m = (int)Math.Max(0, ((toUtc ?? SchoolTime.Current.UtcNow) - fromUtc).TotalMinutes);
        return m < 60 ? $"{m} min" : $"{m / 60} h {m % 60:00} min";
    }

    public static string Time(DateTime? utc) => utc is { } t ? TimeText.OfUtc(t) : "Not recorded";

    public static string DateTimeText(DateTime? utc) =>
        utc is { } t ? TimeText.DateAndTimeOfUtc(t) : "Not recorded";
}

/// <summary>Display names (English and Arabic where staff need both) for the clinic day.</summary>
public static class ClinicDayLabels
{
    public static string Stage(ClinicVisitStage s) => s switch
    {
        ClinicVisitStage.Waiting => "Waiting",
        ClinicVisitStage.NurseAssessment => "Nurse assessment",
        ClinicVisitStage.WaitingForDoctor => "Waiting for doctor",
        ClinicVisitStage.WithDoctor => "With doctor",
        ClinicVisitStage.Treatment => "Treatment",
        ClinicVisitStage.Observation => "Observation",
        ClinicVisitStage.WaitingForGuardian => "Waiting for guardian",
        ClinicVisitStage.ReadyForDischarge => "Ready for discharge",
        ClinicVisitStage.HospitalReferral => "Hospital referral",
        ClinicVisitStage.Completed => "Completed",
        _ => "Not recorded",
    };


    public static string Urgency(ClinicUrgency u) => u switch
    {
        ClinicUrgency.Routine => "Routine",
        ClinicUrgency.NeedsAttention => "Needs attention",
        ClinicUrgency.Urgent => "Urgent",
        ClinicUrgency.Emergency => "Emergency",
        _ => "Not recorded",
    };


    public static string UrgencyCss(ClinicUrgency u) => u switch
    {
        ClinicUrgency.Emergency => "hc-urg--emergency",
        ClinicUrgency.Urgent => "hc-urg--urgent",
        ClinicUrgency.NeedsAttention => "hc-urg--attention",
        _ => "hc-urg--routine",
    };

    public static string Role(ClinicStaffRole r) => r switch
    {
        ClinicStaffRole.Doctor => "Doctor",
        ClinicStaffRole.Nurse => "Nurse",
        ClinicStaffRole.Assistant => "Clinic assistant",
        ClinicStaffRole.ClinicManager => "Clinic manager",
        ClinicStaffRole.FirstAid => "First aid",
        _ => "Not recorded",
    };

    public static string Verification(CredentialVerification v, DateOnly? expires, DateOnly today) => v switch
    {
        CredentialVerification.VerifiedByDocument when expires is { } e && e < today => "Expired",
        CredentialVerification.VerifiedByDocument => "Verified by document",
        CredentialVerification.Rejected => "Rejected",
        _ => "Not verified",
    };

    public static string Facility(ClinicFacilityKind k) => k switch
    {
        ClinicFacilityKind.ExaminationRoom => "Examination room",
        ClinicFacilityKind.TreatmentArea => "Treatment area",
        ClinicFacilityKind.ObservationArea => "Observation area",
        ClinicFacilityKind.WaitingArea => "Waiting area",
        ClinicFacilityKind.FirstAidStation => "First-aid station",
        ClinicFacilityKind.MedicineStorage => "Medicine storage",
        ClinicFacilityKind.MedicineFridge => "Medicine fridge",
        ClinicFacilityKind.Oxygen => "Oxygen",
        ClinicFacilityKind.Defibrillator => "Defibrillator (AED)",
        ClinicFacilityKind.SpareAdrenalineAutoInjector => "Spare adrenaline auto-injector",
        ClinicFacilityKind.Thermometer => "Thermometer",
        ClinicFacilityKind.BloodPressureMonitor => "Blood pressure monitor",
        ClinicFacilityKind.PulseOximeter => "Pulse oximeter",
        ClinicFacilityKind.WeighingScale => "Weighing scale",
        ClinicFacilityKind.ExaminationBed => "Examination bed",
        ClinicFacilityKind.FirstAidSupplies => "First-aid supplies",
        _ => "Other",
    };

    public static string Condition(ClinicEquipmentCondition c) => c switch
    {
        ClinicEquipmentCondition.Good => "Good",
        ClinicEquipmentCondition.NeedsAttention => "Needs attention",
        ClinicEquipmentCondition.OutOfService => "Out of service",
        _ => "Not recorded",
    };

    public static string Bed(ClinicBedStatus s) => s switch
    {
        ClinicBedStatus.Free => "Free",
        ClinicBedStatus.Occupied => "Occupied",
        ClinicBedStatus.Cleaning => "Needs cleaning",
        ClinicBedStatus.OutOfService => "Out of service",
        _ => "Not recorded",
    };

    public static string Operating(ClinicOperatingStatus s) => s switch
    {
        ClinicOperatingStatus.Open => "Open",
        ClinicOperatingStatus.Limited => "Limited service",
        ClinicOperatingStatus.Closed => "Closed",
        _ => "Not recorded",
    };

    public static string SentBy(ClinicSentBy? s) => s switch
    {
        ClinicSentBy.Teacher => "Teacher",
        ClinicSentBy.Staff => "Other staff",
        ClinicSentBy.Self => "Came alone",
        ClinicSentBy.Other => "Other",
        _ => "Not recorded",
    };

    public static string Avpu(AvpuLevel? a) => a switch
    {
        AvpuLevel.Alert => "Alert",
        AvpuLevel.Voice => "Responds to voice",
        AvpuLevel.Pain => "Responds to pain",
        AvpuLevel.Unresponsive => "Unresponsive",
        _ => "Not recorded",
    };

    public static string Decision(AssessmentDecision d) => d switch
    {
        AssessmentDecision.ToDoctor => "Refer to the doctor",
        AssessmentDecision.SimpleCare => "Simple care in the clinic",
        AssessmentDecision.Observation => "Observation",
        AssessmentDecision.Emergency => "Emergency",
        AssessmentDecision.ReadyToReturn => "Ready to return to class",
        AssessmentDecision.GuardianCollection => "Guardian collection",
        _ => "Not recorded",
    };

    public static string Referral(ReferralDecision? r) => r switch
    {
        ReferralDecision.None => "No referral",
        ReferralDecision.Hospital => "Hospital",
        ReferralDecision.Specialist => "Specialist",
        ReferralDecision.FamilyDoctor => "Family doctor",
        ReferralDecision.Other => "Other",
        _ => "Not recorded",
    };

    public static string Basis(ClinicOrderBasis b) => b switch
    {
        ClinicOrderBasis.DoctorPrescription => "Doctor's prescription",
        ClinicOrderBasis.StandingOrder => "Standing order",
        ClinicOrderBasis.GuardianAuthorization => "Guardian's authorization",
        _ => "Not recorded",
    };

    public static string Category(MedicineCategory? c) => c switch
    {
        MedicineCategory.PainRelief => "Pain relief",
        MedicineCategory.FeverRelief => "Fever relief",
        MedicineCategory.Antibiotic => "Antibiotics",
        MedicineCategory.Allergy => "Allergy",
        MedicineCategory.CoughAndCold => "Cough and cold",
        MedicineCategory.Gastrointestinal => "Gastrointestinal",
        MedicineCategory.Topical => "Topical",
        MedicineCategory.FirstAidSupply => "First-aid supplies",
        MedicineCategory.Emergency => "Emergency medicines",
        MedicineCategory.Other => "Other",
        _ => "Not recorded",
    };

    public static string StockKind(StockTransactionKind k) => k switch
    {
        StockTransactionKind.Receipt => "Received",
        StockTransactionKind.Issue => "Issued for a dose",
        StockTransactionKind.Adjustment => "Adjustment",
        StockTransactionKind.Damaged => "Damaged",
        StockTransactionKind.Expired => "Expired (written off)",
        StockTransactionKind.Reversal => "Reversal",
        StockTransactionKind.Reconciliation => "Reconciliation",
        _ => "Not recorded",
    };

    public static string ObservationDecisionText(ObservationDecision? d) => d switch
    {
        ObservationDecision.ReturnToClass => "Return to class",
        ObservationDecision.ToDoctor => "To the doctor",
        ObservationDecision.GuardianCollection => "Guardian collection",
        ObservationDecision.Emergency => "Emergency",
        ObservationDecision.Treatment => "Further treatment",
        _ => "Not recorded",
    };

    public static string Trend(SymptomTrend t) => t switch
    {
        SymptomTrend.Better => "Better",
        SymptomTrend.Same => "No change",
        SymptomTrend.Worse => "Worse",
        _ => "Not recorded",
    };

    public static string Transport(ReferralTransport t) => t switch
    {
        ReferralTransport.Ambulance => "Ambulance",
        ReferralTransport.Guardian => "Guardian",
        ReferralTransport.SchoolVehicle => "School vehicle",
        _ => "Other",
    };

    public static string ReferralStatus(HospitalReferralStatus s) => s switch
    {
        HospitalReferralStatus.Recommended => "Recommended: not departed",
        HospitalReferralStatus.Departed => "Departed for hospital",
        HospitalReferralStatus.Cancelled => "Cancelled",
        _ => "Not recorded",
    };

    public static string EmergencyAction(EmergencyActionKind k) => k switch
    {
        EmergencyActionKind.AmbulanceCalled => "Ambulance called",
        EmergencyActionKind.GuardianCalled => "Guardian called",
        EmergencyActionKind.FirstAidGiven => "First aid given",
        EmergencyActionKind.DoctorCalled => "Doctor called",
        EmergencyActionKind.HandoverToParamedics => "Handed over to paramedics",
        EmergencyActionKind.PrincipalInformed => "Principal informed",
        EmergencyActionKind.ResponsibleAssigned => "Responsible person assigned",
        _ => "Other action",
    };

    public static string NotificationEvent(ClinicNotificationEvent e) => e switch
    {
        ClinicNotificationEvent.Arrived => "Arrived at the clinic",
        ClinicNotificationEvent.IllnessOrFever => "Feeling unwell / fever",
        ClinicNotificationEvent.Injury => "Injury",
        ClinicNotificationEvent.Observation => "Under observation",
        ClinicNotificationEvent.MedicationGiven => "Medicine given",
        ClinicNotificationEvent.CollectionRequired => "Collection required",
        ClinicNotificationEvent.HeadInjury => "Head injury",
        ClinicNotificationEvent.HospitalReferral => "Hospital referral",
        ClinicNotificationEvent.Discharged => "Left the clinic",
        ClinicNotificationEvent.ReturnedToClass => "Returned to class",
        ClinicNotificationEvent.FollowUpRequired => "Follow-up needed",
        ClinicNotificationEvent.AdverseReaction => "Reaction after a medicine",
        ClinicNotificationEvent.MedicationError => "Medication incident",
        _ => "Not recorded",
    };

    public static string NotificationStatusText(NotificationStatus s) => s switch
    {
        NotificationStatus.Prepared => "Prepared",
        NotificationStatus.Pending => "Pending: no provider (contact by hand)",
        NotificationStatus.SentToProvider => "Sent to provider (not confirmed)",
        NotificationStatus.Delivered => "Delivered (provider confirmed)",
        NotificationStatus.Failed => "Failed",
        NotificationStatus.Cancelled => "Cancelled",
        _ => "Not recorded",
    };

    public static string Channel(NotificationChannel? c) => c switch
    {
        NotificationChannel.Sms => "SMS",
        NotificationChannel.Email => "E-mail",
        NotificationChannel.WhatsApp => "WhatsApp",
        NotificationChannel.Portal => "Portal",
        _ => "None",
    };

    public static string Attachment(ClinicAttachmentCategory c) => c switch
    {
        ClinicAttachmentCategory.Wound => "Wound",
        ClinicAttachmentCategory.Bruise => "Bruise",
        ClinicAttachmentCategory.Swelling => "Swelling",
        ClinicAttachmentCategory.Injury => "Injury",
        ClinicAttachmentCategory.IncidentEvidence => "Incident evidence",
        ClinicAttachmentCategory.MedicalDocument => "Medical document",
        _ => "Not recorded",
    };

    public static string Days(int flags)
    {
        string[] names = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
        var on = names.Where((_, i) => (flags & (1 << i)) != 0).ToList();
        return on.Count == 0 ? "Not recorded" : string.Join(", ", on);
    }
}

/// <summary>The reception reasons (product design §8). The school can replace them with its own complaint list in clinic settings.</summary>
public static class ClinicReasons
{
    public static readonly IReadOnlyList<(string Code, string En)> Standard =
    [
        ("headache", "Headache"),
        ("stomach", "Stomach pain"),
        ("fever", "Fever"),
        ("cough", "Cough"),
        ("throat", "Sore throat"),
        ("dizziness", "Dizziness"),
        ("nausea", "Nausea"),
        ("vomiting", "Vomiting"),
        ("injury", "Injury"),
        ("fall", "Fall"),
        ("accident", "Minor accident"),
        ("allergy", "Allergic reaction"),
        ("breathing", "Breathing difficulty"),
        ("illness", "General illness"),
        ("medication", "Medication request"),
        ("other", "Other"),
    ];

    private static readonly HashSet<string> Codes = Standard.Select(r => r.Code).ToHashSet(StringComparer.Ordinal);
    private const char Sep = ';';

    public static bool IsKnown(string code) => Codes.Contains(code);

    public static string? Serialize(IEnumerable<string>? codes)
    {
        var list = (codes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.Ordinal).ToList();
        return list.Count == 0 ? null : string.Join(Sep, list.OrderBy(c => Standard.ToList().FindIndex(r => r.Code == c)));
    }

    public static IReadOnlyList<string> Parse(string? stored) =>
        string.IsNullOrEmpty(stored) ? [] : stored.Split(Sep, StringSplitOptions.RemoveEmptyEntries).Where(IsKnown).ToList();

    public static string Label(string code) => Standard.FirstOrDefault(r => r.Code == code) is { Code: not null } r ? r.En : code;

    public static string Text(string? stored) => Parse(stored) is { Count: > 0 } l ? string.Join(", ", l.Select(Label)) : "Not recorded";

    /// <summary>Reasons that make an injury report and an injury photograph relevant.</summary>
    public static bool IsInjury(string? stored) => Parse(stored).Any(c => c is "injury" or "fall" or "accident");
}
