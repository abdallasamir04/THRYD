using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed record DismissalRow(int Id, string Number, int StudentId, string StudentName, string ClassName, DismissalKind Kind, DateOnly Date, DateOnly? ValidUntil,
    TimeOnly? RequestedTime, string Reason, string? PickupName, string? PickupRelation, DismissalStatus Status, DateTime? ReleasedAt, string? ReleasedToName);

public sealed class DismissalBoard
{
    public required DateOnly Date { get; init; }
    public required bool IsToday { get; init; }
    public required IReadOnlyList<DismissalRow> Requested { get; init; }
    public required IReadOnlyList<DismissalRow> Approved { get; init; }
    public required IReadOnlyList<DismissalRow> Released { get; init; }
    public required IReadOnlyList<DismissalRow> Closed { get; init; }
    public required IReadOnlyList<DismissalRow> TemporaryPickups { get; init; }
    public required bool CanRequest { get; init; }
    public required bool CanApprove { get; init; }
    public required bool CanRelease { get; init; }
}

public sealed record PickupPerson(int? GuardianId, string Name, string Relationship, string? Phone, bool Restricted, string? RestrictionNote, bool Registered);

public sealed class DismissalDetail
{
    public required DismissalRequest Request { get; init; }
    public required SaStudentRow Student { get; init; }
    public required IReadOnlyList<PickupPerson> AllowedPickup { get; init; }
    public required IReadOnlyList<PickupPerson> RestrictedPickup { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required bool CanApprove { get; init; }
    public required bool CanRelease { get; init; }
    public required bool CanSeeRestricted { get; init; }
    public required bool IsActionable { get; init; }
}

public sealed class DismissalForm
{
    public int? StudentId { get; set; }
    public string? StudentName { get; set; }
    public DismissalKind Kind { get; set; } = DismissalKind.EarlyDismissal;
    [Required(ErrorMessage = "Enter the date.")] public DateOnly? Date { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public TimeOnly? RequestedTime { get; set; }
    [Required(ErrorMessage = "Give the reason."), StringLength(DismissalRequest.ReasonMaxLength)] public string? Reason { get; set; }
    public RequestChannel Channel { get; set; } = RequestChannel.Phone;
    public int? RequestedByGuardianId { get; set; }
    [StringLength(DismissalRequest.NameMaxLength)] public string? RequestedByName { get; set; }
    public int? PickupGuardianId { get; set; }
    [StringLength(DismissalRequest.NameMaxLength)] public string? PickupName { get; set; }
    [StringLength(DismissalRequest.RelationMaxLength)] public string? PickupRelation { get; set; }
    [StringLength(DismissalRequest.PhoneMaxLength)] public string? PickupPhone { get; set; }
    [StringLength(DismissalRequest.IdNumberMaxLength)] public string? PickupIdNumber { get; set; }

    public IReadOnlyList<(int Id, string Name, bool CanPickUp, bool Restricted)> Guardians { get; set; } = [];
}

public sealed class ReleaseForm
{
    public int Id { get; set; }
    /// <summary>A registered pickup guardian; null when someone else (named on the request or below) collects the student.</summary>
    public int? ReleasedToGuardianId { get; set; }
    [StringLength(DismissalRequest.NameMaxLength)] public string? ReleasedToName { get; set; }
    [StringLength(DismissalRequest.RelationMaxLength)] public string? ReleasedToRelation { get; set; }
    public bool IdentityVerified { get; set; }
    [StringLength(100)] public string? VerificationMethod { get; set; }
    [StringLength(DismissalRequest.IdNumberMaxLength)] public string? ReleasedToIdNumber { get; set; }
    [StringLength(DismissalRequest.NoteMaxLength)] public string? ReleaseNote { get; set; }
}

public interface IDismissalService
{
    Task<DismissalBoard> BoardAsync(DateOnly? date, CancellationToken ct = default);
    Task<DismissalDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<DismissalForm> NewFormAsync(int? studentId, CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(DismissalForm form, CancellationToken ct = default);
    Task<ServiceResult> DecideAsync(int id, bool approve, string? note, CancellationToken ct = default);
    Task<ServiceResult> ReleaseAsync(ReleaseForm form, CancellationToken ct = default);
    Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default);

    /// <summary>
    /// Health &amp; Clinic (blueprint D4, owner decision O8): an early-dismissal request created by the clinic when it sends a
    /// student home. Internal: called only by the clinic's visit service, after its own clinic permission check, and never by a
    /// controller. It joins the caller's transaction (it opens none), so the request and the visit are saved together or not at
    /// all. The request is Requested (never approved automatically), channel Clinic, with a fixed reason and no clinical text;
    /// the student is collected by a registered guardian who may pick them up. Approval, rejection and the release at the gate
    /// stay with Student Affairs exactly as for any other request.
    /// </summary>
    Task<ServiceResult> CreateFromClinicAsync(int studentId, int requestedByGuardianId, int pickupGuardianId, CancellationToken ct = default);
}

public sealed class DismissalService(SchoolDbContext db, IStudentAffairsAccess access, ISerialNumberService serials, IModuleActivityLog activity,
    ISensitiveAccessLogger sensitive, ICurrentUser user) : IDismissalService
{
    public const string RecordType = "Dismissal";

    private async Task<IQueryable<DismissalRequest>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        return reach.Filter(db.DismissalRequests.AsQueryable(), d => d.Student.SchoolClassId);
    }

    private static IQueryable<DismissalRow> Rows(IQueryable<DismissalRequest> q) => q.Select(d => new DismissalRow(d.Id, d.Number, d.StudentId, d.Student.FullName,
        d.SchoolClass.Name, d.Kind, d.Date, d.ValidUntil, d.RequestedTime, d.Reason, d.PickupGuardian != null ? d.PickupGuardian.FullName : d.PickupName, d.PickupRelation,
        d.Status, d.ReleasedAt, d.ReleasedToName));

    public async Task<DismissalBoard> BoardAsync(DateOnly? date, CancellationToken ct = default)
    {
        var today = SchoolTime.Current.Today;
        var day = date ?? today;
        var q = (await ReachableAsync(StudentAffairsPermission.DismissalsView, ct)).AsNoTracking();
        var early = await Rows(q.Where(d => d.Kind == DismissalKind.EarlyDismissal && d.Date == day).OrderBy(d => d.RequestedTime).ThenBy(d => d.Id)).ToListAsync(ct);
        var pickups = await Rows(q.Where(d => d.Kind == DismissalKind.TemporaryPickup && d.Date <= day && (d.ValidUntil ?? d.Date) >= day
            && d.Status != DismissalStatus.Cancelled && d.Status != DismissalStatus.Rejected).OrderBy(d => d.Student.FullName)).ToListAsync(ct);
        return new DismissalBoard
        {
            Date = day, IsToday = day == today,
            Requested = early.Where(r => r.Status == DismissalStatus.Requested).ToList(),
            Approved = early.Where(r => r.Status == DismissalStatus.Approved).ToList(),
            Released = early.Where(r => r.Status == DismissalStatus.Released).OrderByDescending(r => r.ReleasedAt).ToList(),
            Closed = early.Where(r => r.Status is DismissalStatus.Rejected or DismissalStatus.Cancelled).ToList(),
            TemporaryPickups = pickups,
            CanRequest = await access.HasAsync(StudentAffairsPermission.DismissalsRequest, ct),
            CanApprove = await access.HasAsync(StudentAffairsPermission.DismissalsApprove, ct),
            CanRelease = await access.HasAsync(StudentAffairsPermission.DismissalsRelease, ct),
        };
    }

    public async Task<DismissalDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var d = await (await ReachableAsync(StudentAffairsPermission.DismissalsView, ct)).AsNoTracking()
            .Include(x => x.PickupGuardian).Include(x => x.RequestedByGuardian).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return null;
        var student = await SaStudents.Rows(db.Students.AsNoTracking().Where(s => s.Id == d.StudentId)).FirstAsync(ct);
        var links = await StudentRecordService.GuardianLinksAsync(db, d.StudentId, ct);
        var canRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        if (canRestricted && (d.PickupIdNumber is not null || d.ReleasedToIdNumber is not null))
            await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, id, "Pickup identity numbers", ct);
        else
        {
            d.PickupIdNumber = d.PickupIdNumber is null ? null : SaLabels.Masked(d.PickupIdNumber);
            d.ReleasedToIdNumber = d.ReleasedToIdNumber is null ? null : SaLabels.Masked(d.ReleasedToIdNumber);
        }
        var today = SchoolTime.Current.Today;
        return new DismissalDetail
        {
            Request = d, Student = student,
            AllowedPickup = links.Where(l => l.CanPickUp && !l.PickupRestricted)
                .Select(l => new PickupPerson(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, false, null, true)).ToList(),
            RestrictedPickup = links.Where(l => l.PickupRestricted)
                .Select(l => new PickupPerson(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, true, l.RestrictionNote, true)).ToList(),
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, id, ct),
            CanApprove = await access.HasAsync(StudentAffairsPermission.DismissalsApprove, ct),
            CanRelease = await access.HasAsync(StudentAffairsPermission.DismissalsRelease, ct),
            CanSeeRestricted = canRestricted,
            IsActionable = d.Date <= today && (d.ValidUntil ?? d.Date) >= today,
        };
    }

    public async Task<DismissalForm> NewFormAsync(int? studentId, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DismissalsRequest, ct);
        var form = new DismissalForm { Date = SchoolTime.Current.Today };
        if (studentId is { } sid && await SaStudents.FindAsync(db, access, StudentAffairsPermission.DismissalsRequest, sid, ct) is { } s)
        {
            form.StudentId = sid;
            form.StudentName = $"{s.FullName} · {s.ClassName}";
            form.Guardians = (await StudentRecordService.GuardianLinksAsync(db, sid, ct))
                .Select(l => (l.GuardianId, $"{l.FullName} ({l.RelationshipLabel})", l.CanPickUp, l.PickupRestricted)).ToList();
        }
        return form;
    }

    public async Task<ServiceResult> CreateAsync(DismissalForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DismissalsRequest, ct);
        var result = new ServiceResult();
        SaStudentRow? student = form.StudentId is { } sid ? await SaStudents.FindAsync(db, access, StudentAffairsPermission.DismissalsRequest, sid, ct) : null;
        if (student is null) result.AddError(nameof(form.StudentId), "Choose the student.");
        else if (student.Status != StudentStatus.Active) result.AddError(nameof(form.StudentId), "The student is no longer active.");
        if (!Enum.IsDefined(form.Kind)) result.AddError(nameof(form.Kind), "Choose the type of request.");
        if (!Enum.IsDefined(form.Channel)) result.AddError(nameof(form.Channel), "Choose how the request came in.");
        var today = SchoolTime.Current.Today;
        if (form.Date is not { } date) result.AddError(nameof(form.Date), "Enter the date.");
        else
        {
            if (date < today) result.AddError(nameof(form.Date), "The date cannot be in the past.");
            if (date > today.AddDays(60)) result.AddError(nameof(form.Date), "Enter a date within the next 60 days.");
            if (form.Kind == DismissalKind.TemporaryPickup && form.ValidUntil is { } until && (until < date || until > date.AddDays(60)))
                result.AddError(nameof(form.ValidUntil), "The last date must be on or after the first, within 60 days.");
        }
        var reason = SaText.Clean(form.Reason, DismissalRequest.ReasonMaxLength);
        if (reason is null) result.AddError(nameof(form.Reason), "Give the reason.");

        var links = student is null ? [] : await StudentRecordService.GuardianLinksAsync(db, student.Id, ct);
        if (form.PickupGuardianId is { } pg)
        {
            var link = links.FirstOrDefault(l => l.GuardianId == pg);
            if (link is null) result.AddError(nameof(form.PickupGuardianId), "Choose one of the student's guardians.");
            else if (link.PickupRestricted) result.AddError(nameof(form.PickupGuardianId), $"{link.FullName} has a pickup restriction: {link.RestrictionNote}");
        }
        var pickupName = SaText.Clean(form.PickupName, DismissalRequest.NameMaxLength);
        if (form.PickupGuardianId is null && pickupName is null)
            result.AddError(nameof(form.PickupName), "Say who will collect the student (a registered guardian or a named person).");
        if (form.PickupGuardianId is null && pickupName is not null && SaText.Clean(form.PickupRelation, DismissalRequest.RelationMaxLength) is null)
            result.AddError(nameof(form.PickupRelation), "Give the person's relation to the student.");
        if (form.Kind == DismissalKind.TemporaryPickup && form.PickupGuardianId is not null)
            result.AddError(nameof(form.PickupGuardianId), "A registered pickup guardian needs no temporary authorisation: name the other person.");
        if (form.RequestedByGuardianId is { } rg && links.All(l => l.GuardianId != rg))
            result.AddError(nameof(form.RequestedByGuardianId), "Choose one of the student's guardians.");
        if (!result.Succeeded) return result;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var cls = await db.Students.Where(s => s.Id == student!.Id).Select(s => s.SchoolClassId).FirstAsync(ct);
        var d = new DismissalRequest
        {
            Number = await serials.NextAsync(form.Kind == DismissalKind.EarlyDismissal ? "ED" : "TP", today.Year, ct),
            StudentId = student!.Id, SchoolClassId = cls, Kind = form.Kind, Date = form.Date!.Value,
            ValidUntil = form.Kind == DismissalKind.TemporaryPickup ? form.ValidUntil : null,
            RequestedTime = form.Kind == DismissalKind.EarlyDismissal ? form.RequestedTime : null, Reason = reason!, Channel = form.Channel,
            RequestedByGuardianId = form.RequestedByGuardianId, RequestedByName = SaText.Clean(form.RequestedByName, DismissalRequest.NameMaxLength),
            PickupGuardianId = form.PickupGuardianId, PickupName = form.PickupGuardianId is null ? pickupName : null,
            PickupRelation = form.PickupGuardianId is null ? SaText.Clean(form.PickupRelation, DismissalRequest.RelationMaxLength) : null,
            PickupPhone = SaText.Clean(form.PickupPhone, DismissalRequest.PhoneMaxLength),
            PickupIdNumber = SaText.IdNumber(form.PickupIdNumber, DismissalRequest.IdNumberMaxLength),
            CreatedBy = user.AccountName(),
        };
        db.DismissalRequests.Add(d);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.StudentAffairs, RecordType, d.Id, "Requested", $"{d.Number} · {SaLabels.DismissalKind(d.Kind)} · {SaLabels.Channel(d.Channel)} · {reason}");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, d.StudentId, $"{SaLabels.DismissalKind(d.Kind)} requested", $"{d.Number} for {d.Date:d MMM yyyy}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(d.Id);
    }

    /// <summary>The only reason a clinic request carries (blueprint §7 D): no complaint, no diagnosis.</summary>
    public const string ClinicReason = "Sent home by the school clinic";

    public async Task<ServiceResult> CreateFromClinicAsync(int studentId, int requestedByGuardianId, int pickupGuardianId, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A clinic dismissal request is created inside the clinic's transaction.");
        var student = await db.Students.AsNoTracking().Where(s => s.Id == studentId).Select(s => new { s.Id, s.Status, s.SchoolClassId }).FirstOrDefaultAsync(ct);
        if (student is null) return ServiceResult.Fail("StudentId", "This student no longer exists.");
        if (student.Status != StudentStatus.Active) return ServiceResult.Fail("StudentId", "The student is no longer active.");
        var links = await StudentRecordService.GuardianLinksAsync(db, studentId, ct);
        if (links.All(l => l.GuardianId != requestedByGuardianId))
            return ServiceResult.Fail("requestedByGuardianId", "The guardian who was contacted is not one of the student's registered guardians.");
        var link = links.FirstOrDefault(l => l.GuardianId == pickupGuardianId);
        if (link is null) return ServiceResult.Fail("pickupGuardianId", "Choose one of the student's registered guardians.");
        if (link.PickupRestricted) return ServiceResult.Fail("pickupGuardianId", $"{link.FullName} has a pickup restriction: {link.RestrictionNote}");
        if (!link.CanPickUp) return ServiceResult.Fail("pickupGuardianId", $"{link.FullName} is not registered to pick up this student. Choose a guardian who may collect the student.");
        var today = SchoolTime.Current.Today;
        var now = SchoolTime.Current.TimeOfDay;
        var d = new DismissalRequest
        {
            Number = await serials.NextAsync("ED", today.Year, ct),
            StudentId = student.Id, SchoolClassId = student.SchoolClassId, Kind = DismissalKind.EarlyDismissal, Date = today,
            RequestedTime = new TimeOnly(now.Hour, now.Minute), Reason = ClinicReason, Channel = RequestChannel.Clinic,
            RequestedByGuardianId = requestedByGuardianId, PickupGuardianId = pickupGuardianId, CreatedBy = user.AccountName(),
        };
        db.DismissalRequests.Add(d);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.StudentAffairs, RecordType, d.Id, "Requested", $"{d.Number} · {SaLabels.DismissalKind(d.Kind)} · {SaLabels.Channel(d.Channel)} · {ClinicReason}");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, d.StudentId, $"{SaLabels.DismissalKind(d.Kind)} requested", $"{d.Number} for {d.Date:d MMM yyyy}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(d.Id);
    }

    public async Task<ServiceResult> DecideAsync(int id, bool approve, string? note, CancellationToken ct = default)
    {
        var d = await (await ReachableAsync(StudentAffairsPermission.DismissalsApprove, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return ServiceResult.Fail("", "This request no longer exists.");
        if (d.Status != DismissalStatus.Requested) return ServiceResult.Fail("", "This request was already decided.");
        note = SaText.Clean(note, DismissalRequest.NoteMaxLength);
        if (!approve && note is null) return ServiceResult.Fail("note", "Give the reason for rejecting.");
        d.Status = approve ? DismissalStatus.Approved : DismissalStatus.Rejected;
        d.DecidedAt = SchoolTime.Current.UtcNow;
        d.DecidedBy = user.AccountName();
        d.DecidedByStaffId = user.StaffId;
        d.DecisionNote = note;
        activity.Add(ErpModule.StudentAffairs, RecordType, d.Id, approve ? "Approved" : "Rejected",
            approve ? "Approved. The student stays in class until the release is recorded." + (note is null ? "" : $" {note}") : note);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this request. Reload the page."); }
        return ServiceResult.Ok(d.Id);
    }

    public async Task<ServiceResult> ReleaseAsync(ReleaseForm form, CancellationToken ct = default)
    {
        var d = await (await ReachableAsync(StudentAffairsPermission.DismissalsRelease, ct)).Include(x => x.PickupGuardian).FirstOrDefaultAsync(x => x.Id == form.Id, ct);
        if (d is null) return ServiceResult.Fail("", "This request no longer exists.");
        if (d.Status != DismissalStatus.Approved) return ServiceResult.Fail("", "Only an approved request can be released.");
        var today = SchoolTime.Current.Today;
        if (d.Date > today || (d.ValidUntil ?? d.Date) < today) return ServiceResult.Fail("", "This request is not for today.");
        var links = await StudentRecordService.GuardianLinksAsync(db, d.StudentId, ct);
        string? name;
        string? relation;
        if (form.ReleasedToGuardianId is { } gid)
        {
            var link = links.FirstOrDefault(l => l.GuardianId == gid);
            if (link is null) return ServiceResult.Fail(nameof(form.ReleasedToGuardianId), "Choose one of the student's guardians.");
            if (link.PickupRestricted) return ServiceResult.Fail(nameof(form.ReleasedToGuardianId), $"Do not release to {link.FullName}: {link.RestrictionNote}");
            if (!link.CanPickUp && d.PickupGuardianId != gid)
                return ServiceResult.Fail(nameof(form.ReleasedToGuardianId), $"{link.FullName} is not allowed to pick up this student.");
            name = link.FullName;
            relation = link.RelationshipLabel;
        }
        else
        {
            name = SaText.Clean(form.ReleasedToName, DismissalRequest.NameMaxLength) ?? d.PickupName;
            relation = SaText.Clean(form.ReleasedToRelation, DismissalRequest.RelationMaxLength) ?? d.PickupRelation;
            if (name is null) return ServiceResult.Fail(nameof(form.ReleasedToName), "Enter the name of the person collecting the student.");
            if (relation is null) return ServiceResult.Fail(nameof(form.ReleasedToRelation), "Enter their relation to the student.");
            // Someone who is not a registered pickup guardian is checked against an identity document.
            if (!form.IdentityVerified) return ServiceResult.Fail(nameof(form.IdentityVerified), "Check the person's identity document before releasing the student.");
            if (d.PickupName is not null && !string.Equals(TextNormalizer.NameKey(name), TextNormalizer.NameKey(d.PickupName), StringComparison.Ordinal)
                && SaText.Clean(form.ReleaseNote, DismissalRequest.NoteMaxLength) is null)
                return ServiceResult.Fail(nameof(form.ReleaseNote), $"The request names {d.PickupName}. Explain why someone else is collecting the student.");
        }
        if (form.IdentityVerified && SaText.Clean(form.VerificationMethod, 100) is null)
            return ServiceResult.Fail(nameof(form.VerificationMethod), "Say which document was checked (e.g. national ID card).");

        d.Status = DismissalStatus.Released;
        d.ReleasedAt = SchoolTime.Current.UtcNow;
        d.ReleasedBy = user.AccountName();
        d.ReleasedByStaffId = user.StaffId;
        d.ReleasedToGuardianId = form.ReleasedToGuardianId;
        d.ReleasedToName = name;
        d.ReleasedToRelation = relation;
        d.IdentityVerified = form.IdentityVerified;
        d.VerificationMethod = form.IdentityVerified ? SaText.Clean(form.VerificationMethod, 100) : null;
        d.ReleasedToIdNumber = SaText.IdNumber(form.ReleasedToIdNumber, DismissalRequest.IdNumberMaxLength);
        d.ReleaseNote = SaText.Clean(form.ReleaseNote, DismissalRequest.NoteMaxLength);
        activity.Add(ErpModule.StudentAffairs, RecordType, d.Id, "Released",
            $"Handed to {name} ({relation}) at {TimeText.Of(SchoolTime.Current.Now)}{(d.IdentityVerified ? $" · identity checked ({d.VerificationMethod})" : "")}");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, d.StudentId, "Released early", $"{d.Number} · to {name} ({relation})");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this request. Reload the page."); }
        return ServiceResult.Ok(d.Id);
    }

    public async Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default)
    {
        var d = await (await ReachableAsync(StudentAffairsPermission.DismissalsRequest, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return ServiceResult.Fail("", "This request no longer exists.");
        if (d.Status is not (DismissalStatus.Requested or DismissalStatus.Approved)) return ServiceResult.Fail("", "This request is already closed.");
        reason = SaText.Clean(reason, DismissalRequest.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason.");
        d.Status = DismissalStatus.Cancelled;
        d.DecisionNote = reason;
        d.DecidedAt = SchoolTime.Current.UtcNow;
        d.DecidedBy = user.AccountName();
        activity.Add(ErpModule.StudentAffairs, RecordType, d.Id, "Cancelled", reason);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(d.Id);
    }
}
