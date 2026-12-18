namespace SchoolManagement.Web.Entities;

/// <summary>Where a school policy is in its life. Numbers are stored: add new values, never reuse one.</summary>
public enum SchoolPolicyStatus : byte
{
    /// <summary>Being written or revised; seen only by people who manage policies.</summary>
    Draft = 1,

    /// <summary>In force: every staff account can read it.</summary>
    Published = 2,

    /// <summary>No longer active. Kept with its history; seen only by people who manage policies.</summary>
    Archived = 3,
}

/// <summary>
/// One school policy (School Administration → School Policies): title, category, summary, the full text, its dates and status,
/// and the staff member responsible for it. Never deleted: a policy that is no longer active is archived. Every change is
/// written to the module timeline (<see cref="ModuleActivity"/>, module <see cref="ErpModule.SchoolPolicies"/>).
/// </summary>
public class SchoolPolicy : IAuditable
{
    public const int ReferenceMaxLength = 20;
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 1000;
    public const int ContentMaxLength = 100_000;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }

    /// <summary>"POL-2026-0001": given once when the policy is created, never changed or reused.</summary>
    public string Reference { get; set; } = "";

    public string Title { get; set; } = "";
    public int CategoryId { get; set; }
    public SchoolPolicyCategory Category { get; set; } = null!;
    public string Summary { get; set; } = "";

    /// <summary>The full policy text as typed (plain text; shown encoded, with headings, lists and paragraphs).</summary>
    public string Content { get; set; } = "";

    /// <summary>From when the policy applies. Required to publish.</summary>
    public DateOnly? EffectiveDate { get; set; }

    /// <summary>When the policy is due for review, if it has a review date.</summary>
    public DateOnly? ReviewDate { get; set; }

    public SchoolPolicyStatus Status { get; set; } = SchoolPolicyStatus.Draft;

    /// <summary>The staff member responsible for the policy (optional).</summary>
    public int? ResponsibleStaffId { get; set; }
    public StaffMember? ResponsibleStaff { get; set; }

    /// <summary>1 when created; +1 on every saved edit.</summary>
    public int Revision { get; set; } = 1;

    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? PublishedBy { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedBy { get; set; }

    public byte[] RowVersion { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<SchoolPolicyAttachment> Attachments { get; set; } = [];
}

/// <summary>A category that policies are organised by (Academic, Safeguarding…), added by the people who manage policies.</summary>
public class SchoolPolicyCategory : IAuditable
{
    public const int NameMaxLength = 80;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// A document attached to a policy (the signed copy, a form, a flowchart…). The bytes are kept outside wwwroot in
/// <c>Storage:PolicyFiles</c> (default App_Data/policy-files), named by a GUID; the type is checked against the file's own bytes.
/// Removing an attachment keeps the row (who removed it and when); the file is no longer offered.
/// </summary>
public class SchoolPolicyAttachment
{
    public const int FileNameMaxLength = 200;
    public const int ExtensionMaxLength = 10;
    public const int StoredNameLength = 32;
    public const int ShaLength = 64;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public int PolicyId { get; set; }
    public SchoolPolicy Policy { get; set; } = null!;
    public string FileName { get; set; } = "";
    public string Extension { get; set; } = "";
    public long SizeBytes { get; set; }
    public string StoredName { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
}
