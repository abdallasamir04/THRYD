using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed record WithdrawalRow(int Id, string Number, int StudentId, string StudentName, string ClassName, WithdrawalType Type, WithdrawalStatus Status,
    DateOnly RequestedOn, DateOnly EffectiveDate, int Cleared, int Total);

public sealed class WithdrawalListPage
{
    public required string Tab { get; init; }
    public required IReadOnlyList<(string Key, string Label, int Count)> Tabs { get; init; }
    public required IReadOnlyList<WithdrawalRow> Rows { get; init; }
    public required IReadOnlyList<TransferRow> RecentTransfers { get; init; }
    public required bool CanManage { get; init; }
}

public sealed record TransferRow(int StudentId, string StudentName, string FromClass, string ToClass, DateTime TransferredAt, string? By);

public sealed record ClearanceLine(int Id, int DepartmentId, string Department, bool BlocksApproval, ClearanceStatus Status, string? Note, string? DecidedBy,
    DateTime? DecidedAt, bool CanDecide);

public sealed class WithdrawalDetail
{
    public required StudentWithdrawal Withdrawal { get; init; }
    public required SaStudentRow Student { get; init; }
    public string? RequestedByGuardian { get; init; }
    public required IReadOnlyList<ClearanceLine> Clearances { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanApprove { get; init; }
    public required bool BlockingOpen { get; init; }
    public required bool CanComplete { get; init; }
    public required string? CompleteBlockedReason { get; init; }

    /// <summary>The requester's educational authority today, and at the time of the request (null on older requests).</summary>
    public required EducationalAuthorityState Authority { get; init; }
    public required string AuthorityExplanation { get; init; }
    public EducationalAuthorityState? AuthorityAtRequest { get; init; }
    public required bool CanOverrideAuthority { get; init; }

    /// <summary>Approval waits for an authority override (the requester is not an established educational guardian).</summary>
    public bool AuthorityBlocks => !EducationalAuthority.Authorizes(Authority) && Withdrawal.AuthorityOverrideAt is null;
}

public sealed class WithdrawalForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public WithdrawalType Type { get; set; } = WithdrawalType.TransferToSchool;

    [Required(ErrorMessage = "Give the reason for leaving."), StringLength(StudentWithdrawal.ReasonMaxLength)]
    public string? Reason { get; set; }

    [StringLength(StudentWithdrawal.SchoolMaxLength)] public string? DestinationSchool { get; set; }
    public int? RequestedByGuardianId { get; set; }
    [StringLength(StudentWithdrawal.NameMaxLength)] public string? RequestedByName { get; set; }

    [Required(ErrorMessage = "Enter the date the student stops attending.")]
    public DateOnly? EffectiveDate { get; set; }

    [StringLength(StudentWithdrawal.NoteMaxLength)] public string? Notes { get; set; }

    /// <summary>
    /// Filled only by a person allowed to override guardian authority, when the requester is not an established educational
    /// guardian: the request is then recorded with this reason (kept on the withdrawal and in its history).
    /// </summary>
    [StringLength(StudentWithdrawal.NoteMaxLength)] public string? AuthorityOverrideReason { get; set; }

    public IReadOnlyList<(int Id, string Name)> Guardians { get; set; } = [];
    public bool CanOverrideAuthority { get; set; }
}

public interface IWithdrawalService
{
    Task<WithdrawalListPage> ListAsync(string? tab, CancellationToken ct = default);
    Task<WithdrawalDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<WithdrawalForm?> NewFormAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(WithdrawalForm form, CancellationToken ct = default);
    Task<ServiceResult> ClearAsync(int clearanceId, ClearanceStatus status, string? note, CancellationToken ct = default);
    Task<ServiceResult> DecideAsync(int id, bool approve, string? note, CancellationToken ct = default);
    Task<ServiceResult> CompleteAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default);

    /// <summary>Records an authorised decision to proceed although the requester's educational authority is not established.</summary>
    Task<ServiceResult> OverrideAuthorityAsync(int id, string? reason, CancellationToken ct = default);

    /// <summary>Guardian options of the request form (with each one's educational authority) and the override permission.</summary>
    Task FillFormOptionsAsync(WithdrawalForm form, CancellationToken ct = default);
}

public sealed class WithdrawalService(SchoolDbContext db, IStudentAffairsAccess access, ISerialNumberService serials, IModuleActivityLog activity,
    IStudentStatusService status, ICurrentUser user) : IWithdrawalService
{
    public const string RecordType = "Withdrawal";

    private async Task<IQueryable<StudentWithdrawal>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        return reach.Filter(db.StudentWithdrawals.AsQueryable(), w => w.Student.SchoolClassId);
    }

    public async Task<WithdrawalListPage> ListAsync(string? tab, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.WithdrawalsView, ct)).AsNoTracking();
        var counts = await q.GroupBy(w => w.Status).Select(g => new { g.Key, C = g.Count() }).ToListAsync(ct);
        int C(params WithdrawalStatus[] s) => counts.Where(c => s.Contains(c.Key)).Sum(c => c.C);
        var tabs = new List<(string, string, int)>
        {
            ("open", "In progress", C(WithdrawalStatus.Requested, WithdrawalStatus.InClearance, WithdrawalStatus.Approved)),
            ("completed", "Completed", C(WithdrawalStatus.Completed)),
            ("closed", "Rejected & cancelled", C(WithdrawalStatus.Rejected, WithdrawalStatus.Cancelled)),
        };
        tab = tab is "completed" or "closed" ? tab : "open";
        q = tab switch
        {
            "completed" => q.Where(w => w.Status == WithdrawalStatus.Completed),
            "closed" => q.Where(w => w.Status == WithdrawalStatus.Rejected || w.Status == WithdrawalStatus.Cancelled),
            _ => q.Where(w => w.Status == WithdrawalStatus.Requested || w.Status == WithdrawalStatus.InClearance || w.Status == WithdrawalStatus.Approved),
        };
        var rows = await q.OrderByDescending(w => w.RequestedOn).ThenByDescending(w => w.Id).Take(200)
            .Select(w => new WithdrawalRow(w.Id, w.Number, w.StudentId, w.Student.FullName, w.Student.SchoolClass.Name, w.Type, w.Status, w.RequestedOn, w.EffectiveDate,
                w.Clearances.Count(c => c.Status == ClearanceStatus.Cleared || c.Status == ClearanceStatus.Overridden), w.Clearances.Count)).ToListAsync(ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.WithdrawalsView, ct);
        var transfers = await reach.Filter(db.StudentTransfers.AsNoTracking(), t => t.ToClassId)
            .OrderByDescending(t => t.TransferredAt).Take(10)
            .Select(t => new TransferRow(t.StudentId, t.Student.FullName, t.FromClass.Name, t.ToClass.Name, t.TransferredAt, t.TransferredBy)).ToListAsync(ct);
        return new WithdrawalListPage
        {
            Tab = tab, Tabs = tabs, Rows = rows, RecentTransfers = transfers,
            CanManage = await access.HasAsync(StudentAffairsPermission.WithdrawalsManage, ct),
        };
    }

    public async Task<WithdrawalDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var w = await (await ReachableAsync(StudentAffairsPermission.WithdrawalsView, ct)).AsNoTracking().Include(x => x.Clearances).Include(x => x.RequestedByGuardian)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return null;
        var student = await SaStudents.Rows(db.Students.AsNoTracking().Where(s => s.Id == w.StudentId)).FirstAsync(ct);
        var departments = await access.DepartmentsAsync(ct);
        var canClear = await access.HasAsync(StudentAffairsPermission.WithdrawalsClear, ct);
        var open = w.Status is WithdrawalStatus.Requested or WithdrawalStatus.InClearance;
        var blocking = w.Clearances.Any(c => c.BlocksApproval && c.Status is ClearanceStatus.Pending or ClearanceStatus.Blocked);
        var today = SchoolTime.Current.Today;
        string? completeBlocked = w.Status != WithdrawalStatus.Approved ? "Only an approved withdrawal can be completed."
            : w.EffectiveDate > today ? $"It can be completed from {w.EffectiveDate:d MMM yyyy} (the student is still expected until then)." : null;
        var (authority, authorityWhy) = await EducationalAuthority.CheckAsync(db, w.StudentId, w.RequestedByGuardianId, today, ct);
        return new WithdrawalDetail
        {
            Authority = authority, AuthorityExplanation = authorityWhy,
            AuthorityAtRequest = w.RequesterAuthority is { } snap ? (EducationalAuthorityState)snap : null,
            CanOverrideAuthority = await access.HasAsync(StudentAffairsPermission.WithdrawalsAuthorityOverride, ct),
            Withdrawal = w, Student = student, RequestedByGuardian = w.RequestedByGuardian?.FullName,
            Clearances = w.Clearances.OrderBy(c => c.Id).Select(c => new ClearanceLine(c.Id, c.DepartmentId, c.DepartmentName, c.BlocksApproval, c.Status, c.Note,
                c.DecidedBy, c.DecidedAt, open && canClear && departments.Covers(c.DepartmentId.ToString(System.Globalization.CultureInfo.InvariantCulture)))).ToList(),
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, id, ct),
            CanManage = await access.HasAsync(StudentAffairsPermission.WithdrawalsManage, ct),
            CanApprove = await access.HasAsync(StudentAffairsPermission.WithdrawalsApprove, ct),
            BlockingOpen = blocking,
            CanComplete = completeBlocked is null && await access.HasAsync(StudentAffairsPermission.WithdrawalsManage, ct),
            CompleteBlockedReason = completeBlocked,
        };
    }

    public async Task<WithdrawalForm?> NewFormAsync(int studentId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.WithdrawalsManage, studentId, ct);
        if (student is null) return null;
        var form = new WithdrawalForm { StudentId = studentId, StudentName = $"{student.FullName} · {student.ClassName}" };
        await FillFormOptionsAsync(form, ct);
        return form;
    }

    public async Task FillFormOptionsAsync(WithdrawalForm form, CancellationToken ct = default)
    {
        var today = SchoolTime.Current.Today;
        var options = new List<(int, string)>();
        foreach (var g in await StudentRecordService.GuardianLinksAsync(db, form.StudentId, ct))
        {
            var (state, _) = await EducationalAuthority.CheckAsync(db, form.StudentId, g.GuardianId, today, ct);
            options.Add((g.GuardianId, $"{g.FullName} ({g.RelationshipLabel}) · {EducationalAuthority.Label(state)}"));
        }
        form.Guardians = options;
        form.CanOverrideAuthority = await access.HasAsync(StudentAffairsPermission.WithdrawalsAuthorityOverride, ct);
    }

    public async Task<ServiceResult> CreateAsync(WithdrawalForm form, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.WithdrawalsManage, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var result = new ServiceResult();
        if (student.Status != StudentStatus.Active) result.AddError("", "The student is no longer active.");
        if (!Enum.IsDefined(form.Type)) result.AddError(nameof(form.Type), "Choose the type.");
        var reason = SaText.Clean(form.Reason, StudentWithdrawal.ReasonMaxLength);
        if (reason is null) result.AddError(nameof(form.Reason), "Give the reason for leaving.");
        var today = SchoolTime.Current.Today;
        if (form.EffectiveDate is not { } effective) result.AddError(nameof(form.EffectiveDate), "Enter the date the student stops attending.");
        else if (effective < today.AddDays(-60) || effective > today.AddYears(1)) result.AddError(nameof(form.EffectiveDate), "Enter a date within the next year (or the last 60 days).");
        if (form.RequestedByGuardianId is { } gid && !await db.StudentGuardians.AnyAsync(l => l.StudentId == form.StudentId && l.GuardianId == gid && l.EndedAt == null, ct))
            result.AddError(nameof(form.RequestedByGuardianId), "Choose one of the student's guardians.");
        if (await db.StudentWithdrawals.AnyAsync(w => w.StudentId == form.StudentId && (w.Status == WithdrawalStatus.Requested || w.Status == WithdrawalStatus.InClearance || w.Status == WithdrawalStatus.Approved), ct))
            result.AddError("", "This student already has a withdrawal in progress.");
        if (!result.Succeeded) return result;

        // Leaving the school is an educational decision: it must come from the educational guardian (Child Law art. 54), or an
        // authorised person records why the school proceeds anyway.
        var (authority, authorityWhy) = await EducationalAuthority.CheckAsync(db, form.StudentId, form.RequestedByGuardianId, today, ct);
        var overrideReason = SaText.Clean(form.AuthorityOverrideReason, StudentWithdrawal.NoteMaxLength);
        if (!EducationalAuthority.Authorizes(authority))
        {
            if (overrideReason is null)
                return ServiceResult.Fail(nameof(form.RequestedByGuardianId), $"{authorityWhy} A withdrawal or transfer must be requested by the educational guardian, or an authorised person must record an override with a reason.");
            if (!await access.HasAsync(StudentAffairsPermission.WithdrawalsAuthorityOverride, ct))
                return ServiceResult.Fail(nameof(form.AuthorityOverrideReason), $"{authorityWhy} Only a person allowed to override guardian authority can record this request.");
        }
        else overrideReason = null;

        var departments = await db.ClearanceDepartments.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.SortOrder).ToListAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var w = new StudentWithdrawal
        {
            Number = await serials.NextAsync("WD", today.Year, ct), StudentId = form.StudentId, Type = form.Type, Reason = reason!,
            DestinationSchool = SaText.Clean(form.DestinationSchool, StudentWithdrawal.SchoolMaxLength),
            RequestedByGuardianId = form.RequestedByGuardianId, RequestedByName = SaText.Clean(form.RequestedByName, StudentWithdrawal.NameMaxLength),
            RequestedOn = today, EffectiveDate = form.EffectiveDate!.Value, Notes = SaText.Clean(form.Notes, StudentWithdrawal.NoteMaxLength),
            Status = departments.Count > 0 ? WithdrawalStatus.InClearance : WithdrawalStatus.Requested, CreatedBy = user.AccountName(),
            RequesterAuthority = (byte)authority, AuthorityOverrideReason = overrideReason,
            AuthorityOverrideBy = overrideReason is null ? null : user.AccountName(), AuthorityOverrideAt = overrideReason is null ? null : SchoolTime.Current.UtcNow,
            Clearances = departments.Select(d => new WithdrawalClearance { DepartmentId = d.Id, DepartmentName = d.Name, BlocksApproval = d.BlocksApproval }).ToList(),
        };
        db.StudentWithdrawals.Add(w);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, "Requested", $"{w.Number} · {SaLabels.WithdrawalType(w.Type)} · last attendance before {w.EffectiveDate:d MMM yyyy}");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, w.StudentId, "Withdrawal requested", w.Number);
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, overrideReason is null ? "Requester's authority checked" : "Guardian authority overridden",
            overrideReason is null ? EducationalAuthority.Label(authority) : $"{EducationalAuthority.Label(authority)}. Reason: {overrideReason}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(w.Id);
    }

    public async Task<ServiceResult> ClearAsync(int clearanceId, ClearanceStatus to, string? note, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.WithdrawalsClear, ct);
        if (to is not (ClearanceStatus.Cleared or ClearanceStatus.Blocked or ClearanceStatus.Pending)) return ServiceResult.Fail("", "Choose Cleared or Blocked.");
        var c = await db.WithdrawalClearances.Include(x => x.Withdrawal).ThenInclude(w => w.Student).FirstOrDefaultAsync(x => x.Id == clearanceId, ct);
        if (c is null) return ServiceResult.Fail("", "This clearance no longer exists.");
        var departments = await access.DepartmentsAsync(ct);
        if (!departments.Covers(c.DepartmentId.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            return ServiceResult.Fail("", $"You can sign off only your own department, not {c.DepartmentName}.");
        if (c.Withdrawal.Status is not (WithdrawalStatus.Requested or WithdrawalStatus.InClearance))
            return ServiceResult.Fail("", "Clearance is closed for this withdrawal.");
        note = SaText.Clean(note, WithdrawalClearance.NoteMaxLength);
        if (to == ClearanceStatus.Blocked && note is null) return ServiceResult.Fail("note", "Say what is outstanding.");
        c.Status = to;
        c.Note = note;
        c.DecidedBy = user.AccountName();
        c.DecidedByStaffId = user.StaffId;
        c.DecidedAt = SchoolTime.Current.UtcNow;
        activity.Add(ErpModule.StudentAffairs, RecordType, c.WithdrawalId, $"{c.DepartmentName}: {SaLabels.Clearance(to)}", note);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(c.WithdrawalId);
    }

    public async Task<ServiceResult> DecideAsync(int id, bool approve, string? note, CancellationToken ct = default)
    {
        var w = await (await ReachableAsync(StudentAffairsPermission.WithdrawalsApprove, ct)).Include(x => x.Clearances).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return ServiceResult.Fail("", "This withdrawal no longer exists.");
        if (w.Status is not (WithdrawalStatus.Requested or WithdrawalStatus.InClearance)) return ServiceResult.Fail("", "This withdrawal was already decided.");
        // Separation of duties: the person who recorded the request does not approve it.
        if (approve && !user.IsSuperAdmin && w.CreatedBy is not null && w.CreatedBy == user.AccountName())
            return ServiceResult.Fail("", "Another approver must approve a withdrawal you recorded.");
        note = SaText.Clean(note, StudentWithdrawal.NoteMaxLength);
        if (approve && w.AuthorityOverrideAt is null)
        {
            var (authority, authorityWhy) = await EducationalAuthority.CheckAsync(db, w.StudentId, w.RequestedByGuardianId, SchoolTime.Current.Today, ct);
            if (!EducationalAuthority.Authorizes(authority))
                return ServiceResult.Fail("", $"{authorityWhy} Record a guardian authority override with a reason before approving.");
        }
        var blocking = w.Clearances.Where(c => c.BlocksApproval && c.Status is ClearanceStatus.Pending or ClearanceStatus.Blocked).ToList();
        if (approve && blocking.Count > 0)
        {
            if (note is null) return ServiceResult.Fail("note", $"{string.Join(", ", blocking.Select(b => b.DepartmentName))} not cleared: give a reason to override.");
            foreach (var b in blocking)
            {
                b.Status = ClearanceStatus.Overridden;
                b.Note = $"Overridden: {note}";
                b.DecidedBy = user.AccountName();
                b.DecidedByStaffId = user.StaffId;
                b.DecidedAt = SchoolTime.Current.UtcNow;
            }
        }
        if (!approve && note is null) return ServiceResult.Fail("note", "Give the reason for rejecting.");
        w.Status = approve ? WithdrawalStatus.Approved : WithdrawalStatus.Rejected;
        w.DecidedAt = SchoolTime.Current.UtcNow;
        w.DecidedBy = user.AccountName();
        w.DecisionNote = note;
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, approve ? "Approved" : "Rejected",
            (approve && blocking.Count > 0 ? $"Overrode {string.Join(", ", blocking.Select(b => b.DepartmentName))}. " : "") + note);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this withdrawal. Reload the page."); }
        return ServiceResult.Ok(w.Id);
    }

    public async Task<ServiceResult> CompleteAsync(int id, CancellationToken ct = default)
    {
        var w = await (await ReachableAsync(StudentAffairsPermission.WithdrawalsManage, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return ServiceResult.Fail("", "This withdrawal no longer exists.");
        if (w.Status != WithdrawalStatus.Approved) return ServiceResult.Fail("", "Only an approved withdrawal can be completed.");
        if (w.EffectiveDate > SchoolTime.Current.Today) return ServiceResult.Fail("", $"It can be completed from {w.EffectiveDate:d MMM yyyy}.");
        // The withdrawal and the status change are saved together: the status service saves this context in its own transaction.
        w.Status = WithdrawalStatus.Completed;
        w.CompletedAt = SchoolTime.Current.UtcNow;
        w.CompletedBy = user.AccountName();
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, "Completed", "Student status changed through the student status history.");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, w.StudentId, "Left the school", $"{w.Number} · {SaLabels.WithdrawalType(w.Type)}");
        // The register entry keeps the leaving date and reason (the number itself never changes).
        if (await db.EnrollmentRegister.FirstOrDefaultAsync(e => e.StudentId == w.StudentId, ct) is { } entry)
        {
            entry.LeftOn = w.EffectiveDate;
            entry.LeavingReason = ModuleActivityLog.Cut($"{SaLabels.WithdrawalType(w.Type)}: {w.Reason}", EnrollmentRegisterEntry.ReasonMaxLength);
            entry.WithdrawalId = w.Id;
            entry.UpdatedBy = user.AccountName();
        }
        var newStatus = w.Type == WithdrawalType.TransferToSchool ? StudentStatus.Transferred : StudentStatus.Left;
        var changed = await status.ChangeAsync(w.StudentId, newStatus, w.EffectiveDate, $"Withdrawal {w.Number}: {w.Reason}"[..Math.Min(StudentStatusChange.ReasonMaxLength, $"Withdrawal {w.Number}: {w.Reason}".Length)]);
        if (!changed.Ok)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", changed.Error ?? "The student's status could not be changed.");
        }
        return ServiceResult.Ok(w.Id);
    }

    public async Task<ServiceResult> OverrideAuthorityAsync(int id, string? reason, CancellationToken ct = default)
    {
        var w = await (await ReachableAsync(StudentAffairsPermission.WithdrawalsAuthorityOverride, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return ServiceResult.Fail("", "This withdrawal no longer exists.");
        if (w.Status is not (WithdrawalStatus.Requested or WithdrawalStatus.InClearance)) return ServiceResult.Fail("", "This withdrawal was already decided.");
        if (w.AuthorityOverrideAt is not null) return ServiceResult.Fail("", "An authority override is already recorded.");
        reason = SaText.Clean(reason, StudentWithdrawal.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("note", "Give the reason (for example the court decision the school relies on).");
        var (authority, _) = await EducationalAuthority.CheckAsync(db, w.StudentId, w.RequestedByGuardianId, SchoolTime.Current.Today, ct);
        if (EducationalAuthority.Authorizes(authority)) return ServiceResult.Fail("", "The requester's educational authority is established: no override is needed.");
        w.AuthorityOverrideReason = reason;
        w.AuthorityOverrideBy = user.AccountName();
        w.AuthorityOverrideAt = SchoolTime.Current.UtcNow;
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, "Guardian authority overridden", $"{EducationalAuthority.Label(authority)}. Reason: {reason}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this withdrawal. Reload the page."); }
        return ServiceResult.Ok(w.Id);
    }

    public async Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default)
    {
        var w = await (await ReachableAsync(StudentAffairsPermission.WithdrawalsManage, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (w is null) return ServiceResult.Fail("", "This withdrawal no longer exists.");
        if (w.Status is WithdrawalStatus.Completed or WithdrawalStatus.Rejected or WithdrawalStatus.Cancelled) return ServiceResult.Fail("", "This withdrawal is already closed.");
        reason = SaText.Clean(reason, StudentWithdrawal.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason (for example: the family decided to stay).");
        w.Status = WithdrawalStatus.Cancelled;
        w.DecisionNote = reason;
        w.DecidedAt = SchoolTime.Current.UtcNow;
        w.DecidedBy = user.AccountName();
        activity.Add(ErpModule.StudentAffairs, RecordType, w.Id, "Cancelled", reason);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(w.Id);
    }
}
