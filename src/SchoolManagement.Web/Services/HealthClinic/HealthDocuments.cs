using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ classification (O11)

public static class HealthDocumentLabels
{
    public static string Classification(bool? isHealth) => isHealth switch
    {
        true => "Health document",
        false => "Not a health document",
        null => "Not assessed",
    };

    public static string Token(bool? isHealth) => isHealth switch { true => "health", false => "not-health", null => "none" };

    /// <summary>Content of this type is protected: health or not yet assessed (fail closed).</summary>
    public static bool Protected(bool? isHealth) => isHealth != false;

    public const string NotClassified = "This document type has not been classified yet. The clinic must classify it before files can be uploaded.";
    public const string HealthTypeStoredByClinic = "This is a health document type: its file is kept in protected clinic storage, not here. Record a paper copy here, or use the clinic's health upload.";
}

public sealed record DocumentTypeClassRow(int Id, string Name, string? Description, bool IsRequired, bool RequiredForAdmission, bool IsRecommended, bool IsActive,
    bool? IsHealthDocument, int Documents, int StudentAffairsFiles, int ClinicFiles);

public sealed record ClassificationHistoryRow(DateTime At, string? Actor, string Summary);

public sealed class DocumentClassificationPage
{
    public required IReadOnlyList<DocumentTypeClassRow> Types { get; init; }
    public required IReadOnlyList<ClassificationHistoryRow> History { get; init; }
}

public sealed class ClassificationForm
{
    public int TypeId { get; set; }

    /// <summary>"health" or "not-health".</summary>
    public string? Classification { get; set; }

    /// <summary>The classification the person saw ("none", "health", "not-health"): a change made meanwhile is refused.</summary>
    public string? Expected { get; set; }
    public string? Reason { get; set; }

    /// <summary>Second confirmation when clearing the flag (Health → Not health).</summary>
    public bool ConfirmOpen { get; set; }

    /// <summary>The number of Student Affairs-store files the person was shown (must still be current).</summary>
    public int? AffectedFiles { get; set; }

    public DocumentTypeClassRow? Type { get; set; }
}

public interface IDocumentClassificationService
{
    Task<DocumentClassificationPage> PageAsync(CancellationToken ct = default);
    Task<ClassificationForm?> FormAsync(int typeId, CancellationToken ct = default);
    Task<ServiceResult> ClassifyAsync(ClassificationForm form, CancellationToken ct = default);
}

/// <summary>
/// The health document classification of Student Affairs document types (blueprint O11, §6.6): one type at a time, an explicit
/// Yes or No, a reason, the clinic setup permission, an activity entry (no file names). No bulk action and no suggestion
/// from names. Clearing the flag first shows how many Student Affairs files it would open to Student Affairs and needs a
/// second confirmation. A type cannot go back to "Not assessed". Files already in clinic storage stay clinic-gated.
/// </summary>
public sealed class DocumentClassificationService(SchoolDbContext db, IClinicAccess clinic, IModuleActivityLog activity) : IDocumentClassificationService
{
    public const string RecordType = "DocumentType";
    public const int ReasonMinLength = 10;
    public const int ReasonMaxLength = 300;

    // Filter the types before the projection (a filter on the projected record cannot be translated).
    private IQueryable<DocumentTypeClassRow> Rows(int? typeId = null) => db.StudentDocumentTypes.AsNoTracking().Where(t => typeId == null || t.Id == typeId)
        .Select(t => new DocumentTypeClassRow(t.Id, t.Name, t.Description,
        t.IsRequired, t.RequiredForAdmission, t.IsRecommended, t.IsActive, t.IsHealthDocument,
        db.StudentDocuments.Count(d => d.TypeId == t.Id && d.RemovedAt == null),
        db.StudentDocuments.Count(d => d.TypeId == t.Id && d.RemovedAt == null && d.StoredName != null),
        db.ClinicFiles.Count(f => f.DocumentTypeId == t.Id && f.RemovedAt == null)));

    public async Task<DocumentClassificationPage> PageAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var types = (await Rows().ToListAsync(ct))
            .OrderBy(t => t.IsHealthDocument is null ? 0 : 1).ThenByDescending(t => t.IsActive).ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var history = await db.ModuleActivities.AsNoTracking().Where(a => a.Module == ErpModule.HealthClinic && a.RecordType == RecordType)
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Take(50)
            .Select(a => new ClassificationHistoryRow(a.At, a.Actor, a.Summary ?? a.Action)).ToListAsync(ct);
        return new DocumentClassificationPage { Types = types, History = history };
    }

    public async Task<ClassificationForm?> FormAsync(int typeId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var row = await Rows(typeId).FirstOrDefaultAsync(ct);
        return row is null ? null : new ClassificationForm { TypeId = typeId, Type = row, Expected = HealthDocumentLabels.Token(row.IsHealthDocument), AffectedFiles = row.StudentAffairsFiles };
    }

    public async Task<ServiceResult> ClassifyAsync(ClassificationForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var type = await db.StudentDocumentTypes.FirstOrDefaultAsync(t => t.Id == form.TypeId, ct);
        if (type is null) return ServiceResult.Fail("", "This document type no longer exists.");
        form.Type = await Rows(type.Id).FirstAsync(ct);
        bool? next = form.Classification switch { "health" => true, "not-health" => false, _ => null };
        if (next is null) return ServiceResult.Fail(nameof(form.Classification), "Choose Health document or Not a health document.");
        if (form.Expected != HealthDocumentLabels.Token(type.IsHealthDocument))
            return ServiceResult.Fail("", "Someone else changed this classification after you opened it. Reload the page and try again.");
        if (type.IsHealthDocument == next) return ServiceResult.Fail(nameof(form.Classification), "The type already has this classification.");
        var reason = SaText.Clean(form.Reason, ReasonMaxLength);
        if (reason is null || reason.Length < ReasonMinLength)
            return ServiceResult.Fail(nameof(form.Reason), $"Give the reason (at least {ReasonMinLength} characters), for example who in Student Affairs was consulted.");
        if (type.IsHealthDocument == true && next == false)
        {
            // Clearing the flag opens the type's Student Affairs-store files to Student Affairs: show the count, confirm twice.
            var count = form.Type.StudentAffairsFiles;
            if (form.AffectedFiles != count)
                return ServiceResult.Fail(nameof(form.AffectedFiles), $"The number of files has changed: {Ui.Plural(count, "file", "files")} would now be opened to Student Affairs. Check and confirm again.");
            if (!form.ConfirmOpen)
                return ServiceResult.Fail(nameof(form.ConfirmOpen), $"Confirm that {Ui.Plural(count, "Student Affairs file", "Student Affairs files")} of this type will open in Student Affairs.");
        }
        var before = HealthDocumentLabels.Classification(type.IsHealthDocument);
        type.IsHealthDocument = next;
        activity.Add(ErpModule.HealthClinic, RecordType, type.Id, "Classified", $"{type.Name}: {before} → {HealthDocumentLabels.Classification(next)} · reason: {reason}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(type.Id);
    }
}

// ============================================================================ admission upload (O12, permission 56)

public interface IAdmissionHealthUploadService
{
    Task<ServiceResult> UploadAsync(int applicationId, int typeId, IFormFile? file, string? note, CancellationToken ct = default);
}

/// <summary>
/// The write-only admission upload of a health document (blueprint O12, §6.6). Checks, in order: verified sign-in and the
/// module switched on; permission 56; the person's admission access to the application; the application exists and is
/// open; the type is active and classified as a health document; the file limits. The file is encrypted into clinic storage
/// and owned by the application; the Student Affairs checklist row records receipt with metadata only (no file in the
/// Student Affairs store). Audited without the file name. Nothing here opens, lists or previews a clinic file.
/// </summary>
public sealed class AdmissionHealthUploadService(SchoolDbContext db, IClinicAccess clinic, IStudentAffairsAccess studentAffairs, IModuleActivityLog activity,
    IClinicFileStore store, ICurrentUser user) : IAdmissionHealthUploadService
{
    public const string RecordType = "AdmissionHealthDocument";

    public async Task<ServiceResult> UploadAsync(int applicationId, int typeId, IFormFile? file, string? note, CancellationToken ct = default)
    {
        clinic.EnsureVerified();                                                                         // 1
        if (!await clinic.HasAsync(ClinicPermission.HealthDocumentsAdmissionUpload, ct)) throw new ModuleAccessDeniedException(); // 2
        await studentAffairs.EnsureAsync(StudentAffairsPermission.AdmissionsManage, ct);                // 3
        var reach = await studentAffairs.StudentsAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var app = await db.AdmissionApplications.AsNoTracking().Where(a => a.Id == applicationId)
            .Select(a => new { a.Id, a.Number, a.TargetGrade, a.Status }).FirstOrDefaultAsync(ct);
        if (app is null || !reach.CoversGrade(app.TargetGrade)) return ServiceResult.Fail("", "This application no longer exists.");
        if (app.Status is AdmissionStatus.Enrolled or AdmissionStatus.Rejected or AdmissionStatus.Withdrawn)  // 4
            return ServiceResult.Fail("", "This application is closed: health documents can no longer be added to it.");
        var type = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeId && t.IsActive, ct);   // 5
        if (type is null) return ServiceResult.Fail("", "Choose an active document type.");
        if (type.IsHealthDocument is null) return ServiceResult.Fail("", HealthDocumentLabels.NotClassified);
        if (type.IsHealthDocument == false) return ServiceResult.Fail("", "This is not a health document type: use the normal document upload.");
        if (file is null) return ServiceResult.Fail("File", "Choose the file to upload.");
        var (stored, error) = await ClinicUploads.SaveAsync(store, file, ct);                           // 6 (checked, then encrypted)
        if (error is not null) return ServiceResult.Fail("File", error);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = SchoolTime.Current.UtcNow;
            var cleanNote = SaText.Clean(note, StudentDocument.NoteMaxLength);
            var doc = new StudentDocument
            {
                ApplicationId = app.Id, TypeId = type.Id, Status = StudentDocumentStatus.Submitted, Note = cleanNote,
                FileName = stored!.FileName.Length > StudentDocument.FileNameMaxLength ? stored.FileName[^StudentDocument.FileNameMaxLength..] : stored.FileName,
                Extension = stored.Extension, SizeBytes = stored.Length, UploadedAt = now, UploadedBy = user.AccountName(), StatusAt = now, StatusBy = user.AccountName(),
            };
            db.StudentDocuments.Add(doc);
            await db.SaveChangesAsync(ct);
            var clinicFile = stored.ToFile(ClinicFileOwnerType.HealthDocument, null, null, app.Id, type.Id, cleanNote, user);
            clinicFile.StudentDocumentId = doc.Id;
            db.ClinicFiles.Add(clinicFile);
            await db.SaveChangesAsync(ct);
            // Audit without the file name or content.
            activity.Add(ErpModule.HealthClinic, RecordType, clinicFile.Id, "Uploaded", $"{type.Name} for application {app.Number}");
            activity.Add(ErpModule.StudentAffairs, AdmissionService.RecordType, app.Id, "Document submitted", $"{type.Name} (health document, kept by the clinic)");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return ServiceResult.Ok(doc.Id);
        }
        catch
        {
            store.DeleteUnsaved(stored!.StoredName);
            db.ChangeTracker.Clear();
            throw;
        }
    }
}

// ============================================================================ transfer at enrolment (O12)

public interface IClinicFileTransfer
{
    /// <summary>
    /// Inside the caller's open transaction (<see cref="AdmissionService.EnrollAsync"/>): moves the application's clinic files to
    /// the new student. Changes the tracked rows only; the caller saves and commits (or rolls everything back).
    /// </summary>
    Task<int> MoveFromApplicationAsync(int applicationId, int studentId, string applicationNumber, CancellationToken ct = default);
}

/// <summary>
/// Moves ownership of an application's clinic files to the enrolled student (blueprint §6.6 lifecycle steps 3–7): only rows
/// still owned by that application; identity, type, name, size, note, stored name, hash, key version, bytes, uploader and
/// earlier log rows are untouched; who and when are recorded. Nothing on disk moves, so a rolled-back enrolment leaves every
/// file with its application and a retry moves each once. Internal only: no controller calls it.
/// </summary>
public sealed class ClinicFileTransfer(SchoolDbContext db, IModuleActivityLog activity, ICurrentUser user) : IClinicFileTransfer
{
    public async Task<int> MoveFromApplicationAsync(int applicationId, int studentId, string applicationNumber, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("The clinic file transfer runs only inside the enrolment transaction.");
        var files = await db.ClinicFiles.Where(f => f.ApplicationId == applicationId && f.StudentId == null).ToListAsync(ct);
        var now = SchoolTime.Current.UtcNow;
        foreach (var f in files)
        {
            f.StudentId = studentId;
            f.ApplicationId = null;
            f.TransferredFromApplicationId = applicationId;
            f.TransferredAt = now;
            f.TransferredBy = ModuleActivityLog.Cut(user.AccountName(), ClinicFile.ActorMaxLength);
            activity.Add(ErpModule.HealthClinic, AdmissionHealthUploadService.RecordType, f.Id, "Moved to student", $"Moved from application {applicationNumber} at enrolment");
        }
        return files.Count;
    }
}

// ============================================================================ opening health documents (permission 55)

public sealed record ClinicFileRow(int Id, ClinicFileOwnerType OwnerType, string? TypeName, string FileName, long SizeBytes, string? Note, DateTime UploadedAt,
    string? UploadedBy, int? TransferredFromApplicationId, DateTime? TransferredAt, string? TransferredBy);

public sealed record StudentAffairsHealthFileRow(int DocumentId, string TypeName, bool? IsHealthDocument, string? FileName, long? SizeBytes, string? Note,
    StudentDocumentStatus Status, DateTime? UploadedAt, string? UploadedBy);

public sealed class ClinicStudentDocumentsPage
{
    public required ClinicStudent Student { get; init; }
    public required IReadOnlyList<ClinicFileRow> ClinicFiles { get; init; }
    public required IReadOnlyList<StudentAffairsHealthFileRow> StudentAffairsFiles { get; init; }
}

public sealed record ApplicationFileRow(int Id, int ApplicationId, string ApplicationNumber, string ApplicantName, string? TypeName, string FileName, long SizeBytes,
    DateTime UploadedAt, string? UploadedBy);

public sealed record ClinicFileContent(string FileName, string ContentType, Stream Content);

public interface IClinicDocumentService
{
    Task<ClinicStudentDocumentsPage?> StudentAsync(int studentId, CancellationToken ct = default);
    Task<IReadOnlyList<ApplicationFileRow>> ApplicationFilesAsync(CancellationToken ct = default);
    Task<ClinicFileContent?> OpenClinicFileAsync(int fileId, CancellationToken ct = default);
    Task<ClinicFileContent?> OpenStudentAffairsFileAsync(int documentId, CancellationToken ct = default);
}

/// <summary>
/// Health documents for the clinic (blueprint D9, O11–O13): files in clinic storage (student- or application-owned) and existing
/// Student Affairs files whose type is a health type or not yet assessed. Listing and opening need HealthDocumentsOpen (55);
/// every opening is logged as a download before the content is returned. Existing Student Affairs files are read in place,
/// never moved, copied or changed.
/// </summary>
public sealed class ClinicDocumentService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IClinicFileStore store,
    StudentDocumentFiles studentAffairsFiles) : IClinicDocumentService
{
    public const string ClinicFileRecordType = "ClinicFile";
    public const string StudentDocumentRecordType = "StudentDocument";
    public const string StudentAffairsSection = "Student Affairs health document";

    public async Task<ClinicStudentDocumentsPage?> StudentAsync(int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.HealthDocumentsOpen, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var files = await db.ClinicFiles.AsNoTracking().Where(f => f.StudentId == studentId && f.RemovedAt == null).OrderByDescending(f => f.UploadedAt)
            .Select(f => new ClinicFileRow(f.Id, f.OwnerType, f.DocumentType != null ? f.DocumentType.Name : null, f.FileName, f.SizeBytes, f.Note, f.UploadedAt,
                f.UploadedBy, f.TransferredFromApplicationId, f.TransferredAt, f.TransferredBy)).ToListAsync(ct);
        var saFiles = await db.StudentDocuments.AsNoTracking()
            .Where(d => d.StudentId == studentId && d.RemovedAt == null && d.StoredName != null && d.Type.IsHealthDocument != false)
            .OrderBy(d => d.Type.SortOrder).ThenByDescending(d => d.Id)
            .Select(d => new StudentAffairsHealthFileRow(d.Id, d.Type.Name, d.Type.IsHealthDocument, d.FileName, d.SizeBytes, d.Note, d.Status, d.UploadedAt, d.UploadedBy))
            .ToListAsync(ct);
        await recorder.RecordAsync("Student", studentId, "Health documents", SensitiveAccessAction.View, studentId, ct: ct);
        return new ClinicStudentDocumentsPage { Student = student, ClinicFiles = files, StudentAffairsFiles = saFiles };
    }

    public async Task<IReadOnlyList<ApplicationFileRow>> ApplicationFilesAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.HealthDocumentsOpen, ct);
        return await db.ClinicFiles.AsNoTracking().Where(f => f.ApplicationId != null && f.RemovedAt == null).OrderByDescending(f => f.UploadedAt)
            .Select(f => new ApplicationFileRow(f.Id, f.ApplicationId!.Value, f.Application!.Number, f.Application.ApplicantName,
                f.DocumentType != null ? f.DocumentType.Name : null, f.FileName, f.SizeBytes, f.UploadedAt, f.UploadedBy))
            .Take(200).ToListAsync(ct);
    }

    public async Task<ClinicFileContent?> OpenClinicFileAsync(int fileId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.HealthDocumentsOpen, ct);
        var f = await db.ClinicFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == fileId && x.RemovedAt == null, ct);
        if (f is null) return null;
        // Logged before any content leaves; a failed log refuses the opening.
        await recorder.RecordAsync(ClinicFileRecordType, f.Id, f.OwnerType == ClinicFileOwnerType.HealthConsent ? "Health consent copy" : "Clinic health document",
            SensitiveAccessAction.Download, f.StudentId, ct: ct);
        var stream = await store.OpenAsync(f.StoredName, f.Sha256, ct);
        return stream is null ? null : new ClinicFileContent(f.FileName, TaskAttachmentRules.ContentType(f.Extension), stream);
    }

    public async Task<ClinicFileContent?> OpenStudentAffairsFileAsync(int documentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.HealthDocumentsOpen, ct);
        var d = await db.StudentDocuments.AsNoTracking().Where(x => x.Id == documentId && x.RemovedAt == null)
            .Select(x => new { x.Id, x.StudentId, x.StoredName, x.FileName, x.Extension, x.Type.IsHealthDocument }).FirstOrDefaultAsync(ct);
        // Only health or not-yet-assessed types come through the clinic; a type assessed as not health opens in Student Affairs.
        if (d?.StoredName is null || d.Extension is null || !HealthDocumentLabels.Protected(d.IsHealthDocument)) return null;
        await recorder.RecordAsync(StudentDocumentRecordType, d.Id, StudentAffairsSection, SensitiveAccessAction.Download, d.StudentId, ct: ct);
        var stream = studentAffairsFiles.Store.Open(d.StoredName);
        return stream is null ? null : new ClinicFileContent(d.FileName ?? $"document.{d.Extension}", TaskAttachmentRules.ContentType(d.Extension), stream);
    }
}
