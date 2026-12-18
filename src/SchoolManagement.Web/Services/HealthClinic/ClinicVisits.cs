using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ labels

public static class ClinicVisitLabels
{
    public static string Time(DateTime utc) => TimeText.OfUtc(utc);
    public static string DateTime(DateTime utc) => TimeText.DateAndTimeOfUtc(utc);
    public static int Minutes(DateTime from, DateTime? to = null) => Math.Max(0, (int)((to ?? SchoolTime.Current.UtcNow) - from).TotalMinutes);

    public static string Status(ClinicVisitStatus s) => s switch
    {
        ClinicVisitStatus.EnRoute => "On the way",
        ClinicVisitStatus.InClinic => "In clinic",
        ClinicVisitStatus.Observation => "Observation",
        ClinicVisitStatus.AwaitingPickup => "Waiting for pickup",
        ClinicVisitStatus.Closed => "Closed",
        ClinicVisitStatus.Voided => "Voided",
        _ => HealthLabels.NotRecorded,
    };

    public static string StatusTone(ClinicVisitStatus s) => s switch
    {
        ClinicVisitStatus.AwaitingPickup => "hc-pill--warn",
        ClinicVisitStatus.Closed => "hc-pill--ok",
        ClinicVisitStatus.Voided => "",
        _ => "hc-pill--info",
    };

    public static string Location(ClinicVisitLocation l) => l switch
    {
        ClinicVisitLocation.Assessment => "Assessment",
        ClinicVisitLocation.Bed => "Resting bed",
        ClinicVisitLocation.Isolation => "Isolation",
        _ => HealthLabels.NotRecorded,
    };

    public static string Source(ClinicVisitSource s) => s switch
    {
        ClinicVisitSource.WalkIn => "Walk-in",
        ClinicVisitSource.FloorMovement => "Sent from class (Floor Management)",
        ClinicVisitSource.FloorLessonExit => "Lesson exit (Floor Monitoring)",
        ClinicVisitSource.TeacherSent => "Sent by a teacher",
        ClinicVisitSource.Injury => "Injury",
        ClinicVisitSource.Scheduled => "Scheduled",
        _ => HealthLabels.NotRecorded,
    };

    public static string Disposition(ClinicDisposition? d) => d switch
    {
        null => HealthLabels.NotRecorded,
        ClinicDisposition.ReturnedToClass => "Returned to class",
        ClinicDisposition.Rested => "Rested, then returned to class",
        ClinicDisposition.SentHome => "Sent home (released to the guardian)",
        ClinicDisposition.Referred => "Referred",
        ClinicDisposition.Ambulance => "Ambulance",
        _ => HealthLabels.NotRecorded,
    };

    public static string Referral(ClinicReferralTarget? r) => r switch
    {
        null => HealthLabels.NotRecorded,
        ClinicReferralTarget.Doctor => "Doctor",
        ClinicReferralTarget.Hospital => "Hospital",
        ClinicReferralTarget.Counsellor => "Counsellor",
        ClinicReferralTarget.ChildProtection => "Child protection",
        _ => "Other",
    };

    public static string Channel(GuardianContactChannel? c) => c switch
    {
        null => HealthLabels.NotRecorded,
        GuardianContactChannel.Phone => "Phone call",
        GuardianContactChannel.InPerson => "In person",
        GuardianContactChannel.Message => "Message",
        _ => "Other",
    };

    public static string Outcome(GuardianContactOutcome? o) => o switch
    {
        null => HealthLabels.NotRecorded,
        GuardianContactOutcome.Reached => "Spoke with the guardian",
        GuardianContactOutcome.NoAnswer => "No answer",
        GuardianContactOutcome.MessageLeft => "Message left",
        _ => "Other",
    };

    public static string Pickup(DismissalStatus s) => s switch
    {
        DismissalStatus.Requested => "Awaiting Student Affairs approval",
        DismissalStatus.Approved => "Approved: waiting for the guardian at the gate",
        DismissalStatus.Rejected => "Rejected by Student Affairs",
        DismissalStatus.Released => "Released to the guardian",
        DismissalStatus.Cancelled => "Cancelled",
        _ => HealthLabels.NotRecorded,
    };

    /// <summary>The fixed operational wording used everywhere outside the clinic (no complaint, no diagnosis).</summary>
    public const string NoGuardianMessageSent = "Recorded by clinic staff. THRYD sends no message to guardians and cannot confirm delivery.";
}

// ============================================================================ view models and forms

public sealed record BoardVisitRow(int Id, string Number, int StudentId, string StudentName, string? ClassName, ClinicVisitStatus Status, ClinicVisitLocation Location,
    DateTime ArrivedAt, int Minutes, string? PickupNumber, DismissalStatus? PickupStatus, string? PickupIssue, bool HasOpenMovement,
    DateTime? ReturnConfirmedAt = null);

public sealed record OnTheWayRow(int MovementId, int StudentId, string StudentName, string ClassName, DateTime ExitAt, int Minutes, bool Overdue);

/// <summary>A Floor Monitoring exit to the clinic: counts only, never a student (D6).</summary>
public sealed record UnidentifiedExitRow(int ExitId, string ClassName, int PeriodNumber, TimeOnly ExitTime, int StudentCount, int VisitsLinked);

public sealed class ClinicBoardPage
{
    public required IReadOnlyList<OnTheWayRow> OnTheWay { get; init; }
    public required IReadOnlyList<BoardVisitRow> InClinic { get; init; }
    public required IReadOnlyList<BoardVisitRow> Observation { get; init; }
    public required IReadOnlyList<BoardVisitRow> AwaitingPickup { get; init; }
    public required IReadOnlyList<UnidentifiedExitRow> Exits { get; init; }
    public required ClinicSettingsView Settings { get; init; }
    public required int OverdueMinutes { get; init; }
    public required DateTime GeneratedAt { get; init; }
    public required bool CanLog { get; init; }
    public string? Search { get; init; }
}

public sealed record ClinicSearchRow(int Id, string FullName, string? ClassName, int? ListNumber, int? OpenVisitId);

public sealed record ExitOption(int Id, string Label);

public sealed class CheckInPage
{
    public required CheckInForm Form { get; init; }
    public required IReadOnlyList<ClinicSearchRow> Results { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
    public string? Term { get; init; }
    public int? ClassId { get; init; }
    public ClinicStudent? Student { get; init; }
    public int? OpenVisitId { get; init; }
    public HealthConsentCheck? ClinicRecords { get; init; }
    public OnTheWayRow? Movement { get; init; }
    public IReadOnlyList<ExitOption> Exits { get; init; } = [];
    public IReadOnlyList<string> ComplaintCategories { get; init; } = [];

    /// <summary>Phase 2 reception: the chosen student's card (identity, guardians, alerts within the permissions).</summary>
    public ReceptionCard? Card { get; init; }
    public IReadOnlyList<(int Id, string Name)> StaffOptions { get; init; } = [];
}

/// <summary>
/// What reception sees about the chosen student. Guardians and pickup permissions come from Student Affairs; health alerts only
/// with "View health profiles" and a valid clinic-records consent (otherwise <see cref="AlertsWithheld"/> says why).
/// </summary>
public sealed record ReceptionCard(int StudentId, string? StudentNumber, int? Age, bool HasPhoto, IReadOnlyList<VisitGuardian> Guardians,
    IReadOnlyList<ReceptionAlert> Alerts, string? AlertsWithheld);

public sealed record ReceptionAlert(string Name, ConditionSeverity Severity, bool RequiresEpinephrine, string? EpinephrineLocation, bool IsAllergy);

public sealed class CheckInForm
{
    public int? StudentId { get; set; }
    public ClinicVisitSource Source { get; set; } = ClinicVisitSource.WalkIn;
    public int? MovementId { get; set; }
    public int? ExitId { get; set; }
    [StringLength(ClinicVisit.ComplaintCategoryMaxLength)] public string? ComplaintCategory { get; set; }
    [StringLength(ClinicVisit.ComplaintTextMaxLength)] public string? ComplaintText { get; set; }

    // Phase 2 reception.
    public ClinicSentBy? SentBy { get; set; }
    public int? ReferringStaffId { get; set; }
    [StringLength(ClinicVisit.NameMaxLength)] public string? ReferringName { get; set; }
    public bool? Escorted { get; set; }
    [StringLength(ClinicVisit.NoteMaxLength)] public string? Origin { get; set; }
    public List<string> Reasons { get; set; } = [];
    public ClinicUrgency Urgency { get; set; } = ClinicUrgency.Routine;
    [StringLength(ClinicVisit.ComplaintTextMaxLength)] public string? ReceptionNote { get; set; }
}

public sealed record VitalsRow(int Id, DateTime RecordedAt, decimal? TemperatureC, int? Systolic, int? Diastolic, int? Pulse, int? RespiratoryRate, int? SpO2,
    int? GlucoseMgDl, int? PainScore, string? By, DateTime? StruckAt, string? StruckReason);

public sealed record VisitEventRow(DateTime At, string? By, ClinicVisitEventKind Kind, string Summary);

public sealed record VisitGuardian(int Id, string Name, string Relation, string Phone, bool CanPickUp, bool PickupRestricted, string? RestrictionNote, bool IsEmergencyContact);

public sealed record VisitMovement(int Id, string ToName, DateTime ExitAt, DateTime? ReturnAt, bool Voided);

public sealed record VisitPickup(int Id, string Number, DismissalStatus Status, DateTime? ReleasedAt, string? ReleasedToName);

public sealed class ClinicVisitPage
{
    public required int Id { get; init; }
    public required string Number { get; init; }
    public required ClinicStudent Student { get; init; }
    public required ClinicVisitStatus Status { get; init; }
    public required ClinicVisitLocation Location { get; init; }
    public required ClinicVisitSource Source { get; init; }
    public required DateTime ArrivedAt { get; init; }
    public DateTime? LeftAt { get; init; }
    public ClinicDisposition? Disposition { get; init; }
    public ClinicReferralTarget? ReferralTarget { get; init; }
    public required bool RecordedWithoutConsent { get; init; }
    public string? AttendedBy { get; init; }
    public required HealthConsentCheck ClinicRecords { get; init; }

    /// <summary>Shown only with a valid ClinicRecords consent (and never for a minimal operational record).</summary>
    public required bool ClinicalShown { get; init; }
    public string? ComplaintCategory { get; init; }
    public string? ComplaintText { get; init; }
    public string? Assessment { get; init; }
    public string? Treatment { get; init; }
    public string? ConfidentialNote { get; init; }
    public bool HeadInjury { get; init; }
    public string? ReferralNote { get; init; }
    public required IReadOnlyList<VitalsRow> Vitals { get; init; }

    public required bool GuardianContacted { get; init; }
    public string? ContactedGuardianName { get; init; }
    public GuardianContactChannel? ContactChannel { get; init; }
    public GuardianContactOutcome? ContactOutcome { get; init; }
    public DateTime? ContactedAt { get; init; }
    public string? ContactedBy { get; init; }
    public required IReadOnlyList<VisitGuardian> Guardians { get; init; }

    public VisitMovement? Movement { get; init; }
    public string? ExitLabel { get; init; }
    public VisitPickup? Pickup { get; init; }
    public string? PickupIssue { get; init; }
    public DateTime? ReturnConfirmedAt { get; init; }
    public string? ReturnConfirmedBy { get; init; }
    public string? VoidReason { get; init; }
    public required IReadOnlyList<VisitEventRow> Events { get; init; }
    public required string Version { get; init; }
    public required bool CanLog { get; init; }
    public required bool CanCorrect { get; init; }
    public required IReadOnlyList<string> ComplaintCategories { get; init; }

    /// <summary>Phase 1d/1e records linked to this visit (filled by the clinic controller when the viewer may see them).</summary>
    public IReadOnlyList<(string Label, string Href)> Linked { get; set; } = [];

    public bool IsOpen => Status is ClinicVisitStatus.EnRoute or ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation or ClinicVisitStatus.AwaitingPickup;
}

public sealed class ClinicalForm
{
    public string? Version { get; set; }
    [StringLength(ClinicVisit.ComplaintCategoryMaxLength)] public string? ComplaintCategory { get; set; }
    [StringLength(ClinicVisit.ComplaintTextMaxLength)] public string? ComplaintText { get; set; }
    [StringLength(ClinicVisit.ClinicalMaxLength)] public string? Assessment { get; set; }
    [StringLength(ClinicVisit.ClinicalMaxLength)] public string? Treatment { get; set; }
    [StringLength(ClinicVisit.ClinicalMaxLength)] public string? ConfidentialNote { get; set; }
    public bool HeadInjury { get; set; }
    public ClinicReferralTarget? ReferralTarget { get; set; }
    [StringLength(ClinicVisit.ClinicalMaxLength)] public string? ReferralNote { get; set; }

    /// <summary>Required to correct a closed visit (VisitsCorrect).</summary>
    [StringLength(ClinicVisit.NoteMaxLength)] public string? CorrectionReason { get; set; }
}

public sealed class VitalsForm
{
    public decimal? TemperatureC { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? Pulse { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
    public int? GlucoseMgDl { get; set; }
    public int? PainScore { get; set; }
}

public sealed class GuardianContactForm
{
    public string? Version { get; set; }
    public int? GuardianId { get; set; }
    public GuardianContactChannel? Channel { get; set; }
    public GuardianContactOutcome? Outcome { get; set; }
}

public sealed class CloseVisitForm
{
    public string? Version { get; set; }
    public ClinicDisposition? Disposition { get; set; }
    public ClinicReferralTarget? ReferralTarget { get; set; }
}

public sealed class VisitQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public ClinicVisitStatus? Status { get; set; }
    public ClinicDisposition? Disposition { get; set; }
    public int? ClassId { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record VisitListRow(int Id, string Number, int StudentId, string StudentName, string? ClassName, DateTime ArrivedAt, DateTime? LeftAt,
    ClinicVisitStatus Status, ClinicDisposition? Disposition, ClinicVisitSource Source, bool OperationalOnly, string? ComplaintCategory);

public sealed class VisitListPage
{
    public required VisitQuery Query { get; init; }
    public required PagedResult<VisitListRow> Rows { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
}

// ============================================================================ the service

public interface IClinicVisitService
{
    Task<ClinicBoardPage> BoardAsync(string? search = null, CancellationToken ct = default);
    Task<CheckInPage> CheckInPageAsync(int? studentId, int? movementId, string? term, int? classId, CheckInForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> CheckInAsync(CheckInForm form, CancellationToken ct = default);
    Task<VisitListPage> ListAsync(VisitQuery query, CancellationToken ct = default);
    Task<ClinicVisitPage?> GetAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> SaveClinicalAsync(int id, ClinicalForm form, CancellationToken ct = default);
    Task<ServiceResult> AddVitalsAsync(int id, VitalsForm form, CancellationToken ct = default);
    Task<ServiceResult> StrikeVitalsAsync(int vitalsId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> MoveAsync(int id, ClinicVisitStatus status, ClinicVisitLocation location, string? version, CancellationToken ct = default);
    Task<ServiceResult> RecordGuardianContactAsync(int id, GuardianContactForm form, CancellationToken ct = default);
    Task<ServiceResult> SendHomeAsync(int id, int? pickupGuardianId, string? version, CancellationToken ct = default);
    Task<ServiceResult> ConfirmReturnAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> CloseAsync(int id, CloseVisitForm form, CancellationToken ct = default);
    Task<ServiceResult> VoidAsync(int id, string? reason, string? version, CancellationToken ct = default);

    /// <summary>
    /// Brings visits waiting for pickup in line with their Student Affairs request: released → closed (left at the release
    /// time); rejected or cancelled → back in the clinic with a board warning. Nothing else marks a student as gone.
    /// </summary>
    Task<int> SyncPickupsAsync(CancellationToken ct = default);
}

/// <summary>
/// Clinic visits (blueprint §4.5, §7 A–D). Every method checks its clinic permission (sign-in required; no implicit Super
/// Admin). The clinical part needs a valid health-data consent covering clinic records at the time of each save and each view
/// (O20: without it the visit is a minimal operational record and clinical fields are refused; nothing bypasses this). Sending
/// home creates a Student Affairs early-dismissal request (Requested, channel Clinic, fixed reason) in the clinic's own
/// transaction (D4); the guardian collects the student (O8) and the visit closes only when the gate records the release.
/// Return to class confirms the linked Floor Audit movement at the server's time (D5); closing a visit never closes a movement.
/// </summary>
public sealed class ClinicVisitService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicFieldCipher cipher, ICurrentUser user, ISerialNumberService serials, IClinicSettingsService settings, IDismissalService dismissals,
    IStudentMovementService movements, IAttendanceAlertService? alerts = null, IStudentPhotoStore? photos = null) : IClinicVisitService
{
    /// <summary>
    /// After a visit starts, ends or is voided, the student's lesson-absence alerts for that day are re-checked (blueprint §7 E.3):
    /// a lesson during the visit raises none, and a voided visit brings them back. Marks are never changed. Best effort: an alert
    /// sync failure never undoes the clinic record.
    /// </summary>
    private async Task ResyncLessonsAsync(int studentId, DateTime arrivedAtUtc, CancellationToken ct)
    {
        if (alerts is null) return;
        try { await alerts.SyncLessonDayAsync([studentId], DateOnly.FromDateTime(SchoolTime.Current.ToLocal(arrivedAtUtc)), ct); }
        catch (Exception e) when (e is DbUpdateException or InvalidOperationException) { db.ChangeTracker.Clear(); }
    }

    public const string RecordType = "ClinicVisit";
    public const string Series = "CV";
    public const int PageSize = 25;
    public const string StaleMessage = "Someone else changed this visit. Reload the page and try again.";
    public const string NoConsent = "Clinical details cannot be recorded: there is no valid health data consent covering clinic records. Only the visit's operational facts can be recorded.";
    public const string NotOpen = "This visit is closed. A closed visit can only be corrected, with a reason.";
    public const string OpenVisitExists = "This student already has an open clinic visit.";

    private const string VisitsTable = "ClinicVisits";
    private const string EventsTable = "ClinicVisitEvents";

    private static readonly ClinicVisitStatus[] OpenStatuses = [ClinicVisitStatus.EnRoute, ClinicVisitStatus.InClinic, ClinicVisitStatus.Observation, ClinicVisitStatus.AwaitingPickup];

    // ------------------------------------------------------------------ board

    public async Task<ClinicBoardPage> BoardAsync(string? search = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.BoardView, ct);
        await SyncPickupsAsync(ct);
        var now = SchoolTime.Current.UtcNow;
        var today = SchoolTime.Current.Today;
        var config = await settings.GetAsync(ct);
        var overdue = await movements.OverdueMinutesAsync(ct);
        var term = TextNormalizer.CleanText(search);

        var visits = db.ClinicVisits.AsNoTracking().Where(v => OpenStatuses.Contains(v.Status));
        if (term.Length > 0) visits = visits.Where(v => v.Student.FullName.Contains(term));
        var rows = await visits.OrderBy(v => v.ArrivedAt)
            .Select(v => new
            {
                v.Id, v.Number, v.StudentId, Name = v.Student.FullName, ClassName = v.SchoolClass != null ? v.SchoolClass.Name : null, v.Status, v.Location, v.ArrivedAt,
                PickupNumber = v.DismissalRequest != null ? v.DismissalRequest.Number : null,
                PickupStatus = v.DismissalRequest != null ? (DismissalStatus?)v.DismissalRequest.Status : null, v.PickupIssue,
                OpenMovement = v.StudentMovement != null && v.StudentMovement.ReturnAt == null && v.StudentMovement.VoidedAt == null,
                v.ReturnConfirmedAt,
            }).ToListAsync(ct);
        var board = rows.Select(r => new BoardVisitRow(r.Id, r.Number, r.StudentId, r.Name, r.ClassName, r.Status, r.Location, r.ArrivedAt,
            ClinicVisitLabels.Minutes(r.ArrivedAt, now), r.PickupNumber, r.Status == ClinicVisitStatus.AwaitingPickup ? r.PickupStatus : null, r.PickupIssue, r.OpenMovement, r.ReturnConfirmedAt)).ToList();

        var onTheWay = new List<OnTheWayRow>();
        if (config.ClinicAreaValid && config.ClinicAreaId is { } area)
        {
            var linked = db.ClinicVisits.Where(v => v.StudentMovementId != null).Select(v => v.StudentMovementId);
            var moving = db.StudentMovements.AsNoTracking()
                .Where(m => m.Date == today && m.ToAreaId == area && m.ReturnAt == null && m.VoidedAt == null && !linked.Contains(m.Id));
            if (term.Length > 0) moving = moving.Where(m => m.Student.FullName.Contains(term));
            onTheWay = (await moving.OrderBy(m => m.ExitAt).Select(m => new { m.Id, m.StudentId, Name = m.Student.FullName, Class = m.FromClass.Name, m.ExitAt }).ToListAsync(ct))
                .Select(m =>
                {
                    var minutes = ClinicVisitLabels.Minutes(m.ExitAt, now);
                    return new OnTheWayRow(m.Id, m.StudentId, m.Name, m.Class, m.ExitAt, minutes, minutes > overdue);
                }).ToList();
        }

        var exits = await UnidentifiedExitsAsync(today, null, ct);
        // The board names students (who is in the clinic): one access-log row per board view or refresh.
        await recorder.RecordAsync("ClinicBoard", 0, "Clinic board", SensitiveAccessAction.View, null, ct: ct);
        return new ClinicBoardPage
        {
            OnTheWay = onTheWay,
            InClinic = board.Where(r => r.Status is ClinicVisitStatus.InClinic or ClinicVisitStatus.EnRoute && r.Location != ClinicVisitLocation.Isolation).ToList(),
            Observation = board.Where(r => r.Status == ClinicVisitStatus.Observation || (r.Status == ClinicVisitStatus.InClinic && r.Location == ClinicVisitLocation.Isolation)).ToList(),
            AwaitingPickup = board.Where(r => r.Status == ClinicVisitStatus.AwaitingPickup).ToList(),
            Exits = exits, Settings = config, OverdueMinutes = overdue, GeneratedAt = now,
            CanLog = await clinic.HasAsync(ClinicPermission.VisitsLog, ct), Search = term.Length == 0 ? null : term,
        };
    }

    /// <summary>Today's Floor Monitoring exits to the clinic: class, period, time and counts only (D6).</summary>
    private async Task<List<UnidentifiedExitRow>> UnidentifiedExitsAsync(DateOnly date, int? classId, CancellationToken ct)
    {
        var q = db.FloorLessonExits.AsNoTracking().Where(x => x.Session.Date == date && x.VoidedAt == null && x.Destination == LessonExitDestination.Clinic);
        if (classId is { } c) q = q.Where(x => x.Session.SchoolClassId == c);
        return (await q.OrderBy(x => x.ExitTime)
                .Select(x => new { x.Id, x.Session.ClassName, x.Session.PeriodNumber, x.ExitTime, x.StudentCount, Linked = db.ClinicVisits.Count(v => v.FloorLessonExitId == x.Id && v.Status != ClinicVisitStatus.Voided) })
                .ToListAsync(ct))
            .Select(x => new UnidentifiedExitRow(x.Id, x.ClassName, x.PeriodNumber, x.ExitTime, x.StudentCount, x.Linked)).ToList();
    }

    // ------------------------------------------------------------------ check-in

    public async Task<CheckInPage> CheckInPageAsync(int? studentId, int? movementId, string? term, int? classId, CheckInForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var today = SchoolTime.Current.Today;
        var form = posted ?? new CheckInForm { StudentId = studentId, MovementId = movementId };
        OnTheWayRow? movement = null;
        if (form.MovementId is { } mid)
        {
            movement = await MovementForCheckInAsync(mid, ct);
            if (movement is null) form.MovementId = null;
            else { form.StudentId = movement.StudentId; form.Source = ClinicVisitSource.FloorMovement; }
        }
        var clean = TextNormalizer.CleanText(term);
        var results = new List<ClinicSearchRow>();
        if (form.StudentId is null && (clean.Length > 0 || classId is not null))
        {
            var q = db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active);
            if (classId is { } cid) q = q.Where(s => s.SchoolClassId == cid);
            if (clean.Length > 0)
                q = int.TryParse(clean, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? q.Where(s => s.ListNumber == n || s.FullName.Contains(clean)) : q.Where(s => s.FullName.Contains(clean));
            results = await q.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName).Take(30)
                .Select(s => new ClinicSearchRow(s.Id, s.FullName, s.SchoolClass.Name, s.ListNumber,
                    db.ClinicVisits.Where(v => v.StudentId == s.Id && OpenStatuses.Contains(v.Status)).Select(v => (int?)v.Id).FirstOrDefault()))
                .ToListAsync(ct);
        }
        ClinicStudent? student = null;
        int? openVisit = null;
        HealthConsentCheck? consent = null;
        var exits = new List<ExitOption>();
        if (form.StudentId is { } sid && await ClinicStudents.FindAsync(db, sid, ct) is { } s)
        {
            student = s;
            openVisit = await db.ClinicVisits.Where(v => v.StudentId == sid && OpenStatuses.Contains(v.Status)).Select(v => (int?)v.Id).FirstOrDefaultAsync(ct);
            consent = await HealthConsentGate.ClinicRecordsAsync(db, sid, ct);
            exits = (await UnidentifiedExitsAsync(today, s.ClassId, ct)).Where(e => e.VisitsLinked < e.StudentCount)
                .Select(e => new ExitOption(e.ExitId, $"Period {e.PeriodNumber}, {TimeText.Of(e.ExitTime)}: {Ui.Plural(e.StudentCount, "student", "students")} sent, {e.VisitsLinked} linked")).ToList();
        }
        else form.StudentId = null;
        var classes = (await db.Classes.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(ct))
            .Select(c => (c.Id, c.Name)).ToList();
        return new CheckInPage
        {
            Form = form, Results = results, Classes = classes, Term = clean.Length == 0 ? null : clean, ClassId = classId, Student = student, OpenVisitId = openVisit,
            ClinicRecords = consent, Movement = movement, Exits = exits, ComplaintCategories = (await settings.GetAsync(ct)).ComplaintCategories,
            Card = student is null ? null : await ReceptionCardAsync(student.Id, consent!, ct),
            StaffOptions = (await db.StaffMembers.AsNoTracking().Where(x => x.ArchivedAt == null).OrderBy(x => x.FullName)
                .Select(x => new { x.Id, x.FullName }).ToListAsync(ct)).Select(x => (x.Id, x.FullName)).ToList(),
        };
    }

    /// <summary>The reception card. Opening it with alerts shown is recorded in the access log.</summary>
    private async Task<ReceptionCard> ReceptionCardAsync(int studentId, HealthConsentCheck consent, CancellationToken ct)
    {
        var s = await db.Students.AsNoTracking().Where(x => x.Id == studentId).Select(x => new { x.StudentNumber, x.BirthDate }).FirstAsync(ct);
        var today = SchoolTime.Current.Today;
        int? age = s.BirthDate is { } b ? today.Year - b.Year - (today < b.AddYears(today.Year - b.Year) ? 1 : 0) : null;
        var guardians = (await StudentRecordService.GuardianLinksAsync(db, studentId, ct))
            .Select(l => new VisitGuardian(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, l.CanPickUp, l.PickupRestricted, l.RestrictionNote, l.IsEmergencyContact)).ToList();
        var alerts = new List<ReceptionAlert>();
        string? withheld = null;
        if (!await clinic.HasAsync(ClinicPermission.ProfilesView, ct)) withheld = "Health alerts need the \"View health profiles\" permission.";
        else if (!consent.IsValid) withheld = "No valid clinic-records consent: health alerts are not shown.";
        else
        {
            alerts = (await db.HealthConditions.AsNoTracking().Where(c => c.StudentId == studentId && c.Active).OrderByDescending(c => c.Severity).ThenBy(c => c.Name)
                .Select(c => new { c.Name, c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, c.Category }).ToListAsync(ct))
                .Select(c => new ReceptionAlert(c.Name, c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, c.Category == HealthConditionCategory.Allergy)).ToList();
            await recorder.RecordAsync("Student", studentId, "Reception health alerts", SensitiveAccessAction.View, studentId, ct: ct);
        }
        return new ReceptionCard(studentId, s.StudentNumber, age, photos?.Find(studentId) is not null, guardians, alerts, withheld);
    }

    /// <summary>An open movement of today to the configured clinic area with no visit linked yet.</summary>
    private async Task<OnTheWayRow?> MovementForCheckInAsync(int movementId, CancellationToken ct)
    {
        var config = await settings.GetAsync(ct);
        if (!config.ClinicAreaValid || config.ClinicAreaId is not { } area) return null;
        var today = SchoolTime.Current.Today;
        var m = await db.StudentMovements.AsNoTracking()
            .Where(x => x.Id == movementId && x.Date == today && x.ToAreaId == area && x.ReturnAt == null && x.VoidedAt == null)
            .Where(x => !db.ClinicVisits.Any(v => v.StudentMovementId == x.Id))
            .Select(x => new { x.Id, x.StudentId, Name = x.Student.FullName, Class = x.FromClass.Name, x.ExitAt }).FirstOrDefaultAsync(ct);
        return m is null ? null : new OnTheWayRow(m.Id, m.StudentId, m.Name, m.Class, m.ExitAt, ClinicVisitLabels.Minutes(m.ExitAt), false);
    }

    public async Task<ServiceResult> CheckInAsync(CheckInForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var result = new ServiceResult();
        var student = form.StudentId is { } sid
            ? await db.Students.AsNoTracking().Where(s => s.Id == sid).Select(s => new { s.Id, s.Status, s.SchoolClassId }).FirstOrDefaultAsync(ct)
            : null;
        if (student is null) return ServiceResult.Fail(nameof(form.StudentId), "Choose the student.");
        if (student.Status != StudentStatus.Active) return ServiceResult.Fail(nameof(form.StudentId), "The student is no longer active.");
        if (await db.ClinicVisits.AnyAsync(v => v.StudentId == student.Id && OpenStatuses.Contains(v.Status), ct)) return ServiceResult.Fail("", OpenVisitExists);

        var source = form.Source;
        if (form.MovementId is { } mid)
        {
            var movement = await MovementForCheckInAsync(mid, ct);
            if (movement is null || movement.StudentId != student.Id)
                result.AddError(nameof(form.MovementId), "This movement cannot be linked: it is not an open movement of this student to the clinic today, or it is already linked.");
            source = ClinicVisitSource.FloorMovement;
        }
        else if (form.ExitId is { } eid)
        {
            var today = SchoolTime.Current.Today;
            var exit = await db.FloorLessonExits.AsNoTracking().Where(x => x.Id == eid && x.Session.Date == today && x.VoidedAt == null && x.Destination == LessonExitDestination.Clinic)
                .Select(x => new { x.Session.SchoolClassId, x.StudentCount, Linked = db.ClinicVisits.Count(v => v.FloorLessonExitId == x.Id && v.Status != ClinicVisitStatus.Voided) })
                .FirstOrDefaultAsync(ct);
            if (exit is null || exit.SchoolClassId != student.SchoolClassId) result.AddError(nameof(form.ExitId), "Choose one of today's clinic exits of the student's class.");
            else if (exit.Linked >= exit.StudentCount) result.AddError(nameof(form.ExitId), "Every student counted on this exit already has a visit.");
            source = ClinicVisitSource.FloorLessonExit;
        }
        else if (source is not (ClinicVisitSource.WalkIn or ClinicVisitSource.TeacherSent or ClinicVisitSource.Injury or ClinicVisitSource.Scheduled))
            result.AddError(nameof(form.Source), "Say how the student came to the clinic.");

        var consent = await HealthConsentGate.ClinicRecordsAsync(db, student.Id, ct);
        var category = await ComplaintAsync(form.ComplaintCategory, result, ct);
        var complaint = SaText.Clean(form.ComplaintText, ClinicVisit.ComplaintTextMaxLength);
        if (!consent.IsValid && (category is not null || complaint is not null)) result.AddError(nameof(form.ComplaintText), NoConsent);

        // Phase 2 reception details.
        if (form.SentBy is { } sentBy && !Enum.IsDefined(sentBy)) result.AddError(nameof(form.SentBy), "Choose who sent the student.");
        if (!Enum.IsDefined(form.Urgency)) result.AddError(nameof(form.Urgency), "Choose the urgency.");
        string? referringName = SaText.Clean(form.ReferringName, ClinicVisit.NameMaxLength);
        if (form.ReferringStaffId is { } refId)
        {
            referringName = await db.StaffMembers.AsNoTracking().Where(x => x.Id == refId && x.ArchivedAt == null).Select(x => x.FullName).FirstOrDefaultAsync(ct);
            if (referringName is null) result.AddError(nameof(form.ReferringStaffId), "Choose a current staff member as the referring person.");
        }
        if (form.Reasons.Any(r => !ClinicReasons.IsKnown(r))) result.AddError(nameof(form.Reasons), "Choose reasons from the list.");
        var reasons = ClinicReasons.Serialize(form.Reasons);
        var receptionNote = SaText.Clean(form.ReceptionNote, ClinicVisit.ComplaintTextMaxLength);
        if (!consent.IsValid && (reasons is not null || receptionNote is not null)) result.AddError(nameof(form.Reasons), NoConsent);
        if (!result.Succeeded) return result;

        var now = SchoolTime.Current.UtcNow;
        var visit = new ClinicVisit
        {
            StudentId = student.Id, SchoolClassId = student.SchoolClassId, Source = source, StudentMovementId = form.MovementId,
            FloorLessonExitId = form.MovementId is null ? form.ExitId : null, Status = ClinicVisitStatus.InClinic, Location = ClinicVisitLocation.Assessment,
            ArrivedAt = now, RecordedWithoutConsent = !consent.IsValid, ComplaintCategory = consent.IsValid ? category : null,
            AttendedByStaffId = user.StaffId, AttendedBy = Actor(), CreatedBy = Actor(), UpdatedBy = Actor(),
            Stage = ClinicVisitStage.Waiting, StageChangedAt = now, Urgency = form.Urgency, SentBy = form.SentBy,
            ReferringStaffId = form.ReferringStaffId, ReferringName = referringName, Escorted = form.Escorted,
            Origin = SaText.Clean(form.Origin, ClinicVisit.NoteMaxLength), Reasons = consent.IsValid ? reasons : null,
            EmergencyDeclaredAt = form.Urgency == ClinicUrgency.Emergency ? now : null, EmergencyDeclaredBy = form.Urgency == ClinicUrgency.Emergency ? Actor() : null,
        };
        if (consent.IsValid) visit.ComplaintText = Seal(complaint, nameof(ClinicVisit.ComplaintText), visit);
        if (consent.IsValid) visit.ReceptionNote = Seal(receptionNote, nameof(ClinicVisit.ReceptionNote), visit);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            visit.Number = await serials.NextAsync(Series, SchoolTime.Current.Today.Year, ct);
            db.ClinicVisits.Add(visit);
            await db.SaveChangesAsync(ct);
            AddEvent(visit, ClinicVisitEventKind.CheckedIn,
                $"Checked in · {ClinicVisitLabels.Source(source)} · {ClinicDayLabels.Urgency(visit.Urgency)}{(visit.RecordedWithoutConsent ? " · minimal operational record (no clinic-records consent)" : "")}");
            db.ClinicVisitStepLogs.Add(new ClinicVisitStepLog { VisitId = visit.Id, StudentId = visit.StudentId, Kind = ClinicStepKind.Stage, ToValue = (int)ClinicVisitStage.Waiting,
                Reason = "Registered at reception", At = now, ByStaffId = user.StaffId, By = Actor() });
            db.ClinicVisitStepLogs.Add(new ClinicVisitStepLog { VisitId = visit.Id, StudentId = visit.StudentId, Kind = ClinicStepKind.Urgency, ToValue = (int)visit.Urgency,
                Reason = "Initial urgency at reception", At = now, ByStaffId = user.StaffId, By = Actor() });
            if (visit.Urgency == ClinicUrgency.Emergency) AddEvent(visit, ClinicVisitEventKind.EmergencyDeclared, "Emergency declared at reception");
            activity.Add(ErpModule.HealthClinic, RecordType, visit.Id, "Checked in", $"{visit.Number} · {ClinicVisitLabels.Source(source)}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", await db.ClinicVisits.AnyAsync(v => v.StudentId == student.Id && OpenStatuses.Contains(v.Status), ct)
                ? OpenVisitExists : "The visit could not be recorded. Reload the page and try again.");
        }
        await recorder.RecordAsync(RecordType, visit.Id, "Clinic visit", SensitiveAccessAction.Edit, visit.StudentId, ct: ct);
        await ResyncLessonsAsync(visit.StudentId, visit.ArrivedAt, ct);
        return ServiceResult.Ok(visit.Id);
    }

    private async Task<string?> ComplaintAsync(string? value, ServiceResult result, CancellationToken ct)
    {
        var clean = SaText.Clean(value, ClinicVisit.ComplaintCategoryMaxLength);
        if (clean is null) return null;
        var list = (await settings.GetAsync(ct)).ComplaintCategories;
        var match = list.FirstOrDefault(c => string.Equals(c, clean, StringComparison.OrdinalIgnoreCase));
        if (match is null) result.AddError("ComplaintCategory", "Choose a complaint category from the clinic's list.");
        return match;
    }

    // ------------------------------------------------------------------ list and detail

    public async Task<VisitListPage> ListAsync(VisitQuery query, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsView, ct);
        await SyncPickupsAsync(ct);
        var today = SchoolTime.Current.Today;
        query.From ??= today;
        query.To ??= query.From;
        if (query.To < query.From) (query.From, query.To) = (query.To, query.From);
        var from = SchoolTime.Current.StartOfDayUtc(query.From.Value);
        var to = SchoolTime.Current.StartOfDayUtc(query.To.Value.AddDays(1));
        var q = db.ClinicVisits.AsNoTracking().Where(v => v.ArrivedAt >= from && v.ArrivedAt < to);
        if (query.Status is { } st && Enum.IsDefined(st)) q = q.Where(v => v.Status == st);
        if (query.Disposition is { } d && Enum.IsDefined(d)) q = q.Where(v => v.Disposition == d);
        if (query.ClassId is { } c) q = q.Where(v => v.SchoolClassId == c);
        var term = TextNormalizer.CleanText(query.Search);
        if (term.Length > 0) q = q.Where(v => v.Student.FullName.Contains(term) || v.Number.Contains(term));
        var covering = HealthConsentGate.Covering(db.GuardianConsents, ConsentScopes.ClinicRecords, today);
        var total = await q.CountAsync(ct);
        var page = Paging.ClampPage(query.Page, total, PageSize);
        query.Page = page;
        var rows = await q.OrderByDescending(v => v.ArrivedAt).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(v => new VisitListRow(v.Id, v.Number, v.StudentId, v.Student.FullName, v.SchoolClass != null ? v.SchoolClass.Name : null, v.ArrivedAt, v.LeftAt, v.Status,
                v.Disposition, v.Source, v.RecordedWithoutConsent,
                // The complaint category is clinical: shown only while the student's clinic-records consent is valid.
                covering.Any(g => g.StudentId == v.StudentId) ? v.ComplaintCategory : null))
            .ToListAsync(ct);
        await recorder.RecordAsync("ClinicVisitList", page, "Clinic visits list", SensitiveAccessAction.View, null, ct: ct);
        var classes = (await db.Classes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct))
            .Select(x => (x.Id, x.Name)).ToList();
        return new VisitListPage { Query = query, Classes = classes, Rows = new PagedResult<VisitListRow> { Items = rows, TotalCount = total, Page = page, PageSize = PageSize } };
    }

    public async Task<ClinicVisitPage?> GetAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsView, ct);
        await SyncPickupsAsync(ct);
        var v = await db.ClinicVisits.AsNoTracking().Include(x => x.ContactedGuardian).Include(x => x.DismissalRequest).Include(x => x.StudentMovement)
            .Include(x => x.FloorLessonExit).ThenInclude(e => e!.Session).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return null;
        var student = (await ClinicStudents.FindAsync(db, v.StudentId, ct))!;
        var consent = await HealthConsentGate.ClinicRecordsAsync(db, v.StudentId, ct);
        var shown = consent.IsValid && !v.RecordedWithoutConsent;
        var vitals = shown
            ? await db.ClinicVitalSigns.AsNoTracking().Where(x => x.VisitId == id).OrderBy(x => x.RecordedAt)
                .Select(x => new VitalsRow(x.Id, x.RecordedAt, x.TemperatureC, x.Systolic, x.Diastolic, x.Pulse, x.RespiratoryRate, x.SpO2, x.GlucoseMgDl, x.PainScore, x.By,
                    x.StruckAt, x.StruckReason)).ToListAsync(ct)
            : [];
        var events = await db.ClinicVisitEvents.AsNoTracking().Where(x => x.VisitId == id).OrderBy(x => x.At).ThenBy(x => x.Id)
            .Select(x => new VisitEventRow(x.At, x.By, x.Kind, x.Summary)).ToListAsync(ct);
        var guardians = (await StudentRecordService.GuardianLinksAsync(db, v.StudentId, ct))
            .Select(g => new VisitGuardian(g.GuardianId, g.FullName, SaLabels.Relationship(g.Relationship, g.RelationshipOther), g.Phone, g.CanPickUp, g.PickupRestricted,
                g.RestrictionNote, g.IsEmergencyContact)).ToList();
        await recorder.RecordAsync(RecordType, id, shown ? "Clinic visit" : "Clinic visit (clinical part withheld)", SensitiveAccessAction.View, v.StudentId, ct: ct);
        var exit = v.FloorLessonExit;
        return new ClinicVisitPage
        {
            Id = v.Id, Number = v.Number, Student = student, Status = v.Status, Location = v.Location, Source = v.Source, ArrivedAt = v.ArrivedAt, LeftAt = v.LeftAt,
            Disposition = v.Disposition, ReferralTarget = v.ReferralTarget, RecordedWithoutConsent = v.RecordedWithoutConsent, AttendedBy = v.AttendedBy,
            ClinicRecords = consent, ClinicalShown = shown,
            ComplaintCategory = shown ? v.ComplaintCategory : null,
            ComplaintText = shown ? Open(v.ComplaintText, nameof(v.ComplaintText), v) : null,
            Assessment = shown ? Open(v.Assessment, nameof(v.Assessment), v) : null,
            Treatment = shown ? Open(v.Treatment, nameof(v.Treatment), v) : null,
            ConfidentialNote = shown ? Open(v.ConfidentialNote, nameof(v.ConfidentialNote), v) : null,
            ReferralNote = shown ? Open(v.ReferralNote, nameof(v.ReferralNote), v) : null,
            HeadInjury = shown && v.HeadInjury, Vitals = vitals,
            GuardianContacted = v.GuardianContacted, ContactedGuardianName = v.ContactedGuardian?.FullName, ContactChannel = v.ContactChannel, ContactOutcome = v.ContactOutcome,
            ContactedAt = v.ContactedAt, ContactedBy = v.ContactedBy, Guardians = guardians,
            Movement = v.StudentMovement is { } m ? new VisitMovement(m.Id, m.ToName, m.ExitAt, m.ReturnAt, m.VoidedAt is not null) : null,
            ExitLabel = exit is null ? null : $"{exit.Session.ClassName}, period {exit.Session.PeriodNumber}, {TimeText.Of(exit.ExitTime)} ({Ui.Plural(exit.StudentCount, "student", "students")} counted)",
            Pickup = v.DismissalRequest is { } d ? new VisitPickup(d.Id, d.Number, d.Status, d.ReleasedAt, d.ReleasedToName) : null,
            PickupIssue = v.PickupIssue, ReturnConfirmedAt = v.ReturnConfirmedAt, ReturnConfirmedBy = v.ReturnConfirmedBy, VoidReason = v.VoidReason,
            Events = events, Version = SaVersion.Encode(v.RowVersion),
            CanLog = await clinic.HasAsync(ClinicPermission.VisitsLog, ct), CanCorrect = await clinic.HasAsync(ClinicPermission.VisitsCorrect, ct),
            ComplaintCategories = (await settings.GetAsync(ct)).ComplaintCategories,
        };
    }

    // ------------------------------------------------------------------ clinical part (consent-gated)

    public async Task<ServiceResult> SaveClinicalAsync(int id, ClinicalForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null || v.Status == ClinicVisitStatus.Voided) return ServiceResult.Fail("", "This visit no longer exists or was voided.");
        var correcting = !v.IsOpen;
        string? reason = null;
        if (correcting)
        {
            // A closed visit is locked: a correction needs its own permission and a reason; the earlier text is kept encrypted.
            if (!await clinic.HasAsync(ClinicPermission.VisitsCorrect, ct)) return ServiceResult.Fail("", NotOpen);
            reason = SaText.Clean(form.CorrectionReason, ClinicVisit.NoteMaxLength);
            if (reason is null) return ServiceResult.Fail(nameof(form.CorrectionReason), "Give the reason for the correction.");
        }
        if (!SaVersion.Expect(db, v, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);
        var consent = await HealthConsentGate.ClinicRecordsAsync(db, v.StudentId, ct);
        if (!consent.IsValid) return ServiceResult.Fail("", NoConsent);
        var result = new ServiceResult();
        var category = await ComplaintAsync(form.ComplaintCategory, result, ct);
        if (form.ReferralTarget is { } rt && !Enum.IsDefined(rt)) result.AddError(nameof(form.ReferralTarget), "Choose a referral target from the list.");
        if (!result.Succeeded) return result;

        var changes = new List<(string Field, string? Before, string? After)>();
        void Text(string field, string? stored, string? next, Action<string?> apply)
        {
            var old = v.RecordedWithoutConsent ? null : Open(stored, field, v);
            if (old == next) return;
            changes.Add((field, old, next));
            apply(Seal(next, field, v));
        }
        void Plain<T>(string field, T current, T next, Action<T> apply, Func<T, string?> show)
        {
            if (EqualityComparer<T>.Default.Equals(current, next)) return;
            changes.Add((field, show(current), show(next)));
            apply(next);
        }
        var wasOperational = v.RecordedWithoutConsent;
        Plain(nameof(v.ComplaintCategory), v.ComplaintCategory, category, x => v.ComplaintCategory = x, x => x);
        Text(nameof(v.ComplaintText), v.ComplaintText, SaText.Clean(form.ComplaintText, ClinicVisit.ComplaintTextMaxLength), x => v.ComplaintText = x);
        Text(nameof(v.Assessment), v.Assessment, SaText.Clean(form.Assessment, ClinicVisit.ClinicalMaxLength), x => v.Assessment = x);
        Text(nameof(v.Treatment), v.Treatment, SaText.Clean(form.Treatment, ClinicVisit.ClinicalMaxLength), x => v.Treatment = x);
        Text(nameof(v.ConfidentialNote), v.ConfidentialNote, SaText.Clean(form.ConfidentialNote, ClinicVisit.ClinicalMaxLength), x => v.ConfidentialNote = x);
        Text(nameof(v.ReferralNote), v.ReferralNote, SaText.Clean(form.ReferralNote, ClinicVisit.ClinicalMaxLength), x => v.ReferralNote = x);
        Plain(nameof(v.HeadInjury), v.HeadInjury, form.HeadInjury, x => v.HeadInjury = x, x => x ? "Yes" : "No");
        Plain(nameof(v.ReferralTarget), v.ReferralTarget, form.ReferralTarget, x => v.ReferralTarget = x, x => x is null ? null : ClinicVisitLabels.Referral(x));
        if (changes.Count == 0) return ServiceResult.Ok(v.Id);
        v.RecordedWithoutConsent = false;
        v.UpdatedBy = Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            if (wasOperational)
                AddEvent(v, ClinicVisitEventKind.ClinicalUpdated, "A clinic-records consent is now valid: clinical recording enabled for this visit");
            foreach (var (field, before, after) in changes)
                AddEvent(v, correcting ? ClinicVisitEventKind.Corrected : ClinicVisitEventKind.ClinicalUpdated,
                    correcting ? $"Corrected after closing: {FieldLabel(field)} · reason: {reason}" : $"Updated: {FieldLabel(field)}", field, before, after);
            activity.Add(ErpModule.HealthClinic, RecordType, v.Id, correcting ? "Corrected" : "Clinical details updated", $"{v.Number} · {Ui.Plural(changes.Count, "field", "fields")}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(RecordType, v.Id, "Clinic visit (clinical)", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return ServiceResult.Ok(v.Id);
    }

    private static string FieldLabel(string field) => field switch
    {
        nameof(ClinicVisit.ComplaintCategory) => "complaint category",
        nameof(ClinicVisit.ComplaintText) => "complaint",
        nameof(ClinicVisit.Assessment) => "assessment",
        nameof(ClinicVisit.Treatment) => "care given",
        nameof(ClinicVisit.ConfidentialNote) => "confidential note",
        nameof(ClinicVisit.ReferralNote) => "referral note",
        nameof(ClinicVisit.ReferralTarget) => "referral target",
        nameof(ClinicVisit.HeadInjury) => "head injury",
        _ => field,
    };

    // ------------------------------------------------------------------ vital signs (consent-gated)

    /// <summary>The physically possible ranges (typing errors only; the same as the database checks). No clinical meaning.</summary>
    public static readonly IReadOnlyDictionary<string, (decimal Min, decimal Max, string Label)> VitalRanges = new Dictionary<string, (decimal, decimal, string)>
    {
        [nameof(VitalsForm.TemperatureC)] = (25.0m, 45.0m, "Temperature (°C)"),
        [nameof(VitalsForm.Systolic)] = (40, 260, "Systolic pressure"),
        [nameof(VitalsForm.Diastolic)] = (20, 180, "Diastolic pressure"),
        [nameof(VitalsForm.Pulse)] = (20, 250, "Pulse"),
        [nameof(VitalsForm.RespiratoryRate)] = (4, 80, "Breathing rate"),
        [nameof(VitalsForm.SpO2)] = (50, 100, "Oxygen saturation (%)"),
        [nameof(VitalsForm.GlucoseMgDl)] = (10, 1000, "Blood glucose (mg/dL)"),
        [nameof(VitalsForm.PainScore)] = (0, 10, "Pain score"),
    };

    public static ServiceResult ValidateVitals(VitalsForm form)
    {
        var result = new ServiceResult();
        var values = new (string Name, decimal? Value)[]
        {
            (nameof(form.TemperatureC), form.TemperatureC), (nameof(form.Systolic), form.Systolic), (nameof(form.Diastolic), form.Diastolic), (nameof(form.Pulse), form.Pulse),
            (nameof(form.RespiratoryRate), form.RespiratoryRate), (nameof(form.SpO2), form.SpO2), (nameof(form.GlucoseMgDl), form.GlucoseMgDl), (nameof(form.PainScore), form.PainScore),
        };
        if (values.All(x => x.Value is null)) result.AddError("", "Enter at least one measurement.");
        foreach (var (name, value) in values)
        {
            if (value is not { } x) continue;
            var (min, max, label) = VitalRanges[name];
            if (x < min || x > max) result.AddError(name, $"{label} must be between {min.ToString(CultureInfo.InvariantCulture)} and {max.ToString(CultureInfo.InvariantCulture)}: check for a typing error.");
        }
        if (form.TemperatureC is { } t && decimal.Round(t, 1) != t) result.AddError(nameof(form.TemperatureC), "Enter the temperature with at most one decimal place.");
        return result;
    }

    public async Task<ServiceResult> AddVitalsAsync(int id, VitalsForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null || v.Status == ClinicVisitStatus.Voided) return ServiceResult.Fail("", "This visit no longer exists or was voided.");
        if (!v.IsOpen) return ServiceResult.Fail("", NotOpen);
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, v.StudentId, ct)).IsValid) return ServiceResult.Fail("", NoConsent);
        var result = ValidateVitals(form);
        if (!result.Succeeded) return result;
        var wasOperational = v.RecordedWithoutConsent;
        v.RecordedWithoutConsent = false;
        v.UpdatedBy = Actor();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.ClinicVitalSigns.Add(new ClinicVitalSign
        {
            VisitId = v.Id, StudentId = v.StudentId, RecordedAt = SchoolTime.Current.UtcNow, TemperatureC = form.TemperatureC, Systolic = form.Systolic, Diastolic = form.Diastolic,
            Pulse = form.Pulse, RespiratoryRate = form.RespiratoryRate, SpO2 = form.SpO2, GlucoseMgDl = form.GlucoseMgDl, PainScore = form.PainScore,
            ByStaffId = user.StaffId, By = Actor(),
        });
        if (wasOperational) AddEvent(v, ClinicVisitEventKind.ClinicalUpdated, "A clinic-records consent is now valid: clinical recording enabled for this visit");
        AddEvent(v, ClinicVisitEventKind.VitalsRecorded, "Vital signs recorded");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await recorder.RecordAsync(RecordType, v.Id, "Clinic visit (vital signs)", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> StrikeVitalsAsync(int vitalsId, string? reason, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var row = await db.ClinicVitalSigns.Include(x => x.Visit).FirstOrDefaultAsync(x => x.Id == vitalsId, ct);
        if (row is null || row.StruckAt is not null) return ServiceResult.Fail("", "These vital signs no longer exist or were already struck out.");
        if (!row.Visit.IsOpen && !await clinic.HasAsync(ClinicPermission.VisitsCorrect, ct)) return ServiceResult.Fail("", NotOpen);
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, row.StudentId, ct)).IsValid) return ServiceResult.Fail("", NoConsent);
        reason = SaText.Clean(reason, ClinicVitalSign.ReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason these values are struck out (for example: typing error).");
        row.StruckAt = SchoolTime.Current.UtcNow;
        row.StruckBy = Actor();
        row.StruckReason = reason;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        AddEvent(row.Visit, ClinicVisitEventKind.VitalsStruck, $"Vital signs of {ClinicVisitLabels.Time(row.RecordedAt)} struck out · reason: {reason}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await recorder.RecordAsync(RecordType, row.VisitId, "Clinic visit (vital signs)", SensitiveAccessAction.Edit, row.StudentId, ct: ct);
        return ServiceResult.Ok(row.VisitId);
    }

    // ------------------------------------------------------------------ operational facts

    public async Task<ServiceResult> MoveAsync(int id, ClinicVisitStatus status, ClinicVisitLocation location, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return ServiceResult.Fail("", "This visit no longer exists.");
        if (v.Status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation)) return ServiceResult.Fail("", "Only a student in the clinic can be moved to observation or another place.");
        if (status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation) || !Enum.IsDefined(location)) return ServiceResult.Fail("", "Choose a status and place from the list.");
        if (!SaVersion.Expect(db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        if (v.Status == status && v.Location == location) return ServiceResult.Ok(v.Id);
        var summary = v.Status != status ? $"{ClinicVisitLabels.Status(v.Status)} → {ClinicVisitLabels.Status(status)}" : "";
        if (v.Location != location) summary += (summary.Length > 0 ? " · " : "") + $"{ClinicVisitLabels.Location(v.Location)} → {ClinicVisitLabels.Location(location)}";
        var kind = v.Status != status ? ClinicVisitEventKind.StatusChanged : ClinicVisitEventKind.LocationChanged;
        if (status == ClinicVisitStatus.Observation && v.Status != status) Stage(v, ClinicVisitStage.Observation, "Moved to observation");
        else if (status == ClinicVisitStatus.InClinic && v.Status == ClinicVisitStatus.Observation)
        {
            if (await db.ClinicObservationSessions.AnyAsync(o => o.VisitId == v.Id && o.EndedAt == null, ct))
                return ServiceResult.Fail("", "The student is on an observation bed: end the observation on Observation & beds.");
            Stage(v, ClinicVisitStage.Treatment, "Back from observation");
        }
        v.Status = status;
        v.Location = location;
        v.UpdatedBy = Actor();
        return await SaveOperationalAsync(v, kind, summary, ct);
    }

    public async Task<ServiceResult> RecordGuardianContactAsync(int id, GuardianContactForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return ServiceResult.Fail("", "This visit no longer exists.");
        if (!v.IsOpen) return ServiceResult.Fail("", NotOpen);
        if (!SaVersion.Expect(db, v, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);
        var result = new ServiceResult();
        var links = await StudentRecordService.GuardianLinksAsync(db, v.StudentId, ct);
        var link = form.GuardianId is { } gid ? links.FirstOrDefault(l => l.GuardianId == gid) : null;
        if (link is null) result.AddError(nameof(form.GuardianId), "Choose one of the student's registered guardians.");
        if (form.Channel is not { } channel || !Enum.IsDefined(channel)) result.AddError(nameof(form.Channel), "Say how the guardian was contacted.");
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) result.AddError(nameof(form.Outcome), "Say what happened (for example: spoke with the guardian, no answer).");
        if (!result.Succeeded) return result;
        v.GuardianContacted = true;
        v.ContactedGuardianId = link!.GuardianId;
        v.ContactChannel = form.Channel;
        v.ContactOutcome = form.Outcome;
        v.ContactedAt = SchoolTime.Current.UtcNow;
        v.ContactedByStaffId = user.StaffId;
        v.ContactedBy = Actor();
        v.UpdatedBy = Actor();
        return await SaveOperationalAsync(v, ClinicVisitEventKind.GuardianContactRecorded,
            $"Guardian contact recorded: {link.FullName} · {ClinicVisitLabels.Channel(form.Channel)} · {ClinicVisitLabels.Outcome(form.Outcome)} (recorded by clinic staff; no message sent by THRYD)", ct);
    }

    public async Task<ServiceResult> SendHomeAsync(int id, int? pickupGuardianId, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return ServiceResult.Fail("", "This visit no longer exists.");
        if (v.Status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation))
            return ServiceResult.Fail("", v.Status == ClinicVisitStatus.AwaitingPickup ? "A pickup request already exists for this visit." : NotOpen);
        if (!SaVersion.Expect(db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        // O8: the guardian collects the student, so the clinic must have spoken with a guardian first.
        if (!v.GuardianContacted || v.ContactOutcome != GuardianContactOutcome.Reached || v.ContactedGuardianId is null)
            return ServiceResult.Fail("", "Record that you spoke with the guardian before sending the student home: the guardian collects the student.");
        if (pickupGuardianId is not { } pickup) return ServiceResult.Fail("pickupGuardianId", "Choose the registered guardian who will collect the student.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var created = await dismissals.CreateFromClinicAsync(v.StudentId, v.ContactedGuardianId.Value, pickup, ct);
        if (!created.Succeeded)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return created;
        }
        var number = await db.DismissalRequests.Where(d => d.Id == created.EntityId).Select(d => d.Number).FirstAsync(ct);
        var before = ClinicVisitLabels.Status(v.Status);
        v.DismissalRequestId = created.EntityId;
        v.Status = ClinicVisitStatus.AwaitingPickup;
        v.PickupIssue = null;
        Stage(v, ClinicVisitStage.WaitingForGuardian, $"Early-dismissal request {number}");
        v.UpdatedBy = Actor();
        try
        {
            await db.SaveChangesAsync(ct);
            AddEvent(v, ClinicVisitEventKind.SentHome,
                $"{before} → Waiting for pickup · early-dismissal request {number} sent to Student Affairs (awaiting approval). The student stays in the clinic until released to the guardian at the gate.");
            activity.Add(ErpModule.HealthClinic, RecordType, v.Id, "Sent home", $"{v.Number} · request {number}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(RecordType, v.Id, "Clinic visit (sent home)", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return ServiceResult.Ok(v.Id);
    }

    public async Task<int> SyncPickupsAsync(CancellationToken ct = default)
    {
        var waiting = await db.ClinicVisits.Include(v => v.DismissalRequest)
            .Where(v => v.Status == ClinicVisitStatus.AwaitingPickup && v.DismissalRequest != null
                && (v.DismissalRequest.Status == DismissalStatus.Released || v.DismissalRequest.Status == DismissalStatus.Rejected || v.DismissalRequest.Status == DismissalStatus.Cancelled))
            .ToListAsync(ct);
        if (waiting.Count == 0) return 0;
        foreach (var v in waiting)
        {
            var d = v.DismissalRequest!;
            if (d.Status == DismissalStatus.Released)
            {
                v.Status = ClinicVisitStatus.Closed;
                v.Disposition = ClinicDisposition.SentHome;
                v.LeftAt = d.ReleasedAt is { } r && r >= v.ArrivedAt ? r : SchoolTime.Current.UtcNow;
                v.DischargedAt ??= v.LeftAt;
                v.DischargedBy ??= "Released at the gate (Student Affairs)";
                Stage(v, ClinicVisitStage.Completed, "Released to the guardian at the gate", "System (pickup status)");
                AddEvent(v, ClinicVisitEventKind.Released, $"Released at the gate to {d.ReleasedToName ?? "the guardian"} at {ClinicVisitLabels.Time(v.LeftAt.Value)} (request {d.Number}) · visit closed");
            }
            else
            {
                var what = d.Status == DismissalStatus.Rejected ? "rejected" : "cancelled";
                v.Status = ClinicVisitStatus.InClinic;
                v.PickupIssue = ModuleActivityLog.Cut($"Request {d.Number} was {what} by Student Affairs: the student is still in the clinic.", ClinicVisit.NoteMaxLength);
                Stage(v, ClinicVisitStage.Treatment, $"Pickup request {what}", "System (pickup status)");
                AddEvent(v, ClinicVisitEventKind.PickupNotGoingAhead, $"Request {d.Number} was {what} by Student Affairs · back to In clinic");
            }
            v.UpdatedBy = "System (pickup status)";
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return 0; }   // another request synced the same visit
        db.ChangeTracker.Clear();
        return waiting.Count;
    }

    public async Task<ServiceResult> ConfirmReturnAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null || v.Status == ClinicVisitStatus.Voided) return ServiceResult.Fail("", "This visit no longer exists or was voided.");
        if (v.StudentMovementId is not { } movementId) return ServiceResult.Fail("", "This visit has no Floor Management movement to confirm.");
        if (v.Status == ClinicVisitStatus.AwaitingPickup || v.Disposition == ClinicDisposition.SentHome)
            return ServiceResult.Fail("", "This student was sent home: the return to class cannot be confirmed.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // D5: the Floor Audit service records the return at the server's time; no Floor Audit role is needed or given.
        var confirmed = await movements.ConfirmReturnFromClinicAsync(movementId, v.Id, ct);
        if (!confirmed.Succeeded)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return confirmed;
        }
        var returnAt = await db.StudentMovements.Where(m => m.Id == movementId).Select(m => m.ReturnAt).FirstAsync(ct);
        v.ReturnConfirmedAt = returnAt;
        v.ReturnConfirmedByStaffId = user.StaffId;
        v.ReturnConfirmedBy = Actor();
        v.UpdatedBy = Actor();
        await db.SaveChangesAsync(ct);
        AddEvent(v, ClinicVisitEventKind.ReturnConfirmed, $"Return to class confirmed on Floor Management movement #{movementId} at {ClinicVisitLabels.Time(returnAt!.Value)}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await recorder.RecordAsync(RecordType, v.Id, "Clinic visit (return confirmed)", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        await ResyncLessonsAsync(v.StudentId, v.ArrivedAt, ct);
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> CloseAsync(int id, CloseVisitForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return ServiceResult.Fail("", "This visit no longer exists.");
        if (v.Status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation))
            return ServiceResult.Fail("", v.Status == ClinicVisitStatus.AwaitingPickup
                ? "This student is waiting for the guardian: the visit closes when the gate records the release."
                : NotOpen);
        if (!SaVersion.Expect(db, v, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);
        if (form.Disposition is not ({ } d and (ClinicDisposition.ReturnedToClass or ClinicDisposition.Rested or ClinicDisposition.Referred or ClinicDisposition.Ambulance)))
            return ServiceResult.Fail(nameof(form.Disposition), "Choose how the visit ended. To send the student home, use Send home (the guardian collects them).");
        if (form.ReferralTarget is { } rt && !Enum.IsDefined(rt)) return ServiceResult.Fail(nameof(form.ReferralTarget), "Choose a referral target from the list.");
        if (d == ClinicDisposition.Referred && form.ReferralTarget is null) return ServiceResult.Fail(nameof(form.ReferralTarget), "Say where the student was referred.");
        if (v.HeadInjury && !v.GuardianContacted)
            return ServiceResult.Fail("", "A head injury is recorded on this visit: record the guardian contact before closing it.");
        if (await db.ClinicObservationSessions.AnyAsync(o => o.VisitId == v.Id && o.EndedAt == null, ct))
            return ServiceResult.Fail("", "The student is on an observation bed: end the observation first (Observation & beds).");
        v.Status = ClinicVisitStatus.Closed;
        v.Disposition = d;
        if (form.ReferralTarget is not null) v.ReferralTarget = form.ReferralTarget;
        v.LeftAt = SchoolTime.Current.UtcNow;
        v.DischargedAt ??= v.LeftAt;
        v.DischargedBy ??= Actor();
        Stage(v, ClinicVisitStage.Completed, $"Closed: {ClinicVisitLabels.Disposition(d)}");
        v.UpdatedBy = Actor();
        var movementOpen = v.StudentMovementId is { } mid && await db.StudentMovements.AnyAsync(m => m.Id == mid && m.ReturnAt == null && m.VoidedAt == null, ct);
        return await SaveOperationalAsync(v, ClinicVisitEventKind.Closed,
            $"Closed · {ClinicVisitLabels.Disposition(d)}{(movementOpen ? " · the Floor Management movement stays open until its return is confirmed" : "")}", ct);
    }

    public async Task<ServiceResult> VoidAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsLog, ct);
        var v = await db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return ServiceResult.Fail("", "This visit no longer exists.");
        if (v.Status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation or ClinicVisitStatus.EnRoute))
            return ServiceResult.Fail("", v.Status == ClinicVisitStatus.AwaitingPickup
                ? "A pickup request exists: ask Student Affairs to cancel it first."
                : "Only an open visit can be voided.");
        if (!SaVersion.Expect(db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        reason = SaText.Clean(reason, ClinicVisit.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason the visit is voided (for example: opened for the wrong student).");
        v.Status = ClinicVisitStatus.Voided;
        v.VoidedAt = SchoolTime.Current.UtcNow;
        v.VoidedBy = Actor();
        v.VoidReason = reason;
        v.UpdatedBy = Actor();
        return await SaveOperationalAsync(v, ClinicVisitEventKind.Voided, $"Voided · reason: {reason}", ct);
    }

    private async Task<ServiceResult> SaveOperationalAsync(ClinicVisit v, ClinicVisitEventKind kind, string summary, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            AddEvent(v, kind, summary);
            // The module activity log gets the event kind only: reasons and notes stay in the clinic's own visit history.
            activity.Add(ErpModule.HealthClinic, RecordType, v.Id, ClinicVisitLabels.Status(v.Status), $"{v.Number} · {kind}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(RecordType, v.Id, "Clinic visit", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        if (kind is ClinicVisitEventKind.Closed or ClinicVisitEventKind.Voided) await ResyncLessonsAsync(v.StudentId, v.ArrivedAt, ct);
        return ServiceResult.Ok(v.Id);
    }

    // ------------------------------------------------------------------ helpers

    private void AddEvent(ClinicVisit v, ClinicVisitEventKind kind, string summary, string? field = null, string? before = null, string? after = null)
    {
        var e = new ClinicVisitEvent
        {
            VisitId = v.Id, StudentId = v.StudentId, Kind = kind, Summary = ModuleActivityLog.Cut(summary, ClinicVisitEvent.SummaryMaxLength) ?? "", Field = field,
            At = SchoolTime.Current.UtcNow, By = Actor(), ByStaffId = user.StaffId,
        };
        var key = e.RecordKey.ToString("N");
        e.BeforeValue = before is null ? null : cipher.Encrypt(before, new ClinicFieldContext(EventsTable, nameof(e.BeforeValue), key));
        e.AfterValue = after is null ? null : cipher.Encrypt(after, new ClinicFieldContext(EventsTable, nameof(e.AfterValue), key));
        db.ClinicVisitEvents.Add(e);
    }

    private string? Seal(string? plain, string column, ClinicVisit v) =>
        plain is null ? null : cipher.Encrypt(plain, new ClinicFieldContext(VisitsTable, column, v.RecordKey.ToString("N")));

    private string? Open(string? stored, string column, ClinicVisit v) =>
        stored is null ? null : cipher.Decrypt(stored, new ClinicFieldContext(VisitsTable, column, v.RecordKey.ToString("N")));

    private string? Actor() => ModuleActivityLog.Cut(user.AccountName(), ClinicVisit.ActorMaxLength);

    /// <summary>Phase 2: keeps the queue step in line with the lifecycle (logged like every step change).</summary>
    private void Stage(ClinicVisit v, ClinicVisitStage stage, string reason, string? by = null)
    {
        if (v.Stage == stage) return;
        var now = SchoolTime.Current.UtcNow;
        db.ClinicVisitStepLogs.Add(new ClinicVisitStepLog
        {
            VisitId = v.Id, StudentId = v.StudentId, Kind = ClinicStepKind.Stage, FromValue = (int)v.Stage, ToValue = (int)stage, Reason = reason, At = now,
            ByStaffId = by is null ? user.StaffId : null, By = by ?? Actor(),
        });
        v.Stage = stage;
        v.StageChangedAt = now;
    }
}

// ============================================================================ presence outside the clinic (S1)

/// <summary>A neutral clinic presence line for a Floor Management movement: times only, never a complaint or outcome.</summary>
/// <param name="SentHome">The visit ended with the student released home (blueprint §7 D.6: lessons after it show "Left early (clinic)").
/// An operational outcome only, like the times; no complaint or condition.</param>
public sealed record ClinicPresence(DateTime ArrivedAt, DateTime? LeftAt, bool InClinicNow, bool SentHome = false);

public interface IClinicPresenceService
{
    /// <summary>
    /// For movements linked to a clinic visit: when the student arrived at and left the clinic. Empty while the module is off or
    /// the request is not a verified sign-in. No permission beyond seeing the movement is needed (S1 presence; blueprint §5.3).
    /// </summary>
    Task<IReadOnlyDictionary<int, ClinicPresence>> ForMovementsAsync(IEnumerable<int> movementIds, CancellationToken ct = default);

    /// <summary>
    /// For the lesson register (blueprint §7 E.1, E.4): per student on <paramref name="date"/>, the clinic visits' times and whether
    /// the student is on the way (an open movement to the configured clinic area with no visit yet). Times only: no complaint,
    /// outcome or condition. Empty while the module is off or the request is not a verified sign-in. Nothing is written to attendance.
    /// </summary>
    Task<IReadOnlyDictionary<int, StudentClinicPresence>> ForStudentsAsync(IEnumerable<int> studentIds, DateOnly date, CancellationToken ct = default);
}

/// <summary>A student's clinic presence on one day: visits (times only) and an open trip to the clinic.</summary>
public sealed record StudentClinicPresence(IReadOnlyList<ClinicPresence> Visits, DateTime? OnTheWaySince)
{
    public ClinicPresence? Current => Visits.FirstOrDefault(v => v.InClinicNow);
}

public sealed class ClinicPresenceService(SchoolDbContext db, IClinicAccess clinic, IClinicSettingsService settings) : IClinicPresenceService
{
    private static readonly IReadOnlyDictionary<int, StudentClinicPresence> NoStudents = new Dictionary<int, StudentClinicPresence>();

    public async Task<IReadOnlyDictionary<int, StudentClinicPresence>> ForStudentsAsync(IEnumerable<int> studentIds, DateOnly date, CancellationToken ct = default)
    {
        if (!clinic.Enabled || !clinic.Verified || clinic.RecordsLocked) return NoStudents;
        var ids = studentIds.Distinct().ToList();
        if (ids.Count == 0) return NoStudents;
        var start = SchoolTime.Current.StartOfDayUtc(date);
        var end = SchoolTime.Current.StartOfDayUtc(date.AddDays(1));
        var visits = await db.ClinicVisits.AsNoTracking()
            .Where(v => ids.Contains(v.StudentId) && v.ArrivedAt >= start && v.ArrivedAt < end && v.Status != ClinicVisitStatus.Voided)
            .OrderBy(v => v.ArrivedAt).Select(v => new
            {
                v.StudentId, v.ArrivedAt, v.LeftAt, v.Status, v.ReturnConfirmedAt, v.Disposition,
                // Released at the gate: the student left then, even before the clinic pages settle the visit (SyncPickupsAsync).
                ReleasedAt = v.Status == ClinicVisitStatus.AwaitingPickup && v.DismissalRequest != null && v.DismissalRequest.Status == DismissalStatus.Released
                    ? v.DismissalRequest.ReleasedAt : null,
            }).ToListAsync(ct);
        var moving = new Dictionary<int, DateTime>();
        var config = await settings.GetAsync(ct);
        if (config.ClinicAreaValid && config.ClinicAreaId is { } area)
        {
            var linked = db.ClinicVisits.Where(v => v.StudentMovementId != null).Select(v => v.StudentMovementId);
            foreach (var m in await db.StudentMovements.AsNoTracking()
                         .Where(m => ids.Contains(m.StudentId) && m.Date == date && m.ToAreaId == area && m.ReturnAt == null && m.VoidedAt == null && !linked.Contains(m.Id))
                         .Select(m => new { m.StudentId, m.ExitAt }).ToListAsync(ct))
                if (!moving.TryGetValue(m.StudentId, out var at) || m.ExitAt < at) moving[m.StudentId] = m.ExitAt;
        }
        return ids.Where(id => moving.ContainsKey(id) || visits.Any(v => v.StudentId == id)).ToDictionary(id => id, id => new StudentClinicPresence(
            // Blueprint §C.4: once the clinic confirms the return to class, the student is no longer shown "in the clinic" (the
            // visit itself stays open until the nurse records how it ended; confirming never closes it).
            visits.Where(v => v.StudentId == id).Select(v => new ClinicPresence(v.ArrivedAt, v.LeftAt ?? v.ReleasedAt ?? v.ReturnConfirmedAt,
                v.Status != ClinicVisitStatus.Closed && v.ReturnConfirmedAt == null && v.ReleasedAt == null,
                (v.Status == ClinicVisitStatus.Closed && v.Disposition == ClinicDisposition.SentHome && v.LeftAt != null) || v.ReleasedAt != null)).ToList(),
            moving.TryGetValue(id, out var since) ? since : null));
    }

    private static readonly IReadOnlyDictionary<int, ClinicPresence> None = new Dictionary<int, ClinicPresence>();

    public async Task<IReadOnlyDictionary<int, ClinicPresence>> ForMovementsAsync(IEnumerable<int> movementIds, CancellationToken ct = default)
    {
        if (!clinic.Enabled || !clinic.Verified || clinic.RecordsLocked) return None;
        var ids = movementIds.Distinct().ToList();
        if (ids.Count == 0) return None;
        var rows = await db.ClinicVisits.AsNoTracking().Where(v => v.StudentMovementId != null && ids.Contains(v.StudentMovementId.Value) && v.Status != ClinicVisitStatus.Voided)
            .Select(v => new { Movement = v.StudentMovementId!.Value, v.ArrivedAt, v.LeftAt, v.Status, v.ReturnConfirmedAt }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Movement, r => new ClinicPresence(r.ArrivedAt, r.LeftAt ?? r.ReturnConfirmedAt,
            r.Status != ClinicVisitStatus.Closed && r.ReturnConfirmedAt == null));
    }
}
