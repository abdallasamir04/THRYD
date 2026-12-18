using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ consent gate (blueprint §4.4)

/// <summary>Why a health operation is or is not covered by consent (the first failing check, in the blueprint's order).</summary>
public enum HealthConsentState
{
    Valid = 1,
    Missing = 2,
    NotGranted = 3,
    Revoked = 4,
    NotYetValid = 5,
    Expired = 6,
    ScopeMissing = 7,
}

public sealed record HealthConsentCheck(HealthConsentState State, int? ConsentId)
{
    public bool IsValid => State == HealthConsentState.Valid;
}

/// <summary>
/// The consent gate (blueprint §4.4, D2, D8): a current answer for the purpose; Granted; not revoked; not superseded; inside
/// its validity dates; and, when the operation needs one, the scope code literally stored on it. Every check is mandatory and
/// re-evaluated at each use: nothing is cached and no exception or bypass exists. A scope that is empty or holds an unknown
/// code grants nothing.
/// </summary>
public static class HealthConsentGate
{
    /// <summary>Binary (case- and accent-exact) comparison for scope matching: "staffsafetynotices" never matches.</summary>
    private const string Exact = "Latin1_General_BIN2";

    /// <summary>Current, granted, unrevoked consents for the purpose that are inside their dates on <paramref name="today"/>.</summary>
    public static IQueryable<GuardianConsent> Valid(IQueryable<GuardianConsent> q, ConsentPurpose purpose, DateOnly today) =>
        q.Where(c => c.Purpose == purpose && c.SupersededAt == null && c.Status == ConsentStatus.Granted && c.RevokedAt == null && c.RevokedOn == null
            && (c.ValidFrom == null || c.ValidFrom <= today) && (c.ValidUntil == null || c.ValidUntil >= today));

    /// <summary>Valid health-data consents (purpose 6) whose stored scope holds <paramref name="code"/> as a whole code.</summary>
    public static IQueryable<GuardianConsent> Covering(IQueryable<GuardianConsent> q, string code, DateOnly today)
    {
        if (!ConsentScopes.IsKnown(code)) return q.Where(_ => false);
        var token = ConsentScopes.Separator + code + ConsentScopes.Separator;
        return Valid(q, ConsentScopes.ScopedPurpose, today)
            .Where(c => c.Scope != null && EF.Functions.Collate(";" + c.Scope + ";", Exact).Contains(token));
    }

    public static async Task<HealthConsentCheck> CheckAsync(SchoolDbContext db, int studentId, ConsentPurpose purpose, string? requiredCode, CancellationToken ct)
    {
        var c = await db.GuardianConsents.AsNoTracking().Where(x => x.StudentId == studentId && x.Purpose == purpose && x.SupersededAt == null)
            .Select(x => new { x.Id, x.Status, x.RevokedAt, x.RevokedOn, x.ValidFrom, x.ValidUntil, x.Scope }).FirstOrDefaultAsync(ct);
        if (c is null) return new(HealthConsentState.Missing, null);
        if (c.Status == ConsentStatus.Revoked || c.RevokedAt is not null || c.RevokedOn is not null) return new(HealthConsentState.Revoked, c.Id);
        if (c.Status != ConsentStatus.Granted) return new(HealthConsentState.NotGranted, c.Id);
        var today = SchoolTime.Current.Today;
        if (c.ValidFrom is { } from && from > today) return new(HealthConsentState.NotYetValid, c.Id);
        if (c.ValidUntil is { } until && until < today) return new(HealthConsentState.Expired, c.Id);
        if (requiredCode is not null && !ConsentScopes.Covers(c.Scope, requiredCode)) return new(HealthConsentState.ScopeMissing, c.Id);
        return new(HealthConsentState.Valid, c.Id);
    }

    /// <summary>A valid health-data consent covering clinic records (conditions, clinical detail, history, medication notes).</summary>
    public static Task<HealthConsentCheck> ClinicRecordsAsync(SchoolDbContext db, int studentId, CancellationToken ct) =>
        CheckAsync(db, studentId, ConsentScopes.ScopedPurpose, ConsentScopes.ClinicRecords, ct);

    /// <summary>A valid health-data consent covering staff safety notices (D8).</summary>
    public static Task<HealthConsentCheck> StaffNoticesAsync(SchoolDbContext db, int studentId, CancellationToken ct) =>
        CheckAsync(db, studentId, ConsentScopes.ScopedPurpose, ConsentScopes.StaffSafetyNotices, ct);

    public static string Describe(HealthConsentState state, string? requiredCode = null) => state switch
    {
        HealthConsentState.Valid => "Valid",
        HealthConsentState.Missing => "No consent recorded",
        HealthConsentState.NotGranted => "Consent not granted",
        HealthConsentState.Revoked => "Consent revoked",
        HealthConsentState.NotYetValid => "Consent not valid yet",
        HealthConsentState.Expired => "Consent expired",
        HealthConsentState.ScopeMissing => requiredCode is null ? "Consent does not cover this use" : $"Consent does not cover “{ConsentScopes.Label(requiredCode)}”",
        _ => "Not recorded",
    };
}

// ============================================================================ clinic consents (purposes 6–7; purpose 4 read)

public static class ClinicConsentLabels
{
    public static string Purpose(ConsentPurpose p) => p switch
    {
        ConsentPurpose.HealthDataProcessing => "Health data processing",
        ConsentPurpose.StandingMedication => "Standing medication",
        ConsentPurpose.Vaccination => "Vaccination (reserved)",
        ConsentPurpose.EmergencyMedical => "Emergency medical procedures",
        _ => ConsentLabels.Purpose(p),
    };

    public static string Description(ConsentPurpose p) => p switch
    {
        ConsentPurpose.HealthDataProcessing => "The school clinic may process the student's health data, for the uses (scopes) the guardian agreed to.",
        ConsentPurpose.StandingMedication => "The clinic may give medicines under the school doctor's standing orders.",
        ConsentPurpose.Vaccination => "Reserved for a later phase: it cannot be recorded yet.",
        _ => ConsentLabels.Description(p),
    };

    /// <summary>The purposes the clinic records now (8 is reserved).</summary>
    public static readonly IReadOnlyList<ConsentPurpose> Recordable =
        ConsentPurposeOwnership.HealthClinic.Where(p => ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, p)).ToArray();
}

public sealed record ClinicConsentRow(int Id, ConsentPurpose Purpose, ConsentStatus Status, string GuardianName, string WordingVersion, string? WordingText,
    DateOnly? AnsweredOn, ConsentMethod? Method, string? Notes, string? RecordedBy, DateTime CreatedAt, DateOnly? ValidFrom, DateOnly? ValidUntil,
    string? Scope, DateOnly? RevokedOn, string? RevokedBy, string? RevocationReason, DateTime? SupersededAt, int? CopyFileId)
{
    public bool IsCurrent => SupersededAt is null;
}

public sealed record ClinicConsentLine(ConsentPurpose Purpose, ClinicConsentRow? Current, HealthConsentCheck Check, IReadOnlyList<ClinicConsentRow> History);

/// <summary>Purpose 4 (Student Affairs-owned), read by the clinic: the status only.</summary>
public sealed record EmergencyConsentStatus(ConsentState State, string? GuardianName, DateOnly? AnsweredOn, string? WordingVersion);

public sealed class ClinicConsentsPage
{
    public required ClinicStudent Student { get; init; }
    public required IReadOnlyList<ClinicConsentLine> Lines { get; init; }
    public required EmergencyConsentStatus Emergency { get; init; }
    public required bool CanRecord { get; init; }
    public required bool CanOpenCopies { get; init; }
    public required bool HasGuardian { get; init; }
}

public sealed class ClinicConsentForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public ConsentPurpose Purpose { get; set; } = ConsentPurpose.HealthDataProcessing;
    public int? GuardianId { get; set; }
    public ConsentStatus Status { get; set; } = ConsentStatus.Granted;
    [StringLength(GuardianConsent.WordingVersionMaxLength)] public string? WordingVersion { get; set; }
    [StringLength(GuardianConsent.WordingTextMaxLength)] public string? WordingText { get; set; }
    public DateOnly? AnsweredOn { get; set; }
    public ConsentMethod? Method { get; set; }
    [StringLength(GuardianConsent.NoteMaxLength)] public string? Notes { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }

    /// <summary>The scope codes ticked (health data processing only).</summary>
    public List<string> Scopes { get; set; } = [];
    public IFormFile? File { get; set; }

    public IReadOnlyList<(int Id, string Label)> Guardians { get; set; } = [];
    public string? Replaces { get; set; }
}

/// <summary>A student as the clinic pages show them (identity only).</summary>
public sealed record ClinicStudent(int Id, string FullName, string? ClassName, int? ClassId);

public interface IClinicConsentService
{
    Task<ClinicConsentsPage?> StudentAsync(int studentId, CancellationToken ct = default);
    Task<ClinicConsentForm?> FormAsync(int studentId, ConsentPurpose purpose, CancellationToken ct = default);
    Task FillOptionsAsync(ClinicConsentForm form, CancellationToken ct = default);
    Task<ServiceResult> RecordAsync(ClinicConsentForm form, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(int consentId, DateOnly? revokedOn, string? reason, CancellationToken ct = default);
}

/// <summary>
/// Health consents (blueprint D2, §4.4): the clinic records purposes 6 and 7 only (8 is reserved and refused) with the same
/// validation and superseding as Student Affairs (<see cref="GuardianConsentRules"/>), plus validity dates and, for purpose 6,
/// the canonical scope codes. Signed copies go to protected clinic storage. Purpose 4 is read, never written, and each read is
/// logged. Viewing needs ProfilesView; recording and revoking need ConsentsRecord. Existing consents never gain a scope.
/// </summary>
public sealed class ClinicConsentService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    IClinicFileStore store, ICurrentUser user) : IClinicConsentService
{
    public const string RecordType = "HealthConsent";
    private static readonly ConsentPurpose[] Clinic = [.. ConsentPurposeOwnership.HealthClinic];

    public async Task<ClinicConsentsPage?> StudentAsync(int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesView, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var history = await db.GuardianConsents.AsNoTracking().Where(c => c.StudentId == studentId && Clinic.Contains(c.Purpose))
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Select(c => new ClinicConsentRow(c.Id, c.Purpose, c.Status, c.Guardian.FullName, c.WordingVersion, c.WordingText, c.AnsweredOn, c.Method, c.Notes,
                c.RecordedBy, c.CreatedAt, c.ValidFrom, c.ValidUntil, c.Scope, c.RevokedOn, c.RevokedBy, c.RevocationReason, c.SupersededAt,
                db.ClinicFiles.Where(f => f.OwnerType == ClinicFileOwnerType.HealthConsent && f.OwnerId == c.Id && f.RemovedAt == null).Select(f => (int?)f.Id).FirstOrDefault()))
            .ToListAsync(ct);
        var emergency = await db.GuardianConsents.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.Purpose == ConsentPurpose.EmergencyMedical && c.SupersededAt == null)
            .Select(c => new { c.Status, c.Guardian.FullName, c.AnsweredOn, c.WordingVersion }).FirstOrDefaultAsync(ct);
        var lines = new List<ClinicConsentLine>();
        foreach (var p in Clinic)
        {
            var of = history.Where(h => h.Purpose == p).ToList();
            var check = await HealthConsentGate.CheckAsync(db, studentId, p, null, ct);
            lines.Add(new ClinicConsentLine(p, of.FirstOrDefault(h => h.IsCurrent), check, of));
        }
        await recorder.RecordAsync("Student", studentId, "Health consents", SensitiveAccessAction.View, studentId, ct: ct);
        await recorder.RecordAsync("Student", studentId, "Emergency medical consent (Student Affairs)", SensitiveAccessAction.View, studentId, ct: ct);
        return new ClinicConsentsPage
        {
            Student = student, Lines = lines,
            Emergency = emergency is null ? new(ConsentState.Missing, null, null, null)
                : new(ConsentLabels.StateOf(emergency.Status), emergency.FullName, emergency.AnsweredOn, emergency.WordingVersion),
            CanRecord = await clinic.HasAsync(ClinicPermission.ConsentsRecord, ct),
            CanOpenCopies = await clinic.HasAsync(ClinicPermission.HealthDocumentsOpen, ct),
            HasGuardian = await db.StudentGuardians.AnyAsync(l => l.StudentId == studentId && l.EndedAt == null, ct),
        };
    }

    public async Task<ClinicConsentForm?> FormAsync(int studentId, ConsentPurpose purpose, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ConsentsRecord, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null || !ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, purpose)) return null;
        var form = new ClinicConsentForm
        {
            StudentId = studentId, StudentName = student.FullName, Purpose = purpose, AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper,
            // The wording version last used for this purpose: a starting value only.
            WordingVersion = await db.GuardianConsents.AsNoTracking().Where(c => c.Purpose == purpose).OrderByDescending(c => c.Id).Select(c => c.WordingVersion).FirstOrDefaultAsync(ct),
        };
        await FillOptionsAsync(form, ct);
        return form;
    }

    public async Task FillOptionsAsync(ClinicConsentForm form, CancellationToken ct = default)
    {
        form.Guardians = await GuardianConsentRules.GuardianOptionsAsync(db, form.StudentId, ct);
        form.Replaces = await GuardianConsentRules.ReplacesAsync(db, form.StudentId, form.Purpose, ct);
    }

    public async Task<ServiceResult> RecordAsync(ClinicConsentForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ConsentsRecord, ct);
        var student = await ClinicStudents.FindAsync(db, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var result = new ServiceResult();
        if (form.Purpose == ConsentPurpose.Vaccination)
            result.AddError(nameof(form.Purpose), "Vaccination consent is reserved for a later phase and cannot be recorded yet.");
        else if (!ConsentPurposeOwnership.Recordable(ErpModule.HealthClinic, form.Purpose))
            result.AddError(nameof(form.Purpose), "Choose Health data processing or Standing medication.");
        var version = await GuardianConsentRules.ValidateAnswerAsync(db, result, form.StudentId, form.GuardianId, form.Status, form.WordingVersion, form.AnsweredOn, form.Method, ct);
        if (form.ValidFrom is { } vf && form.ValidUntil is { } vu && vf > vu) result.AddError(nameof(form.ValidUntil), "The end of validity must be on or after its start.");
        string? scope = null;
        var codes = form.Scopes ?? [];
        if (form.Purpose == ConsentScopes.ScopedPurpose)
        {
            var check = ConsentScopes.Validate(codes);
            if (!check.Valid) result.AddError(nameof(form.Scopes), check.Error!);
            else scope = check.Canonical;
        }
        else if (codes.Count > 0) result.AddError(nameof(form.Scopes), "This purpose has no scopes.");
        if (!result.Succeeded) return result;
        var answered = form.Status != ConsentStatus.Requested;

        // The signed copy, checked and encrypted before anything is saved.
        Stored? copy = null;
        if (form.File is { } file)
        {
            var (stored, error) = await ClinicUploads.SaveAsync(store, file, ct);
            if (error is not null) return ServiceResult.Fail(nameof(form.File), error);
            copy = stored;
        }

        var consent = new GuardianConsent
        {
            StudentId = form.StudentId, GuardianId = form.GuardianId!.Value, Purpose = form.Purpose, Status = form.Status, WordingVersion = version!,
            WordingText = SaText.Clean(form.WordingText, GuardianConsent.WordingTextMaxLength), AnsweredOn = form.AnsweredOn,
            Method = answered ? form.Method : form.Method is { } mm && Enum.IsDefined(mm) ? mm : null, Notes = SaText.Clean(form.Notes, GuardianConsent.NoteMaxLength),
            RecordedBy = user.AccountName(), RecordedByStaffId = user.StaffId, ValidFrom = form.ValidFrom, ValidUntil = form.ValidUntil, Scope = scope,
        };
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var previous = await GuardianConsentRules.SupersedeAndAddAsync(db, consent, ct);
            if (copy is not null)
                db.ClinicFiles.Add(copy.ToFile(ClinicFileOwnerType.HealthConsent, consent.Id, form.StudentId, null, null, null, user));
            var guardianName = await db.Guardians.Where(g => g.Id == consent.GuardianId).Select(g => g.FullName).FirstAsync(ct);
            var scopes = ConsentScopes.Parse(scope).Codes;
            var summary = $"{ClinicConsentLabels.Purpose(consent.Purpose)}: {ConsentLabels.State(ConsentLabels.StateOf(consent.Status))} by {guardianName} · wording {consent.WordingVersion}"
                + (scopes.Count > 0 ? $" · scope: {string.Join(", ", scopes.Select(ConsentScopes.Label))}" : "")
                + (previous is null ? "" : $" · replaces the answer of {previous.CreatedAt:d MMM yyyy}");
            activity.Add(ErpModule.HealthClinic, RecordType, consent.Id, previous is null ? "Recorded" : "Replaced", summary);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (copy is not null) store.DeleteUnsaved(copy.StoredName);
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "Someone else recorded an answer for this purpose at the same time. Reload the page and try again.");
        }
        catch
        {
            if (copy is not null) store.DeleteUnsaved(copy.StoredName);
            throw;
        }
        return ServiceResult.Ok(consent.Id);
    }

    public async Task<ServiceResult> RevokeAsync(int consentId, DateOnly? revokedOn, string? reason, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ConsentsRecord, ct);
        var c = await db.GuardianConsents.Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == consentId, ct);
        if (c is null || !ConsentPurposeOwnership.Owns(ErpModule.HealthClinic, c.Purpose)) return ServiceResult.Fail("", "This consent no longer exists.");
        var revoked = GuardianConsentRules.Revoke(c, revokedOn, reason, user.AccountName());
        if (!revoked.Succeeded) return revoked;
        activity.Add(ErpModule.HealthClinic, RecordType, c.Id, "Revoked",
            $"{ClinicConsentLabels.Purpose(c.Purpose)}: revoked by {c.Guardian.FullName} on {c.RevokedOn:d MMM yyyy} · {c.RevocationReason}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this consent. Reload the page."); }
        return ServiceResult.Ok(c.Id);
    }
}

// ============================================================================ shared helpers

public static class ClinicStudents
{
    public static Task<ClinicStudent?> FindAsync(SchoolDbContext db, int studentId, CancellationToken ct) =>
        db.Students.AsNoTracking().Where(s => s.Id == studentId)
            .Select(s => new ClinicStudent(s.Id, s.FullName, s.SchoolClass.Name, s.SchoolClassId)).FirstOrDefaultAsync(ct);
}

/// <summary>A file saved encrypted in clinic storage whose row is not saved yet.</summary>
public sealed record Stored(string StoredName, int KeyVersion, string Sha256, long Length, string FileName, string Extension)
{
    public ClinicFile ToFile(ClinicFileOwnerType type, int? ownerId, int? studentId, int? applicationId, int? documentTypeId, string? note, ICurrentUser user) => new()
    {
        OwnerType = type, OwnerId = ownerId, StudentId = studentId, ApplicationId = applicationId, DocumentTypeId = documentTypeId,
        FileName = FileName, Extension = Extension, SizeBytes = Length, StoredName = StoredName, Sha256 = Sha256, KeyVersion = KeyVersion, Note = note,
        UploadedAt = SchoolTime.Current.UtcNow, UploadedBy = ModuleActivityLog.Cut(user.AccountName(), ClinicFile.ActorMaxLength), UploadedByStaffId = user.StaffId,
    };
}

/// <summary>Upload checks for clinic storage: the student-document rules (PDF, PNG, JPG; 15 MB; content matches the type).</summary>
public static class ClinicUploads
{
    public static async Task<(Stored? File, string? Error)> SaveAsync(IClinicFileStore store, IFormFile file, CancellationToken ct)
    {
        var extension = TaskAttachmentRules.ExtensionOf(file.FileName);
        if (!StudentDocumentFiles.Allowed.Contains(extension)) return (null, "Upload a PDF, PNG or JPG file.");
        if (file.Length == 0) return (null, "The file is empty.");
        if (file.Length > StudentDocumentFiles.MaxBytes) return (null, "The file is larger than 15 MB.");
        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        if (buffer.Length == 0) return (null, "The file is empty.");
        var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 2048));
        if (TaskAttachmentRules.CheckContent(extension, head, buffer) is { } bad) return (null, bad);
        buffer.Position = 0;
        var saved = await store.SaveAsync(buffer, ct);
        var name = TaskAttachmentRules.CleanName(file.FileName, extension);
        if (name.Length > ClinicFile.FileNameMaxLength) name = name[^ClinicFile.FileNameMaxLength..];
        return (new Stored(saved.StoredName, saved.KeyVersion, saved.Sha256, saved.Length, name, extension), null);
    }
}
