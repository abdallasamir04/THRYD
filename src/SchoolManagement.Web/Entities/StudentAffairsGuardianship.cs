namespace SchoolManagement.Web.Entities;

// Student Affairs: legal evidence, duplicate guardian review and document follow-up (migration StudentAffairsGuardianship).
// Adapted from the Student Affairs Lab (Phase 1); every table is new, and the columns added to existing tables are nullable
// or have a default, so rows written before the migration stay valid.

/// <summary>What a piece of legal evidence is about. Numbers are stored.</summary>
public enum LegalEvidenceKind : byte
{
    Custody = 1,
    LegalGuardianship = 2,
    EducationalGuardianship = 3,
    CourtOrder = 4,
    Other = 5,
}

/// <summary>
/// Review state of a piece of legal evidence. Numbers are stored. "Reviewed" means an authorised reviewer compared the copy
/// and its details with the original; it is not a finding that the document is legally sufficient (no such rule is encoded).
/// "Expired" is not stored: it is shown when <see cref="GuardianLegalEvidence.ExpiresOn"/> has passed.
/// </summary>
public enum LegalEvidenceStatus : byte
{
    /// <summary>Recorded (with or without a copy); not yet sent for review.</summary>
    Uploaded = 1,
    PendingReview = 2,
    Reviewed = 3,
    Rejected = 4,
    Withdrawn = 5,
}

/// <summary>
/// A legal document about one guardian (custodian, legal or educational guardian, or the person a court order concerns) that
/// covers one or more of that guardian's students. The copy is kept in the student document store (outside wwwroot, named by
/// a GUID, SHA-256 recorded), as student documents are.
/// </summary>
public class GuardianLegalEvidence : IAuditable
{
    public const int TextMaxLength = 200;
    public const int ReferenceMaxLength = 80;
    public const int NoteMaxLength = 500;
    public const int FileNameMaxLength = 200;

    public int Id { get; set; }
    public int GuardianId { get; set; }
    public Guardian Guardian { get; set; } = null!;
    public LegalEvidenceKind Kind { get; set; }

    /// <summary>What the document is (required for Other).</summary>
    public string? Description { get; set; }

    public string? IssuingAuthority { get; set; }
    public string? CourtName { get; set; }
    public string? CaseNumber { get; set; }
    public DateOnly? IssuedOn { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public LegalEvidenceStatus Status { get; set; } = LegalEvidenceStatus.Uploaded;

    // The copy (all null = no copy received yet).
    public string? FileName { get; set; }
    public string? Extension { get; set; }
    public long? SizeBytes { get; set; }
    public string? StoredName { get; set; }
    public string? Sha256 { get; set; }
    public DateTime? UploadedAt { get; set; }
    public string? UploadedBy { get; set; }

    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<GuardianLegalEvidenceStudent> Students { get; set; } = new List<GuardianLegalEvidenceStudent>();

    public bool HasCopy => StoredName is not null;
    public bool IsOpen => Status is LegalEvidenceStatus.Uploaded or LegalEvidenceStatus.PendingReview or LegalEvidenceStatus.Reviewed;
    public bool IsExpired(DateOnly today) => ExpiresOn is { } e && e < today;
}

/// <summary>A student covered by a piece of legal evidence.</summary>
public class GuardianLegalEvidenceStudent
{
    public int EvidenceId { get; set; }
    public GuardianLegalEvidence Evidence { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
}

/// <summary>Numbers are stored.</summary>
public enum DuplicateProposalStatus : byte
{
    Pending = 1,
    Rejected = 2,
    Merged = 3,

    /// <summary>One of the two records changed (merged elsewhere or archived) before review.</summary>
    Obsolete = 4,
}

/// <summary>
/// Two guardian records that may be the same person, found by the matching rules. Never merged automatically: a reviewer
/// rejects the proposal or, with the merge permission, approves a merge. <see cref="GuardianAId"/> is always the lower id.
/// </summary>
public class GuardianDuplicateProposal
{
    public const int ReasonsMaxLength = 300;
    public const int NoteMaxLength = 500;

    public int Id { get; set; }
    public int GuardianAId { get; set; }
    public Guardian GuardianA { get; set; } = null!;
    public int GuardianBId { get; set; }
    public Guardian GuardianB { get; set; } = null!;

    /// <summary>Matching rule codes, separated by ";" (see GuardianMatching).</summary>
    public string Reasons { get; set; } = "";
    public int Score { get; set; }
    public DuplicateProposalStatus Status { get; set; } = DuplicateProposalStatus.Pending;
    public DateTime DetectedAt { get; set; }
    public string? DetectedBy { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }

    /// <summary>The record kept after an approved merge.</summary>
    public int? SurvivorGuardianId { get; set; }

    /// <summary>JSON: everything the merge moved (link, evidence, request ids) and the field choices.</summary>
    public string? MergeSummaryJson { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Why a document is not on file yet. Numbers are stored.</summary>
public enum DocumentMissingState : byte
{
    /// <summary>The family has not provided it (no request recorded).</summary>
    NotProvided = 1,

    /// <summary>Requested from the family; waiting for it.</summary>
    Pending = 2,
}

/// <summary>Follow-up of a missing document. Numbers are stored.</summary>
public enum DocumentFollowUpStatus : byte
{
    Open = 1,
    Contacted = 2,
    Promised = 3,
    Closed = 4,
}

/// <summary>
/// The office's follow-up of one document type for one student while no acceptable copy is on file: why it is missing, who
/// follows it up and when. One row per student and type; the document itself stays in <see cref="StudentDocument"/>.
/// </summary>
public class StudentDocumentFollowUp : IAuditable
{
    public const int ReasonMaxLength = 300;
    public const int NotesMaxLength = 500;

    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int TypeId { get; set; }
    public StudentDocumentType Type { get; set; } = null!;
    public DocumentMissingState State { get; set; } = DocumentMissingState.NotProvided;
    public string? MissingReason { get; set; }
    public string? ResponsibleDepartment { get; set; }
    public int? ResponsibleStaffId { get; set; }
    public StaffMember? ResponsibleStaff { get; set; }
    public DocumentFollowUpStatus FollowUpStatus { get; set; } = DocumentFollowUpStatus.Open;
    public DateOnly? DueOn { get; set; }
    public DateOnly? LastContactOn { get; set; }
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
