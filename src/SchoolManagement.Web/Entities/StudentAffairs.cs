namespace SchoolManagement.Web.Entities;

// Student Affairs (registrar's office). Every enum number is stored: add new values, never reuse one. Business records are
// never deleted: they are cancelled, ended, voided or removed with a reason, and every change is written to ModuleActivities.

/// <summary>Numbers are stored.</summary>
public enum Gender : byte
{
    Male = 1,
    Female = 2,
}

/// <summary>
/// The student's official registration details, kept apart from <see cref="Student"/> so restricted personal data stays out
/// of every roster query and out of the Student Portal. Every field is optional and shows "Not recorded" until entered:
/// nothing is derived or invented.
/// </summary>
public class StudentRegistration : IAuditable
{
    public const int NameArMaxLength = 150;
    public const int NationalIdMaxLength = 20;
    public const int PassportMaxLength = 30;
    public const int NationalityMaxLength = 60;
    public const int PlaceMaxLength = 100;
    public const int SchoolMaxLength = 150;
    public const int NotesMaxLength = 500;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string? FullNameAr { get; set; }

    /// <summary>Restricted: shown only with the Restricted details permission, and every view is logged.</summary>
    public string? NationalId { get; set; }

    /// <summary>Restricted, like <see cref="NationalId"/>.</summary>
    public string? PassportNumber { get; set; }

    public string? Nationality { get; set; }
    public Gender? Gender { get; set; }
    public string? PlaceOfBirth { get; set; }
    public string? PreviousSchool { get; set; }

    /// <summary>The day the student joined the school (not the application date, which is on the student).</summary>
    public DateOnly? AdmissionDate { get; set; }

    public string? Notes { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Numbers are stored.</summary>
public enum GuardianRelationship : byte
{
    Father = 1,
    Mother = 2,
    LegalGuardian = 3,
    Grandparent = 4,
    Sibling = 5,
    UncleAunt = 6,
    Other = 7,
}

/// <summary>
/// A parent or guardian: one record per real person, linked to any number of students. Created only with a known name
/// (never from a bare phone number). Matching by phone is suggested, never merged automatically. Archived, never deleted.
/// </summary>
public class Guardian : IAuditable
{
    public const int NameMaxLength = 150;
    public const int PhoneMaxLength = 30;
    public const int EmailMaxLength = 150;
    public const int NationalIdMaxLength = 20;
    public const int OccupationMaxLength = 100;
    public const int AddressMaxLength = 300;
    public const int NotesMaxLength = 500;
    public const int PassportMaxLength = 20;

    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? FullNameAr { get; set; }
    public string Phone { get; set; } = "";

    /// <summary>Digits only (matching key for sibling and duplicate suggestions).</summary>
    public string NormalizedPhone { get; set; } = "";

    public string? Phone2 { get; set; }
    public string? Email { get; set; }

    /// <summary>Restricted.</summary>
    public string? NationalId { get; set; }

    /// <summary>Restricted. A guardian without an Egyptian national number (optional; "Not recorded" when empty).</summary>
    public string? PassportNumber { get; set; }

    public string? Occupation { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public DateTime? ArchivedAt { get; set; }

    /// <summary>
    /// Set when a reviewer merged this record into another (duplicate review). The record is archived, never deleted, and
    /// points at the record that absorbed it, so every older reference can still be traced.
    /// </summary>
    public int? MergedIntoGuardianId { get; set; }
    public Guardian? MergedIntoGuardian { get; set; }
    public DateTime? MergedAt { get; set; }
    public string? MergedBy { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency: an edit or merge based on an outdated copy is refused.</summary>
    public byte[] RowVersion { get; set; } = [];

    public ICollection<StudentGuardian> Students { get; set; } = new List<StudentGuardian>();
}

/// <summary>
/// A guardian's link to a student, with what they may do: primary contact, legal custody, pick up, emergency contact. A
/// pickup restriction (e.g. a custody order) blocks release to that person. Ending a link keeps the row.
/// Family relationship, legal guardianship (الولاية), educational guardianship (الولاية التعليمية), custody (الحضانة) and
/// pickup rights are separate facts: none is inferred from another, and the documents behind them are
/// <see cref="GuardianLegalEvidence"/> records.
/// </summary>
public class StudentGuardian : IAuditable
{
    public const int RelationshipOtherMaxLength = 50;
    public const int RestrictionMaxLength = 300;
    public const int EndedReasonMaxLength = 300;

    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int GuardianId { get; set; }
    public Guardian Guardian { get; set; } = null!;
    public GuardianRelationship Relationship { get; set; }
    public string? RelationshipOther { get; set; }
    public bool IsPrimary { get; set; }
    public bool HasLegalCustody { get; set; }
    public bool CanPickUp { get; set; }
    public bool PickupRestricted { get; set; }
    public string? PickupRestrictionNote { get; set; }
    public bool IsEmergencyContact { get; set; }
    public int? EmergencyOrder { get; set; }
    public bool LivesWithStudent { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? EndedBy { get; set; }

    /// <summary>Why the link was ended (required when ending it from now on; older ended links have none).</summary>
    public string? EndedReason { get; set; }

    /// <summary>Holds legal guardianship (الولاية) for this student. Null = not recorded: never inferred from the relationship.</summary>
    public bool? IsLegalGuardian { get; set; }

    /// <summary>Holds educational guardianship for this student (the person who decides on schooling). Recorded, not inferred.</summary>
    public bool HasEducationalGuardianship { get; set; }

    /// <summary>When the school should look at the educational guardianship again (for example a decision with a term). Optional.</summary>
    public DateOnly? EducationalGuardianshipReviewOn { get; set; }

    /// <summary>Last day a pickup restriction applies (null = until it is lifted).</summary>
    public DateOnly? PickupRestrictionValidUntil { get; set; }

    /// <summary>
    /// What supports <see cref="HasEducationalGuardianship"/>: a legal evidence record or a recorded school decision. Null on
    /// links recorded before this field existed (shown as "basis not recorded", which does not authorise a withdrawal).
    /// </summary>
    public EducationalGuardianshipBasis? EducationalGuardianshipBasis { get; set; }

    /// <summary>The legal evidence behind the educational guardianship (basis Evidence).</summary>
    public int? EducationalGuardianshipEvidenceId { get; set; }
    public GuardianLegalEvidence? EducationalGuardianshipEvidence { get; set; }

    /// <summary>Who recorded the basis, when, and the note of a school decision.</summary>
    public string? EducationalGuardianshipDecidedBy { get; set; }
    public DateTime? EducationalGuardianshipDecidedAt { get; set; }
    public string? EducationalGuardianshipNote { get; set; }

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency for rights edits and ending the link.</summary>
    public byte[] RowVersion { get; set; } = [];
}

// ---------------------------------------------------------------- admissions

/// <summary>An admission window for an academic year (configured by the school).</summary>
public class AdmissionPeriod : IAuditable
{
    public const int NameMaxLength = 100;
    public const int NotesMaxLength = 500;

    public int Id { get; set; }
    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;
    public string Name { get; set; } = "";
    public DateOnly OpensOn { get; set; }
    public DateOnly ClosesOn { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Admission lifecycle. Numbers are stored.</summary>
public enum AdmissionStatus : byte
{
    Inquiry = 1,
    Applied = 2,
    DocumentsPending = 3,
    UnderReview = 4,
    Assessment = 5,
    Approved = 6,
    Offered = 7,
    Enrolled = 8,
    Waitlisted = 9,
    Rejected = 10,

    /// <summary>The family withdrew the application.</summary>
    Withdrawn = 11,

    /// <summary>The family declined the offer.</summary>
    Declined = 12,
}

/// <summary>Numbers are stored.</summary>
public enum AdmissionSource : byte
{
    WalkIn = 1,
    Phone = 2,
    Website = 3,
    Referral = 4,
    Sibling = 5,
    SocialMedia = 6,
    Other = 7,
}

/// <summary>
/// One child's admission, from the first inquiry to enrolment. Enrolment creates the student through the existing student
/// service (never a student number) and links or creates the named guardians. Never deleted: closed as Rejected, Withdrawn or
/// Declined.
/// </summary>
public class AdmissionApplication : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int GradeMaxLength = 10;
    public const int NameMaxLength = 150;
    public const int ShortMaxLength = 100;
    public const int NoteMaxLength = 2000;

    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;
    public int? AdmissionPeriodId { get; set; }
    public AdmissionPeriod? AdmissionPeriod { get; set; }

    /// <summary>Requested grade code as the Classes pages read it ("PREK", "KG1", "G7").</summary>
    public string TargetGrade { get; set; } = "";

    public AdmissionStatus Status { get; set; } = AdmissionStatus.Inquiry;
    public AdmissionSource Source { get; set; } = AdmissionSource.WalkIn;

    public string ApplicantName { get; set; } = "";
    public string? ApplicantNameAr { get; set; }
    public DateOnly? BirthDate { get; set; }
    public Gender? Gender { get; set; }
    public string? Nationality { get; set; }

    /// <summary>Restricted.</summary>
    public string? NationalId { get; set; }

    public string? PreviousSchool { get; set; }
    public string? PreviousGrade { get; set; }

    public string Guardian1Name { get; set; } = "";
    public GuardianRelationship Guardian1Relationship { get; set; }
    public string Guardian1Phone { get; set; } = "";
    public string Guardian1NormalizedPhone { get; set; } = "";
    public string? Guardian1Email { get; set; }
    public string? Guardian2Name { get; set; }
    public GuardianRelationship? Guardian2Relationship { get; set; }
    public string? Guardian2Phone { get; set; }
    public string? Guardian2Email { get; set; }

    public DateOnly InquiryDate { get; set; }
    public DateOnly? AppliedOn { get; set; }

    public DateTime? AssessmentAt { get; set; }
    public int? AssessorStaffId { get; set; }
    public StaffMember? Assessor { get; set; }
    public string? AssessmentResult { get; set; }
    public string? AssessmentNotes { get; set; }

    public DateTime? DecisionAt { get; set; }
    public string? DecidedBy { get; set; }
    public string? DecisionNote { get; set; }
    public int? WaitlistRank { get; set; }
    public DateOnly? OfferExpiresOn { get; set; }

    public int? PlacedClassId { get; set; }
    public SchoolClass? PlacedClass { get; set; }

    /// <summary>The student created at enrolment.</summary>
    public int? StudentId { get; set; }
    public Student? Student { get; set; }
    public DateTime? EnrolledAt { get; set; }

    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// An authorised decision to proceed although the age check did not pass (outside the grade's range, or the date of
    /// birth is missing). The reason is required; what was overridden is kept as text, so a later rule change does not
    /// rewrite history.
    /// </summary>
    public DateTime? AgeOverrideAt { get; set; }
    public string? AgeOverrideBy { get; set; }
    public int? AgeOverrideByStaffId { get; set; }
    public string? AgeOverrideReason { get; set; }
    public string? AgeOverrideOutcome { get; set; }
}

// ---------------------------------------------------------------- documents

/// <summary>A kind of student document (birth certificate, passport…). Configured by the school; deactivated, never deleted.</summary>
public class StudentDocumentType : IAuditable
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 300;
    public const int DepartmentMaxLength = 100;
    public const int ApplicabilityNoteMaxLength = 300;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    /// <summary>Counted as missing on an enrolled student's file until submitted (the school decides).</summary>
    public bool IsRequired { get; set; }

    /// <summary>Asked for during admission.</summary>
    public bool RequiredForAdmission { get; set; }

    /// <summary>
    /// Counted as a recommended item of the student's file when not required (completeness shows it apart from mandatory
    /// items). A type that is neither required nor recommended is optional.
    /// </summary>
    public bool IsRecommended { get; set; }

    /// <summary>The department that collects or follows up this document (free text; optional).</summary>
    public string? ResponsibleDepartment { get; set; }

    public bool TracksExpiry { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>When the type applies to a student (Always for every type created before this field existed).</summary>
    public DocumentApplicability Applicability { get; set; } = DocumentApplicability.Always;

    /// <summary>The condition in the school's words (shown on the checklist to explain why it is or is not asked for).</summary>
    public string? ApplicabilityNote { get; set; }

    /// <summary>The checklist asks whether the copy is computer-issued (شهادة ميلاد مميكنة).</summary>
    public bool RecordsComputerIssued { get; set; }

    /// <summary>
    /// Health &amp; Clinic classification (blueprint O11): true = a health document type, false = not a health document type,
    /// null = not assessed yet. This flag alone decides; ids and names never do. A health or not-assessed type's file content
    /// is protected: Student Affairs never opens it (the clinic does, with its own permission and logging) and new uploads of
    /// a not-assessed type are refused. Changed only by the clinic's setup permission, with a reason (never by Student Affairs
    /// type editing). It grants no access by itself.
    /// </summary>
    public bool? IsHealthDocument { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Numbers are stored.</summary>
public enum StudentDocumentStatus : byte
{
    Submitted = 1,
    Verified = 2,
    Rejected = 3,

    /// <summary>Does not apply to this student (with a reason).</summary>
    Waived = 4,
}

/// <summary>
/// A document on a student's file, or on an application before enrolment (exactly one of the two). The file is optional:
/// a paper copy can be recorded as submitted. Removing keeps the row (with who, when and why).
/// </summary>
public class StudentDocument : IAuditable
{
    public const int NumberMaxLength = 60;
    public const int NoteMaxLength = 500;
    public const int FileNameMaxLength = 200;

    public int Id { get; set; }
    public int? StudentId { get; set; }
    public Student? Student { get; set; }
    public int? ApplicationId { get; set; }
    public AdmissionApplication? Application { get; set; }
    public int TypeId { get; set; }
    public StudentDocumentType Type { get; set; } = null!;
    public StudentDocumentStatus Status { get; set; } = StudentDocumentStatus.Submitted;

    /// <summary>Staff saw the original (اطلع على الأصل).</summary>
    public bool OriginalSeen { get; set; }

    /// <summary>For a type that records it: the copy is computer-issued (مميكنة). Null = not recorded.</summary>
    public bool? IsComputerIssued { get; set; }

    public string? DocumentNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Note { get; set; }
    public string? StatusNote { get; set; }
    public DateTime? StatusAt { get; set; }
    public string? StatusBy { get; set; }

    public string? FileName { get; set; }
    public string? Extension { get; set; }
    public long? SizeBytes { get; set; }
    public string? StoredName { get; set; }
    public string? Sha256 { get; set; }
    public DateTime? UploadedAt { get; set; }
    public string? UploadedBy { get; set; }

    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemovedReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ---------------------------------------------------------------- withdrawals

/// <summary>A department that signs off a withdrawal (Finance, Books, Clinic…). Configured by the school.</summary>
public class ClearanceDepartment : IAuditable
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 300;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    /// <summary>A pending or blocked sign-off stops approval (an approver can still override it with a reason).</summary>
    public bool BlocksApproval { get; set; } = true;

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Numbers are stored.</summary>
public enum WithdrawalType : byte
{
    TransferToSchool = 1,
    Withdrawal = 2,
    Relocation = 3,
    Other = 4,
}

/// <summary>Numbers are stored.</summary>
public enum WithdrawalStatus : byte
{
    Requested = 1,
    InClearance = 2,
    Approved = 3,
    Completed = 4,
    Rejected = 5,
    Cancelled = 6,
}

/// <summary>
/// A student leaving the school: request → clearance → approval → completion. Completing changes the student's status
/// through the existing status service (dated history; the student's account is disabled as before).
/// </summary>
public class StudentWithdrawal : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int ReasonMaxLength = 1000;
    public const int SchoolMaxLength = 150;
    public const int NameMaxLength = 150;
    public const int NoteMaxLength = 1000;

    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public WithdrawalType Type { get; set; }
    public string Reason { get; set; } = "";
    public string? DestinationSchool { get; set; }
    public int? RequestedByGuardianId { get; set; }
    public Guardian? RequestedByGuardian { get; set; }
    public string? RequestedByName { get; set; }
    public DateOnly RequestedOn { get; set; }

    /// <summary>The first school day the student no longer attends (the status change's effective date).</summary>
    public DateOnly EffectiveDate { get; set; }

    public WithdrawalStatus Status { get; set; } = WithdrawalStatus.Requested;
    public DateTime? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CompletedBy { get; set; }
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// The requester's educational authority when the request was recorded (<see cref="Services.StudentAffairs.EducationalAuthorityState"/>
    /// as a number). Null on requests recorded before the check existed.
    /// </summary>
    public byte? RequesterAuthority { get; set; }

    /// <summary>An authorised decision to proceed although the requester's educational authority is not established (reason required).</summary>
    public string? AuthorityOverrideReason { get; set; }
    public string? AuthorityOverrideBy { get; set; }
    public DateTime? AuthorityOverrideAt { get; set; }

    public ICollection<WithdrawalClearance> Clearances { get; set; } = new List<WithdrawalClearance>();
}

/// <summary>Numbers are stored.</summary>
public enum ClearanceStatus : byte
{
    Pending = 1,
    Cleared = 2,
    Blocked = 3,

    /// <summary>Overridden by an approver, with a reason.</summary>
    Overridden = 4,
}

/// <summary>One department's sign-off on a withdrawal. The department name is kept as it was at the time.</summary>
public class WithdrawalClearance
{
    public const int NoteMaxLength = 500;

    public int Id { get; set; }
    public int WithdrawalId { get; set; }
    public StudentWithdrawal Withdrawal { get; set; } = null!;
    public int DepartmentId { get; set; }
    public ClearanceDepartment Department { get; set; } = null!;
    public string DepartmentName { get; set; } = "";
    public bool BlocksApproval { get; set; }
    public ClearanceStatus Status { get; set; } = ClearanceStatus.Pending;
    public string? Note { get; set; }
    public string? DecidedBy { get; set; }
    public int? DecidedByStaffId { get; set; }
    public DateTime? DecidedAt { get; set; }
}

// ---------------------------------------------------------------- pickup and early dismissal

/// <summary>Numbers are stored.</summary>
public enum DismissalKind : byte
{
    /// <summary>The student leaves before the end of the school day.</summary>
    EarlyDismissal = 1,

    /// <summary>A named person who is not a registered pickup guardian may collect the student on the given dates.</summary>
    TemporaryPickup = 2,
}

/// <summary>Numbers are stored.</summary>
public enum DismissalStatus : byte
{
    Requested = 1,
    Approved = 2,
    Rejected = 3,

    /// <summary>The student was actually handed over (who, when, identity checked).</summary>
    Released = 4,

    Cancelled = 5,
}

/// <summary>Numbers are stored.</summary>
public enum RequestChannel : byte
{
    Phone = 1,
    InPerson = 2,
    WrittenNote = 3,
    Clinic = 4,
    Other = 5,
}

/// <summary>
/// An early dismissal or temporary pickup authorisation. Approval alone changes nothing: only a recorded release (the person
/// the student was handed to, their relation and the identity check) completes it. Attendance is never changed by it.
/// </summary>
public class DismissalRequest : IAuditable
{
    public const int NumberMaxLength = 20;
    public const int ReasonMaxLength = 500;
    public const int NameMaxLength = 150;
    public const int RelationMaxLength = 60;
    public const int PhoneMaxLength = 30;
    public const int IdNumberMaxLength = 30;
    public const int NoteMaxLength = 300;

    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    /// <summary>The student's class when the request was made.</summary>
    public int SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;

    public DismissalKind Kind { get; set; }
    public DateOnly Date { get; set; }

    /// <summary>Last date of a temporary pickup authorisation (null = the one day).</summary>
    public DateOnly? ValidUntil { get; set; }

    public TimeOnly? RequestedTime { get; set; }
    public string Reason { get; set; } = "";
    public RequestChannel Channel { get; set; }
    public int? RequestedByGuardianId { get; set; }
    public Guardian? RequestedByGuardian { get; set; }
    public string? RequestedByName { get; set; }

    public int? PickupGuardianId { get; set; }
    public Guardian? PickupGuardian { get; set; }
    public string? PickupName { get; set; }
    public string? PickupRelation { get; set; }
    public string? PickupPhone { get; set; }

    /// <summary>Restricted.</summary>
    public string? PickupIdNumber { get; set; }

    public DismissalStatus Status { get; set; } = DismissalStatus.Requested;
    public DateTime? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
    public int? DecidedByStaffId { get; set; }
    public string? DecisionNote { get; set; }

    public DateTime? ReleasedAt { get; set; }
    public string? ReleasedBy { get; set; }
    public int? ReleasedByStaffId { get; set; }
    public string? ReleasedToName { get; set; }
    public string? ReleasedToRelation { get; set; }
    public int? ReleasedToGuardianId { get; set; }
    public bool IdentityVerified { get; set; }
    public string? VerificationMethod { get; set; }

    /// <summary>Restricted.</summary>
    public string? ReleasedToIdNumber { get; set; }

    public string? ReleaseNote { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

// ---------------------------------------------------------------- certificates

/// <summary>Numbers are stored.</summary>
public enum CertificateType : byte
{
    Enrollment = 1,
}

/// <summary>
/// An official certificate issued for a student. The data printed (student, class, year, header and signatory) is kept as a
/// snapshot, so a reprint is identical. Voided with a reason, never deleted.
/// </summary>
public class IssuedCertificate
{
    public const int SerialMaxLength = 30;
    public const int TextMaxLength = 200;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public string SerialNumber { get; set; } = "";
    public CertificateType Type { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string? AddressedTo { get; set; }
    public string? Purpose { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public DateTime IssuedAt { get; set; }
    public string? IssuedBy { get; set; }
    public int? IssuedByStaffId { get; set; }
    public int ReprintCount { get; set; }
    public DateTime? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}
