namespace SchoolManagement.Web.Entities;

/// <summary>
/// The five administration modules (sidebar order). Numbers are stored in every shared foundation table: add new values,
/// never reuse one.
/// </summary>
public enum ErpModule : byte
{
    SchoolPolicies = 1,
    HealthClinic = 2,
    InventoryAssets = 3,
    StudentAffairs = 4,
    Finance = 5,
}

/// <summary>Which records a module grant reaches. Numbers are stored.</summary>
public enum ModuleGrantScope : byte
{
    WholeSchool = 1,

    /// <summary>Students of one school stage (<see cref="ModuleAccessGrant.ScopeValue"/> = the stage slug: kg, elementary, middle, high).</summary>
    Stage = 2,

    /// <summary>One configured department of the module (<see cref="ModuleAccessGrant.ScopeValue"/> = its id), e.g. a withdrawal clearance department.</summary>
    Department = 3,
}

/// <summary>
/// One permission of one administration module given to a person by name, to whoever holds an organizational position, or to
/// every holder of a role type (the same grantee model as <see cref="HrPermissionGrant"/>). Granting is the Super Admin's
/// alone. Nothing is granted by default, and a role template only creates ordinary grant rows for a grantee the Super Admin
/// chooses. Revoking keeps the row (the history of who could do what).
/// </summary>
public class ModuleAccessGrant : IAuditable
{
    public const int ScopeValueMaxLength = 40;
    public const int TemplateMaxLength = 50;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public ErpModule Module { get; set; }

    /// <summary>The module's own permission number (e.g. <c>StudentAffairsPermission</c>).</summary>
    public int Permission { get; set; }

    public HrGranteeKind GranteeKind { get; set; }
    public int? StaffMemberId { get; set; }
    public StaffMember? StaffMember { get; set; }
    public int? StaffPositionId { get; set; }
    public StaffPosition? StaffPosition { get; set; }
    public LeadershipRoleType? RoleType { get; set; }

    public ModuleGrantScope Scope { get; set; } = ModuleGrantScope.WholeSchool;
    public string? ScopeValue { get; set; }

    /// <summary>The role template that created the grant, when one was applied (information only).</summary>
    public string? TemplateKey { get; set; }

    public string? GrantedBy { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// The next number of a document series in a year ("ADM" 2026 → 17). Incremented under an update lock inside the caller's
/// transaction, so numbers are unique and only consumed when the document is saved.
/// </summary>
public class SerialCounter
{
    public const int SeriesMaxLength = 20;

    public string SeriesKey { get; set; } = "";
    public int Year { get; set; }
    public int NextValue { get; set; } = 1;
}

/// <summary>
/// One event in the life of a module record (created, status changed, approved, released…): the record's timeline and the
/// module's audit trail. Append-only: rows are never edited or deleted.
/// </summary>
public class ModuleActivity
{
    public const int RecordTypeMaxLength = 50;
    public const int ActionMaxLength = 60;
    public const int SummaryMaxLength = 500;
    public const int ActorMaxLength = 150;

    public long Id { get; set; }
    public ErpModule Module { get; set; }
    public string RecordType { get; set; } = "";
    public int RecordId { get; set; }
    public string Action { get; set; } = "";
    public string? Summary { get; set; }
    public string? Actor { get; set; }
    public int? ActorStaffId { get; set; }
    public DateTime At { get; set; }
}

/// <summary>
/// What was done with restricted information (stored in <see cref="SensitiveAccessLog.Action"/>; numbers are stored, never
/// reuse one). Rows written before the action existed have no action: they all record views.
/// </summary>
public enum SensitiveAccessAction : byte
{
    View = 1,
    Print = 2,
    Download = 3,
    Export = 4,
    Edit = 5,

    /// <summary>A view under an emergency (break-glass) session; the row carries the session id.</summary>
    BreakGlassView = 6,
}

/// <summary>
/// A view of restricted information (national ID numbers, medical details, release identity numbers…). The change audit
/// records writes only; this records who looked, when and from where. Append-only: no page or service edits or deletes a row.
/// The action, subject student, reason and break-glass session are optional (older callers record views without them).
/// </summary>
public class SensitiveAccessLog
{
    public const int RecordTypeMaxLength = 50;
    public const int SectionMaxLength = 60;
    public const int ActorMaxLength = 150;
    public const int IpMaxLength = 45;
    public const int ReasonMaxLength = 300;

    public long Id { get; set; }
    public ErpModule Module { get; set; }
    public string RecordType { get; set; } = "";
    public int RecordId { get; set; }
    public string Section { get; set; } = "";
    public string? Actor { get; set; }
    public int? ActorStaffId { get; set; }
    public string? IpAddress { get; set; }
    public DateTime At { get; set; }

    /// <summary>What was done; null on rows from callers that record views only.</summary>
    public SensitiveAccessAction? Action { get; set; }

    /// <summary>The student whose information was opened. No foreign key: a log row never depends on or blocks a student row.</summary>
    public int? SubjectStudentId { get; set; }

    /// <summary>Why (break-glass, exports).</summary>
    public string? Reason { get; set; }

    /// <summary>The break-glass session the access happened under. No foreign key (audit rows stand alone).</summary>
    public int? BreakGlassSessionId { get; set; }
}
