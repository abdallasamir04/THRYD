using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>
/// Where student document files are kept: <c>Storage:StudentDocuments</c> (default App_Data/student-documents), outside
/// wwwroot, named by a GUID (the same rules as task attachments). These files are not inside database backups.
/// </summary>
public sealed class StudentDocumentFiles(IConfiguration config, IWebHostEnvironment env)
{
    private readonly Lazy<DiskTaskFileStore> _store = new(() => new DiskTaskFileStore(DiskTaskFileStore.RootOf(config["Storage:StudentDocuments"], env, "student-documents")));
    public ITaskFileStore Store => _store.Value;

    public static readonly string[] Allowed = ["pdf", "png", "jpg", "jpeg"];
    public const string Accept = ".pdf,.png,.jpg,.jpeg";
    public const long MaxBytes = 15 * 1024 * 1024;
}

public sealed record DocumentLine(int TypeId, string TypeName, string? Description, bool IsRequired, bool TracksExpiry, int? DocumentId,
    StudentDocumentStatus? Status, bool OriginalSeen, string? DocumentNumber, DateOnly? ExpiryDate, string? FileName, bool HasFile, string? Note,
    string? StatusNote, DateTime? UploadedAt, string? UploadedBy)
{
    /// <summary>Mandatory, Recommended or Optional (from the type).</summary>
    public CompletenessLevel Level { get; init; } = IsRequired ? CompletenessLevel.Mandatory : CompletenessLevel.Optional;

    /// <summary>The state shown: Verified, Awaiting verification, Rejected, Expired, Not applicable, Pending, Not provided, Missing document or Not recorded.</summary>
    public ItemState State { get; init; }
    public string? ResponsibleDepartment { get; init; }
    public DocumentFollowUpRow? FollowUp { get; init; }

    /// <summary>Why the type does not apply to this student (null when it applies).</summary>
    public string? NotApplicableBecause { get; init; }
    public DocumentApplicability Applicability { get; init; } = DocumentApplicability.Always;
    public string? ApplicabilityNote { get; init; }

    /// <summary>For a birth certificate: whether the copy is computer-issued (مميكنة); null when not recorded or not asked.</summary>
    public bool? IsComputerIssued { get; init; }
    public bool RecordsComputerIssued { get; init; }

    /// <summary>The stored file size (metadata only).</summary>
    public long? SizeBytes { get; init; }

    /// <summary>
    /// The type is a health type or not yet assessed (Health &amp; Clinic O11): its file content never opens here (no link is
    /// rendered and <see cref="StudentDocumentService.OpenAsync"/> refuses it). The metadata stays visible (O13).
    /// </summary>
    public bool ContentProtected { get; init; }

    /// <summary>The file is kept in protected clinic storage (metadata only here; no id, path or link).</summary>
    public bool KeptByClinic { get; init; }
}

public sealed record DocumentFollowUpRow(int Id, DocumentMissingState State, string? MissingReason, string? Department, string? StaffName,
    DocumentFollowUpStatus Status, DateOnly? DueOn, DateOnly? LastContactOn, string? Notes, DateTime UpdatedAt, string? UpdatedBy)
{
    public bool Overdue(DateOnly today) => Status != DocumentFollowUpStatus.Closed && DueOn is { } d && d < today;
}

/// <summary>Record or update the follow-up of a missing document.</summary>
public sealed class DocumentFollowUpForm
{
    public int StudentId { get; set; }
    public int TypeId { get; set; }
    public string? StudentName { get; set; }
    public string? TypeName { get; set; }
    public DocumentMissingState State { get; set; } = DocumentMissingState.NotProvided;
    [StringLength(StudentDocumentFollowUp.ReasonMaxLength)] public string? MissingReason { get; set; }
    [StringLength(StudentDocumentType.DepartmentMaxLength)] public string? ResponsibleDepartment { get; set; }
    public int? ResponsibleStaffId { get; set; }
    public DocumentFollowUpStatus FollowUpStatus { get; set; } = DocumentFollowUpStatus.Open;
    public DateOnly? DueOn { get; set; }
    public DateOnly? LastContactOn { get; set; }
    [StringLength(StudentDocumentFollowUp.NotesMaxLength)] public string? Notes { get; set; }
    public string? Version { get; set; }
    public bool Exists { get; set; }
    public IReadOnlyList<(int Id, string Name)> Staff { get; set; } = [];
}

public sealed class StudentDocumentsPage
{
    public required SaStudentRow Student { get; init; }
    public required IReadOnlyList<DocumentLine> Lines { get; init; }
    public required IReadOnlyList<(int Id, string Serial, DateTime IssuedAt, string? IssuedBy, bool Voided)> Certificates { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanVerify { get; init; }
    public required bool CanIssue { get; init; }
}

public sealed class DocumentUploadForm
{
    public int? StudentId { get; set; }
    public int? ApplicationId { get; set; }
    public int TypeId { get; set; }
    public string? TypeName { get; set; }
    public string? OwnerName { get; set; }
    public IFormFile? File { get; set; }

    /// <summary>A paper copy was received without a scan.</summary>
    public bool PaperOnly { get; set; }

    public bool OriginalSeen { get; set; }
    [StringLength(StudentDocument.NumberMaxLength)] public string? DocumentNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    [StringLength(StudentDocument.NoteMaxLength)] public string? Note { get; set; }
    public bool TracksExpiry { get; set; }

    /// <summary>"yes", "no" or "" (not recorded); asked only for types that record it (the birth certificate).</summary>
    public string? ComputerIssued { get; set; }
    public bool RecordsComputerIssued { get; set; }
}

public sealed record DocumentFile(string FileName, string ContentType, Stream Content);

public interface IStudentDocumentService
{
    Task<StudentDocumentsPage?> StudentAsync(int studentId, CancellationToken ct = default);
    Task<DocumentUploadForm?> UploadFormAsync(int? studentId, int? applicationId, int typeId, CancellationToken ct = default);
    Task<ServiceResult> UploadAsync(DocumentUploadForm form, CancellationToken ct = default);
    Task<ServiceResult> SetStatusAsync(int documentId, StudentDocumentStatus status, string? note, bool originalSeen, CancellationToken ct = default);
    Task<ServiceResult> WaiveAsync(int studentId, int typeId, string? note, CancellationToken ct = default);
    Task<ServiceResult> RemoveAsync(int documentId, string? reason, CancellationToken ct = default);
    Task<DocumentFile?> OpenAsync(int documentId, CancellationToken ct = default);
    Task<DocumentFollowUpForm?> FollowUpFormAsync(int studentId, int typeId, CancellationToken ct = default);
    Task<ServiceResult> SaveFollowUpAsync(DocumentFollowUpForm form, CancellationToken ct = default);
}

public sealed class StudentDocumentService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, StudentDocumentFiles files,
    ICurrentUser user) : IStudentDocumentService
{
    /// <summary>The record a document belongs to: the student's file or the application.</summary>
    private static (string Type, int Id) Owner(StudentDocument d) => d.StudentId is { } s ? (StudentRecordService.RecordType, s) : (AdmissionService.RecordType, d.ApplicationId!.Value);

    public async Task<StudentDocumentsPage?> StudentAsync(int studentId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.DocumentsView, studentId, ct);
        if (student is null) return null;
        var docs = await db.StudentDocuments.AsNoTracking().Where(d => d.StudentId == studentId && d.RemovedAt == null).ToListAsync(ct);
        var types = await db.StudentDocumentTypes.AsNoTracking().Where(t => t.IsActive || docs.Select(d => d.TypeId).Contains(t.Id)).OrderBy(t => t.SortOrder).ToListAsync(ct);
        var followUps = await db.StudentDocumentFollowUps.AsNoTracking().Where(f => f.StudentId == studentId)
            .Select(f => new { f.TypeId, Row = new DocumentFollowUpRow(f.Id, f.State, f.MissingReason, f.ResponsibleDepartment,
                f.ResponsibleStaff != null ? f.ResponsibleStaff.FullName : null, f.FollowUpStatus, f.DueOn, f.LastContactOn, f.Notes, f.UpdatedAt, f.UpdatedBy) })
            .ToDictionaryAsync(f => f.TypeId, f => f.Row, ct);
        var today = SchoolTime.Current.Today;
        var hasPreviousSchool = await db.StudentRegistrations.AnyAsync(r => r.StudentId == studentId && r.PreviousSchool != null, ct);
        var nonFatherEducational = await db.StudentGuardians.AnyAsync(l => l.StudentId == studentId && l.EndedAt == null && l.HasEducationalGuardianship
            && l.Relationship != GuardianRelationship.Father, ct);
        var docIds = docs.Select(d => d.Id).ToList();
        var keptByClinic = (await db.ClinicFiles.AsNoTracking().Where(f => f.StudentDocumentId != null && docIds.Contains(f.StudentDocumentId.Value))
            .Select(f => f.StudentDocumentId!.Value).ToListAsync(ct)).ToHashSet();
        return new StudentDocumentsPage
        {
            Student = student,
            Lines = types.Select(t =>
            {
                var d = docs.Where(x => x.TypeId == t.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                var follow = followUps.GetValueOrDefault(t.Id);
                var level = StudentCompleteness.LevelOf(t);
                var openFollow = follow is { Status: not DocumentFollowUpStatus.Closed };
                var (applies, why) = StudentCompleteness.Applicability(t.Applicability, hasPreviousSchool, nonFatherEducational, d is not null || openFollow);
                return new DocumentLine(t.Id, t.Name, t.Description, t.IsRequired, t.TracksExpiry, d?.Id, d?.Status, d?.OriginalSeen ?? false, d?.DocumentNumber,
                    d?.ExpiryDate, d?.FileName, d?.StoredName is not null, d?.Note, d?.StatusNote, d?.UploadedAt ?? d?.CreatedAt, d?.UploadedBy)
                {
                    Level = level, ResponsibleDepartment = t.ResponsibleDepartment, FollowUp = follow,
                    State = applies ? StudentCompleteness.DocumentState(d?.Status, d?.ExpiryDate, openFollow ? follow!.State : null, level, today) : ItemState.NotApplicable,
                    NotApplicableBecause = why, Applicability = t.Applicability, ApplicabilityNote = t.ApplicabilityNote,
                    IsComputerIssued = d?.IsComputerIssued, RecordsComputerIssued = t.RecordsComputerIssued,
                    SizeBytes = d?.SizeBytes, ContentProtected = HealthClinic.HealthDocumentLabels.Protected(t.IsHealthDocument),
                    KeptByClinic = d is not null && keptByClinic.Contains(d.Id),
                };
            }).ToList(),
            Certificates = (await db.IssuedCertificates.AsNoTracking().Where(c => c.StudentId == studentId).OrderByDescending(c => c.IssuedAt)
                .Select(c => new { c.Id, c.SerialNumber, c.IssuedAt, c.IssuedBy, Voided = c.VoidedAt != null }).ToListAsync(ct))
                .Select(c => (c.Id, c.SerialNumber, c.IssuedAt, c.IssuedBy, c.Voided)).ToList(),
            CanManage = await access.HasAsync(StudentAffairsPermission.DocumentsManage, ct),
            CanVerify = await access.HasAsync(StudentAffairsPermission.DocumentsVerify, ct),
            CanIssue = await access.HasAsync(StudentAffairsPermission.CertificatesIssue, ct),
        };
    }

    private async Task<string?> OwnerNameAsync(int? studentId, int? applicationId, StudentAffairsPermission permission, CancellationToken ct)
    {
        if (studentId is { } sid) return (await SaStudents.FindAsync(db, access, permission, sid, ct))?.FullName;
        if (applicationId is not { } aid) return null;
        await access.EnsureAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var app = await db.AdmissionApplications.AsNoTracking().Where(a => a.Id == aid).Select(a => new { a.ApplicantName, a.TargetGrade, a.Status }).FirstOrDefaultAsync(ct);
        return app is not null && reach.CoversGrade(app.TargetGrade) && app.Status != AdmissionStatus.Enrolled ? app.ApplicantName : null;
    }

    public async Task<DocumentUploadForm?> UploadFormAsync(int? studentId, int? applicationId, int typeId, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DocumentsManage, ct);
        var owner = await OwnerNameAsync(studentId, applicationId, StudentAffairsPermission.DocumentsManage, ct);
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeId && t.IsActive, ct);
        if (owner is null || type is null) return null;
        return new DocumentUploadForm { StudentId = studentId, ApplicationId = studentId is null ? applicationId : null, TypeId = typeId, TypeName = type.Name, OwnerName = owner,
            TracksExpiry = type.TracksExpiry, RecordsComputerIssued = type.RecordsComputerIssued };
    }

    public async Task<ServiceResult> UploadAsync(DocumentUploadForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DocumentsManage, ct);
        var owner = await OwnerNameAsync(form.StudentId, form.StudentId is null ? form.ApplicationId : null, StudentAffairsPermission.DocumentsManage, ct);
        if (owner is null) return ServiceResult.Fail("", "This record no longer exists.");
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == form.TypeId && t.IsActive, ct);
        if (type is null) return ServiceResult.Fail("", "Choose an active document type.");
        if (form.File is null && !form.PaperOnly) return ServiceResult.Fail(nameof(form.File), "Choose a file, or tick “Paper copy received”.");
        // Health & Clinic (O11): a file of a type not yet assessed is refused; a health type's file never enters the Student Affairs
        // store (it belongs in protected clinic storage). A paper-copy record holds no content and stays possible.
        if (form.File is not null && type.IsHealthDocument is null) return ServiceResult.Fail(nameof(form.File), HealthClinic.HealthDocumentLabels.NotClassified);
        if (form.File is not null && type.IsHealthDocument == true) return ServiceResult.Fail(nameof(form.File), HealthClinic.HealthDocumentLabels.HealthTypeStoredByClinic);

        string? storedName = null, fileName = null, extension = null, sha = null;
        long? size = null;
        if (form.File is { } file)
        {
            extension = TaskAttachmentRules.ExtensionOf(file.FileName);
            if (!StudentDocumentFiles.Allowed.Contains(extension)) return ServiceResult.Fail(nameof(form.File), "Upload a PDF, PNG or JPG file.");
            if (file.Length == 0) return ServiceResult.Fail(nameof(form.File), "The file is empty.");
            if (file.Length > StudentDocumentFiles.MaxBytes) return ServiceResult.Fail(nameof(form.File), "The file is larger than 15 MB.");
            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 2048));
            if (TaskAttachmentRules.CheckContent(extension, head, buffer) is { } bad) return ServiceResult.Fail(nameof(form.File), bad);
            sha = TaskAttachmentRules.Sha256Hex(buffer);
            storedName = Guid.NewGuid().ToString("N");
            fileName = TaskAttachmentRules.CleanName(file.FileName, extension);
            if (fileName.Length > StudentDocument.FileNameMaxLength) fileName = fileName[^StudentDocument.FileNameMaxLength..];
            size = buffer.Length;
            await files.Store.SaveAsync(storedName, buffer, ct);
        }

        var doc = new StudentDocument
        {
            StudentId = form.StudentId, ApplicationId = form.StudentId is null ? form.ApplicationId : null, TypeId = type.Id,
            Status = StudentDocumentStatus.Submitted, OriginalSeen = form.OriginalSeen,
            DocumentNumber = SaText.Clean(form.DocumentNumber, StudentDocument.NumberMaxLength), ExpiryDate = type.TracksExpiry ? form.ExpiryDate : null,
            Note = SaText.Clean(form.Note, StudentDocument.NoteMaxLength) ?? (storedName is null ? "Paper copy in the student file." : null),
            FileName = fileName, Extension = extension, SizeBytes = size, StoredName = storedName, Sha256 = sha,
            UploadedAt = SchoolTime.Current.UtcNow, UploadedBy = user.AccountName(),
            StatusAt = SchoolTime.Current.UtcNow, StatusBy = user.AccountName(),
            IsComputerIssued = type.RecordsComputerIssued ? form.ComputerIssued switch { "yes" => true, "no" => false, _ => null } : null,
        };
        db.StudentDocuments.Add(doc);
        try
        {
            await db.SaveChangesAsync(ct);
            var (recordType, recordId) = Owner(doc);
            activity.Add(ErpModule.StudentAffairs, recordType, recordId, "Document submitted", $"{type.Name}{(storedName is null ? " (paper copy)" : $" · {fileName}")}");
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            if (storedName is not null) files.Store.Delete(storedName);
            throw;
        }
        return ServiceResult.Ok(doc.Id);
    }

    private async Task<StudentDocument?> FindAsync(int documentId, StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var doc = await db.StudentDocuments.Include(d => d.Type).Include(d => d.Student).Include(d => d.Application)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.RemovedAt == null, ct);
        if (doc is null) return null;
        var reach = await access.StudentsAsync(permission, ct);
        if (doc.Student is { } s) return reach.CoversClass(s.SchoolClassId) ? doc : null;
        return doc.Application is { } a && reach.CoversGrade(a.TargetGrade) ? doc : null;
    }

    public async Task<ServiceResult> SetStatusAsync(int documentId, StudentDocumentStatus status, string? note, bool originalSeen, CancellationToken ct = default)
    {
        var doc = await FindAsync(documentId, StudentAffairsPermission.DocumentsVerify, ct);
        if (doc is null) return ServiceResult.Fail("", "This document no longer exists.");
        if (status is not (StudentDocumentStatus.Verified or StudentDocumentStatus.Rejected)) return ServiceResult.Fail("", "Choose Verify or Reject.");
        note = SaText.Clean(note, StudentDocument.NoteMaxLength);
        if (status == StudentDocumentStatus.Rejected && note is null) return ServiceResult.Fail("note", "Say why the document is rejected (the family needs to know what to bring).");
        doc.Status = status;
        doc.StatusNote = note;
        doc.OriginalSeen = originalSeen || doc.OriginalSeen;
        doc.StatusAt = SchoolTime.Current.UtcNow;
        doc.StatusBy = user.AccountName();
        var (recordType, recordId) = Owner(doc);
        activity.Add(ErpModule.StudentAffairs, recordType, recordId, $"Document {SaLabels.Document(status).ToLowerInvariant()}",
            $"{doc.Type.Name}{(doc.OriginalSeen ? " · original seen" : "")}{(note is null ? "" : $" · {note}")}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<ServiceResult> WaiveAsync(int studentId, int typeId, string? note, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.DocumentsVerify, studentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeId, ct);
        if (type is null) return ServiceResult.Fail("", "This document type no longer exists.");
        note = SaText.Clean(note, StudentDocument.NoteMaxLength);
        if (note is null) return ServiceResult.Fail("note", "Say why this document does not apply to the student.");
        db.StudentDocuments.Add(new StudentDocument
        {
            StudentId = studentId, TypeId = typeId, Status = StudentDocumentStatus.Waived, StatusNote = note,
            StatusAt = SchoolTime.Current.UtcNow, StatusBy = user.AccountName(),
        });
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, studentId, "Document waived", $"{type.Name} · {note}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(studentId);
    }

    public async Task<ServiceResult> RemoveAsync(int documentId, string? reason, CancellationToken ct = default)
    {
        var doc = await FindAsync(documentId, StudentAffairsPermission.DocumentsManage, ct);
        if (doc is null) return ServiceResult.Fail("", "This document was already removed.");
        reason = SaText.Clean(reason, StudentDocument.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason (for example: wrong file uploaded).");
        doc.RemovedAt = SchoolTime.Current.UtcNow;
        doc.RemovedBy = user.AccountName();
        doc.RemovedReason = reason;
        var (recordType, recordId) = Owner(doc);
        activity.Add(ErpModule.StudentAffairs, recordType, recordId, "Document removed", $"{doc.Type.Name} · {reason}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<DocumentFile?> OpenAsync(int documentId, CancellationToken ct = default)
    {
        var doc = await FindAsync(documentId, StudentAffairsPermission.DocumentsView, ct);
        if (doc?.StoredName is null || doc.Extension is null) return null;
        // Health & Clinic (D9, O11, O13): a health or not-yet-assessed type never opens through Student Affairs, whatever the
        // permission; the clinic opens it with its own permission and logging.
        if (HealthClinic.HealthDocumentLabels.Protected(doc.Type.IsHealthDocument)) return null;
        var stream = files.Store.Open(doc.StoredName);
        return stream is null ? null : new DocumentFile(doc.FileName ?? $"document.{doc.Extension}", TaskAttachmentRules.ContentType(doc.Extension), stream);
    }

    public async Task<DocumentFollowUpForm?> FollowUpFormAsync(int studentId, int typeId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.DocumentsManage, studentId, ct);
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeId, ct);
        if (student is null || type is null) return null;
        var f = await db.StudentDocumentFollowUps.AsNoTracking().FirstOrDefaultAsync(x => x.StudentId == studentId && x.TypeId == typeId, ct);
        var form = new DocumentFollowUpForm
        {
            StudentId = studentId, TypeId = typeId, StudentName = student.FullName, TypeName = type.Name, Staff = await StaffAsync(ct),
            ResponsibleDepartment = type.ResponsibleDepartment,
        };
        if (f is not null)
        {
            form.State = f.State; form.MissingReason = f.MissingReason; form.ResponsibleDepartment = f.ResponsibleDepartment; form.ResponsibleStaffId = f.ResponsibleStaffId;
            form.FollowUpStatus = f.FollowUpStatus; form.DueOn = f.DueOn; form.LastContactOn = f.LastContactOn; form.Notes = f.Notes;
            form.Version = SaVersion.Encode(f.RowVersion); form.Exists = true;
        }
        return form;
    }

    private async Task<IReadOnlyList<(int Id, string Name)>> StaffAsync(CancellationToken ct) =>
        (await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct))
            .Select(s => (s.Id, s.FullName)).ToList();

    public async Task<ServiceResult> SaveFollowUpAsync(DocumentFollowUpForm form, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.DocumentsManage, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == form.TypeId, ct);
        if (type is null) return ServiceResult.Fail("", "This document type no longer exists.");
        form.StudentName = student.FullName; form.TypeName = type.Name; form.Staff = await StaffAsync(ct);
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.State)) result.AddError(nameof(form.State), "Choose why the document is missing.");
        if (!Enum.IsDefined(form.FollowUpStatus)) result.AddError(nameof(form.FollowUpStatus), "Choose the follow-up status.");
        if (form.ResponsibleStaffId is { } sid && !form.Staff.Any(s => s.Id == sid)) result.AddError(nameof(form.ResponsibleStaffId), "Choose a current staff member.");
        var today = SchoolTime.Current.Today;
        if (form.LastContactOn is { } lc && lc > today) result.AddError(nameof(form.LastContactOn), "The last contact cannot be in the future.");
        if (!result.Succeeded) return result;

        var f = await db.StudentDocumentFollowUps.FirstOrDefaultAsync(x => x.StudentId == form.StudentId && x.TypeId == form.TypeId, ct);
        var isNew = f is null;
        if (f is null)
        {
            f = new StudentDocumentFollowUp { StudentId = form.StudentId, TypeId = form.TypeId, CreatedBy = user.AccountName() };
            db.StudentDocumentFollowUps.Add(f);
        }
        else if (!SaVersion.Expect(db, f, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        f.State = form.State;
        f.MissingReason = SaText.Clean(form.MissingReason, StudentDocumentFollowUp.ReasonMaxLength);
        f.ResponsibleDepartment = SaText.Clean(form.ResponsibleDepartment, StudentDocumentType.DepartmentMaxLength);
        f.ResponsibleStaffId = form.ResponsibleStaffId;
        f.FollowUpStatus = form.FollowUpStatus;
        f.DueOn = form.DueOn;
        f.LastContactOn = form.LastContactOn;
        f.Notes = SaText.Clean(form.Notes, StudentDocumentFollowUp.NotesMaxLength);
        f.UpdatedBy = user.AccountName();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, form.StudentId, isNew ? "Document follow-up opened" : "Document follow-up updated",
            $"{type.Name} · {SaLabels.MissingState(f.State)} · {SaLabels.FollowUp(f.FollowUpStatus)}{(f.DueOn is { } d ? $" · due {SaUi.Day(d)}" : "")}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(f.Id);
    }
}
