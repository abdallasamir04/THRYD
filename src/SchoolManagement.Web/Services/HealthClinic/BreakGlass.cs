using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ access recording (O1)

/// <summary>
/// Records clinic accesses in the shared sensitive-access log without changing the logger (blueprint O1). The logger saves
/// the whole context, so a clinic caller must have saved its own changes first, or be inside its own explicit transaction
/// (the access row then commits or rolls back with the write). Anything else is refused: recording an access never commits
/// a clinic write by accident.
/// </summary>
public sealed class ClinicAccessRecorder(SchoolDbContext db, ISensitiveAccessLogger logger)
{
    public const string PendingChanges = "Save the clinic change (or open a transaction) before recording the access.";

    public Task RecordAsync(string recordType, int recordId, string section, SensitiveAccessAction action, int? subjectStudentId,
        string? reason = null, int? breakGlassSessionId = null, CancellationToken ct = default)
    {
        if (db.ChangeTracker.HasChanges() && db.Database.CurrentTransaction is null) throw new InvalidOperationException(PendingChanges);
        return logger.RecordAsync(ErpModule.HealthClinic, recordType, recordId, section, action, subjectStudentId, reason, breakGlassSessionId, ct);
    }
}

// ============================================================================ break-glass (D13, O15)

/// <summary>
/// The break-glass form. There is deliberately no name field: the actor is always the signed-in account.
/// </summary>
public sealed class BreakGlassForm
{
    [Display(Name = "Reason")]
    public string? Reason { get; set; }

    /// <summary>"I understand this access is logged, notified and reviewed."</summary>
    public bool Acknowledged { get; set; }
}

public sealed class BreakGlassReviewForm
{
    public BreakGlassReviewOutcome? Outcome { get; set; }
    public string? Note { get; set; }
}

public sealed record BreakGlassStudent(int Id, string FullName, string? ClassName);

public sealed class BreakGlassStartPage
{
    public required BreakGlassStudent Student { get; init; }
    public required string AccountHolder { get; init; }
    public required int Minutes { get; init; }
    public required bool ActorIsIndividual { get; init; }
    public required bool RealDataApproved { get; init; }

    /// <summary>This account's session for the student that is still running, if any.</summary>
    public HealthBreakGlassSession? Active { get; init; }
    public BreakGlassForm Form { get; init; } = new();
}

public sealed class BreakGlassSessionPage
{
    public required HealthBreakGlassSession Session { get; init; }
    public required BreakGlassStudent Student { get; init; }
}

/// <summary>A security notice about a break-glass session. It never names the student's condition (or the student).</summary>
public sealed record BreakGlassNotice(int SessionId, DateTime StartedAt, string AccountHolder, BreakGlassReviewStatus Status)
{
    public string Text => $"Break-glass access to a student's health record at {Ui.DateTime(StartedAt)} by {AccountHolder}.";
}

public interface IBreakGlassService
{
    Task<BreakGlassStartPage?> StartPageAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> StartAsync(int studentId, BreakGlassForm form, CancellationToken ct = default);

    /// <summary>An access to the student's health record under the session: refused unless it is this account's running session; logged.</summary>
    Task<BreakGlassSessionPage?> OpenAsync(int sessionId, CancellationToken ct = default);

    Task<ServiceResult> EndAsync(int sessionId, CancellationToken ct = default);
    Task<ServiceResult> ReviewAsync(int sessionId, BreakGlassReviewForm form, CancellationToken ct = default);

    /// <summary>In-app security notices for the current person (sessions waiting for review, and the reader's own).</summary>
    Task<IReadOnlyList<BreakGlassNotice>> NoticesAsync(CancellationToken ct = default);
}

public sealed class BreakGlassService(SchoolDbContext db, IClinicAccess clinic, ICurrentUser user, IIndividualAccountPolicy individuals,
    IOptionsMonitor<HealthClinicOptions> options, IModuleActivityLog activity, ClinicAccessRecorder recorder) : IBreakGlassService
{
    public const string RecordType = "BreakGlassSession";
    public const string NotIndividual =
        "Break-glass on real medical records needs a verified individual Super Admin account. The shared Super Admin account cannot be used.";
    public const string OnlySuperAdmin = "Only a signed-in Super Admin can start break-glass access.";

    public async Task<BreakGlassStartPage?> StartPageAsync(int studentId, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        EnsureRecordsOpen();
        var student = await StudentAsync(studentId, ct);
        if (student is null) return null;
        var now = SchoolTime.Current.UtcNow;
        var account = user.AccountId!;
        var active = await db.HealthBreakGlassSessions.AsNoTracking()
            .Where(s => s.ActorUserAccountId == account && s.StudentId == studentId && s.EndedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.Id).FirstOrDefaultAsync(ct);
        return new BreakGlassStartPage
        {
            Student = student, AccountHolder = Holder(), Minutes = (int)options.CurrentValue.BreakGlassDuration.TotalMinutes,
            ActorIsIndividual = await individuals.IsIndividualAsync(user, ct), RealDataApproved = options.CurrentValue.RealDataApproved, Active = active,
        };
    }

    public async Task<ServiceResult> StartAsync(int studentId, BreakGlassForm form, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        EnsureRecordsOpen();
        var o = options.CurrentValue;
        var individual = await individuals.IsIndividualAsync(user, ct);
        if (o.RealDataApproved && !individual) return ServiceResult.Fail("", NotIndividual);
        var student = await StudentAsync(studentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");

        var result = new ServiceResult();
        var reason = form.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length < HealthBreakGlassSession.ReasonMinLength)
            result.AddError(nameof(form.Reason), $"Explain the emergency in at least {HealthBreakGlassSession.ReasonMinLength} characters.");
        else if (reason.Length > HealthBreakGlassSession.ReasonMaxLength)
            result.AddError(nameof(form.Reason), $"Keep the reason under {HealthBreakGlassSession.ReasonMaxLength} characters.");
        if (!form.Acknowledged) result.AddError(nameof(form.Acknowledged), "Confirm that you understand this access is logged, notified and reviewed.");
        if (!result.Succeeded) return result;

        var now = SchoolTime.Current.UtcNow;
        var account = user.AccountId!;
        if (await db.HealthBreakGlassSessions.AnyAsync(s => s.ActorUserAccountId == account && s.StudentId == studentId && s.EndedAt == null && s.ExpiresAt > now, ct))
            return ServiceResult.Fail("", "You already have break-glass access to this student running. End it before starting a new one.");

        // The actor comes only from the signed-in account (never from the form).
        var session = new HealthBreakGlassSession
        {
            ActorUserAccountId = account,
            ActorAccountName = ModuleActivityLog.Cut(user.AccountUserName ?? user.AccountName() ?? account, HealthBreakGlassSession.ActorMaxLength)!,
            ActorDisplayName = ModuleActivityLog.Cut(user.Name, HealthBreakGlassSession.ActorMaxLength),
            ActorStaffId = user.StaffId,
            ActorIsIndividual = individual,
            StudentId = studentId,
            Reason = reason!,
            ReasonAcknowledged = true,
            StartedAt = now,
            ExpiresAt = now + o.BreakGlassDuration,
            NotificationCreatedAt = now,
            ReviewStatus = BreakGlassReviewStatus.Pending,
        };
        db.HealthBreakGlassSessions.Add(session);
        await db.SaveChangesAsync(ct);
        // The activity timeline: no reason text and no student detail in the summary.
        activity.Add(ErpModule.HealthClinic, RecordType, session.Id, "Started", $"Break-glass started by {Holder()} until {Ui.DateTime(session.ExpiresAt)}.");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(session.Id);
    }

    public async Task<BreakGlassSessionPage?> OpenAsync(int sessionId, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        EnsureRecordsOpen();
        var session = await OwnSessionAsync(sessionId, ct);
        if (session is null) return null;
        var now = SchoolTime.Current.UtcNow;
        if (!session.IsActiveAt(now)) throw new BreakGlassExpiredException();
        if (options.CurrentValue.RealDataApproved && (!session.ActorIsIndividual || !await individuals.IsIndividualAsync(user, ct)))
            throw new Erp.ModuleAccessDeniedException(NotIndividual);
        var student = await StudentAsync(session.StudentId, ct);
        if (student is null) return null;
        await recorder.RecordAsync("Student", session.StudentId, "Health record (break-glass)", SensitiveAccessAction.BreakGlassView,
            session.StudentId, session.Reason, session.Id, ct);
        return new BreakGlassSessionPage { Session = session, Student = student };
    }

    public async Task<ServiceResult> EndAsync(int sessionId, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var account = user.AccountId!;
        var session = await db.HealthBreakGlassSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.ActorUserAccountId == account, ct);
        if (session is null) return ServiceResult.Fail("", "This break-glass session no longer exists.");
        if (session.EndedAt is not null) return ServiceResult.Fail("", "This break-glass session has already ended.");
        var now = SchoolTime.Current.UtcNow;
        session.EndedAt = now < session.ExpiresAt ? now : session.ExpiresAt;
        session.EndedBy = ModuleActivityLog.Cut(Holder(), HealthBreakGlassSession.ActorMaxLength);
        activity.Add(ErpModule.HealthClinic, RecordType, session.Id, "Ended", $"Break-glass ended by {Holder()}.");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(session.Id);
    }

    public async Task<ServiceResult> ReviewAsync(int sessionId, BreakGlassReviewForm form, CancellationToken ct = default)
    {
        clinic.EnsureVerified();
        // Reviews are by access-log holders (the Super Admin included); nobody reviews a session their own account used (below).
        if (!await clinic.HasAsync(ClinicPermission.AccessLogView, ct)) throw new Erp.ModuleAccessDeniedException();
        var session = await db.HealthBreakGlassSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null) return ServiceResult.Fail("", "This break-glass session no longer exists.");
        if (session.ActorUserAccountId == user.AccountId) return ServiceResult.Fail("", "A session cannot be reviewed by the account that used it.");
        if (session.ReviewStatus == BreakGlassReviewStatus.Reviewed) return ServiceResult.Fail("", "This session has already been reviewed.");
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) return ServiceResult.Fail(nameof(form.Outcome), "Choose the outcome of the review.");
        var note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();
        if (note is { Length: > HealthBreakGlassSession.NoteMaxLength }) return ServiceResult.Fail(nameof(form.Note), $"Keep the note under {HealthBreakGlassSession.NoteMaxLength} characters.");
        if (outcome != BreakGlassReviewOutcome.Justified && note is null) return ServiceResult.Fail(nameof(form.Note), "Say why the access is questioned or referred.");
        session.ReviewStatus = BreakGlassReviewStatus.Reviewed;
        session.ReviewOutcome = outcome;
        session.ReviewNote = note;
        session.ReviewedBy = ModuleActivityLog.Cut(user.AccountName() ?? user.AccountUserName ?? "", HealthBreakGlassSession.ActorMaxLength);
        session.ReviewedByStaffId = user.StaffId;
        session.ReviewedAt = SchoolTime.Current.UtcNow;
        activity.Add(ErpModule.HealthClinic, RecordType, session.Id, "Reviewed", $"Reviewed: {BreakGlassLabels.Outcome(outcome)}.");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(session.Id);
    }

    public async Task<IReadOnlyList<BreakGlassNotice>> NoticesAsync(CancellationToken ct = default)
    {
        if (!clinic.Enabled || !clinic.Verified) return [];
        IQueryable<HealthBreakGlassSession> q = db.HealthBreakGlassSessions.AsNoTracking();
        if (await clinic.HasAsync(ClinicPermission.AccessLogView, ct) || await clinic.HasAsync(ClinicPermission.MedicationsAuthorize, ct))
        {
            // Sessions waiting for review, and the reader's own sessions (so a Super Admin also sees how its own were reviewed).
            var account = user.AccountId;
            q = q.Where(s => s.ReviewStatus == BreakGlassReviewStatus.Pending || (account != null && s.ActorUserAccountId == account));
        }
        else return [];
        return (await q.OrderByDescending(s => s.StartedAt).Take(20)
                .Select(s => new { s.Id, s.StartedAt, s.ActorDisplayName, s.ActorAccountName, s.ReviewStatus }).ToListAsync(ct))
            .Select(s => new BreakGlassNotice(s.Id, s.StartedAt, s.ActorDisplayName ?? s.ActorAccountName, s.ReviewStatus)).ToList();
    }

    private void EnsureSuperAdmin()
    {
        clinic.EnsureVerified();
        if (!clinic.IsVerifiedSuperAdmin || string.IsNullOrEmpty(user.AccountId)) throw new Erp.ModuleAccessDeniedException(OnlySuperAdmin);
    }

    // Clinical records locked (real medical data not approved on a real database): there is nothing to break the glass for, and
    // starting a session would record a real student's name with a reason. Ending a session stays possible.
    private void EnsureRecordsOpen()
    {
        if (clinic.RecordsLocked) throw new Erp.ModuleAccessDeniedException(HealthClinicOptions.RecordsLockedMessage);
    }

    private Task<HealthBreakGlassSession?> OwnSessionAsync(int sessionId, CancellationToken ct)
    {
        var account = user.AccountId!;
        return db.HealthBreakGlassSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId && s.ActorUserAccountId == account, ct);
    }

    private Task<BreakGlassStudent?> StudentAsync(int studentId, CancellationToken ct) =>
        db.Students.AsNoTracking().Where(s => s.Id == studentId)
            .Select(s => new BreakGlassStudent(s.Id, s.FullName, s.SchoolClass.Name)).FirstOrDefaultAsync(ct);

    private string Holder() => user.Name ?? user.AccountUserName ?? CurrentUserNames.SuperAdmin;
}

/// <summary>The break-glass session has ended or expired: a new one needs a new reason.</summary>
public sealed class BreakGlassExpiredException() : InvalidOperationException("This break-glass session has ended. Start a new one with a new reason.");

public static class BreakGlassLabels
{
    public static string Outcome(BreakGlassReviewOutcome o) => o switch
    {
        BreakGlassReviewOutcome.Justified => "Justified",
        BreakGlassReviewOutcome.Questioned => "Questioned",
        BreakGlassReviewOutcome.ReferredToDpo => "Referred to the DPO",
        _ => "Not recorded",
    };

    public static string Action(SensitiveAccessAction? a) => a switch
    {
        null => "View",
        SensitiveAccessAction.View => "View",
        SensitiveAccessAction.Print => "Print",
        SensitiveAccessAction.Download => "Download",
        SensitiveAccessAction.Export => "Export",
        SensitiveAccessAction.Edit => "Edit",
        SensitiveAccessAction.BreakGlassView => "Break-glass view",
        _ => "Not recorded",
    };
}

// ============================================================================ access log page (read-only)

public sealed class ClinicAccessLogQuery
{
    public int? StudentId { get; set; }
    public string? Actor { get; set; }
    public SensitiveAccessAction? Action { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? Session { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record ClinicAccessLogRow(long Id, DateTime At, string? Actor, SensitiveAccessAction? Action, string RecordType, int RecordId,
    string Section, int? SubjectStudentId, string? StudentName, int? BreakGlassSessionId);

public sealed class ClinicAccessLogPage
{
    public required ClinicAccessLogQuery Query { get; init; }
    public required PagedResult<ClinicAccessLogRow> Rows { get; init; }
    public required IReadOnlyList<HealthBreakGlassSession> Sessions { get; init; }
    public required IReadOnlyDictionary<int, string> SessionStudents { get; init; }

    /// <summary>Always false since 16 Dec 2026 (the Super Admin sees the whole log); kept for the view.</summary>
    public required bool OwnSessionsOnly { get; init; }

    /// <summary>The viewer may record reviews.</summary>
    public required bool CanReview { get; init; }
}

/// <summary>
/// The clinic access log (read-only): who opened health information, and break-glass sessions with their review. Access-log
/// holders, the Super Admin included, see the whole clinic log; nobody reviews a session their own account used.
/// There is no method to change or delete a log row.
/// </summary>
public interface IClinicAccessLogService
{
    Task<ClinicAccessLogPage> PageAsync(ClinicAccessLogQuery query, CancellationToken ct = default);
}

public sealed class ClinicAccessLogService(SchoolDbContext db, IClinicAccess clinic, ICurrentUser user) : IClinicAccessLogService
{
    public const int PageSize = 50;

    public async Task<ClinicAccessLogPage> PageAsync(ClinicAccessLogQuery query, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.AccessLogView, ct);
        // The whole log for every holder of AccessLogView, the Super Admin included (it holds every clinic permission).
        var sessions = db.HealthBreakGlassSessions.AsNoTracking();
        var rows = db.SensitiveAccessLogs.AsNoTracking().Where(l => l.Module == ErpModule.HealthClinic);

        if (query.StudentId is { } sid) rows = rows.Where(l => l.SubjectStudentId == sid);
        var actor = query.Actor?.Trim();
        if (!string.IsNullOrEmpty(actor)) rows = rows.Where(l => l.Actor != null && l.Actor.Contains(actor));
        if (query.Action is { } action && Enum.IsDefined(action))
            rows = action == SensitiveAccessAction.View ? rows.Where(l => l.Action == action || l.Action == null) : rows.Where(l => l.Action == action);
        else query.Action = null;
        if (query.From is { } from) { var f = SchoolTime.Current.StartOfDayUtc(from); rows = rows.Where(l => l.At >= f); }
        if (query.To is { } to) { var t = SchoolTime.Current.StartOfDayUtc(to.AddDays(1)); rows = rows.Where(l => l.At < t); }
        if (query.Session is { } session) rows = rows.Where(l => l.BreakGlassSessionId == session);

        var total = await rows.CountAsync(ct);
        var page = Paging.ClampPage(query.Page, total, PageSize);
        query.Page = page;
        var items = await rows.OrderByDescending(l => l.At).ThenByDescending(l => l.Id).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(l => new ClinicAccessLogRow(l.Id, l.At, l.Actor, l.Action, l.RecordType, l.RecordId, l.Section, l.SubjectStudentId,
                db.Students.Where(s => s.Id == l.SubjectStudentId).Select(s => s.FullName).FirstOrDefault(), l.BreakGlassSessionId))
            .ToListAsync(ct);

        var sessionList = await sessions.OrderBy(s => s.ReviewStatus).ThenByDescending(s => s.StartedAt).Take(100).ToListAsync(ct);
        var studentIds = sessionList.Select(s => s.StudentId).Distinct().ToList();
        var names = await db.Students.AsNoTracking().Where(s => studentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, ct);
        return new ClinicAccessLogPage
        {
            Query = query,
            Rows = new PagedResult<ClinicAccessLogRow> { Items = items, TotalCount = total, Page = page, PageSize = PageSize },
            Sessions = sessionList, SessionStudents = names, OwnSessionsOnly = false, CanReview = true,
        };
    }
}
