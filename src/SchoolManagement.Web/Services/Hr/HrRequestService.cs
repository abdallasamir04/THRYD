using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Hr;

public static class HrRequestRules
{
    public static string TypeName(HrRequestType t) => t switch
    {
        HrRequestType.Administrative => "Administrative request",
        HrRequestType.EmploymentDocument => "Employment document",
        HrRequestType.AssignmentChange => "Assignment change",
        HrRequestType.WorkScheduleChange => "Work schedule change",
        HrRequestType.DutyAssignment => "Duty assignment",
        HrRequestType.Workload => "Workload",
        HrRequestType.General => "General HR request",
        _ => t.ToString(),
    };

    public static string TypeHint(HrRequestType t) => t switch
    {
        HrRequestType.Administrative => "An administrative matter about your employment.",
        HrRequestType.EmploymentDocument => "A document issued by the school, such as an experience certificate or employment letter.",
        HrRequestType.AssignmentChange => "A change to your position, department or responsibilities.",
        HrRequestType.WorkScheduleChange => "A change to your working days or hours.",
        HrRequestType.DutyAssignment => "A change to a duty you are assigned (Duties). Swaps with a backup stay in Duties.",
        HrRequestType.Workload => "Your teaching workload: periods, classes or subjects.",
        _ => "Anything else for HR.",
    };

    /// <summary>Where an approved request of this type is carried out: the decision never changes those records itself.</summary>
    public static (string Text, string? Href) Fulfilment(HrRequestType t, int staffId) => t switch
    {
        HrRequestType.EmploymentDocument => ("Upload the issued document to the staff member's documents.", $"/hr/documents/staff/{staffId}"),
        HrRequestType.AssignmentChange => ("Change positions and assignments on the staff member's profile.", $"/staff/{staffId}"),
        HrRequestType.WorkScheduleChange => ("Change working days and hours on the staff record.", $"/staff/{staffId}"),
        HrRequestType.DutyAssignment => ("Change the duty in Duties.", "/duties"),
        HrRequestType.Workload => ("Change workload in Workload.", "/workload"),
        _ => ("Carry out the request where its data is kept.", null),
    };

    public static string StatusName(HrRequestStatus s) => s switch
    {
        HrRequestStatus.Submitted => "Awaiting decision",
        HrRequestStatus.Returned => "Returned for clarification",
        HrRequestStatus.Approved => "Approved",
        HrRequestStatus.Rejected => "Rejected",
        HrRequestStatus.Withdrawn => "Withdrawn",
        _ => s.ToString(),
    };

    public static string StatusTone(HrRequestStatus s) => s switch
    {
        HrRequestStatus.Submitted => "info",
        HrRequestStatus.Returned => "warning",
        HrRequestStatus.Approved => "success",
        HrRequestStatus.Rejected => "danger",
        _ => "neutral",
    };

    public static string ActionName(HrRequestAction a) => a switch
    {
        HrRequestAction.Submitted => "Submitted",
        HrRequestAction.Resubmitted => "Resubmitted",
        HrRequestAction.Returned => "Returned for clarification",
        HrRequestAction.Approved => "Approved",
        HrRequestAction.Rejected => "Rejected",
        HrRequestAction.Withdrawn => "Withdrawn",
        HrRequestAction.Commented => "Comment",
        _ => a.ToString(),
    };

    public static bool IsOpen(HrRequestStatus s) => s is HrRequestStatus.Submitted or HrRequestStatus.Returned;
}

public sealed record HrRequestRow(int Id, int StaffId, string StaffName, string? Department, HrRequestType Type, string Subject, HrRequestStatus Status,
    DateTime SubmittedAt, DateTime LastSubmittedAt, DateTime? DecidedAt, string? DecidedBy);

public sealed class HrRequestQuery
{
    /// <summary>open (awaiting decision), returned, approved, rejected, withdrawn or all. Default: open.</summary>
    public string? Status { get; set; }
    public HrRequestType? Type { get; set; }
    public string? Department { get; set; }
    public string? Search { get; set; }

    public static readonly string[] Statuses = ["open", "returned", "approved", "rejected", "withdrawn", "all"];
}

public sealed record HrRequestCounts(int Open, int Returned, int Approved, int Rejected, int Withdrawn)
{
    public int All => Open + Returned + Approved + Rejected + Withdrawn;
}

public sealed record HrRequestList(HrRequestQuery Query, IReadOnlyList<HrRequestRow> Rows, HrRequestCounts Counts, IReadOnlyList<(int Id, string Name)> Departments,
    bool CanReview);

public sealed record HrRequestEventView(long Id, HrRequestAction Action, HrRequestStatus? From, HrRequestStatus To, string? Note, string? Actor, DateTime At);

public sealed record HrRequestDetail(HrRequestRow Row, string? Details, string? DocumentType, int? DocumentTypeId, HrDutyOption? Duty, string? DecisionNote,
    IReadOnlyList<HrRequestEventView> Events, bool IsRequester, bool CanDecide, bool CanComment, IReadOnlyList<string> Deciders)
{
    public bool CanWithdraw => IsRequester && HrRequestRules.IsOpen(Row.Status);
    public bool CanResubmit => IsRequester && Row.Status == HrRequestStatus.Returned;
}

public sealed record HrDutyOption(int Id, DateOnly Date, string Label);

public sealed class HrRequestForm
{
    public HrRequestType Type { get; set; } = HrRequestType.General;
    public string? Subject { get; set; }
    public string? Details { get; set; }
    public int? DocumentTypeId { get; set; }
    public int? DutyAssignmentId { get; set; }
}

public enum HrDecision { Approve = 1, Reject = 2, Return = 3 }

public interface IHrRequestService
{
    Task<HrRequestList?> ListAsync(HrRequestQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<HrRequestRow>> MineAsync(CancellationToken ct = default);
    Task<HrRequestDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<HrDutyOption>> MyDutiesAsync(CancellationToken ct = default);
    Task<ServiceResult> SubmitAsync(HrRequestForm form, CancellationToken ct = default);
    Task<ServiceResult> ResubmitAsync(int id, HrRequestForm form, CancellationToken ct = default);
    Task<ServiceResult> WithdrawAsync(int id, string? note, CancellationToken ct = default);
    Task<ServiceResult> DecideAsync(int id, HrDecision decision, string? note, CancellationToken ct = default);
    Task<ServiceResult> CommentAsync(int id, string? note, CancellationToken ct = default);

    /// <summary>Requests awaiting a decision that the current person may decide.</summary>
    Task<int> AwaitingMyDecisionAsync(CancellationToken ct = default);
}

/// <summary>
/// Staff requests to HR. A staff member submits their own request; it is decided by anyone holding "Decide requests" whose
/// scope covers the requester (HR → Permissions) — never by the requester. A decision is approve, reject or return for
/// clarification (the requester edits and resubmits). Every step is a <see cref="HrRequestEvent"/>. An approval records the
/// decision; what it calls for is done in the module that owns the data.
/// </summary>
public sealed class HrRequestService(SchoolDbContext db, IHrAccess access, ICurrentUser currentUser, ISchoolTimeService? time = null) : IHrRequestService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    public async Task<HrRequestList?> ListAsync(HrRequestQuery q, CancellationToken ct = default)
    {
        var view = await access.ReachAsync(HrPermission.RequestsView, ct);
        var review = await access.ReachAsync(HrPermission.RequestsReview, ct);
        if (!await access.HasAsync(HrPermission.RequestsView, ct) && !await access.HasAsync(HrPermission.RequestsReview, ct)) return null;
        var reach = view.All || review.All ? HrReach.Everyone : new HrReach(false, view.StaffIds.Concat(review.StaffIds).ToHashSet());

        var baseQuery = reach.Filter(db.HrRequests.AsNoTracking(), r => r.StaffMemberId);
        if (q.Type is { } type && Enum.IsDefined(type)) baseQuery = baseQuery.Where(r => r.Type == type); else q.Type = null;
        if (q.Department == "none") baseQuery = baseQuery.Where(r => r.StaffMember.DepartmentId == null);
        else if (int.TryParse(q.Department, out var dep)) baseQuery = baseQuery.Where(r => r.StaffMember.DepartmentId == dep);
        else q.Department = null;
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            baseQuery = baseQuery.Where(r => r.Subject.Contains(s) || r.StaffMember.FullName.Contains(s));
        }

        var byStatus = await baseQuery.GroupBy(r => r.Status).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var counts = new HrRequestCounts(byStatus.GetValueOrDefault(HrRequestStatus.Submitted), byStatus.GetValueOrDefault(HrRequestStatus.Returned),
            byStatus.GetValueOrDefault(HrRequestStatus.Approved), byStatus.GetValueOrDefault(HrRequestStatus.Rejected), byStatus.GetValueOrDefault(HrRequestStatus.Withdrawn));

        q.Status = HrRequestQuery.Statuses.Contains(q.Status) ? q.Status : "open";
        var filtered = q.Status switch
        {
            "open" => baseQuery.Where(r => r.Status == HrRequestStatus.Submitted),
            "returned" => baseQuery.Where(r => r.Status == HrRequestStatus.Returned),
            "approved" => baseQuery.Where(r => r.Status == HrRequestStatus.Approved),
            "rejected" => baseQuery.Where(r => r.Status == HrRequestStatus.Rejected),
            "withdrawn" => baseQuery.Where(r => r.Status == HrRequestStatus.Withdrawn),
            _ => baseQuery,
        };
        // Waiting longest first while open; most recent first otherwise.
        filtered = q.Status == "open" ? filtered.OrderBy(r => r.LastSubmittedAt).ThenBy(r => r.Id) : filtered.OrderByDescending(r => r.LastSubmittedAt).ThenByDescending(r => r.Id);
        var rows = await Rows(filtered).Take(500).ToListAsync(ct);
        var departments = await db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(ct);
        return new HrRequestList(q, rows, counts, departments.Select(d => (d.Id, d.Name)).ToList(), !review.IsEmpty);
    }

    public async Task<IReadOnlyList<HrRequestRow>> MineAsync(CancellationToken ct = default)
    {
        if (currentUser.StaffId is not { } me) return [];
        return await Rows(db.HrRequests.AsNoTracking().Where(r => r.StaffMemberId == me).OrderByDescending(r => r.LastSubmittedAt).ThenByDescending(r => r.Id)).ToListAsync(ct);
    }

    public async Task<HrRequestDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var r = await db.HrRequests.AsNoTracking().Include(x => x.StaffMember).ThenInclude(s => s.Department).Include(x => x.DocumentType)
            .Include(x => x.DutyAssignment).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return null;
        var isRequester = currentUser.StaffId == r.StaffMemberId;
        var canDecide = await CanDecideAsync(r.StaffMemberId, ct);
        var canView = isRequester || canDecide || (await access.ReachAsync(HrPermission.RequestsView, ct)).Covers(r.StaffMemberId);
        if (!canView) return null;

        var events = await db.HrRequestEvents.AsNoTracking().Where(e => e.HrRequestId == id).OrderBy(e => e.At).ThenBy(e => e.Id)
            .Select(e => new HrRequestEventView(e.Id, e.Action, e.FromStatus, e.ToStatus, e.Note, e.Actor, e.At)).ToListAsync(ct);
        var row = new HrRequestRow(r.Id, r.StaffMemberId, r.StaffMember.FullName, r.StaffMember.Department?.Name, r.Type, r.Subject, r.Status, r.SubmittedAt,
            r.LastSubmittedAt, r.DecidedAt, r.DecidedBy);
        var duty = r.DutyAssignment is { } d ? DutyOption(d) : null;
        return new HrRequestDetail(row, r.Details, r.DocumentType?.Name, r.StaffDocumentTypeId, duty, r.DecisionNote, events, isRequester,
            canDecide && r.Status == HrRequestStatus.Submitted, isRequester || canDecide, await DecidersAsync(r.StaffMemberId, ct));
    }

    public async Task<IReadOnlyList<HrDutyOption>> MyDutiesAsync(CancellationToken ct = default)
    {
        if (currentUser.StaffId is not { } me) return [];
        var today = _time.Today;
        var duties = await db.DutyAssignments.AsNoTracking()
            .Where(d => d.DutyDate >= today && (d.PrimaryStaffId == me || d.BackupStaffId == me || d.StaffAssignments.Any(s => s.StaffMemberId == me && s.IsCurrent)))
            .OrderBy(d => d.DutyDate).ThenBy(d => d.StartTime).Take(60).ToListAsync(ct);
        return duties.Select(DutyOption).ToList();
    }

    // ------------------------------------------------------------------ requester

    public async Task<ServiceResult> SubmitAsync(HrRequestForm form, CancellationToken ct = default)
    {
        if (currentUser.StaffId is not { } me)
            return ServiceResult.Fail("", "Requests are made by a staff member for themselves. Choose who you are under “Working as” (or sign in with your account).");
        var result = await ValidateAsync(form, me, ct);
        if (!result.Succeeded) return result;

        var now = _time.UtcNow;
        var request = new HrRequest
        {
            StaffMemberId = me,
            Status = HrRequestStatus.Submitted,
            SubmittedAt = now,
            LastSubmittedAt = now,
            CreatedBy = currentUser.AccountName(),
        };
        Apply(request, form);
        db.HrRequests.Add(request);
        request.Events.Add(NewEvent(HrRequestAction.Submitted, null, HrRequestStatus.Submitted, null, now));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(request.Id);
    }

    public async Task<ServiceResult> ResubmitAsync(int id, HrRequestForm form, CancellationToken ct = default)
    {
        var r = await db.HrRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "Request not found.");
        if (currentUser.StaffId != r.StaffMemberId) throw new HrAccessDeniedException();
        if (r.Status != HrRequestStatus.Returned) return ServiceResult.Fail("", "Only a request returned for clarification can be resubmitted.");
        var result = await ValidateAsync(form, r.StaffMemberId, ct);
        if (!result.Succeeded) return result;

        var now = _time.UtcNow;
        Apply(r, form);
        db.HrRequestEvents.Add(NewEvent(HrRequestAction.Resubmitted, r.Status, HrRequestStatus.Submitted, null, now, r.Id));
        r.Status = HrRequestStatus.Submitted;
        r.LastSubmittedAt = now;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> WithdrawAsync(int id, string? note, CancellationToken ct = default)
    {
        var r = await db.HrRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "Request not found.");
        if (currentUser.StaffId != r.StaffMemberId) throw new HrAccessDeniedException();
        if (!HrRequestRules.IsOpen(r.Status)) return ServiceResult.Fail("", "This request has already been decided.");
        note = Clean(note);
        if (note?.Length > HrRequest.NoteMaxLength) return ServiceResult.Fail("Note", $"At most {HrRequest.NoteMaxLength} characters.");

        var now = _time.UtcNow;
        db.HrRequestEvents.Add(NewEvent(HrRequestAction.Withdrawn, r.Status, HrRequestStatus.Withdrawn, note, now, r.Id));
        r.Status = HrRequestStatus.Withdrawn;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(r.Id);
    }

    // ------------------------------------------------------------------ reviewer

    public async Task<ServiceResult> DecideAsync(int id, HrDecision decision, string? note, CancellationToken ct = default)
    {
        var r = await db.HrRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "Request not found.");
        if (!await CanDecideAsync(r.StaffMemberId, ct)) throw new HrAccessDeniedException();
        if (!Enum.IsDefined(decision)) return ServiceResult.Fail("Decision", "Choose approve, reject or return.");
        if (r.Status != HrRequestStatus.Submitted)
            return ServiceResult.Fail("", r.Status == HrRequestStatus.Returned ? "This request is waiting for the requester's clarification." : "This request has already been decided.");
        note = Clean(note);
        if (decision != HrDecision.Approve && note is null)
            return ServiceResult.Fail("Note", decision == HrDecision.Reject ? "Give the reason for rejecting the request." : "Say what the requester should clarify.");
        if (note?.Length > HrRequest.NoteMaxLength) return ServiceResult.Fail("Note", $"At most {HrRequest.NoteMaxLength} characters.");

        var now = _time.UtcNow;
        var (status, action) = decision switch
        {
            HrDecision.Approve => (HrRequestStatus.Approved, HrRequestAction.Approved),
            HrDecision.Reject => (HrRequestStatus.Rejected, HrRequestAction.Rejected),
            _ => (HrRequestStatus.Returned, HrRequestAction.Returned),
        };
        db.HrRequestEvents.Add(NewEvent(action, r.Status, status, note, now, r.Id));
        r.Status = status;
        if (decision != HrDecision.Return)
        {
            r.DecidedAt = now;
            r.DecidedBy = currentUser.AccountName();
            r.DecidedByStaffId = currentUser.StaffId;
            r.DecisionNote = note;
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> CommentAsync(int id, string? note, CancellationToken ct = default)
    {
        var r = await db.HrRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "Request not found.");
        if (currentUser.StaffId != r.StaffMemberId && !await CanDecideAsync(r.StaffMemberId, ct)) throw new HrAccessDeniedException();
        note = Clean(note);
        if (note is null) return ServiceResult.Fail("Note", "Write the comment.");
        if (note.Length > HrRequest.NoteMaxLength) return ServiceResult.Fail("Note", $"At most {HrRequest.NoteMaxLength} characters.");
        db.HrRequestEvents.Add(NewEvent(HrRequestAction.Commented, r.Status, r.Status, note, _time.UtcNow, r.Id));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<int> AwaitingMyDecisionAsync(CancellationToken ct = default)
    {
        var reach = await access.ReachAsync(HrPermission.RequestsReview, ct);
        if (reach.IsEmpty) return 0;
        var q = reach.Filter(db.HrRequests.AsNoTracking().Where(r => r.Status == HrRequestStatus.Submitted), r => r.StaffMemberId);
        if (currentUser.StaffId is { } me) q = q.Where(r => r.StaffMemberId != me);
        return await q.CountAsync(ct);
    }

    // ------------------------------------------------------------------ routing

    /// <summary>Holds "Decide requests" over the requester, and is not the requester.</summary>
    private async Task<bool> CanDecideAsync(int requesterId, CancellationToken ct) =>
        currentUser.StaffId != requesterId && (await access.ReachAsync(HrPermission.RequestsReview, ct)).Covers(requesterId);

    /// <summary>
    /// Who can decide a request of <paramref name="requesterId"/>: the holders of "Decide requests" grants whose scope covers
    /// the requester, from the grants and the current organizational assignments — the route is the school's own structure.
    /// </summary>
    private async Task<IReadOnlyList<string>> DecidersAsync(int requesterId, CancellationToken ct)
    {
        var grants = await db.HrPermissionGrants.AsNoTracking().Where(g => g.RevokedAt == null && g.Permission == HrPermission.RequestsReview).ToListAsync(ct);
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in grants)
        {
            var holders = g.GranteeKind switch
            {
                HrGranteeKind.StaffMember => [g.StaffMemberId!.Value],
                HrGranteeKind.Position => await db.StaffPositionAssignments.AsNoTracking().Where(a => a.IsCurrent && a.StaffPositionId == g.StaffPositionId)
                    .Select(a => a.StaffMemberId).ToListAsync(ct),
                _ => await db.StaffPositionAssignments.AsNoTracking().Where(a => a.IsCurrent && a.Position.RoleType == g.RoleType)
                    .Select(a => a.StaffMemberId).ToListAsync(ct),
            };
            foreach (var h in holders.Distinct().Where(h => h != requesterId))
            {
                var covers = g.Scope switch
                {
                    HrScope.WholeSchool => true,
                    HrScope.Department => (await HrGrantResolver.DepartmentStaffAsync(db, h, ct)).Contains(requesterId),
                    _ => (await HrGrantResolver.DirectReportsAsync(db, h, ct)).Contains(requesterId),
                };
                if (!covers) continue;
                var name = await db.StaffMembers.AsNoTracking().Where(s => s.Id == h && s.ArchivedAt == null).Select(s => s.FullName).FirstOrDefaultAsync(ct);
                if (name is not null) names.Add(name);
            }
        }
        return [.. names, CurrentUserNames.SuperAdmin];
    }

    // ------------------------------------------------------------------ helpers

    private async Task<ServiceResult> ValidateAsync(HrRequestForm form, int staffId, CancellationToken ct)
    {
        var r = new ServiceResult();
        if (!Enum.IsDefined(form.Type)) r.AddError("Type", "Choose the type of request.");
        var subject = Clean(form.Subject);
        if (subject is null) r.AddError("Subject", "Enter a short subject.");
        else if (subject.Length > HrRequest.SubjectMaxLength) r.AddError("Subject", $"At most {HrRequest.SubjectMaxLength} characters.");
        if (Clean(form.Details)?.Length > HrRequest.DetailsMaxLength) r.AddError("Details", $"At most {HrRequest.DetailsMaxLength} characters.");

        if (form.Type == HrRequestType.EmploymentDocument)
        {
            if (form.DocumentTypeId is not { } t || !await db.StaffDocumentTypes.AnyAsync(x => x.Id == t && x.IsActive, ct))
                r.AddError("DocumentTypeId", "Choose the document you need.");
        }
        if (form.Type == HrRequestType.DutyAssignment && form.DutyAssignmentId is { } dutyId)
        {
            var mine = await db.DutyAssignments.AnyAsync(d => d.Id == dutyId
                && (d.PrimaryStaffId == staffId || d.BackupStaffId == staffId || d.StaffAssignments.Any(s => s.StaffMemberId == staffId && s.IsCurrent)), ct);
            if (!mine) r.AddError("DutyAssignmentId", "Choose one of your own duties.");
        }
        return r;
    }

    private static void Apply(HrRequest r, HrRequestForm form)
    {
        r.Type = form.Type;
        r.Subject = Clean(form.Subject)!;
        r.Details = Clean(form.Details);
        r.StaffDocumentTypeId = form.Type == HrRequestType.EmploymentDocument ? form.DocumentTypeId : null;
        r.DutyAssignmentId = form.Type == HrRequestType.DutyAssignment ? form.DutyAssignmentId : null;
    }

    private HrRequestEvent NewEvent(HrRequestAction action, HrRequestStatus? from, HrRequestStatus to, string? note, DateTime at, int requestId = 0) => new()
    {
        HrRequestId = requestId,
        Action = action,
        FromStatus = from,
        ToStatus = to,
        Note = note,
        Actor = currentUser.AccountName(),
        ActorStaffId = currentUser.StaffId,
        At = at,
    };

    private static IQueryable<HrRequestRow> Rows(IQueryable<HrRequest> q) => q.Select(r => new HrRequestRow(r.Id, r.StaffMemberId, r.StaffMember.FullName,
        r.StaffMember.Department != null ? r.StaffMember.Department.Name : null, r.Type, r.Subject, r.Status, r.SubmittedAt, r.LastSubmittedAt, r.DecidedAt, r.DecidedBy));

    private static HrDutyOption DutyOption(DutyAssignment d) =>
        new(d.Id, d.DutyDate, $"{d.DutyDate:ddd d MMM} · {Common.TimeText.Range(d.StartTime, d.EndTime)} · {d.Description}");

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
