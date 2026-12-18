using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

public static class SickLeaveStatusLabels
{
    public static string Status(SickLeaveStatus s) => s switch
    {
        SickLeaveStatus.Received => "Received",
        SickLeaveStatus.Accepted => "Accepted",
        SickLeaveStatus.Rejected => "Rejected",
        SickLeaveStatus.Withdrawn => "Withdrawn",
        _ => HealthLabels.NotRecorded,
    };

    public static string Channel(CertificateChannel c) => c switch
    {
        CertificateChannel.StudentAffairsDesk => "Student Affairs desk",
        CertificateChannel.Clinic => "Clinic",
        _ => "Other",
    };
}

public sealed class SickLeaveIntakeForm
{
    public int? StudentId { get; set; }
    public int? ClinicVisitId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public CertificateIssuerType? IssuerType { get; set; }
    [StringLength(SickLeaveCertificate.IssuerMaxLength)] public string? IssuerName { get; set; }
    [StringLength(SickLeaveCertificate.CertificateNumberMaxLength)] public string? CertificateNumber { get; set; }
    public CertificateChannel? Channel { get; set; }
    public IFormFile? File { get; set; }
}

public sealed record SickLeaveRow(int Id, string Number, int StudentId, string StudentName, string? ClassName, DateTime ReceivedAt, SickLeaveStatus Status,
    DateOnly? FromDate, DateOnly? ToDate, bool? Late);

public sealed class SickLeaveListPage
{
    public required IReadOnlyList<SickLeaveRow> Rows { get; init; }

    /// <summary>Intake only (SickLeaveReceive without SickLeaveReview): the list shows what was received, never its content.</summary>
    public required bool IntakeOnly { get; init; }
    public required bool CanReceive { get; init; }
}

public sealed class SickLeaveIntakePage
{
    public required SickLeaveIntakeForm Form { get; init; }
    public ClinicStudent? Student { get; init; }
    public required IReadOnlyList<ClinicSearchRow> Results { get; init; }
    public string? Term { get; init; }
}

public sealed class SickLeavePage
{
    public required SickLeaveCertificate Certificate { get; init; }
    public required ClinicStudent Student { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
    public string? ExcuseState { get; init; }
    public string? FileName { get; init; }
    public required string Version { get; init; }
}

public interface IClinicSickLeaveService
{
    Task<SickLeaveListPage> ListAsync(CancellationToken ct = default);
    Task<SickLeaveIntakePage> IntakePageAsync(int? studentId, string? term, SickLeaveIntakeForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> ReceiveAsync(SickLeaveIntakeForm form, CancellationToken ct = default);
    Task<SickLeavePage?> GetAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> DecideAsync(int id, bool accept, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> WithdrawAsync(int id, string? reason, string? version, CancellationToken ct = default);
    Task<(Stream Content, string FileName, string ContentType)?> FileAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Sick-leave certificates (blueprint §4.8, §7 E; D3). Intake (SickLeaveReceive) records the certificate and its scan (an
/// encrypted clinic file) and cannot open it again; review (SickLeaveReview) sees it, with warnings for a late submission or
/// an issuer not on the school's list (only when those settings exist; the reviewer decides). Acceptance asks Attendance for a
/// Pending attendance excuse: nothing is excused on upload, no attendance record is changed and approval stays with Attendance.
/// One live excuse per certificate (database index). The certificate holds no diagnosis.
/// </summary>
public sealed class ClinicSickLeaveService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicHistory history, ICurrentUser user, ISerialNumberService serials, IClinicFileStore store, IClinicSettingsService settings,
    IClinicWorkflowStore? workflow = null, IAttendanceAlertService? alerts = null) : IClinicSickLeaveService
{
    private readonly IClinicWorkflowStore _workflow = workflow ?? new ClinicWorkflowStore(db);
    private readonly IAttendanceAlertService _alerts = alerts ?? new AttendanceAlertService(db, user);

    public const string RecordType = "SickLeaveCertificate";
    public const string Series = "SLC";
    public const string StaleMessage = "Someone else changed this certificate. Reload the page and try again.";

    public async Task<SickLeaveListPage> ListAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, ClinicPermission.SickLeaveReceive, ClinicPermission.SickLeaveReview);
        var review = await clinic.HasAsync(ClinicPermission.SickLeaveReview, ct);
        var q = db.SickLeaveCertificates.AsNoTracking();
        // Intake only: just what this person received, and only while it is waiting.
        if (!review) q = q.Where(c => c.Status == SickLeaveStatus.Received && c.ReceivedByStaffId == user.StaffId && user.StaffId != null);
        var rows = await q.OrderByDescending(c => c.ReceivedAt).Take(200)
            .Select(c => new SickLeaveRow(c.Id, c.Number, c.StudentId, c.Student.FullName, c.Student.SchoolClass != null ? c.Student.SchoolClass.Name : null, c.ReceivedAt, c.Status,
                review ? c.FromDate : null, review ? c.ToDate : null, review ? c.LateSubmission : null)).ToListAsync(ct);
        await recorder.RecordAsync("SickLeaveList", 0, "Sick-leave certificates", SensitiveAccessAction.View, null, ct: ct);
        return new SickLeaveListPage { Rows = rows, IntakeOnly = !review, CanReceive = await clinic.HasAsync(ClinicPermission.SickLeaveReceive, ct) };
    }

    public async Task<SickLeaveIntakePage> IntakePageAsync(int? studentId, string? term, SickLeaveIntakeForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReceive, ct);
        var form = posted ?? new SickLeaveIntakeForm { StudentId = studentId, Channel = CertificateChannel.StudentAffairsDesk };
        var student = form.StudentId is { } sid ? await ClinicStudents.FindAsync(db, sid, ct) : null;
        var clean = TextNormalizer.CleanText(term);
        var results = new List<ClinicSearchRow>();
        if (student is null && clean.Length > 0)
            results = await db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active && s.FullName.Contains(clean)).OrderBy(s => s.FullName).Take(30)
                .Select(s => new ClinicSearchRow(s.Id, s.FullName, s.SchoolClass.Name, s.ListNumber, null)).ToListAsync(ct);
        return new SickLeaveIntakePage { Form = form, Student = student, Results = results, Term = clean.Length == 0 ? null : clean };
    }

    public async Task<ServiceResult> ReceiveAsync(SickLeaveIntakeForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReceive, ct);
        var result = new ServiceResult();
        if (form.StudentId is not { } sid || !await db.Students.AnyAsync(s => s.Id == sid, ct)) return ServiceResult.Fail(nameof(form.StudentId), "Choose the student.");
        if (form.FromDate is null || form.ToDate is null) result.AddError(nameof(form.FromDate), "Enter the first and last day of the sick leave.");
        else if (form.ToDate < form.FromDate) result.AddError(nameof(form.ToDate), "The last day is before the first day.");
        if (form.IssuerType is not { } it || !Enum.IsDefined(it)) result.AddError(nameof(form.IssuerType), "Choose who issued the certificate.");
        var issuer = SaText.Clean(form.IssuerName, SickLeaveCertificate.IssuerMaxLength);
        if (issuer is null) result.AddError(nameof(form.IssuerName), "Enter the issuer's name as printed.");
        if (form.Channel is not { } ch || !Enum.IsDefined(ch)) result.AddError(nameof(form.Channel), "Say where the certificate was handed in.");
        var number = SaText.Clean(form.CertificateNumber, SickLeaveCertificate.CertificateNumberMaxLength);
        if (number is not null && await db.SickLeaveCertificates.AnyAsync(c => c.StudentId == sid && c.CertificateNumber == number
                && (c.Status == SickLeaveStatus.Received || c.Status == SickLeaveStatus.Accepted), ct))
            result.AddError(nameof(form.CertificateNumber), "This certificate number is already recorded for the student.");
        if (form.ClinicVisitId is { } vid && !await db.ClinicVisits.AnyAsync(v => v.Id == vid && v.StudentId == sid, ct))
            result.AddError(nameof(form.ClinicVisitId), "The visit is not this student's.");
        if (!result.Succeeded) return result;

        var config = await settings.GetAsync(ct);
        var today = SchoolTime.Current.Today;
        var cert = new SickLeaveCertificate
        {
            StudentId = sid, ClinicVisitId = form.ClinicVisitId, FromDate = form.FromDate!.Value, ToDate = form.ToDate!.Value, IssuerType = form.IssuerType!.Value,
            IssuerName = issuer!, CertificateNumber = number, ReceivedAt = SchoolTime.Current.UtcNow, ReceivedByStaffId = user.StaffId, ReceivedBy = history.Actor(),
            ReceivedChannel = form.Channel!.Value,
            // A warning for the reviewer only when the school set a deadline (never an automatic rejection).
            LateSubmission = config.SickLeaveDeadlineDays is { } days && today > form.ToDate!.Value.AddDays(days),
            CreatedBy = history.Actor(), UpdatedBy = history.Actor(),
        };
        Stored? copy = null;
        if (form.File is { Length: > 0 } file)
        {
            var (stored, error) = await ClinicUploads.SaveAsync(store, file, ct);
            if (error is not null) return ServiceResult.Fail(nameof(form.File), error);
            copy = stored;
        }
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            cert.Number = await serials.NextAsync(Series, today.Year, ct);
            db.SickLeaveCertificates.Add(cert);
            await db.SaveChangesAsync(ct);
            if (copy is not null)
            {
                var f = copy.ToFile(ClinicFileOwnerType.Certificate, cert.Id, sid, null, null, null, user);
                db.ClinicFiles.Add(f);
                await db.SaveChangesAsync(ct);
                cert.FileId = f.Id;
            }
            history.Add(sid, RecordType, cert.Id, "Certificate", HealthRecordChangeKind.Created, null, "Received");
            activity.Add(ErpModule.HealthClinic, RecordType, cert.Id, "Received", $"{cert.Number} · {SickLeaveStatusLabels.Channel(cert.ReceivedChannel)}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (copy is not null) store.DeleteUnsaved(copy.StoredName);
            db.ChangeTracker.Clear();
            return ServiceResult.Fail(nameof(form.CertificateNumber), "This certificate is already recorded for the student.");
        }
        catch
        {
            if (copy is not null) store.DeleteUnsaved(copy.StoredName);
            throw;
        }
        await recorder.RecordAsync(RecordType, cert.Id, "Sick-leave certificate (received)", SensitiveAccessAction.Edit, sid, ct: ct);
        return ServiceResult.Ok(cert.Id);
    }

    public async Task<SickLeavePage?> GetAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReview, ct);
        var c = await db.SickLeaveCertificates.AsNoTracking().Include(x => x.File).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return null;
        var config = await settings.GetAsync(ct);
        var warnings = new List<string>();
        if (c.LateSubmission) warnings.Add($"Handed in after the school's deadline of {config.SickLeaveDeadlineDays} days.");
        if (config.IssuersConfigured && !config.AcceptedIssuers.Contains(c.IssuerType)) warnings.Add($"{SickLeaveLabels.Issuer(c.IssuerType)} is not on the school's list of accepted issuers.");
        if (await db.SickLeaveCertificates.AnyAsync(o => o.Id != c.Id && o.StudentId == c.StudentId && o.Status == SickLeaveStatus.Accepted && o.FromDate <= c.ToDate && o.ToDate >= c.FromDate, ct))
            warnings.Add("Another accepted certificate covers some of these days.");
        var excuse = await db.AttendanceExcuses.AsNoTracking()
            .Where(e => e.SupportingReferenceType == AttendanceExcuse.SickLeaveReference && e.SupportingReferenceId == c.Id).OrderByDescending(e => e.Id)
            .Select(e => (AttendanceExcuseStatus?)e.Status).FirstOrDefaultAsync(ct);
        await recorder.RecordAsync(RecordType, id, "Sick-leave certificate", SensitiveAccessAction.View, c.StudentId, ct: ct);
        return new SickLeavePage
        {
            Certificate = c, Student = (await ClinicStudents.FindAsync(db, c.StudentId, ct))!, Warnings = warnings, FileName = c.File?.FileName,
            ExcuseState = excuse is { } s ? AttendanceExcuseLabels.Status(s) : null, Version = SaVersion.Encode(c.RowVersion),
        };
    }

    public async Task<ServiceResult> DecideAsync(int id, bool accept, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReview, ct);
        var c = await db.SickLeaveCertificates.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return ServiceResult.Fail("", "This certificate no longer exists.");
        if (c.Status != SickLeaveStatus.Received) return ServiceResult.Fail("", "This certificate was already decided.");
        if (!SaVersion.Expect(db, c, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        var clean = SaText.Clean(reason, SickLeaveCertificate.ReasonMaxLength);
        if (!accept && clean is null) return ServiceResult.Fail("reason", "Give the reason the certificate is not accepted.");
        c.Status = accept ? SickLeaveStatus.Accepted : SickLeaveStatus.Rejected;
        c.DecisionReason = clean;
        c.ReviewedAt = SchoolTime.Current.UtcNow;
        c.ReviewedBy = history.Actor();
        c.ReviewedByStaffId = user.StaffId;
        c.UpdatedBy = history.Actor();
        // O6 (owner's setting, Settings → Workflows): the excuse waits for the Super Admin, or is approved with the certificate.
        var approveNow = accept && (await _workflow.GetAsync(ct)).ExcuseMode == ExcuseApprovalMode.ApproveOnAcceptance;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            if (accept)
            {
                // Attendance's own record: dates, reason category and the reference only.
                var now = SchoolTime.Current.UtcNow;
                db.AttendanceExcuses.Add(new AttendanceExcuse
                {
                    StudentId = c.StudentId, FromDate = c.FromDate, ToDate = c.ToDate, ReasonCategory = AttendanceExcuseReason.MedicalCertificate,
                    SupportingReferenceType = AttendanceExcuse.SickLeaveReference, SupportingReferenceId = c.Id, SupportingReferenceNumber = c.Number,
                    CreatedAt = now, CreatedBy = history.Actor(), CreatedByStaffId = user.StaffId,
                    Status = approveNow ? AttendanceExcuseStatus.Approved : AttendanceExcuseStatus.Pending,
                    DecidedAt = approveNow ? now : null, DecidedBy = approveNow ? history.Actor(AttendanceExcuse.ActorMaxLength) : null,
                    DecidedByStaffId = approveNow ? user.StaffId : null,
                    DecisionNote = approveNow ? "Approved with the accepted certificate (school setting)." : null,
                });
            }
            history.Add(c.StudentId, RecordType, c.Id, "Status", HealthRecordChangeKind.Changed, "Received", SickLeaveStatusLabels.Status(c.Status));
            activity.Add(ErpModule.HealthClinic, RecordType, c.Id, SickLeaveStatusLabels.Status(c.Status),
                !accept ? $"{c.Number} · not accepted"
                : approveNow ? $"{c.Number} · attendance excuse approved with the certificate" : $"{c.Number} · attendance excuse requested (waiting for the Super Admin)");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        // An approved excuse stops its days counting towards a consecutive-absence alert (and clears an alert they completed).
        if (approveNow) await _alerts.SyncStudentDayAsync(c.StudentId, c.FromDate, ct);
        await recorder.RecordAsync(RecordType, c.Id, "Sick-leave certificate", SensitiveAccessAction.Edit, c.StudentId, ct: ct);
        return ServiceResult.Ok(c.Id);
    }

    public async Task<ServiceResult> WithdrawAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReview, ct);
        var c = await db.SickLeaveCertificates.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return ServiceResult.Fail("", "This certificate no longer exists.");
        if (c.Status != SickLeaveStatus.Received)
            return ServiceResult.Fail("", "Only a certificate that is still waiting can be withdrawn. An accepted certificate's excuse is revoked in Attendance.");
        if (!SaVersion.Expect(db, c, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        var clean = SaText.Clean(reason, SickLeaveCertificate.ReasonMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason.");
        c.Status = SickLeaveStatus.Withdrawn;
        c.DecisionReason = clean;
        c.UpdatedBy = history.Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(c.StudentId, RecordType, c.Id, "Status", HealthRecordChangeKind.Changed, "Received", "Withdrawn");
            activity.Add(ErpModule.HealthClinic, RecordType, c.Id, "Withdrawn", c.Number);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        return ServiceResult.Ok(c.Id);
    }

    public async Task<(Stream Content, string FileName, string ContentType)?> FileAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.SickLeaveReview, ct);
        var c = await db.SickLeaveCertificates.AsNoTracking().Include(x => x.File).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c?.File is not { RemovedAt: null } f) return null;
        // Logged before the content is opened: no log row, no file.
        await recorder.RecordAsync(RecordType, c.Id, "Sick-leave certificate file", SensitiveAccessAction.Download, c.StudentId, ct: ct);
        var stream = await store.OpenAsync(f.StoredName, f.Sha256, ct);
        if (stream is null) return null;
        return (stream, f.FileName, TaskAttachmentRules.ContentType(f.Extension));
    }
}
