namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 2 ("the clinic day", owner directive of 16 Dec 2026 and the product design "العيادة المدرسية في THRYD"):
// the one school clinic's setup, staff and duty, the live queue around the visit, nurse assessment, doctor consultation with
// revisions, visit-linked medication orders, medicine stock, observation beds, the three discharge paths, emergencies, guardian
// notifications, medical photographs and follow-ups. Built on Phases 1a–1f: the visit stays the central record, the medication
// administration record (MAR), encrypted files, consents, the access log and the activity log are reused, never duplicated.
// Every enum value is stored with an explicit number: never reuse one. Nothing here is hard-deleted. 🔒 = ciphertext bound to
// its table, column and the row's RecordKey (ClinicFieldCipher).

// ============================================================================ the one clinic

/// <summary>Whether the clinic is taking students. Numbers are stored.</summary>
public enum ClinicOperatingStatus : byte
{
    Open = 1,
    Limited = 2,
    Closed = 3,
}

/// <summary>
/// The school's one clinic (exactly one row, Id = 1). Its place in the school is the Floor Management area chosen in clinic
/// settings (<c>HealthClinic.ClinicAreaId</c>), never a copy. <see cref="StatusOverride"/> null means the status follows the
/// working days and hours.
/// </summary>
public class ClinicProfile : IAuditable
{
    public const int NameMaxLength = 120;
    public const int CodeMaxLength = 20;
    public const int TextMaxLength = 1000;
    public const int ShortMaxLength = 150;
    public const int PhoneMaxLength = 30;
    public const int ActorMaxLength = 150;
    public const int DefaultObservationMinutes = 15;
    public const int DefaultWaitingAlertMinutes = 15;

    public int Id { get; set; } = 1;
    public string Name { get; set; } = "School clinic";
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? RoomNote { get; set; }
    public string? Phone { get; set; }

    /// <summary>Working days as flags: bit 0 = Sunday … bit 6 = Saturday.</summary>
    public int WorkingDays { get; set; }
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }

    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? AmbulanceNumber { get; set; }
    public string? NearestHospital { get; set; }
    public string? NearestHospitalPhone { get; set; }

    /// <summary>The school's written emergency procedure, shown on every emergency screen.</summary>
    public string? EmergencyProcedure { get; set; }

    public int? WaitingPlaces { get; set; }
    public ClinicOperatingStatus? StatusOverride { get; set; }
    public string? StatusNote { get; set; }
    public int ObservationIntervalMinutes { get; set; } = DefaultObservationMinutes;
    public int WaitingAlertMinutes { get; set; } = DefaultWaitingAlertMinutes;

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A facility or piece of equipment. Numbers are stored.</summary>
public enum ClinicFacilityKind : byte
{
    ExaminationRoom = 1,
    TreatmentArea = 2,
    ObservationArea = 3,
    WaitingArea = 4,
    FirstAidStation = 5,
    MedicineStorage = 6,
    MedicineFridge = 7,
    Oxygen = 8,
    Defibrillator = 9,
    SpareAdrenalineAutoInjector = 10,
    Thermometer = 11,
    BloodPressureMonitor = 12,
    PulseOximeter = 13,
    WeighingScale = 14,
    ExaminationBed = 15,
    FirstAidSupplies = 16,
    Other = 99,
}

/// <summary>Numbers are stored.</summary>
public enum ClinicEquipmentCondition : byte
{
    Good = 1,
    NeedsAttention = 2,
    OutOfService = 3,
}

/// <summary>A facility or piece of equipment the clinic really has (the school records only what exists). Archived, never deleted.</summary>
public class ClinicFacility : IAuditable
{
    public const int NameMaxLength = 120;
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public ClinicFacilityKind Kind { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public ClinicEquipmentCondition Condition { get; set; } = ClinicEquipmentCondition.Good;

    /// <summary>The clinic needs it to run normally: the dashboard warns while it is out of service.</summary>
    public bool IsEssential { get; set; }
    public DateOnly? LastCheckedOn { get; set; }
    public DateOnly? NextCheckDue { get; set; }
    public string? Notes { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedBy { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Numbers are stored.</summary>
public enum ClinicBedStatus : byte
{
    Free = 1,
    Occupied = 2,

    /// <summary>Freed by an observation that ended: usable again only after the cleaning is confirmed.</summary>
    Cleaning = 3,
    OutOfService = 4,
}

/// <summary>An observation bed of the clinic. Its occupant is the open <see cref="ClinicObservationSession"/>.</summary>
public class ClinicBed : IAuditable
{
    public const int LabelMaxLength = 40;
    public const int NoteMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public string Label { get; set; } = "";
    public int SortOrder { get; set; }
    public ClinicBedStatus Status { get; set; } = ClinicBedStatus.Free;
    public string? Notes { get; set; }
    public DateTime? LastCleanedAt { get; set; }
    public string? LastCleanedBy { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

// ============================================================================ clinic staff and duty

/// <summary>A person's role in the clinic. Numbers are stored.</summary>
public enum ClinicStaffRole : byte
{
    Doctor = 1,
    Nurse = 2,
    Assistant = 3,
    ClinicManager = 4,
    FirstAid = 5,
}

/// <summary>Whether a professional credential was checked against a document. Expiry is computed from the date. Numbers are stored.</summary>
public enum CredentialVerification : byte
{
    Unverified = 1,
    VerifiedByDocument = 2,
    Rejected = 3,
}

/// <summary>
/// A staff member's clinic profile (one per existing <see cref="StaffMember"/>: the clinic never creates an employee). The
/// credential is verified only when a person checked a document and said so; THRYD never infers it.
/// </summary>
public class ClinicStaffProfile : IAuditable
{
    public const int TextMaxLength = 150;
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
    public ClinicStaffRole Role { get; set; }
    public string? Qualification { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
    public string? LicenseIssuer { get; set; }
    public DateOnly? LicenseExpiresOn { get; set; }
    public CredentialVerification Verification { get; set; } = CredentialVerification.Unverified;
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedBy { get; set; }
    public int? VerifiedByStaffId { get; set; }
    public string? VerificationNote { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly? StartedOn { get; set; }
    public DateOnly? EndedOn { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Verified by a document and not past its licence expiry on <paramref name="today"/>.</summary>
    public bool IsVerifiedOn(DateOnly today) =>
        Verification == CredentialVerification.VerifiedByDocument && (LicenseExpiresOn is null || LicenseExpiresOn >= today);
}

/// <summary>Numbers are stored.</summary>
public enum ClinicShiftStatus : byte
{
    Planned = 1,
    Absent = 2,
    Cancelled = 3,
}

/// <summary>
/// One duty shift of a clinic staff member (the roster) with its real check-in and check-out. "On duty now" comes from the
/// check-ins, never from the plan. An absence keeps the shift (status Absent) and names the replacement's shift.
/// </summary>
public class ClinicDutyShift : IAuditable
{
    public const int NoteMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public int StaffProfileId { get; set; }
    public ClinicStaffProfile StaffProfile { get; set; } = null!;
    public DateOnly Date { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
    public ClinicShiftStatus Status { get; set; } = ClinicShiftStatus.Planned;

    /// <summary>Created by a check-in without a planned shift.</summary>
    public bool Unplanned { get; set; }
    public string? AbsenceReason { get; set; }

    /// <summary>The shift this one covers (the absent person's shift).</summary>
    public int? ReplacesShiftId { get; set; }
    public ClinicDutyShift? ReplacesShift { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public string? CheckedOutBy { get; set; }
    public string? Note { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

// ============================================================================ the visit in the queue

/// <summary>
/// Where a visit stands in the clinic's queue (the product design's 11 steps). <see cref="ClinicVisit.Status"/> keeps the coarse
/// lifecycle other modules read (open, observation, waiting for pickup, closed); the stage is the queue step. Numbers are stored.
/// </summary>
public enum ClinicVisitStage : byte
{
    /// <summary>Registered at reception: waiting for the nurse.</summary>
    Waiting = 1,
    NurseAssessment = 2,
    WaitingForDoctor = 3,
    WithDoctor = 4,
    Treatment = 5,
    Observation = 6,
    WaitingForGuardian = 7,
    ReadyForDischarge = 8,
    HospitalReferral = 9,
    Completed = 10,
}

/// <summary>Operational urgency set by clinic staff (never by THRYD). Numbers are stored.</summary>
public enum ClinicUrgency : byte
{
    Routine = 1,
    NeedsAttention = 2,
    Urgent = 3,
    Emergency = 4,
}

/// <summary>Who sent the student. Numbers are stored.</summary>
public enum ClinicSentBy : byte
{
    Teacher = 1,
    Staff = 2,
    Self = 3,
    Other = 99,
}

/// <summary>What a visit step log row records. Numbers are stored.</summary>
public enum ClinicStepKind : byte
{
    Stage = 1,
    Urgency = 2,
    NurseAssigned = 3,
    DoctorAssigned = 4,
}

/// <summary>
/// Every stage, urgency and assignment change of a visit with its time (waiting times, reports, audit). Operational only: the
/// reason is a short non-clinical note. Append-only.
/// </summary>
public class ClinicVisitStepLog
{
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public ClinicStepKind Kind { get; set; }
    public int? FromValue { get; set; }
    public int? ToValue { get; set; }
    public string? Reason { get; set; }
    public DateTime At { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ nurse assessment

/// <summary>Level of responsiveness (AVPU). Numbers are stored.</summary>
public enum AvpuLevel : byte
{
    Alert = 1,
    Voice = 2,
    Pain = 3,
    Unresponsive = 4,
}

/// <summary>What the nurse decided after the assessment. Numbers are stored.</summary>
public enum AssessmentDecision : byte
{
    ToDoctor = 1,
    SimpleCare = 2,
    Observation = 3,
    Emergency = 4,
    ReadyToReturn = 5,
    GuardianCollection = 6,
}

/// <summary>
/// A nurse's structured triage of a visit (consent-gated clinical record). Several per visit are allowed; the latest is current.
/// Vital signs are the linked <see cref="ClinicVitalSign"/> row (one store of readings). Never edited.
/// </summary>
public class NurseAssessment
{
    public const int TextMaxLength = 1000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public DateTime AssessedAt { get; set; }

    /// <summary>🔒</summary>
    public string? MainComplaint { get; set; }

    /// <summary>🔒</summary>
    public string? Symptoms { get; set; }

    /// <summary>🔒 Onset and duration as told.</summary>
    public string? Onset { get; set; }
    public AvpuLevel? Avpu { get; set; }
    public bool VisibleInjury { get; set; }

    /// <summary>🔒</summary>
    public string? InjuryDescription { get; set; }

    /// <summary>🔒</summary>
    public string? Observations { get; set; }
    public ClinicUrgency Urgency { get; set; }
    public AssessmentDecision Decision { get; set; }
    public int? VitalSignId { get; set; }
    public ClinicVitalSign? VitalSign { get; set; }

    /// <summary>The nurse confirmed readings outside the configured alert ranges.</summary>
    public bool OutOfRangeConfirmed { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ doctor consultation

/// <summary>Numbers are stored.</summary>
public enum ConsultationStatus : byte
{
    Draft = 1,
    Finalized = 2,
}

/// <summary>Numbers are stored.</summary>
public enum ReferralDecision : byte
{
    None = 1,
    Hospital = 2,
    Specialist = 3,
    FamilyDoctor = 4,
    Other = 99,
}

/// <summary>
/// The doctor's consultation of a visit (one per visit). A draft is edited freely; once finalized, every change needs a reason and
/// is kept as a new <see cref="ConsultationRevision"/> (the earlier one stays readable). THRYD never fills a diagnosis.
/// </summary>
public class DoctorConsultation : IAuditable
{
    public const int TextMaxLength = 2000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public int? DoctorStaffId { get; set; }
    public string? DoctorName { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.Draft;
    public DateTime StartedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }

    /// <summary>0 while a draft; 1 when finalized; +1 per amendment.</summary>
    public int Revision { get; set; }

    /// <summary>🔒</summary>
    public string? Observations { get; set; }

    /// <summary>🔒</summary>
    public string? Findings { get; set; }

    /// <summary>🔒</summary>
    public string? PreliminaryAssessment { get; set; }

    /// <summary>🔒 Only where clinically established, written by the doctor.</summary>
    public string? Diagnosis { get; set; }

    /// <summary>🔒</summary>
    public string? Plan { get; set; }

    /// <summary>🔒</summary>
    public string? Recommendations { get; set; }

    /// <summary>🔒</summary>
    public string? FollowUp { get; set; }
    public DateOnly? FollowUpOn { get; set; }
    public ReferralDecision? Referral { get; set; }
    public bool? CanReturnToClass { get; set; }
    public bool? GuardianCollectionRequired { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// One finalized version of a consultation: the whole content as an encrypted snapshot, the names of the fields that changed and
/// the reason. Append-only.
/// </summary>
public class ConsultationRevision
{
    public const int FieldsMaxLength = 300;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int ConsultationId { get; set; }
    public DoctorConsultation Consultation { get; set; } = null!;
    public int Revision { get; set; }

    /// <summary>🔒 JSON of every consultation field at this revision.</summary>
    public string Snapshot { get; set; } = "";

    /// <summary>Names of the changed fields (no values).</summary>
    public string? ChangedFields { get; set; }

    /// <summary>🔒 Required from revision 2 on.</summary>
    public string? Reason { get; set; }
    public DateTime At { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ visit-linked medication orders

/// <summary>What authorizes a clinic order: the three are never interchangeable (consent is not a prescription). Numbers are stored.</summary>
public enum ClinicOrderBasis : byte
{
    /// <summary>Written by a doctor whose credential is verified.</summary>
    DoctorPrescription = 1,

    /// <summary>Under one of the school doctor's standing orders, with the guardian's standing-medication consent.</summary>
    StandingOrder = 2,

    /// <summary>The guardian's authorization of the student's own medicine (an active Phase 1d authorization).</summary>
    GuardianAuthorization = 3,
}

/// <summary>Numbers are stored.</summary>
public enum ClinicOrderStatus : byte
{
    Active = 1,
    Completed = 2,
    Cancelled = 3,
}

/// <summary>
/// A medication order made during a visit, always from the catalogue. Doses are recorded on the MAR
/// (<see cref="MedicationAdministration.ClinicOrderId"/>). THRYD never proposes a medicine or a dose: the prescriber types it.
/// </summary>
public class ClinicMedicationOrder : IAuditable
{
    public const int UnitMaxLength = 20;
    public const int TextMaxLength = 150;
    public const int InstructionsMaxLength = 1000;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int MedicineId { get; set; }
    public ClinicMedicine Medicine { get; set; } = null!;
    public decimal DoseAmount { get; set; }
    public string DoseUnit { get; set; } = "";
    public string Route { get; set; } = "";
    public string? Frequency { get; set; }
    public string? Duration { get; set; }

    /// <summary>🔒</summary>
    public string? Instructions { get; set; }
    public ClinicOrderBasis Basis { get; set; }
    public int? StandingOrderId { get; set; }
    public StandingOrder? StandingOrder { get; set; }
    public int? AuthorizationId { get; set; }
    public MedicationAuthorization? Authorization { get; set; }
    public int? PrescriptionFileId { get; set; }
    public ClinicFile? PrescriptionFile { get; set; }
    public int? PrescriberStaffId { get; set; }
    public string PrescriberName { get; set; } = "";
    public DateTime OrderedAt { get; set; }
    public ClinicOrderStatus Status { get; set; } = ClinicOrderStatus.Active;

    /// <summary>The prescriber ordered despite a recorded allergy in the same class (permission 32, reason kept 🔒).</summary>
    public bool AllergyOverridden { get; set; }

    /// <summary>🔒</summary>
    public string? OverrideReason { get; set; }

    /// <summary>The prescriber acknowledged another active order with the same active ingredient.</summary>
    public bool DuplicateAcknowledged { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? EndedBy { get; set; }
    public string? EndedReason { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// A doctor-maintained interaction pair between two active ingredients (a warning, never a complete interaction database).
/// </summary>
public class ClinicMedicineInteraction : IAuditable
{
    public const int IngredientMaxLength = 100;
    public const int NoteMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public string IngredientA { get; set; } = "";
    public string IngredientB { get; set; } = "";
    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Numbers are stored.</summary>
public enum AdverseReactionSeverity : byte
{
    Mild = 1,
    Moderate = 2,
    Severe = 3,
}

/// <summary>
/// An adverse reaction after a medicine (escalated: a follow-up, a board alert and a guardian notification are prepared).
/// </summary>
public class ClinicAdverseReaction : IAuditable
{
    public const int TextMaxLength = 1000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public int? VisitId { get; set; }
    public ClinicVisit? Visit { get; set; }
    public long? AdministrationId { get; set; }
    public MedicationAdministration? Administration { get; set; }
    public int? OrderId { get; set; }
    public DateTime ObservedAt { get; set; }
    public AdverseReactionSeverity Severity { get; set; }

    /// <summary>🔒</summary>
    public string? Description { get; set; }

    /// <summary>🔒</summary>
    public string? ActionTaken { get; set; }
    public DateTime? DoctorInformedAt { get; set; }
    public string? DoctorInformedBy { get; set; }
    public int? FollowUpId { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ============================================================================ medicine stock (clinic-owned until Inventory & Assets exists)

/// <summary>Numbers are stored.</summary>
public enum StockTransactionKind : byte
{
    Receipt = 1,
    Issue = 2,
    Adjustment = 3,
    Damaged = 4,
    Expired = 5,
    Reversal = 6,
    Reconciliation = 7,
}

/// <summary>A received batch of a catalogue medicine. The database refuses a negative balance.</summary>
public class ClinicStockBatch : IAuditable
{
    public const int BatchMaxLength = 50;
    public const int TextMaxLength = 150;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public int MedicineId { get; set; }
    public ClinicMedicine Medicine { get; set; } = null!;
    public string BatchNumber { get; set; } = "";
    public DateOnly ExpiresOn { get; set; }
    public string Unit { get; set; } = "";
    public string? Supplier { get; set; }
    public string? StorageLocation { get; set; }
    public DateOnly ReceivedOn { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal Balance { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// One stock movement (append-only). An issue for a dose names the MAR row (at most one issue per dose); a reversal names the
/// transaction it compensates (at most once).
/// </summary>
public class ClinicStockTransaction
{
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public int BatchId { get; set; }
    public ClinicStockBatch Batch { get; set; } = null!;
    public int MedicineId { get; set; }
    public StockTransactionKind Kind { get; set; }

    /// <summary>Signed: receipts are positive, issues negative.</summary>
    public decimal Quantity { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Reason { get; set; }
    public long? AdministrationId { get; set; }
    public long? ReversesId { get; set; }
    public DateTime At { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ observation

/// <summary>What happened at the end of an observation. Numbers are stored.</summary>
public enum ObservationDecision : byte
{
    ReturnToClass = 1,
    ToDoctor = 2,
    GuardianCollection = 3,
    Emergency = 4,
    Treatment = 5,
}

/// <summary>How the symptoms changed since the last reading. Numbers are stored.</summary>
public enum SymptomTrend : byte
{
    Better = 1,
    Same = 2,
    Worse = 3,
}

/// <summary>
/// A visit's time on an observation bed. The database allows one open session per bed and per visit, so two students can
/// never occupy the same bed.
/// </summary>
public class ClinicObservationSession : IAuditable
{
    public const int NoteMaxLength = 1000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public int BedId { get; set; }
    public ClinicBed Bed { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int? ResponsibleStaffId { get; set; }
    public string ResponsibleName { get; set; } = "";
    public int IntervalMinutes { get; set; }
    public ObservationDecision? Decision { get; set; }

    /// <summary>🔒</summary>
    public string? EndNote { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A periodic observation reading (vital signs are the linked <see cref="ClinicVitalSign"/>). Append-only.</summary>
public class ClinicObservationReading
{
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int SessionId { get; set; }
    public ClinicObservationSession Session { get; set; } = null!;
    public int VisitId { get; set; }
    public int StudentId { get; set; }
    public DateTime At { get; set; }
    public int? VitalSignId { get; set; }
    public SymptomTrend Trend { get; set; }

    /// <summary>🔒</summary>
    public string? Note { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ discharge: guardian collection and hospital referral

/// <summary>
/// The guardian-collection path of a visit: who was called and when, expected and actual arrival. The identity check, the
/// authorized-person check and the gate release are the Student Affairs early-dismissal request's (<see cref="ClinicVisit.DismissalRequestId"/>).
/// </summary>
public class ClinicGuardianCollection : IAuditable
{
    public const int TextMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }

    /// <summary>General reason (no diagnosis).</summary>
    public string Reason { get; set; } = "";
    public int? GuardianId { get; set; }
    public Guardian? Guardian { get; set; }
    public DateTime? ContactedAt { get; set; }
    public DateTime? ExpectedArrivalAt { get; set; }
    public DateTime? ArrivedAt { get; set; }
    public string? ArrivedPersonName { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>How the student goes to hospital. Numbers are stored.</summary>
public enum ReferralTransport : byte
{
    Ambulance = 1,
    Guardian = 2,
    SchoolVehicle = 3,
    Other = 99,
}

/// <summary>Numbers are stored.</summary>
public enum HospitalReferralStatus : byte
{
    /// <summary>Decided by the clinician: the student has not left yet.</summary>
    Recommended = 1,

    /// <summary>Someone confirmed the student actually left for the hospital.</summary>
    Departed = 2,
    Cancelled = 3,
}

/// <summary>
/// A hospital referral of a visit. A recommendation is never a departure: <see cref="DepartedAt"/> is set only when staff confirm
/// the student left. Software never delays calling emergency services.
/// </summary>
public class ClinicHospitalReferral : IAuditable
{
    public const int TextMaxLength = 1000;
    public const int ShortMaxLength = 150;
    public const int PhoneMaxLength = 30;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }

    /// <summary>🔒</summary>
    public string? Reason { get; set; }
    public string Destination { get; set; } = "";
    public string? DestinationPhone { get; set; }
    public DateTime ReferredAt { get; set; }
    public int? ClinicianStaffId { get; set; }
    public string ClinicianName { get; set; } = "";
    public ReferralTransport Transport { get; set; }
    public int? EscortStaffId { get; set; }
    public string? EscortName { get; set; }
    public DateTime? AmbulanceCalledAt { get; set; }
    public DateTime? GuardianContactedAt { get; set; }
    public string? GuardianResponse { get; set; }

    /// <summary>🔒</summary>
    public string? EmergencyActions { get; set; }

    /// <summary>🔒 The handover summary that goes with the student.</summary>
    public string? ClinicalSummary { get; set; }
    public HospitalReferralStatus Status { get; set; } = HospitalReferralStatus.Recommended;
    public DateTime? DepartedAt { get; set; }
    public string? DepartedConfirmedBy { get; set; }
    public string? CancelledReason { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

// ============================================================================ emergencies

/// <summary>A time-stamped emergency action. Numbers are stored.</summary>
public enum EmergencyActionKind : byte
{
    AmbulanceCalled = 1,
    GuardianCalled = 2,
    FirstAidGiven = 3,
    DoctorCalled = 4,
    HandoverToParamedics = 5,
    PrincipalInformed = 6,
    ResponsibleAssigned = 7,
    Other = 99,
}

/// <summary>One action during an emergency (append-only). The note is 🔒.</summary>
public class ClinicEmergencyAction
{
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public EmergencyActionKind Kind { get; set; }
    public DateTime At { get; set; }

    /// <summary>🔒</summary>
    public string? Note { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
}

// ============================================================================ guardian notifications

/// <summary>The event a guardian is told about (the event travels, never the diagnosis). Numbers are stored.</summary>
public enum ClinicNotificationEvent : byte
{
    Arrived = 1,
    IllnessOrFever = 2,
    Injury = 3,
    Observation = 4,
    MedicationGiven = 5,
    CollectionRequired = 6,
    HeadInjury = 7,
    HospitalReferral = 8,
    Discharged = 9,
    ReturnedToClass = 10,
    FollowUpRequired = 11,
    AdverseReaction = 12,
    MedicationError = 13,
}

/// <summary>Numbers are stored.</summary>
public enum NotificationChannel : byte
{
    Sms = 1,
    Email = 2,
    WhatsApp = 3,
    Portal = 4,
}

/// <summary>
/// A notification's honest state: "Delivered" only when a provider confirmed delivery. Pending = no provider could take it (the
/// nurse contacts the guardian by hand). Numbers are stored.
/// </summary>
public enum NotificationStatus : byte
{
    Prepared = 1,
    Pending = 2,
    SentToProvider = 3,
    Delivered = 4,
    Failed = 5,
    Cancelled = 6,
}

/// <summary>A message template per event and language ("ar" or "en"), maintained in Settings.</summary>
public class ClinicNotificationTemplate : IAuditable
{
    public const int BodyMaxLength = 1000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public ClinicNotificationEvent Event { get; set; }
    public string Language { get; set; } = "ar";
    public string Body { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// A message to one guardian about a clinic event, with its delivery state, its attempts and any manual contact. The text is
/// rendered from a template with general wording only (🔒 at rest).
/// </summary>
public class GuardianNotification : IAuditable
{
    public const int RecipientMaxLength = 150;
    public const int ErrorMaxLength = 300;
    public const int ProviderIdMaxLength = 100;
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? VisitId { get; set; }
    public ClinicVisit? Visit { get; set; }
    public int GuardianId { get; set; }
    public Guardian Guardian { get; set; } = null!;
    public ClinicNotificationEvent Event { get; set; }
    public string Language { get; set; } = "ar";
    public NotificationChannel? Channel { get; set; }

    /// <summary>The phone number or e-mail address the message went to (contact data of the guardian record).</summary>
    public string? Recipient { get; set; }

    /// <summary>🔒</summary>
    public string Body { get; set; } = "";
    public bool RequiresResponse { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Prepared;
    public int Attempts { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? LastError { get; set; }
    public DateTime? DeliveredAt { get; set; }

    // Manual contact (recorded by staff: a statement, never a delivery confirmation).
    public DateTime? ManualContactAt { get; set; }
    public string? ManualContactBy { get; set; }
    public GuardianContactChannel? ManualChannel { get; set; }
    public GuardianContactOutcome? ManualOutcome { get; set; }
    public bool? GuardianResponded { get; set; }

    /// <summary>🔒</summary>
    public string? ResponseNote { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Numbers are stored.</summary>
public enum DeliveryAttemptResult : byte
{
    NoProvider = 1,
    SentToProvider = 2,
    Failed = 3,
    Delivered = 4,
}

/// <summary>One delivery attempt or provider receipt (append-only; no message text).</summary>
public class NotificationDeliveryAttempt
{
    public const int DetailMaxLength = 300;

    public long Id { get; set; }
    public int NotificationId { get; set; }
    public GuardianNotification Notification { get; set; } = null!;
    public int Attempt { get; set; }
    public NotificationChannel? Channel { get; set; }
    public DeliveryAttemptResult Result { get; set; }
    public string? Detail { get; set; }
    public string? ProviderMessageId { get; set; }
    public DateTime At { get; set; }
}

// ============================================================================ medical photographs and attachments

/// <summary>Numbers are stored.</summary>
public enum ClinicAttachmentCategory : byte
{
    Wound = 1,
    Bruise = 2,
    Swelling = 3,
    Injury = 4,
    IncidentEvidence = 5,
    MedicalDocument = 6,
}

/// <summary>
/// A medical photograph or document of a visit: the encrypted <see cref="ClinicFile"/> (EXIF and location stripped), its category
/// and description, the consent basis (the medical-photographs consent scope, or an emergency with its reason) and retention.
/// Never in notifications, the ordinary student profile or general exports.
/// </summary>
public class ClinicAttachment : IAuditable
{
    public const int TextMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public int? InjuryReportId { get; set; }
    public int FileId { get; set; }
    public ClinicFile File { get; set; } = null!;
    public ClinicAttachmentCategory Category { get; set; }

    /// <summary>🔒</summary>
    public string? Description { get; set; }
    public DateTime CapturedAt { get; set; }
    public int? UploadedByStaffId { get; set; }
    public string? UploadedBy { get; set; }
    public bool EmergencyBasis { get; set; }

    /// <summary>🔒</summary>
    public string? EmergencyReason { get; set; }
    public DateOnly RetainUntil { get; set; }

    /// <summary>Kept past retention (open incident or legal matter).</summary>
    public bool LegalHold { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemovedReason { get; set; }

    /// <summary>The encrypted file was securely deleted after retention (the row stays as evidence).</summary>
    public DateTime? DestroyedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ============================================================================ follow-ups

/// <summary>Numbers are stored.</summary>
public enum FollowUpStatus : byte
{
    Open = 1,
    Done = 2,
    Cancelled = 3,
}

/// <summary>Where a follow-up came from. Numbers are stored.</summary>
public enum FollowUpSource : byte
{
    Consultation = 1,
    AdverseReaction = 2,
    Injury = 3,
    Manual = 4,
}

/// <summary>A follow-up or reminder for a student after a visit (dashboard reminders).</summary>
public class ClinicFollowUp : IAuditable
{
    public const int TextMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? VisitId { get; set; }
    public ClinicVisit? Visit { get; set; }
    public DateOnly DueOn { get; set; }

    /// <summary>🔒</summary>
    public string? What { get; set; }
    public FollowUpSource Source { get; set; }
    public FollowUpStatus Status { get; set; } = FollowUpStatus.Open;
    public DateTime? DoneAt { get; set; }
    public string? DoneBy { get; set; }

    /// <summary>🔒</summary>
    public string? Outcome { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
