namespace SchoolManagement.Web.Entities;

// Student Affairs P1 compliance (migration StudentAffairsP1Compliance): admission age rules and overrides, the basis of an
// educational guardianship, guardian consents, the general enrolment register (سجل القيد العام) and conditional document
// requirements. Every table is new; every column added to an existing table is nullable or has a default, so rows written
// before the migration stay valid and nothing is filled in for them. Enum numbers are stored: add values, never reuse one.

/// <summary>
/// The admission age range of one grade, on the admission year's reference date (1 October unless Settings say otherwise).
/// Configured by the school: nothing is seeded, because the applicable rules depend on the school's licence and must be
/// confirmed with the educational administration. A grade without an active rule is "not configured", never assumed.
/// </summary>
public class AdmissionAgeRule : IAuditable
{
    public const int GradeMaxLength = 10;
    public const int SourceMaxLength = 200;
    public const int NotesMaxLength = 500;

    public int Id { get; set; }

    /// <summary>Grade code as the Classes pages read it ("KG1", "G1", "G10").</summary>
    public string Grade { get; set; } = "";

    /// <summary>Youngest allowed age in completed months (inclusive); null = no minimum.</summary>
    public int? MinAgeMonths { get; set; }

    /// <summary>Oldest allowed age in completed months (inclusive: 72 = up to 6 years 0 months); null = no maximum.</summary>
    public int? MaxAgeMonths { get; set; }

    /// <summary>Where the rule comes from (decision number, circular, school bylaw).</summary>
    public string? Source { get; set; }

    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>What supports a recorded educational guardianship. Numbers are stored.</summary>
public enum EducationalGuardianshipBasis : byte
{
    /// <summary>A legal evidence record (court decision or order) about this guardian and student.</summary>
    Evidence = 1,

    /// <summary>An authorised person recorded the school's decision, with a note (for example: the father, no dispute recorded).</summary>
    SchoolDecision = 2,
}

/// <summary>When a document type applies to a student. Numbers are stored.</summary>
public enum DocumentApplicability : byte
{
    /// <summary>Every student.</summary>
    Always = 1,

    /// <summary>Students who joined from another school (a previous school is recorded).</summary>
    TransferIn = 2,

    /// <summary>Students whose recorded educational guardian is not the father (an educational guardianship order is asked for).</summary>
    NonFatherEducationalGuardian = 3,

    /// <summary>Only some students, decided case by case (equivalency, inclusion decision): never counted as missing on its own.</summary>
    CaseByCase = 4,
}

/// <summary>A purpose a guardian consents to. Each is recorded separately: one consent never covers another. Numbers are stored.</summary>
public enum ConsentPurpose : byte
{
    PersonalData = 1,
    Photography = 2,
    TripsActivities = 3,
    EmergencyMedical = 4,
    ElectronicCommunication = 5,

    // 6–8 are owned by Health & Clinic (ConsentPurposeOwnership); Student Affairs neither records nor shows them.

    /// <summary>Processing the student's health data by the school clinic (scoped by <see cref="GuardianConsent.Scope"/> codes).</summary>
    HealthDataProcessing = 6,

    /// <summary>Giving medicines under the school doctor's standing orders.</summary>
    StandingMedication = 7,

    /// <summary>Reserved for the Phase 2 vaccination work: nothing records it yet.</summary>
    Vaccination = 8,
}

/// <summary>Numbers are stored. "Missing" is not stored: it is the absence of any record for the purpose.</summary>
public enum ConsentStatus : byte
{
    /// <summary>The form was given to the family; no answer yet.</summary>
    Requested = 1,
    Granted = 2,
    Declined = 3,

    /// <summary>A granted consent the guardian withdrew (with a date and reason).</summary>
    Revoked = 4,
}

/// <summary>How the answer was recorded. Numbers are stored.</summary>
public enum ConsentMethod : byte
{
    SignedPaper = 1,
    InPerson = 2,
    Electronic = 3,
    Other = 4,
}

/// <summary>
/// One guardian's answer for one student and one purpose, with the wording version they answered. Never edited or deleted:
/// a new answer supersedes the previous one (which keeps its own history), and a granted consent can be revoked with a
/// reason. Nothing is recorded for a student until the school records it (no historical consent is assumed).
/// </summary>
public class GuardianConsent : IAuditable
{
    public const int WordingVersionMaxLength = 50;
    public const int WordingTextMaxLength = 2000;
    public const int NoteMaxLength = 500;
    public const int FileNameMaxLength = 200;
    public const int ScopeMaxLength = 300;

    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int GuardianId { get; set; }
    public Guardian Guardian { get; set; } = null!;
    public ConsentPurpose Purpose { get; set; }
    public ConsentStatus Status { get; set; }

    /// <summary>The version of the consent wording the guardian answered (the school's own reference).</summary>
    public string WordingVersion { get; set; } = "";

    /// <summary>The wording itself, when the school records it.</summary>
    public string? WordingText { get; set; }

    /// <summary>The day the guardian signed or gave the answer (not when it was typed in).</summary>
    public DateOnly? AnsweredOn { get; set; }

    public ConsentMethod? Method { get; set; }
    public string? Notes { get; set; }

    // Optional copy of the signed form (kept in the student document store, as legal evidence is).
    public string? FileName { get; set; }
    public string? Extension { get; set; }
    public long? SizeBytes { get; set; }
    public string? StoredName { get; set; }
    public string? Sha256 { get; set; }

    public string? RecordedBy { get; set; }
    public int? RecordedByStaffId { get; set; }

    public DateOnly? RevokedOn { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevocationReason { get; set; }

    /// <summary>Set when a later answer for the same student and purpose replaced this one.</summary>
    public DateTime? SupersededAt { get; set; }
    public int? SupersededById { get; set; }

    /// <summary>First day the consent applies; empty = no start limit (every consent recorded before this column existed).</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Last day the consent applies; empty = no end limit.</summary>
    public DateOnly? ValidUntil { get; set; }

    /// <summary>
    /// The uses the guardian agreed to, as canonical scope codes (<see cref="Services.HealthClinic.ConsentScopes"/>): distinct,
    /// ordinal-sorted, joined by ";". Null = no scoped use at all. Only Health data processing (purpose 6) carries codes.
    /// </summary>
    public string? Scope { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public bool HasCopy => StoredName is not null;
}

/// <summary>How a register number was given. Numbers are stored.</summary>
public enum RegisterEntrySource : byte
{
    /// <summary>Given when the student was enrolled from Admissions.</summary>
    NewEnrollment = 1,

    /// <summary>Given later by an authorised person to a student who had no number (the next number, never an older one).</summary>
    ExistingStudent = 2,
}

/// <summary>
/// A student's line in the general enrolment register (سجل القيد العام, art. 27 of decree 420/2014): a permanent sequential
/// number, given once from a concurrency-safe counter, never reused or renumbered, and kept after the student leaves. The
/// dates and year are what the school knows; a missing one shows "Not recorded".
/// </summary>
public class EnrollmentRegisterEntry : IAuditable
{
    public const int GradeMaxLength = 10;
    public const int ClassMaxLength = 50;
    public const int ReasonMaxLength = 300;
    public const int NotesMaxLength = 500;

    public int Id { get; set; }
    public int RegisterNumber { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public RegisterEntrySource Source { get; set; }

    /// <summary>The day the student joined the school, when known (from the registration details at the time the number was given).</summary>
    public DateOnly? EnrolledOn { get; set; }

    /// <summary>The academic year the student joined in, when known.</summary>
    public int? AcademicYearId { get; set; }
    public AcademicYear? AcademicYear { get; set; }

    /// <summary>The grade and class when the number was given (the current class is read from the student).</summary>
    public string? GradeAtEntry { get; set; }
    public string? ClassAtEntry { get; set; }

    /// <summary>Filled when the student leaves through a completed withdrawal.</summary>
    public DateOnly? LeftOn { get; set; }
    public string? LeavingReason { get; set; }
    public int? WithdrawalId { get; set; }
    public StudentWithdrawal? Withdrawal { get; set; }

    public string? Notes { get; set; }
    public DateTime AssignedAt { get; set; }
    public string? AssignedBy { get; set; }
    public int? AssignedByStaffId { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
