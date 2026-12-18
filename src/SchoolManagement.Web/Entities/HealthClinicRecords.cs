namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 1b: health profiles, conditions, their history and clinic files (blueprint §4.2, §4.3, §4.9).
// Every enum value is stored with an explicit number: never reuse one. Nothing here is ever hard-deleted.

public enum BloodGroup : byte
{
    A = 1,
    B = 2,
    AB = 3,
    O = 4,
    Unknown = 9,
}

public enum RhFactor : byte
{
    Positive = 1,
    Negative = 2,
    Unknown = 9,
}

public enum HealthInsuranceType : byte
{
    None = 1,
    StudentHealthInsurance = 2,
    UniversalHealthInsurance = 3,
    Private = 4,
    Unknown = 9,
}

public enum HealthConditionCategory : byte
{
    Allergy = 1,
    Chronic = 2,
    Disability = 3,
    History = 4,
    Other = 99,
}

public enum AllergenType : byte
{
    Food = 1,
    Drug = 2,
    Insect = 3,
    Latex = 4,
    Environmental = 5,
    Other = 99,
}

public enum ConditionSeverity : byte
{
    Low = 1,
    Moderate = 2,
    High = 3,
    Critical = 4,
}

/// <summary>Where the clinic learned of the condition.</summary>
public enum ConditionSource : byte
{
    Guardian = 1,
    DoctorLetter = 2,
    SchoolDoctor = 3,
    Other = 99,
}

/// <summary>
/// A student's health profile (blueprint §4.2). Created only when the clinic first records data for the student; until then
/// every page shows "Not recorded". The primary key is the student's id. The clinical notes are shown only with a valid consent
/// and are never queried or indexed. Field history is in <see cref="HealthRecordChange"/> (before / after values).
/// </summary>
public class StudentHealthProfile : IAuditable
{
    public const int DoctorNameMaxLength = 100;
    public const int PhoneMaxLength = 30;
    public const int ProviderMaxLength = 100;
    public const int InsuranceNumberMaxLength = 60;
    public const int DietaryMaxLength = 300;
    public const int NoteMaxLength = 1000;
    public const int ActorMaxLength = 150;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public BloodGroup? BloodGroup { get; set; }
    public RhFactor? Rh { get; set; }
    public string? FamilyDoctorName { get; set; }
    public string? FamilyDoctorPhone { get; set; }
    public HealthInsuranceType? InsuranceType { get; set; }
    public string? InsuranceProvider { get; set; }
    public string? InsuranceNumber { get; set; }
    public string? DietaryNotes { get; set; }

    /// <summary>🔒 Regular medicines (clinic only; needs a ClinicRecords consent to save or show).</summary>
    public string? RegularMedicationsNote { get; set; }

    /// <summary>🔒 Past illnesses, operations, family history (clinic only; needs a ClinicRecords consent).</summary>
    public string? HistoryNote { get; set; }

    public DateTime? LastReviewedAt { get; set; }
    public int? LastReviewedByStaffId { get; set; }
    public string? LastReviewedBy { get; set; }

    /// <summary>Retention: a profile is archived, never deleted.</summary>
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedBy { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// A health condition (blueprint §4.3). The clinical part (Name, Reaction 🔒, ClinicalDetail 🔒) is clinic-only. The staff
/// part is <see cref="StaffNotice"/> and <see cref="StaffAction"/>: plain words, no diagnosis, shown to staff in reach only
/// while sharing is approved and a valid health-data consent covering staff safety notices exists (checked at every read).
/// Ended, never deleted.
/// </summary>
public class HealthCondition : IAuditable
{
    public const int NameMaxLength = 100;
    public const int AllergyClassMaxLength = 50;
    public const int ReactionMaxLength = 300;
    public const int EpinephrineLocationMaxLength = 100;
    public const int ClinicalDetailMaxLength = 2000;
    public const int StaffNoticeMaxLength = 120;
    public const int StaffActionMaxLength = 200;
    public const int EndedReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public HealthConditionCategory Category { get; set; }

    /// <summary>The condition's name (S3: never shown to staff).</summary>
    public string Name { get; set; } = "";
    public AllergenType? AllergenType { get; set; }
    public string? AllergyClass { get; set; }

    /// <summary>🔒</summary>
    public string? Reaction { get; set; }
    public ConditionSeverity Severity { get; set; }
    public bool RequiresEpinephrine { get; set; }
    public string? EpinephrineLocation { get; set; }

    /// <summary>🔒 Clinic only.</summary>
    public string? ClinicalDetail { get; set; }

    /// <summary>What staff see: plain words, no diagnosis ("Severe allergy: see clinic").</summary>
    public string? StaffNotice { get; set; }

    /// <summary>What staff should do ("If breathing is difficult: call the clinic").</summary>
    public string? StaffAction { get; set; }

    /// <summary>The clinic proposes sharing the notice with staff; it is shown only once approved (and only with consent).</summary>
    public bool ShareWithStaff { get; set; }
    public int? ShareApprovedByStaffId { get; set; }
    public string? ShareApprovedBy { get; set; }
    public DateTime? ShareApprovedAt { get; set; }

    public bool Active { get; set; } = true;
    public DateOnly? DiagnosedOn { get; set; }
    public ConditionSource Source { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? EndedReason { get; set; }
    public string? EndedBy { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>What happened to a health record field. Numbers are stored.</summary>
public enum HealthRecordChangeKind : byte
{
    Created = 1,
    Changed = 2,
    Ended = 3,
    ShareApproved = 4,
    ShareWithdrawn = 5,
}

/// <summary>
/// The field history of health profiles and conditions: one row per changed field, never edited or deleted. Before and after
/// values are kept here; the activity timeline only says that fields changed, never their values.
/// </summary>
public class HealthRecordChange
{
    public const int RecordTypeMaxLength = 30;
    public const int FieldMaxLength = 50;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public Guid RecordKey { get; set; } = Guid.NewGuid();
    public int StudentId { get; set; }

    /// <summary>"HealthProfile" or "HealthCondition".</summary>
    public string RecordType { get; set; } = "";
    public int RecordId { get; set; }
    public string Field { get; set; } = "";
    public HealthRecordChangeKind Kind { get; set; }

    /// <summary>🔒</summary>
    public string? BeforeValue { get; set; }

    /// <summary>🔒</summary>
    public string? AfterValue { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public int? ChangedByStaffId { get; set; }
}

/// <summary>What a clinic file belongs to. Numbers are stored.</summary>
public enum ClinicFileOwnerType : byte
{
    Prescription = 1,
    HealthConsent = 2,
    Certificate = 3,
    InjuryPhoto = 4,
    CarePlan = 5,
    HealthDocument = 6,
    Other = 99,
}

/// <summary>
/// A file in protected clinic storage (blueprint §4.9, D9, O12): on disk outside wwwroot under a random stored
/// name; opened only through the clinic with its permission and an access-log row. It belongs to exactly one of a student
/// (<see cref="StudentId"/>) or an admission application (<see cref="ApplicationId"/>); at enrolment it moves to the new
/// student inside the enrolment transaction (the transfer fields record who and when), and nothing on disk changes.
/// <see cref="StudentDocumentId"/> links a health document to its Student Affairs checklist row (which holds no file).
/// </summary>
public class ClinicFile : IAuditable
{
    public const int FileNameMaxLength = 200;
    public const int NoteMaxLength = 500;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public ClinicFileOwnerType OwnerType { get; set; }

    /// <summary>The owning clinic record (a consent id for a consent copy); null for a health document.</summary>
    public int? OwnerId { get; set; }

    public int? StudentId { get; set; }
    public Student? Student { get; set; }
    public int? ApplicationId { get; set; }
    public AdmissionApplication? Application { get; set; }

    /// <summary>For a health document: its type (classified as a health type when uploaded).</summary>
    public int? DocumentTypeId { get; set; }
    public StudentDocumentType? DocumentType { get; set; }

    /// <summary>For a health document: the Student Affairs checklist row it belongs to.</summary>
    public int? StudentDocumentId { get; set; }
    public StudentDocument? StudentDocument { get; set; }

    public string FileName { get; set; } = "";
    public string Extension { get; set; } = "";
    public long SizeBytes { get; set; }
    public string StoredName { get; set; } = "";

    /// <summary>SHA-256 of the file (hex), checked on every opening.</summary>
    public string Sha256 { get; set; } = "";

    /// <summary>
    /// Kept from the former storage format so the schema is unchanged (the column has a check constraint KeyVersion &gt;= 1, so
    /// every file is saved with <see cref="UnencryptedKeyVersion"/>). Not read: files are stored as uploaded.
    /// </summary>
    public int KeyVersion { get; set; }

    public const int UnencryptedKeyVersion = 1;
    public string? Note { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }
    public int? UploadedByStaffId { get; set; }

    public int? TransferredFromApplicationId { get; set; }
    public DateTime? TransferredAt { get; set; }
    public string? TransferredBy { get; set; }

    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemovedReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
