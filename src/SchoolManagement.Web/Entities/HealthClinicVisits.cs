namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 1c: clinic visits, vital signs and the visit timeline (blueprint §4.5, §7 A–D; decisions D4, D5,
// D6, D11; owner decisions O8 = guardian collection, O20 = minimal operational record, one configured clinic area).
// Every enum value is stored with an explicit number: never reuse one. Nothing here is ever hard-deleted.

/// <summary>How the student came to the clinic. Numbers are stored.</summary>
public enum ClinicVisitSource : byte
{
    WalkIn = 1,

    /// <summary>A Floor Audit movement to the configured clinic area ("On the way").</summary>
    FloorMovement = 2,

    /// <summary>A Floor Monitoring lesson exit to the clinic (counts only: the exit never names the student, D6).</summary>
    FloorLessonExit = 3,
    TeacherSent = 4,
    Injury = 5,
    Scheduled = 6,
}

/// <summary>Where the visit stands. Numbers are stored.</summary>
public enum ClinicVisitStatus : byte
{
    /// <summary>Reserved (blueprint §4.5): "On the way" comes from Floor Audit movements; a visit starts at check-in.</summary>
    EnRoute = 1,
    InClinic = 2,
    Observation = 3,

    /// <summary>Sent home: a Student Affairs early-dismissal request exists; the student has not left until the gate releases them.</summary>
    AwaitingPickup = 4,
    Closed = 5,
    Voided = 9,
}

/// <summary>Where in the clinic the student is (board). Numbers are stored.</summary>
public enum ClinicVisitLocation : byte
{
    Assessment = 1,
    Bed = 2,
    Isolation = 3,
}

/// <summary>How the visit ended. Numbers are stored.</summary>
public enum ClinicDisposition : byte
{
    ReturnedToClass = 1,
    Rested = 2,

    /// <summary>Released to the guardian at the gate through the Student Affairs early-dismissal request (D4, O8).</summary>
    SentHome = 3,
    Referred = 4,
    Ambulance = 5,
}

/// <summary>Referral target (HC-86). Numbers are stored.</summary>
public enum ClinicReferralTarget : byte
{
    Doctor = 1,
    Hospital = 2,
    Counsellor = 3,
    ChildProtection = 4,
    Other = 99,
}

/// <summary>How clinic staff contacted the guardian (recorded by staff; THRYD sends nothing). Numbers are stored.</summary>
public enum GuardianContactChannel : byte
{
    Phone = 1,
    InPerson = 2,
    Message = 3,
    Other = 99,
}

/// <summary>What clinic staff report about the contact attempt (a staff statement, never a delivery confirmation). Numbers are stored.</summary>
public enum GuardianContactOutcome : byte
{
    Reached = 1,
    NoAnswer = 2,
    MessageLeft = 3,
    Other = 99,
}

/// <summary>
/// A clinic visit (blueprint §4.5). Students only (D11). Created at check-in (status In clinic). Operational facts (times,
/// status, location, disposition, guardian contact, sent home, return confirmation) are always recordable; the clinical part
/// (complaint category, 🔒 complaint text, assessment, treatment, confidential and referral notes, head injury, vital signs) is
/// saved and shown only while a valid health-data consent covering clinic records exists (O20: minimal operational record, no
/// bypass). 🔒 fields hold ciphertext bound to this table, the column and <see cref="RecordKey"/>. A closed visit is locked; a
/// correction needs VisitsCorrect and a reason (history in <see cref="ClinicVisitEvent"/>).
/// </summary>
public class ClinicVisit : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int ComplaintCategoryMaxLength = 60;
    public const int ComplaintTextMaxLength = 500;
    public const int ClinicalMaxLength = 2000;
    public const int NoteMaxLength = 300;
    public const int NameMaxLength = 150;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();

    /// <summary>CV-yyyy-nnnn.</summary>
    public string Number { get; set; } = "";

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    /// <summary>The student's class at check-in (kept if the student changes class later).</summary>
    public int? SchoolClassId { get; set; }
    public SchoolClass? SchoolClass { get; set; }

    public ClinicVisitSource Source { get; set; }

    /// <summary>The Floor Audit movement this visit accounts for (a link, never a copy; D5).</summary>
    public int? StudentMovementId { get; set; }
    public StudentMovement? StudentMovement { get; set; }

    /// <summary>The Floor Monitoring exit this visit was counted against (a link; the exit never names a student, D6).</summary>
    public int? FloorLessonExitId { get; set; }
    public FloorLessonExit? FloorLessonExit { get; set; }

    public ClinicVisitStatus Status { get; set; } = ClinicVisitStatus.InClinic;
    public ClinicVisitLocation Location { get; set; } = ClinicVisitLocation.Assessment;
    public DateTime ArrivedAt { get; set; }
    public DateTime? LeftAt { get; set; }

    /// <summary>No valid ClinicRecords consent at check-in: the visit holds operational facts only (O20).</summary>
    public bool RecordedWithoutConsent { get; set; }

    /// <summary>A label from the clinic's complaint list (clinical: needs the consent).</summary>
    public string? ComplaintCategory { get; set; }

    /// <summary>🔒</summary>
    public string? ComplaintText { get; set; }

    /// <summary>🔒</summary>
    public string? Assessment { get; set; }

    /// <summary>🔒</summary>
    public string? Treatment { get; set; }

    /// <summary>🔒</summary>
    public string? ConfidentialNote { get; set; }

    /// <summary>Clinical (needs the consent): guardian contact is required when set.</summary>
    public bool HeadInjury { get; set; }

    public ClinicDisposition? Disposition { get; set; }
    public ClinicReferralTarget? ReferralTarget { get; set; }

    /// <summary>🔒</summary>
    public string? ReferralNote { get; set; }

    /// <summary>Escort for an ambulance or referral (HC-67).</summary>
    public int? EscortStaffId { get; set; }

    // Guardian contact: recorded by clinic staff; THRYD sends no message and never claims delivery (blueprint §2.11).
    public bool GuardianContacted { get; set; }
    public int? ContactedGuardianId { get; set; }
    public Guardian? ContactedGuardian { get; set; }
    public GuardianContactChannel? ContactChannel { get; set; }
    public GuardianContactOutcome? ContactOutcome { get; set; }
    public DateTime? ContactedAt { get; set; }
    public int? ContactedByStaffId { get; set; }
    public string? ContactedBy { get; set; }

    /// <summary>The Student Affairs early-dismissal request created when the clinic sent the student home (D4).</summary>
    public int? DismissalRequestId { get; set; }
    public DismissalRequest? DismissalRequest { get; set; }

    /// <summary>Why the visit came back from "Waiting for pickup" (the request was rejected or cancelled): a board warning.</summary>
    public string? PickupIssue { get; set; }

    /// <summary>The clinic confirmed the linked Floor Audit movement's return (D5): copied for the visit timeline.</summary>
    public DateTime? ReturnConfirmedAt { get; set; }
    public int? ReturnConfirmedByStaffId { get; set; }
    public string? ReturnConfirmedBy { get; set; }

    public int? AttendedByStaffId { get; set; }
    public string? AttendedBy { get; set; }

    // ---- Phase 2 (the clinic day): the queue step, urgency, assignments, reception details, emergency and discharge.

    /// <summary>The queue step (<see cref="ClinicVisitStage"/>); every change is in <see cref="ClinicVisitStepLog"/>.</summary>
    public ClinicVisitStage Stage { get; set; } = ClinicVisitStage.Waiting;
    public DateTime? StageChangedAt { get; set; }

    /// <summary>Set by clinic staff only (never computed). Every change is in <see cref="ClinicVisitStepLog"/> with who, when and why.</summary>
    public ClinicUrgency Urgency { get; set; } = ClinicUrgency.Routine;
    public int? AssignedNurseStaffId { get; set; }
    public string? AssignedNurseName { get; set; }
    public int? AssignedDoctorStaffId { get; set; }
    public string? AssignedDoctorName { get; set; }

    public ClinicSentBy? SentBy { get; set; }
    public int? ReferringStaffId { get; set; }
    public string? ReferringName { get; set; }
    public bool? Escorted { get; set; }

    /// <summary>Where the student came from (a lesson, the playground, the bus…): operational.</summary>
    public string? Origin { get; set; }

    /// <summary>Reception reason codes (<c>ClinicReasons</c>), separated by ';' (clinical: saved only with the consent or the emergency basis).</summary>
    public string? Reasons { get; set; }

    /// <summary>🔒 Reception note.</summary>
    public string? ReceptionNote { get; set; }

    /// <summary>
    /// Clinical information recorded for an emergency without a valid consent (vital interest): who invoked it, when and why. Only
    /// while the visit is an emergency; the basis stays on the visit and in the access log.
    /// </summary>
    public DateTime? EmergencyBasisAt { get; set; }
    public string? EmergencyBasisBy { get; set; }
    public string? EmergencyBasisReason { get; set; }

    public DateTime? EmergencyDeclaredAt { get; set; }
    public string? EmergencyDeclaredBy { get; set; }
    public int? EmergencyResponsibleStaffId { get; set; }
    public string? EmergencyResponsibleName { get; set; }
    public DateTime? EmergencyClosedAt { get; set; }
    public string? EmergencyClosedBy { get; set; }

    /// <summary>🔒 The emergency review after it ended.</summary>
    public string? EmergencyReview { get; set; }

    /// <summary>Return to class: the class the student went back to.</summary>
    public int? ReturnClassId { get; set; }

    /// <summary>🔒 Instructions given at discharge (to the student, teacher or guardian).</summary>
    public string? DischargeInstructions { get; set; }
    public bool TeacherNotified { get; set; }
    public DateTime? DischargedAt { get; set; }
    public string? DischargedBy { get; set; }

    public DateTime? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public bool IsOpen => Status is ClinicVisitStatus.EnRoute or ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation or ClinicVisitStatus.AwaitingPickup;
}

/// <summary>
/// One set of vital signs taken during a visit (clinical: recorded only with a valid ClinicRecords consent). The database
/// accepts only physically possible values, to catch typing errors; THRYD never interprets them. Never edited: a mistaken
/// set is struck out with a reason and a new set recorded.
/// </summary>
public class ClinicVitalSign
{
    public const int ActorMaxLength = 150;
    public const int ReasonMaxLength = 300;

    public int Id { get; set; }
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public DateTime RecordedAt { get; set; }
    public decimal? TemperatureC { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? Pulse { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
    public int? GlucoseMgDl { get; set; }
    public int? PainScore { get; set; }

    /// <summary>Phase 2.</summary>
    public decimal? WeightKg { get; set; }
    public int? ByStaffId { get; set; }
    public string? By { get; set; }
    public DateTime? StruckAt { get; set; }
    public string? StruckBy { get; set; }
    public string? StruckReason { get; set; }
}

/// <summary>What happened on a visit's timeline. Numbers are stored.</summary>
public enum ClinicVisitEventKind : byte
{
    CheckedIn = 1,
    StatusChanged = 2,
    LocationChanged = 3,
    ClinicalUpdated = 4,
    VitalsRecorded = 5,
    GuardianContactRecorded = 6,
    SentHome = 7,
    Released = 8,
    PickupNotGoingAhead = 9,
    ReturnConfirmed = 10,
    Closed = 11,
    Corrected = 12,
    Voided = 13,
    VitalsStruck = 14,

    // Phase 2 (the clinic day).
    QueueChanged = 15,
    AssessmentRecorded = 16,
    ConsultationSaved = 17,
    ConsultationFinalized = 18,
    OrderWritten = 19,
    DoseRecorded = 20,
    ObservationStarted = 21,
    ObservationEnded = 22,
    EmergencyDeclared = 23,
    EmergencyAction = 24,
    ReferralRecorded = 25,
    Discharged = 26,
    PhotoAdded = 27,
    NotificationPrepared = 28,
    CollectionUpdated = 29,
}

/// <summary>
/// The visit timeline (append-only). <see cref="Summary"/> is operational wording only, never a clinical value; a correction
/// keeps the earlier and later clinical text encrypted (🔒, bound to this row's <see cref="RecordKey"/>).
/// </summary>
public class ClinicVisitEvent
{
    public const int SummaryMaxLength = 300;
    public const int FieldMaxLength = 50;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int VisitId { get; set; }
    public ClinicVisit Visit { get; set; } = null!;
    public int StudentId { get; set; }
    public ClinicVisitEventKind Kind { get; set; }
    public string Summary { get; set; } = "";
    public string? Field { get; set; }

    /// <summary>🔒</summary>
    public string? BeforeValue { get; set; }

    /// <summary>🔒</summary>
    public string? AfterValue { get; set; }
    public DateTime At { get; set; }
    public string? By { get; set; }
    public int? ByStaffId { get; set; }
}
