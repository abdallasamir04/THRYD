namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 1d (owner grouping): injury reports (blueprint §4.7, D7, D11) and sick-leave certificates (§4.8, D3).
// The classification lists are the blueprint's (§4.7, §4.8); THRYD gives no medical advice. Numbers are stored: never reuse one.

/// <summary>Where the injury happened (blueprint §4.7). Numbers are stored.</summary>
public enum InjuryLocationKind : byte
{
    Classroom = 1,
    Yard = 2,
    Pitch = 3,
    Lab = 4,
    Bus = 5,
    Trip = 6,
    Stairs = 7,
    Other = 99,
}

/// <summary>Injury type (blueprint §4.7). Numbers are stored.</summary>
public enum InjuryType : byte
{
    Cut = 1,
    Bruise = 2,
    Sprain = 3,
    SuspectedFracture = 4,
    Burn = 5,
    Bite = 6,
    Head = 7,
    Eye = 8,
    Dental = 9,
    Other = 99,
}

/// <summary>Injury severity as recorded by the clinic (blueprint §4.7). Numbers are stored.</summary>
public enum InjurySeverity : byte
{
    Minor = 1,
    Moderate = 2,
    Serious = 3,
}

/// <summary>Numbers are stored.</summary>
public enum InjuryReportStatus : byte
{
    Draft = 1,
    Submitted = 2,
    Reviewed = 3,
    Closed = 4,
}

/// <summary>
/// An injury report (blueprint §4.7; students only, D11). Operational facts (time, place, witnesses, supervising staff,
/// incident reference) are always recordable; the clinical part (type, severity, body parts, how it happened, first aid,
/// head injury, hospital referral) needs a valid health-data consent covering clinic records (O20). The incident link (D7)
/// stores the incident's id only, set by reference after checking that the student is on that incident; no incident content
/// is copied here and no injury fact is copied to the incident. Photos are clinic files (S4).
/// </summary>
public class InjuryReport : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int ShortMaxLength = 150;
    public const int TextMaxLength = 2000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();

    /// <summary>INJ-yyyy-nnnn.</summary>
    public string Number { get; set; } = "";
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? ClinicVisitId { get; set; }
    public ClinicVisit? ClinicVisit { get; set; }

    public DateTime OccurredAt { get; set; }
    public int? FloorAreaId { get; set; }
    public FloorArea? FloorArea { get; set; }
    public InjuryLocationKind LocationKind { get; set; }
    public string? LocationText { get; set; }
    public string? Activity { get; set; }

    /// <summary>Clinical (needs the consent).</summary>
    public InjuryType? InjuryType { get; set; }

    /// <summary>Clinical (needs the consent).</summary>
    public InjurySeverity? Severity { get; set; }

    /// <summary>🔒 Body part(s) affected, as written by the clinic.</summary>
    public string? BodyParts { get; set; }

    /// <summary>🔒</summary>
    public string? HowItHappened { get; set; }

    /// <summary>🔒</summary>
    public string? FirstAid { get; set; }
    public bool HospitalReferral { get; set; }
    public bool HeadInjury { get; set; }
    public int? SupervisingStaffId { get; set; }
    public StaffMember? SupervisingStaff { get; set; }

    /// <summary>D7: the linked incident (id only).</summary>
    public int? IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public DateTime? IncidentLinkedAt { get; set; }
    public int? IncidentLinkedByStaffId { get; set; }
    public string? IncidentLinkedBy { get; set; }

    public InjuryReportStatus Status { get; set; } = InjuryReportStatus.Draft;
    public DateTime? SubmittedAt { get; set; }
    public int? ReviewedByStaffId { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>🔒</summary>
    public string? ReviewNote { get; set; }
    public DateTime? LastPrintedAt { get; set; }

    public List<InjuryWitness> Witnesses { get; set; } = [];

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A witness of an injury: a staff member, or a name as written. Staff appear as witnesses only (no staff health data).</summary>
public class InjuryWitness
{
    public const int NameMaxLength = 150;

    public int Id { get; set; }
    public int InjuryReportId { get; set; }
    public InjuryReport InjuryReport { get; set; } = null!;
    public int? StaffMemberId { get; set; }
    public StaffMember? StaffMember { get; set; }
    public string? Name { get; set; }
}

/// <summary>Who issued a sick-leave certificate (blueprint §4.8). Numbers are stored.</summary>
public enum CertificateIssuerType : byte
{
    HealthInsurance = 1,
    GovernmentHospital = 2,
    UniversityHospital = 3,
    PrivateLicensed = 4,
    SchoolDoctor = 5,
    Other = 99,
}

/// <summary>Where the certificate was handed in. Numbers are stored.</summary>
public enum CertificateChannel : byte
{
    StudentAffairsDesk = 1,
    Clinic = 2,
    Other = 99,
}

/// <summary>Numbers are stored.</summary>
public enum SickLeaveStatus : byte
{
    Received = 1,
    Accepted = 2,
    Rejected = 3,
    Withdrawn = 4,
}

/// <summary>
/// A sick-leave certificate (blueprint §4.8, D3): the medical evidence, held by Health &amp; Clinic. The scanned file is a
/// clinic file (encrypted). The certificate holds no diagnosis. Intake (SickLeaveReceive) cannot read it again afterwards;
/// review (SickLeaveReview) accepts or rejects it. Acceptance asks Attendance for a <see cref="AttendanceExcuse"/>; it never
/// changes an attendance record.
/// </summary>
public class SickLeaveCertificate : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int IssuerMaxLength = 150;
    public const int CertificateNumberMaxLength = 60;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();

    /// <summary>SLC-yyyy-nnnn.</summary>
    public string Number { get; set; } = "";
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? ClinicVisitId { get; set; }
    public ClinicVisit? ClinicVisit { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public CertificateIssuerType IssuerType { get; set; }
    public string IssuerName { get; set; } = "";
    public string? CertificateNumber { get; set; }
    public int? FileId { get; set; }
    public ClinicFile? File { get; set; }

    public DateTime ReceivedAt { get; set; }
    public int? ReceivedByStaffId { get; set; }
    public string? ReceivedBy { get; set; }
    public CertificateChannel ReceivedChannel { get; set; }

    /// <summary>Handed in after the deadline setting (a warning, never an automatic rejection); false when no deadline is set.</summary>
    public bool LateSubmission { get; set; }

    public SickLeaveStatus Status { get; set; } = SickLeaveStatus.Received;
    public string? DecisionReason { get; set; }
    public int? ReviewedByStaffId { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Why a school day is excused. Numbers are stored.</summary>
public enum AttendanceExcuseReason : byte
{
    MedicalCertificate = 1,

    /// <summary>Reserved: excusing the rest of a sent-home day is open item O7; nothing creates it.</summary>
    ClinicSentHome = 2,

    /// <summary>Reserved for Phase 2 (communicable-disease exclusion); nothing creates it.</summary>
    CommunicableExclusion = 3,
}

/// <summary>Numbers are stored.</summary>
public enum AttendanceExcuseStatus : byte
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Revoked = 4,
}

/// <summary>
/// An attendance excuse (blueprint §4.8, D3): owned by Attendance. It holds the attendance consequence only: the dates, the
/// reason category and a reference to the supporting record (type, id and number, never a file link, so Attendance can never
/// open the evidence). Arrival and lesson records are never changed. A school day is excused when it falls inside an
/// Approved excuse; overlaps are allowed. Revocation keeps the row. Who approves is open item O6: until the owner decides,
/// approval is restricted to the Super Admin.
/// </summary>
public class AttendanceExcuse
{
    public const int ReferenceTypeMaxLength = 40;
    public const int ReferenceNumberMaxLength = 20;
    public const int NoteMaxLength = 300;
    public const int ActorMaxLength = 150;
    public const string SickLeaveReference = "SickLeaveCertificate";

    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public AttendanceExcuseReason ReasonCategory { get; set; }
    public string SupportingReferenceType { get; set; } = "";
    public int SupportingReferenceId { get; set; }
    public string SupportingReferenceNumber { get; set; } = "";
    public AttendanceExcuseStatus Status { get; set; } = AttendanceExcuseStatus.Pending;

    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public int? CreatedByStaffId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
    public int? DecidedByStaffId { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevokedReason { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
