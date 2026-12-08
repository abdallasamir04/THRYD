namespace SchoolManagement.Web.Entities;

// ============================================================ Staff profile records
//
// The employee record beyond the core StaffMember fields: qualifications (one person can hold several), restricted HR notes,
// the original values of every source workbook row tied to the person (kept verbatim, with their workbook / worksheet /
// row / column and what was done with them), and the change history of the profile fields.

/// <summary>One qualification of a staff member. The source's own wording is kept verbatim in <see cref="OriginalText"/>.</summary>
public class StaffQualification : IAuditable
{
    public const int TitleMaxLength = 200;
    public const int SpecializationMaxLength = 200;
    public const int InstitutionMaxLength = 200;
    public const int GradeMaxLength = 50;
    public const int OriginalTextMaxLength = 500;
    public const int SourceMaxLength = 300;
    public const int NotesMaxLength = 500;
    public const int DegreeTypeMaxLength = 100;
    public const int FacultyMaxLength = 200;
    public const int VerificationNoteMaxLength = 500;
    public const int DocumentReferenceMaxLength = 300;
    public const int MinYear = 1940;
    public const int MaxYear = 2100;

    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;

    /// <summary>The official English qualification (e.g. "Bachelor of Arts and Education"): what the records show.</summary>
    public string Title { get; set; } = "";
    /// <summary>The degree level only (Bachelor's degree, Diploma, Secondary diploma…), never raised or lowered from the source.</summary>
    public string? DegreeType { get; set; }
    /// <summary>The faculty / college, only when a source or a document names it (never inferred from the degree).</summary>
    public string? Faculty { get; set; }
    public string? Specialization { get; set; }
    /// <summary>The university / institution, only when named.</summary>
    public string? Institution { get; set; }
    public int? GraduationYear { get; set; }
    /// <summary>The grade / honours (تقدير), when recorded.</summary>
    public string? Grade { get; set; }
    public string? Notes { get; set; }

    /// <summary>The source's text exactly as written (Arabic or English), never translated or rewritten.</summary>
    public string? OriginalText { get; set; }
    /// <summary>Where it came from ("Profile" for a manual entry, or workbook · worksheet · row). Audit information only.</summary>
    public string? Source { get; set; }

    /// <summary>
    /// The original Arabic qualification. Starts as the Arabic source wording (kept verbatim in StaffSourceValues and
    /// <see cref="OriginalText"/>); a Super Admin may correct it, and every correction is kept in the change history.
    /// </summary>
    public string? ArabicText { get; set; }
    /// <summary>Set by evidence, never by a translation alone: only a Super Admin marks a qualification Verified.</summary>
    public QualificationStatus VerificationStatus { get; set; } = QualificationStatus.Unverified;
    /// <summary>Why the status was given (conflicting sources, missing degree level…).</summary>
    public string? VerificationNote { get; set; }
    /// <summary>The supporting document (e.g. the graduation certificate in the HR Documents Center), when there is one.</summary>
    public int? SupportingDocumentId { get; set; }
    /// <summary>A reference to a paper document not uploaded to THRYD (e.g. "Original certificate seen, file 12").</summary>
    public string? DocumentReference { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedBy { get; set; }
    /// <summary>The source cell the qualification was recorded from (StaffSourceValues), when there is one.</summary>
    public int? SourceValueId { get; set; }

    public int SortOrder { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>How far a qualification is supported by evidence. A translation alone never makes one Verified.</summary>
public enum QualificationStatus
{
    /// <summary>Checked by a Super Admin against sufficient evidence (a certificate, an official document).</summary>
    Verified = 1,
    /// <summary>Recorded from a source workbook, complete and consistent with the other sources, but not checked against a document.</summary>
    Unverified = 2,
    /// <summary>The sources disagree or the wording is unclear: a Super Admin must decide.</summary>
    NeedsReview = 3,
    /// <summary>The source leaves out the degree level or the field of study: recorded as far as it goes.</summary>
    Incomplete = 4,
}

public enum StaffNoteCategory
{
    General = 1,
    /// <summary>Hiring paperwork: which papers were received or are still missing (never an uploaded document).</summary>
    HiringPaperwork = 2,
    /// <summary>The employee record's note (Staff Records → Notes), edited in versions.</summary>
    RecordNote = 3,
}

/// <summary>A restricted HR note on a staff member. Append-only: a removed note is kept with who removed it and when.</summary>
public class StaffNote
{
    public const int TextMaxLength = 2000;
    public const int SourceMaxLength = 300;

    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
    public StaffNoteCategory Category { get; set; } = StaffNoteCategory.General;
    public string Text { get; set; } = "";
    public string? Source { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }

    /// <summary>A professional English translation of an Arabic note (the Arabic <see cref="Text"/> is never changed).</summary>
    public string? Translation { get; set; }
    /// <summary>Who translated it (e.g. a reviewed import, or the Super Admin).</summary>
    public string? TranslatedBy { get; set; }
    /// <summary>The newer version that replaced this one when the record note was edited (this version is kept, marked removed).</summary>
    public int? ReplacedById { get; set; }
}

/// <summary>What a source cell holds, as far as it is known (unlabelled columns stay <see cref="Unlabelled"/>).</summary>
public enum StaffSourceField
{
    Other = 0,
    RowNumber = 1,
    Name = 2,
    JobTitle = 3,
    Phone = 4,
    DateOfBirth = 5,
    StartDate = 6,
    Qualification = 7,
    GraduationYear = 8,
    Contract = 9,
    Notes = 10,
    /// <summary>A column without a header: its meaning is not confirmed, so it is shown by its position only.</summary>
    Unlabelled = 11,
}

/// <summary>What was done with a source value.</summary>
public enum StaffSourceStatus
{
    /// <summary>Written into a THRYD field (or record) by the import.</summary>
    Imported = 1,
    /// <summary>The same as the value THRYD already holds.</summary>
    Matches = 2,
    /// <summary>Differs from THRYD or from another source: kept, never applied. Awaits a Super Admin decision.</summary>
    Conflict = 3,
    /// <summary>A date (or other value) that cannot be read with certainty: kept, never applied.</summary>
    NeedsVerification = 4,
    /// <summary>Kept as source information only.</summary>
    Informational = 5,
    /// <summary>The row's person is not (reliably) a THRYD staff member: kept for review, no record is created.</summary>
    Unmatched = 6,
    /// <summary>The same information as another source row (a repeated row or an older copy of the workbook).</summary>
    Duplicate = 7,
}

/// <summary>
/// One original cell of a source workbook (staff lists, hiring reports), kept exactly as written with its workbook, worksheet,
/// row and column. <see cref="StaffMemberId"/> is set only when the row's person is reliably identified; otherwise the row is
/// an unmatched record kept for review (<see cref="SourceName"/> = the name on that row).
/// </summary>
public class StaffSourceValue
{
    public const int WorkbookMaxLength = 200;
    public const int WorksheetMaxLength = 100;
    public const int ColumnMaxLength = 5;
    public const int HeaderMaxLength = 200;
    public const int ValueMaxLength = 2000;
    public const int NameMaxLength = 200;
    public const int NoteMaxLength = 500;
    public const int MatchMaxLength = 300;
    public const int BatchMaxLength = 60;
    public const int ResolutionMaxLength = 500;

    public int Id { get; set; }
    public int? StaffMemberId { get; set; }
    public StaffMember? StaffMember { get; set; }

    public string Workbook { get; set; } = "";
    public string Worksheet { get; set; } = "";
    public int RowNumber { get; set; }
    /// <summary>Column letter (A, B, …).</summary>
    public string Column { get; set; } = "";
    /// <summary>The column's header exactly as written; null for a column without a header.</summary>
    public string? Header { get; set; }
    /// <summary>The cell exactly as stored (text verbatim; an Excel date as "Excel date yyyy-MM-dd"; numbers as digits).</summary>
    public string Value { get; set; } = "";
    /// <summary>The person's name on that row (every value of the row carries it).</summary>
    public string SourceName { get; set; } = "";

    public StaffSourceField Field { get; set; }
    public StaffSourceStatus Status { get; set; }
    /// <summary>Why it was accepted, kept, or not applied.</summary>
    public string? Note { get; set; }
    /// <summary>How the row was tied to the person ("Exact name", "Name + phone", …) or why it was not.</summary>
    public string? MatchEvidence { get; set; }
    public string ImportBatch { get; set; } = "";
    public DateTime ImportedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedBy { get; set; }
    public string? Resolution { get; set; }

    public bool IsOpen => (Status is StaffSourceStatus.Conflict or StaffSourceStatus.NeedsVerification) && ReviewedAt is null;
}

/// <summary>One change of a staff profile field: who, when, what, the previous and the new value, and through what.</summary>
public class StaffChangeLog
{
    public const int FieldMaxLength = 100;
    public const int ValueMaxLength = 1000;
    public const int ByMaxLength = 150;
    public const int SourceMaxLength = 300;
    public const int EntityMaxLength = 30;
    public const int ReasonMaxLength = 300;

    public long Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember StaffMember { get; set; } = null!;
    /// <summary>The property name (e.g. ContactNumber, DateOfBirth, Qualification).</summary>
    public string Field { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    /// <summary>Where the change was made: a page, the Excel import, an organizational sync…</summary>
    public string? Source { get; set; }
    /// <summary>The record changed: "Staff" (the staff record itself), "Qualification" or "Note"; null on rows written before 8 Dec 2026.</summary>
    public string? Entity { get; set; }
    /// <summary>The changed record's id (the qualification or note id); null for the staff record itself.</summary>
    public int? EntityId { get; set; }
    /// <summary>The reason given by the person who made the change, when one was given.</summary>
    public string? Reason { get; set; }
}
