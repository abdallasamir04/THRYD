namespace SchoolManagement.Web.Entities;

// ============================================================ HR (Phase 2: permissions, documents, requests)
//
// Everything here refers to the existing staff records (StaffMembers) and organizational structure (StaffPositions);
// nothing copies a person, a department or a role. Work plans and reports have no tables of their own: they read the
// existing timetable, duties, floor posts, tasks, workload and attendance.

/// <summary>
/// An HR permission: one operation in the HR area. The Super Admin holds every permission; anyone else only through an
/// <see cref="HrPermissionGrant"/>. Granting permissions is the Super Admin's alone and is not a permission itself, so no
/// grant can widen another.
/// </summary>
public enum HrPermission
{
    /// <summary>HR Overview (whole-school figures only).</summary>
    OverviewView = 1,

    DocumentsView = 10,
    /// <summary>Upload, replace and edit the details of staff documents.</summary>
    DocumentsManage = 11,
    /// <summary>Verify or reject an uploaded document.</summary>
    DocumentsVerify = 12,
    /// <summary>Remove a document from a staff member's current documents (kept in its history).</summary>
    DocumentsRemove = 13,
    /// <summary>Document categories: add, edit, mark required.</summary>
    DocumentTypesManage = 14,

    RequestsView = 20,
    /// <summary>Approve, reject or return requests.</summary>
    RequestsReview = 21,

    WorkPlansView = 30,

    ReportsView = 40,
    ReportsExport = 41,
}

/// <summary>Who a grant is for: a specific person, whoever currently holds an organizational position, or every holder of a role type.</summary>
public enum HrGranteeKind
{
    StaffMember = 1,
    Position = 2,
    RoleType = 3,
}

/// <summary>Whose records a grant covers.</summary>
public enum HrScope
{
    WholeSchool = 1,
    /// <summary>The departments the grantee currently heads, and their own department.</summary>
    Department = 2,
    /// <summary>Staff whose current organizational assignment reports to the grantee (Positions &amp; Assignments).</summary>
    DirectReports = 3,
}

/// <summary>
/// One permission given to a person, a position or a role type, with a scope. Revoking keeps the row (RevokedAt) as the
/// record of who had access when.
/// </summary>
public class HrPermissionGrant : IAuditable
{
    public int Id { get; set; }
    public HrPermission Permission { get; set; }
    public HrGranteeKind GranteeKind { get; set; }
    public int? StaffMemberId { get; set; }
    public StaffMember? StaffMember { get; set; }
    public int? StaffPositionId { get; set; }
    public StaffPosition? StaffPosition { get; set; }
    public LeadershipRoleType? RoleType { get; set; }
    public HrScope Scope { get; set; } = HrScope.WholeSchool;
    public string? GrantedBy { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Which staff a document category is for.</summary>
public enum StaffDocumentAudience
{
    AllStaff = 0,
    Academic = 1,
    Management = 2,
    Support = 3,
}

/// <summary>A category of employee document (Personal identification, Employment contract…). Never deleted: deactivated.</summary>
public class StaffDocumentType : IAuditable
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 300;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>Set by the school; no category is required until it says so.</summary>
    public bool IsRequired { get; set; }
    public StaffDocumentAudience Audience { get; set; }
    /// <summary>Documents of this category carry an expiry date (asked on upload, optional).</summary>
    public bool TracksExpiry { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum StaffDocumentStatus
{
    /// <summary>Uploaded, not yet checked by HR.</summary>
    Pending = 1,
    Verified = 2,
    /// <summary>Checked and not accepted (wrong, unreadable…): a new file is needed.</summary>
    Rejected = 3,
}

/// <summary>
/// One employee document file of a staff member. Replacing a document adds a new row and points the old one at it
/// (<see cref="ReplacedById"/>); removing sets <see cref="RemovedAt"/>. The current documents are the rows with neither.
/// Files are kept outside wwwroot under a generated name.
/// </summary>
public class StaffDocument : IAuditable
{
    public const int TitleMaxLength = 150;
    public const int NumberMaxLength = 60;
    public const int NotesMaxLength = 500;
    public const int FileNameMaxLength = 200;

    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
    public int StaffDocumentTypeId { get; set; }
    public StaffDocumentType Type { get; set; } = null!;
    public string? Title { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly? IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Notes { get; set; }
    public StaffDocumentStatus Status { get; set; } = StaffDocumentStatus.Pending;
    public string? StatusNote { get; set; }
    public DateTime? StatusAt { get; set; }
    public string? StatusBy { get; set; }

    public string FileName { get; set; } = "";
    public string Extension { get; set; } = "";
    public long SizeBytes { get; set; }
    public string StoredName { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }

    public int? ReplacedById { get; set; }
    public StaffDocument? ReplacedBy { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemoveReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<StaffDocumentEvent> Events { get; set; } = new List<StaffDocumentEvent>();
}

public enum StaffDocumentAction
{
    Uploaded = 1,
    Replaced = 2,
    DetailsEdited = 3,
    Verified = 4,
    Rejected = 5,
    Removed = 6,
}

/// <summary>The history of a document: who did what, when.</summary>
public class StaffDocumentEvent
{
    public const int NoteMaxLength = 500;

    public long Id { get; set; }
    public int StaffDocumentId { get; set; }
    public StaffDocument Document { get; set; } = null!;
    public StaffDocumentAction Action { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
    public int? ActorStaffId { get; set; }
    public DateTime At { get; set; }
}

/// <summary>
/// What an HR request is about. Requests the school already handles elsewhere keep their own workflow (duty backup
/// requests, task reviews); these are requests to HR / the people authorized to decide them.
/// </summary>
public enum HrRequestType
{
    Administrative = 1,
    /// <summary>A document issued by the school (experience certificate, employment letter…).</summary>
    EmploymentDocument = 2,
    AssignmentChange = 3,
    WorkScheduleChange = 4,
    DutyAssignment = 5,
    Workload = 6,
    General = 7,
}

public enum HrRequestStatus
{
    /// <summary>Waiting for a decision.</summary>
    Submitted = 1,
    /// <summary>Sent back to the requester for clarification; they can edit and resubmit.</summary>
    Returned = 2,
    Approved = 3,
    Rejected = 4,
    /// <summary>Withdrawn by the requester before a decision.</summary>
    Withdrawn = 5,
}

/// <summary>
/// A staff member's request. An approval records the decision only: any change it calls for is made in the module that
/// owns the data (Duties, Workload, the staff record…), never by the request itself.
/// </summary>
public class HrRequest : IAuditable
{
    public const int SubjectMaxLength = 150;
    public const int DetailsMaxLength = 2000;
    public const int NoteMaxLength = 1000;

    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
    public HrRequestType Type { get; set; }
    public string Subject { get; set; } = "";
    public string? Details { get; set; }
    /// <summary>Employment document requests: the category of document asked for.</summary>
    public int? StaffDocumentTypeId { get; set; }
    public StaffDocumentType? DocumentType { get; set; }
    /// <summary>Duty requests: the duty concerned, when there is one.</summary>
    public int? DutyAssignmentId { get; set; }
    public DutyAssignment? DutyAssignment { get; set; }
    public HrRequestStatus Status { get; set; } = HrRequestStatus.Submitted;
    public DateTime SubmittedAt { get; set; }
    /// <summary>The latest (re)submission: when the request last started waiting for a decision.</summary>
    public DateTime LastSubmittedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecidedBy { get; set; }
    public int? DecidedByStaffId { get; set; }
    public string? DecisionNote { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<HrRequestEvent> Events { get; set; } = new List<HrRequestEvent>();
}

public enum HrRequestAction
{
    Submitted = 1,
    Resubmitted = 2,
    Returned = 3,
    Approved = 4,
    Rejected = 5,
    Withdrawn = 6,
    Commented = 7,
}

/// <summary>The history of a request: every submission, decision and comment, never edited or deleted.</summary>
public class HrRequestEvent
{
    public long Id { get; set; }
    public int HrRequestId { get; set; }
    public HrRequest Request { get; set; } = null!;
    public HrRequestAction Action { get; set; }
    public HrRequestStatus? FromStatus { get; set; }
    public HrRequestStatus ToStatus { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
    public int? ActorStaffId { get; set; }
    public DateTime At { get; set; }
}
