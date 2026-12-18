using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// Removes metadata from JPEG and PNG images without re-encoding them: EXIF (including GPS and camera serials), XMP, IPTC,
/// comments and text chunks. Pixel data is untouched. The page re-draws camera photos on a canvas first, which also applies
/// the orientation; this is the server's own guarantee for every upload.
/// </summary>
public static class ImageMetadata
{
    public static byte[]? Strip(byte[] data, string extension) => extension switch
    {
        "jpg" or "jpeg" => StripJpeg(data),
        "png" => StripPng(data),
        _ => null,
    };

    public static byte[]? StripJpeg(byte[] d)
    {
        if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return null;
        using var o = new MemoryStream(d.Length);
        o.WriteByte(0xFF);
        o.WriteByte(0xD8);
        var i = 2;
        while (i + 4 <= d.Length)
        {
            if (d[i] != 0xFF) return null;
            var marker = d[i + 1];
            if (marker == 0xFF) { i++; continue; }   // fill byte
            if (marker == 0xDA)
            {
                // Start of scan: the rest is image data (and later markers inside it are part of the compressed stream).
                o.Write(d, i, d.Length - i);
                return o.ToArray();
            }
            if (marker is 0x01 or (>= 0xD0 and <= 0xD7)) { o.Write(d, i, 2); i += 2; continue; }
            var length = (d[i + 2] << 8) | d[i + 3];
            if (length < 2 || i + 2 + length > d.Length) return null;
            // Keep APP0 (JFIF) and APP14 (Adobe colour transform); drop APP1–APP13, APP15 (EXIF, XMP, ICC-with-metadata, IPTC) and comments.
            var drop = marker is (>= 0xE1 and <= 0xED) or 0xEF or 0xFE;
            if (!drop) o.Write(d, i, 2 + length);
            i += 2 + length;
        }
        return null;
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly HashSet<string> PngDropped = ["eXIf", "tEXt", "iTXt", "zTXt", "tIME"];

    public static byte[]? StripPng(byte[] d)
    {
        if (d.Length < 8 || !d.AsSpan(0, 8).SequenceEqual(PngSignature)) return null;
        using var o = new MemoryStream(d.Length);
        o.Write(PngSignature);
        var i = 8;
        while (i + 12 <= d.Length)
        {
            var length = (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
            if (length < 0 || i + 12 + (long)length > d.Length) return null;
            var type = System.Text.Encoding.ASCII.GetString(d, i + 4, 4);
            if (!PngDropped.Contains(type)) o.Write(d, i, 12 + length);
            i += 12 + length;
            if (type == "IEND") return o.ToArray();
        }
        return null;
    }
}

public sealed class PhotoUploadForm
{
    public ClinicAttachmentCategory Category { get; set; } = ClinicAttachmentCategory.Wound;
    public string? Description { get; set; }
    public int? InjuryReportId { get; set; }
    public string? EmergencyReason { get; set; }
}

public sealed record PhotoRow(int Id, ClinicAttachmentCategory Category, string? Description, DateTime CapturedAt, string? By, bool EmergencyBasis, DateOnly RetainUntil, bool LegalHold,
    DateTime? RemovedAt, string? RemovedReason, DateTime? DestroyedAt, long SizeBytes, string Extension);

public sealed class VisitPhotosPage
{
    public required CareHeader Visit { get; init; }
    public required IReadOnlyList<PhotoRow> Photos { get; init; }
    public bool ConsentCoversPhotos { get; init; }
    public string ConsentText { get; init; } = "";
    public bool CanCapture { get; init; }
    public bool CanView { get; init; }
    public bool CanManage { get; init; }
    public int RetentionYears { get; init; }
    public IReadOnlyList<(int Id, string Label)> Injuries { get; init; } = [];
}

public interface IClinicPhotoService
{
    Task<VisitPhotosPage?> PageAsync(int visitId, CancellationToken ct = default);
    Task<ServiceResult> UploadAsync(int visitId, PhotoUploadForm form, IFormFile? file, CancellationToken ct = default);
    Task<(Stream Content, string ContentType, string FileName)?> OpenAsync(int photoId, bool download, CancellationToken ct = default);
    Task<ServiceResult> RemoveAsync(int photoId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> SetLegalHoldAsync(int photoId, bool hold, string? reason, CancellationToken ct = default);

    /// <summary>Securely deletes the files of photos past retention without a legal hold (rows stay). Returns how many.</summary>
    Task<int> DestroyExpiredAsync(CancellationToken ct = default);
}

public sealed class ClinicPhotoService(ClinicDayKit kit, IClinicFileStore store) : IClinicPhotoService
{
    public const string RecordType = "ClinicAttachment";
    private const string Table = "ClinicAttachments";

    /// <summary>Default retention for medical photos when the school has not set one (years after capture). Documented choice.</summary>
    public const int DefaultRetentionYears = 5;
    public const string RetentionSettingKey = "HealthClinic.PhotoRetentionYears";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    private async Task<int> RetentionYearsAsync(CancellationToken ct)
    {
        var raw = await Db.Settings.AsNoTracking().Where(s => s.Key == RetentionSettingKey).Select(s => s.Value).FirstOrDefaultAsync(ct);
        return int.TryParse(raw, out var y) && y is >= 1 and <= 30 ? y : DefaultRetentionYears;
    }

    public async Task<VisitPhotosPage?> PageAsync(int visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.PhotosCapture, ClinicPermission.PhotosView, ClinicPermission.PhotosManage);
        var header = await CareHeaders.LoadAsync(kit, visitId, ct);
        if (header is null) return null;
        var canView = await kit.Clinic.HasAnyAsync(ct, ClinicPermission.PhotosView, ClinicPermission.PhotosManage);
        var consent = await HealthConsentGate.CheckAsync(Db, header.StudentId, ConsentScopes.ScopedPurpose, ConsentScopes.MedicalPhotographs, ct);
        var rows = (await Db.ClinicAttachments.AsNoTracking().Where(a => a.VisitId == visitId).OrderBy(a => a.CapturedAt)
                .Select(a => new { a, a.File.SizeBytes, a.File.Extension }).ToListAsync(ct))
            .Select(x => new PhotoRow(x.a.Id, x.a.Category, canView ? kit.Open(x.a.Description, Table, nameof(x.a.Description), x.a.RecordKey) : null, x.a.CapturedAt, x.a.UploadedBy,
                x.a.EmergencyBasis, x.a.RetainUntil, x.a.LegalHold, x.a.RemovedAt, x.a.RemovedReason, x.a.DestroyedAt, x.SizeBytes, x.Extension)).ToList();
        await kit.Recorder.RecordAsync(ClinicVisitService.RecordType, visitId, "Visit photos (list)", SensitiveAccessAction.View, header.StudentId, ct: ct);
        return new VisitPhotosPage
        {
            Visit = header, Photos = rows, ConsentCoversPhotos = consent.IsValid, ConsentText = HealthConsentGate.Describe(consent.State, ConsentScopes.MedicalPhotographs),
            CanCapture = header.IsOpen && await kit.Clinic.HasAsync(ClinicPermission.PhotosCapture, ct), CanView = canView,
            CanManage = await kit.Clinic.HasAsync(ClinicPermission.PhotosManage, ct), RetentionYears = await RetentionYearsAsync(ct),
            Injuries = (await Db.InjuryReports.AsNoTracking().Where(r => r.ClinicVisitId == visitId).Select(r => new { r.Id, r.Number }).ToListAsync(ct)).Select(r => (r.Id, r.Number)).ToList(),
        };
    }

    public async Task<ServiceResult> UploadAsync(int visitId, PhotoUploadForm form, IFormFile? file, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.PhotosCapture, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!Enum.IsDefined(form.Category)) return ServiceResult.Fail(nameof(form.Category), "Choose what the photo shows.");
        if (file is null || file.Length == 0) return ServiceResult.Fail("file", "Take or choose a photo.");
        var extension = TaskAttachmentRules.ExtensionOf(file.FileName);
        if (extension is not ("jpg" or "jpeg" or "png")) return ServiceResult.Fail("file", "Upload a JPG or PNG photo.");
        if (file.Length > StudentDocumentFiles.MaxBytes) return ServiceResult.Fail("file", "The photo is larger than 15 MB.");

        // Consent: the guardian's health-data consent must cover medical photographs. Without it, only during a declared
        // emergency, with a recorded reason (documenting an injury for the hospital), and the photo is flagged.
        var consent = await HealthConsentGate.CheckAsync(Db, v.StudentId, ConsentScopes.ScopedPurpose, ConsentScopes.MedicalPhotographs, ct);
        var emergencyReason = SaText.Clean(form.EmergencyReason, ClinicAttachment.TextMaxLength);
        var emergency = false;
        if (!consent.IsValid)
        {
            if (v.Urgency != ClinicUrgency.Emergency || v.EmergencyDeclaredAt is null || v.EmergencyClosedAt is not null)
                return ServiceResult.Fail("", $"Photos need the guardian's consent to medical photographs ({HealthConsentGate.Describe(consent.State, ConsentScopes.MedicalPhotographs)}). Outside a declared emergency no photo is taken.");
            if (emergencyReason is null) return ServiceResult.Fail(nameof(form.EmergencyReason), "No photo consent: in this emergency, give the reason the photo is needed now.");
            emergency = true;
        }
        if (form.InjuryReportId is { } rid && !await Db.InjuryReports.AnyAsync(r => r.Id == rid && r.ClinicVisitId == v.Id, ct))
            return ServiceResult.Fail(nameof(form.InjuryReportId), "Choose an injury report of this visit.");

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var raw = buffer.ToArray();
        if (TaskAttachmentRules.CheckContent(extension, raw.AsSpan(0, Math.Min(raw.Length, 2048)), buffer) is { } bad) return ServiceResult.Fail("file", bad);
        var clean = ImageMetadata.Strip(raw, extension);
        if (clean is null) return ServiceResult.Fail("file", "The image could not be read. Take the photo again.");
        await using var cleanStream = new MemoryStream(clean, writable: false);
        var saved = await store.SaveAsync(cleanStream, ct);
        var now = SchoolTime.Current.UtcNow;
        var category = ClinicDayLabels.Attachment(form.Category).ToLowerInvariant().Replace(' ', '-');
        try
        {
            await using var tx = await Db.Database.BeginTransactionAsync(ct);
            var stored = new Stored(saved.StoredName, saved.KeyVersion, saved.Sha256, saved.Length, $"{v.Number}-{category}.{extension}", extension);
            var row = stored.ToFile(ClinicFileOwnerType.InjuryPhoto, null, v.StudentId, null, null, null, kit.User);
            Db.ClinicFiles.Add(row);
            await Db.SaveChangesAsync(ct);
            var a = new ClinicAttachment
            {
                VisitId = v.Id, StudentId = v.StudentId, InjuryReportId = form.InjuryReportId, FileId = row.Id, Category = form.Category, CapturedAt = now,
                UploadedByStaffId = kit.User.StaffId, UploadedBy = kit.Actor(), EmergencyBasis = emergency,
                RetainUntil = SchoolTime.Current.Today.AddYears(await RetentionYearsAsync(ct)), CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
            };
            a.Description = kit.Seal(SaText.Clean(form.Description, ClinicAttachment.TextMaxLength), Table, nameof(a.Description), a.RecordKey);
            a.EmergencyReason = kit.Seal(emergency ? emergencyReason : null, Table, nameof(a.EmergencyReason), a.RecordKey);
            Db.ClinicAttachments.Add(a);
            await Db.SaveChangesAsync(ct);
            row.OwnerId = a.Id;
            kit.Event(v, ClinicVisitEventKind.PhotoAdded, $"Photo added ({ClinicDayLabels.Attachment(form.Category)}){(emergency ? " · emergency basis, no photo consent" : "")}");
            kit.Activity.Add(ErpModule.HealthClinic, RecordType, a.Id, "Photo added", ClinicDayLabels.Attachment(form.Category));
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await kit.Recorder.RecordAsync(RecordType, a.Id, "Medical photo captured", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
            return ServiceResult.Ok(a.Id);
        }
        catch
        {
            Db.ChangeTracker.Clear();
            store.DeleteUnsaved(saved.StoredName);
            throw;
        }
    }

    public async Task<(Stream Content, string ContentType, string FileName)?> OpenAsync(int photoId, bool download, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.PhotosView, ClinicPermission.PhotosManage);
        var a = await Db.ClinicAttachments.AsNoTracking().Include(x => x.File).FirstOrDefaultAsync(x => x.Id == photoId, ct);
        if (a is null || a.RemovedAt is not null || a.DestroyedAt is not null) return null;
        var stream = await store.OpenAsync(a.File.StoredName, a.File.Sha256, ct);
        if (stream is null) return null;
        // Every view and download is logged against the student.
        await kit.Recorder.RecordAsync(RecordType, a.Id, download ? "Medical photo downloaded" : "Medical photo viewed",
            download ? SensitiveAccessAction.Download : SensitiveAccessAction.View, a.StudentId, ct: ct);
        return (stream, a.File.Extension == "png" ? "image/png" : "image/jpeg", a.File.FileName);
    }

    public async Task<ServiceResult> RemoveAsync(int photoId, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.PhotosManage, ct);
        var a = await Db.ClinicAttachments.Include(x => x.File).FirstOrDefaultAsync(x => x.Id == photoId, ct);
        if (a is null || a.RemovedAt is not null) return ServiceResult.Fail("", "This photo is already removed.");
        if (a.LegalHold) return ServiceResult.Fail("", "This photo is under a legal hold: release the hold first (with the reason).");
        var clean = SaText.Clean(reason, 300);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason the photo is removed.");
        var now = SchoolTime.Current.UtcNow;
        a.RemovedAt = now;
        a.RemovedBy = kit.Actor();
        a.RemovedReason = clean;
        a.UpdatedBy = kit.Actor();
        a.File.RemovedAt = now;
        a.File.RemovedBy = kit.Actor();
        a.File.RemovedReason = ModuleActivityLog.Cut(clean, ClinicFile.NoteMaxLength);
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, a.Id, "Photo removed", clean);
        await Db.SaveChangesAsync(ct);
        await kit.Recorder.RecordAsync(RecordType, a.Id, "Medical photo removed", SensitiveAccessAction.Edit, a.StudentId, reason: clean, ct: ct);
        return ServiceResult.Ok(a.Id);
    }

    public async Task<ServiceResult> SetLegalHoldAsync(int photoId, bool hold, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.PhotosManage, ct);
        var a = await Db.ClinicAttachments.FirstOrDefaultAsync(x => x.Id == photoId, ct);
        if (a is null || a.DestroyedAt is not null) return ServiceResult.Fail("", "This photo no longer exists.");
        var clean = SaText.Clean(reason, 300);
        if (clean is null) return ServiceResult.Fail("reason", hold ? "Give the reason for the legal hold." : "Give the reason the hold is released.");
        a.LegalHold = hold;
        a.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, a.Id, hold ? "Legal hold set" : "Legal hold released", clean);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(a.Id);
    }

    public async Task<int> DestroyExpiredAsync(CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.PhotosManage, ct);
        var today = SchoolTime.Current.Today;
        var due = await Db.ClinicAttachments.Include(a => a.File).Where(a => a.DestroyedAt == null && !a.LegalHold && a.RetainUntil < today).Take(200).ToListAsync(ct);
        var n = 0;
        foreach (var a in due)
        {
            await store.DestroyAsync(a.File.StoredName, ct);
            a.DestroyedAt = SchoolTime.Current.UtcNow;
            a.RemovedAt ??= a.DestroyedAt;
            a.RemovedBy ??= kit.Actor();
            a.RemovedReason ??= "Retention period ended";
            a.File.RemovedAt ??= a.DestroyedAt;
            a.File.RemovedReason ??= "Retention period ended: file securely deleted";
            a.UpdatedBy = kit.Actor();
            kit.Activity.Add(ErpModule.HealthClinic, RecordType, a.Id, "Photo file destroyed", "Retention period ended");
            n++;
        }
        await Db.SaveChangesAsync(ct);
        return n;
    }
}
