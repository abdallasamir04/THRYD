namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 1d: medication orders, the school doctor's standing orders, the medication administration record
// (MAR) and medication error reports (blueprint §4.6, D10, D12). No stock, quantity, purchasing, dispensing or inventory of any
// kind: Inventory & Assets owns stock (D10) and the owner excluded per-student counts (O14). THRYD never computes or suggests
// a dose; every clinical value is copied from the prescription or the doctor's order. Numbers are stored: never reuse one.

/// <summary>Where the student's own medicine is kept. Numbers are stored.</summary>
public enum MedicationStorage : byte
{
    Cabinet = 1,
    Fridge = 2,
    Controlled = 3,
    WithStudent = 4,
}

/// <summary>Numbers are stored.</summary>
public enum MedicationAuthorizationStatus : byte
{
    PendingAuthorization = 1,
    Active = 2,
    Suspended = 3,
    Ended = 4,
}

/// <summary>
/// A student's medicine order (blueprint §4.6): the written medical order copied from the prescription, with the guardian's
/// written consent for this order. Recorded as Pending; only MedicationsAuthorize activates it, and only when the prescriber,
/// the guardian consent and the first label check are recorded. A dose is refused outside its dates or after the label's expiry
/// date (a safety check on the student's own package, not stock tracking). Suspended or ended, never deleted.
/// </summary>
public class MedicationAuthorization : IAuditable
{
    public const int DrugMaxLength = 100;
    public const int ShortMaxLength = 50;
    public const int ScheduleMaxLength = 100;
    public const int IndicationMaxLength = 500;
    public const int NameMaxLength = 100;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public string DrugName { get; set; } = "";
    public string? Strength { get; set; }

    /// <summary>As written on the prescription (e.g. tablet, inhaler).</summary>
    public string Form { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Route { get; set; } = "";

    /// <summary>Scheduled times of day ("HH:mm" separated by ';'); empty for an as-needed (PRN) order.</summary>
    public string? ScheduleTimes { get; set; }
    public bool IsPrn { get; set; }

    /// <summary>🔒 When an as-needed dose may be given, as written by the prescriber.</summary>
    public string? PrnIndication { get; set; }

    /// <summary>Only as written by the prescriber; THRYD holds no dosage tables.</summary>
    public int? MinIntervalMinutes { get; set; }
    public int? MaxDosesPerDay { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? PrescriberName { get; set; }
    public int? PrescriptionFileId { get; set; }
    public ClinicFile? PrescriptionFile { get; set; }

    /// <summary>The guardian's written consent for this order (NASN).</summary>
    public int? ConsentGuardianId { get; set; }
    public Guardian? ConsentGuardian { get; set; }
    public DateOnly? ConsentOn { get; set; }
    public int? ConsentFileId { get; set; }
    public ClinicFile? ConsentFile { get; set; }

    public bool OriginalPackageVerified { get; set; }
    public int? LabelCheckedByStaffId { get; set; }
    public string? LabelCheckedBy { get; set; }
    public DateTime? LabelCheckedAt { get; set; }

    /// <summary>The expiry date printed on the student's own package: a dose after it is refused (safety check, not stock).</summary>
    public DateOnly? LabelExpiry { get; set; }

    /// <summary>For the allergy conflict check against the student's active allergies.</summary>
    public string? AllergyClass { get; set; }
    public bool SelfCarry { get; set; }
    public bool BackupInClinic { get; set; }
    public MedicationStorage? Storage { get; set; }
    public bool IsControlled { get; set; }

    /// <summary>The catalogue entry the order was chosen from (Phase 1f), when one was chosen.</summary>
    public int? MedicineId { get; set; }
    public ClinicMedicine? Medicine { get; set; }

    public MedicationAuthorizationStatus Status { get; set; } = MedicationAuthorizationStatus.PendingAuthorization;
    public int? AuthorizedByStaffId { get; set; }
    public string? AuthorizedBy { get; set; }
    public DateTime? AuthorizedAt { get; set; }

    /// <summary>Why the order was suspended or ended.</summary>
    public string? StatusReason { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// A clinic-level standing order entered by the school doctor (blueprint §4.6). Never seeded: THRYD holds no protocols or
/// doses; the doctor enters each one with the approving professional's name and its validity. A dose under it needs the
/// student's valid standing-medication consent (purpose 7). Revoked, never deleted.
/// </summary>
public class StandingOrder : IAuditable
{
    public const int DrugMaxLength = 100;
    public const int ShortMaxLength = 50;
    public const int IndicationMaxLength = 300;
    public const int NameMaxLength = 100;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public string DrugName { get; set; } = "";
    public string? Strength { get; set; }
    public string Form { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Route { get; set; } = "";
    public string Indication { get; set; } = "";
    public int? MinIntervalMinutes { get; set; }
    public int? MaxPerDay { get; set; }
    public string? AllergyClass { get; set; }

    /// <summary>The catalogue entry the standing order was chosen from (Phase 1f), when one was chosen.</summary>
    public int? MedicineId { get; set; }
    public ClinicMedicine? Medicine { get; set; }

    /// <summary>The approving doctor as named on the signed order.</summary>
    public string ApprovedByName { get; set; } = "";
    public int? ApprovedByStaffId { get; set; }
    public DateOnly ApprovedOn { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidUntil { get; set; }

    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevokedReason { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>What happened at a scheduled or as-needed dose. Numbers are stored.</summary>
public enum MedicationOutcome : byte
{
    Given = 1,
    Refused = 2,
    Absent = 3,
    Unavailable = 4,
    Held = 5,
    Missed = 6,

    /// <summary>The dose was attempted but not completed (for example spat out); recorded with a note.</summary>
    NotCompleted = 7,

    /// <summary>Given later than scheduled, in the nurse's judgement (THRYD sets no lateness threshold); recorded with the reason.</summary>
    GivenLate = 8,
}

/// <summary>The rights confirmed before a dose (flags). Numbers are stored.</summary>
[Flags]
public enum MedicationRights : byte
{
    None = 0,
    Student = 1,
    Drug = 2,
    Dose = 4,
    Route = 8,
    Time = 16,
    All = Student | Drug | Dose | Route | Time,
}

/// <summary>Which safety warnings a dose was given despite (flags). Numbers are stored.</summary>
[Flags]
public enum MedicationOverride : byte
{
    None = 0,
    AllergyConflict = 1,
    Interval = 2,
    DailyMax = 4,
}

/// <summary>
/// One line of the medication administration record (MAR): append-only. A dose is recorded under exactly one active order or
/// valid standing order (no free-text medicine). Refused, missed, held, absent and unavailable doses are rows too. A mistake is
/// corrected by a new row that points to the one it corrects (<see cref="CorrectsId"/>), never by editing. A form submission
/// carries a one-time key so a double submit or retry records nothing twice.
/// </summary>
public class MedicationAdministration
{
    public const int DoseMaxLength = 50;
    public const int NoteMaxLength = 500;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();

    /// <summary>The form's one-time key (duplicate submissions are refused by a unique index).</summary>
    public Guid SubmissionKey { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? AuthorizationId { get; set; }
    public MedicationAuthorization? Authorization { get; set; }
    public int? StandingOrderId { get; set; }
    public StandingOrder? StandingOrder { get; set; }
    public int? ClinicVisitId { get; set; }
    public ClinicVisit? ClinicVisit { get; set; }

    /// <summary>Phase 2: the visit's clinic order this dose was given under (the basis may also be an authorization or standing order).</summary>
    public int? ClinicOrderId { get; set; }
    public ClinicMedicationOrder? ClinicOrder { get; set; }

    /// <summary>Phase 2: how the student's identity was confirmed (name band, photo, staff who know the student…).</summary>
    public string? IdentityCheck { get; set; }

    /// <summary>The scheduled time of the dose (school-local date and time), when it was a scheduled dose.</summary>
    public DateTime? ScheduledFor { get; set; }

    /// <summary>When the dose was given, or the outcome recorded (UTC).</summary>
    public DateTime GivenAt { get; set; }
    public string? DoseGiven { get; set; }
    public MedicationOutcome Outcome { get; set; }

    /// <summary>🔒</summary>
    public string? Note { get; set; }
    public MedicationRights RightsConfirmed { get; set; }
    public bool LabelRechecked { get; set; }
    public bool PhotoShown { get; set; }
    public MedicationOverride Overrides { get; set; }
    public string? OverrideReason { get; set; }
    public int? OverrideByStaffId { get; set; }
    public string? OverrideBy { get; set; }

    /// <summary>Clinic staff recorded that they told the guardian about a refused, missed or held dose.</summary>
    public bool GuardianNotified { get; set; }

    /// <summary>A controlled-medicine dose: the giver confirmed the medicine was taken from and returned to the locked store (Phase 1f).</summary>
    public bool ControlledStoreChecked { get; set; }

    /// <summary>A controlled-medicine dose: the staff member who witnessed it, when the school's setting asks for a witness (Phase 1f).</summary>
    public int? WitnessStaffId { get; set; }
    public string? WitnessName { get; set; }

    public long? CorrectsId { get; set; }
    public MedicationAdministration? Corrects { get; set; }
    public string? CorrectionReason { get; set; }

    public int? ByStaffId { get; set; }
    public string? By { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Kind of medication error (non-punitive wording). Numbers are stored.</summary>
public enum MedicationErrorType : byte
{
    WrongStudent = 1,
    WrongDrug = 2,
    WrongDose = 3,
    WrongRoute = 4,
    WrongTime = 5,
    Omission = 6,
    Documentation = 7,
    Other = 99,
}

/// <summary>Numbers are stored.</summary>
public enum MedicationErrorStatus : byte
{
    Open = 1,
    UnderReview = 2,
    Reviewed = 3,
    Closed = 4,
}

/// <summary>
/// A medication error or near miss (blueprint §4.6, D12; S4). Learning, not blame: there is no fault field, and nothing is
/// copied to Behaviour or Incidents. Both the time of the error and the time it was reported are required. Reviewed by
/// MedicationErrorsReview; every change kept in the clinic's field history.
/// </summary>
public class MedicationErrorReport : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int TextMaxLength = 2000;
    public const int NameMaxLength = 100;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();

    /// <summary>MAE-yyyy-nnnn.</summary>
    public string Number { get; set; } = "";
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? AuthorizationId { get; set; }
    public MedicationAuthorization? Authorization { get; set; }
    public int? StandingOrderId { get; set; }
    public StandingOrder? StandingOrder { get; set; }
    public long? AdministrationId { get; set; }
    public MedicationAdministration? Administration { get; set; }
    public int? ClinicVisitId { get; set; }
    public ClinicVisit? ClinicVisit { get; set; }

    public DateTime OccurredAt { get; set; }
    public DateTime ReportedAt { get; set; }
    public int? ReportedByStaffId { get; set; }
    public string? ReportedBy { get; set; }
    public MedicationErrorType ErrorType { get; set; }

    /// <summary>🔒</summary>
    public string? Description { get; set; }

    /// <summary>🔒</summary>
    public string? ImmediateResponse { get; set; }

    // Recorded facts only: THRYD sends no message.
    public DateTime? DoctorInformedAt { get; set; }
    public string? DoctorInformedBy { get; set; }
    public DateTime? PrincipalInformedAt { get; set; }
    public string? PrincipalInformedBy { get; set; }
    public DateTime? GuardianInformedAt { get; set; }
    public string? GuardianInformedBy { get; set; }

    /// <summary>🔒</summary>
    public string? FollowUp { get; set; }
    public DateOnly? FollowUpDueOn { get; set; }
    public DateTime? FollowUpDoneAt { get; set; }

    public MedicationErrorStatus Status { get; set; } = MedicationErrorStatus.Open;
    public int? ReviewedByStaffId { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>🔒</summary>
    public string? ReviewNote { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
