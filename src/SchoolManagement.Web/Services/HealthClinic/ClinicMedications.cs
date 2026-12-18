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

public static class MedicationLabels
{
    public static string Status(MedicationAuthorizationStatus s) => s switch
    {
        MedicationAuthorizationStatus.PendingAuthorization => "Waiting for authorization",
        MedicationAuthorizationStatus.Active => "Active",
        MedicationAuthorizationStatus.Suspended => "Suspended",
        MedicationAuthorizationStatus.Ended => "Ended",
        _ => HealthLabels.NotRecorded,
    };

    public static string Outcome(MedicationOutcome o) => o switch
    {
        MedicationOutcome.Given => "Given",
        MedicationOutcome.Refused => "Refused by the student",
        MedicationOutcome.Absent => "Student absent",
        MedicationOutcome.Unavailable => "Medicine not available",
        MedicationOutcome.Held => "Held (not given on purpose)",
        MedicationOutcome.Missed => "Missed",
        MedicationOutcome.NotCompleted => "Not completed (e.g. spat out)",
        MedicationOutcome.GivenLate => "Given late",
        _ => HealthLabels.NotRecorded,
    };

    public static bool IsGiven(MedicationOutcome o) => o is MedicationOutcome.Given or MedicationOutcome.GivenLate;

    /// <summary>Outcomes that need a written note (why).</summary>
    public static bool NeedsNote(MedicationOutcome o) => o is MedicationOutcome.Held or MedicationOutcome.NotCompleted or MedicationOutcome.GivenLate or MedicationOutcome.Missed;

    public static string Storage(MedicationStorage? s) => s switch
    {
        null => HealthLabels.NotRecorded,
        MedicationStorage.Cabinet => "Clinic cabinet",
        MedicationStorage.Fridge => "Clinic fridge",
        MedicationStorage.Controlled => "Locked controlled-medicine store",
        MedicationStorage.WithStudent => "Carried by the student",
        _ => HealthLabels.NotRecorded,
    };

    public static string ErrorType(MedicationErrorType t) => t switch
    {
        MedicationErrorType.WrongStudent => "Wrong student",
        MedicationErrorType.WrongDrug => "Wrong medicine",
        MedicationErrorType.WrongDose => "Wrong dose",
        MedicationErrorType.WrongRoute => "Wrong route",
        MedicationErrorType.WrongTime => "Wrong time",
        MedicationErrorType.Omission => "Dose omitted",
        MedicationErrorType.Documentation => "Recording error",
        _ => "Other",
    };

    public static string ErrorStatus(MedicationErrorStatus s) => s switch
    {
        MedicationErrorStatus.Open => "Open",
        MedicationErrorStatus.UnderReview => "Under review",
        MedicationErrorStatus.Reviewed => "Reviewed",
        MedicationErrorStatus.Closed => "Closed",
        _ => HealthLabels.NotRecorded,
    };

    public static string Order(string drug, string? strength, string dose, string route) =>
        $"{drug}{(strength is null ? "" : " " + strength)} · {dose} · {route}";

    /// <summary>Controlled-medicine doses are switched off in Settings → Workflows (the default until the school chooses its procedure).</summary>
    public const string ControlledUnavailable =
        "Controlled-medicine doses are switched off for this school. A clinic setup manager can switch them on, and choose whether a witness is needed, in Health & Clinic → Settings → Workflows.";

    public const string ControlledPermission =
        "Giving a controlled medicine needs the \"Give controlled medicines\" permission (Health & Clinic → Permissions).";

    public const string ControlledProcedure = "Controlled medicine: take it from the locked store, confirm the store check";

    public static string ControlledSteps(ControlledWitnessMode witness) =>
        witness == ControlledWitnessMode.StaffWitness
            ? ControlledProcedure + " and name the staff member who witnesses the dose."
            : ControlledProcedure + " before recording the dose.";
}

// ============================================================================ forms and pages

public sealed class MedicationOrderForm
{
    public int StudentId { get; set; }

    /// <summary>The catalogue entry chosen (Phase 1f): its name, strength, form, route, allergy class and controlled status are copied.</summary>
    public int? MedicineId { get; set; }
    [StringLength(MedicationAuthorization.DrugMaxLength)] public string? DrugName { get; set; }
    [StringLength(MedicationAuthorization.ShortMaxLength)] public string? Strength { get; set; }
    [StringLength(MedicationAuthorization.ShortMaxLength)] public string? Form { get; set; }
    [StringLength(MedicationAuthorization.ShortMaxLength)] public string? Dose { get; set; }
    [StringLength(MedicationAuthorization.ShortMaxLength)] public string? Route { get; set; }
    public bool IsPrn { get; set; }

    /// <summary>Times as typed, separated by commas or semicolons: "8:00 AM, 1:30 PM" (or 24-hour "08:00, 13:30"). Read with <see cref="ClinicMedicationService.ReadScheduleInput"/>.</summary>
    [StringLength(MedicationAuthorization.ScheduleMaxLength)] public string? ScheduleTimes { get; set; }
    [StringLength(MedicationAuthorization.IndicationMaxLength)] public string? PrnIndication { get; set; }
    public int? MinIntervalMinutes { get; set; }
    public int? MaxDosesPerDay { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [StringLength(MedicationAuthorization.NameMaxLength)] public string? PrescriberName { get; set; }
    public int? ConsentGuardianId { get; set; }
    public DateOnly? ConsentOn { get; set; }
    public bool OriginalPackageVerified { get; set; }
    public DateOnly? LabelExpiry { get; set; }
    [StringLength(MedicationAuthorization.ShortMaxLength)] public string? AllergyClass { get; set; }
    public bool SelfCarry { get; set; }
    public bool BackupInClinic { get; set; }
    public MedicationStorage? Storage { get; set; }
    public bool IsControlled { get; set; }
    public IFormFile? PrescriptionFile { get; set; }
    public IFormFile? ConsentFile { get; set; }
}

public sealed class MedicationOrderFormPage
{
    public required MedicationOrderForm Form { get; init; }
    public required ClinicStudent Student { get; init; }
    public required IReadOnlyList<(int Id, string Label)> Guardians { get; init; }
}

public sealed class DoseForm
{
    public Guid SubmissionKey { get; set; }
    public int? AuthorizationId { get; set; }
    public int? StandingOrderId { get; set; }
    public int? StudentId { get; set; }

    /// <summary>For a scheduled dose: "HH:mm" of today's schedule.</summary>
    public string? ScheduledTime { get; set; }
    public MedicationOutcome? Outcome { get; set; }
    [StringLength(MedicationAdministration.DoseMaxLength)] public string? DoseGiven { get; set; }
    public List<MedicationRights> Rights { get; set; } = [];
    public bool LabelRechecked { get; set; }
    public bool PhotoShown { get; set; }
    [StringLength(MedicationAdministration.NoteMaxLength)] public string? Note { get; set; }
    [StringLength(MedicationAdministration.ReasonMaxLength)] public string? OverrideReason { get; set; }
    public bool GuardianNotified { get; set; }
    public int? ClinicVisitId { get; set; }

    /// <summary>Controlled medicine: taken from and returned to the locked store.</summary>
    public bool ControlledStoreChecked { get; set; }

    /// <summary>Controlled medicine, when the school asks for a witness: the witnessing staff member.</summary>
    public int? WitnessStaffId { get; set; }
}

public sealed class DoseCorrectionForm
{
    public Guid SubmissionKey { get; set; }
    public MedicationOutcome? Outcome { get; set; }
    [StringLength(MedicationAdministration.DoseMaxLength)] public string? DoseGiven { get; set; }
    public List<MedicationRights> Rights { get; set; } = [];
    [StringLength(MedicationAdministration.NoteMaxLength)] public string? Note { get; set; }
    [StringLength(MedicationAdministration.ReasonMaxLength)] public string? CorrectionReason { get; set; }
    public MedicationErrorType? ErrorType { get; set; }
    [StringLength(MedicationErrorReport.TextMaxLength)] public string? ErrorDescription { get; set; }
}

public sealed class StandingOrderForm
{
    /// <summary>The catalogue entry chosen (Phase 1f).</summary>
    public int? MedicineId { get; set; }
    [StringLength(StandingOrder.DrugMaxLength)] public string? DrugName { get; set; }
    [StringLength(StandingOrder.ShortMaxLength)] public string? Strength { get; set; }
    [StringLength(StandingOrder.ShortMaxLength)] public string? Form { get; set; }
    [StringLength(StandingOrder.ShortMaxLength)] public string? Dose { get; set; }
    [StringLength(StandingOrder.ShortMaxLength)] public string? Route { get; set; }
    [StringLength(StandingOrder.IndicationMaxLength)] public string? Indication { get; set; }
    public int? MinIntervalMinutes { get; set; }
    public int? MaxPerDay { get; set; }
    [StringLength(StandingOrder.ShortMaxLength)] public string? AllergyClass { get; set; }
    [StringLength(StandingOrder.NameMaxLength)] public string? ApprovedByName { get; set; }
    public DateOnly? ApprovedOn { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
}

public sealed class MedicationErrorForm
{
    public int? StudentId { get; set; }
    public int? AuthorizationId { get; set; }
    public int? StandingOrderId { get; set; }
    public int? ClinicVisitId { get; set; }
    public DateTime? OccurredAt { get; set; }
    public MedicationErrorType? ErrorType { get; set; }
    [StringLength(MedicationErrorReport.TextMaxLength)] public string? Description { get; set; }
    [StringLength(MedicationErrorReport.TextMaxLength)] public string? ImmediateResponse { get; set; }
}

public sealed class MedicationErrorReviewForm
{
    public string? Version { get; set; }
    public MedicationErrorStatus? Status { get; set; }
    [StringLength(MedicationErrorReport.TextMaxLength)] public string? ReviewNote { get; set; }
    [StringLength(MedicationErrorReport.TextMaxLength)] public string? FollowUp { get; set; }
    public DateOnly? FollowUpDueOn { get; set; }
    public bool FollowUpDone { get; set; }
    public bool DoctorInformed { get; set; }
    public bool PrincipalInformed { get; set; }
    public bool GuardianInformed { get; set; }
}

public sealed record DueDose(int AuthorizationId, int StudentId, string StudentName, string? ClassName, string Order, TimeOnly Time, DateTime ScheduledFor,
    MedicationOutcome? Recorded, DateTime? RecordedAt, bool Controlled);

public sealed record OrderRow(int Id, int StudentId, string StudentName, string? ClassName, string Order, MedicationAuthorizationStatus Status, bool IsPrn,
    string? Schedule, DateOnly StartDate, DateOnly EndDate, bool Controlled);

public sealed record StandingOrderRow(int Id, string Order, string Indication, string ApprovedByName, DateOnly ValidFrom, DateOnly ValidUntil, bool Revoked, bool ValidToday, string Version);

public sealed class MedicationsPage
{
    public required DateOnly Today { get; init; }
    public required IReadOnlyList<DueDose> Due { get; init; }
    public required IReadOnlyList<OrderRow> Active { get; init; }
    public required IReadOnlyList<OrderRow> Pending { get; init; }
    public required IReadOnlyList<StandingOrderRow> StandingOrders { get; init; }
    public required bool CanRecord { get; init; }
    public required bool CanAuthorize { get; init; }
    public required bool CanManageStanding { get; init; }
    public required bool CanReportErrors { get; init; }
}

public sealed record MarRow(long Id, DateTime GivenAt, DateTime? ScheduledFor, MedicationOutcome Outcome, string? DoseGiven, string? Note, MedicationOverride Overrides,
    string? OverrideReason, string? By, long? CorrectsId, string? CorrectionReason, bool CorrectedLater, bool GuardianNotified, string? ErrorNumber,
    string? Witness = null, bool ControlledStoreChecked = false);

public sealed class MedicationOrderPage
{
    public required MedicationAuthorization Order { get; init; }
    public required ClinicStudent Student { get; init; }
    public string? PrnIndication { get; init; }
    public string? ConsentGuardianName { get; init; }
    public required bool AllergyConflict { get; init; }
    public required bool AllergyCheckAvailable { get; init; }
    public required IReadOnlyList<string> Problems { get; init; }
    public required IReadOnlyList<MarRow> Mar { get; init; }
    public required IReadOnlyList<TimeOnly> Schedule { get; init; }
    public required bool CanRecord { get; init; }
    public required bool CanAuthorize { get; init; }
    public required bool CanOverride { get; init; }
    public required bool HasPhoto { get; init; }
    public required string Version { get; init; }
    public Guid NewSubmissionKey { get; init; } = Guid.NewGuid();

    /// <summary>A controlled order: why a dose cannot be given by this user now (null when it can, or the order is not controlled).</summary>
    public string? ControlledBlock { get; init; }
    public bool WitnessRequired { get; init; }
    public IReadOnlyList<(int Id, string Name)> WitnessOptions { get; init; } = [];
    public ControlledWitnessMode ControlledWitness { get; init; } = ControlledWitnessMode.None;
}

public sealed class StandingDosePage
{
    public required StandingOrder Order { get; init; }
    public required ClinicStudent Student { get; init; }
    public required HealthConsentCheck Consent { get; init; }
    public required bool AllergyConflict { get; init; }
    public required bool AllergyCheckAvailable { get; init; }
    public required bool CanOverride { get; init; }
    public required bool HasPhoto { get; init; }
    public required IReadOnlyList<MarRow> Today { get; init; }
    public Guid NewSubmissionKey { get; init; } = Guid.NewGuid();
}

public sealed record ErrorRow(int Id, string Number, int StudentId, string StudentName, DateTime OccurredAt, MedicationErrorType Type, MedicationErrorStatus Status);

public sealed class MedicationErrorPage
{
    public required MedicationErrorReport Report { get; init; }
    public required ClinicStudent Student { get; init; }
    public string? Description { get; init; }
    public string? ImmediateResponse { get; init; }
    public string? FollowUp { get; init; }
    public string? ReviewNote { get; init; }
    public string? Related { get; init; }
    public required bool CanReview { get; init; }
    public required string Version { get; init; }
}

// ============================================================================ the service

public interface IClinicMedicationService
{
    Task<MedicationsPage> PageAsync(CancellationToken ct = default);
    Task<MedicationOrderFormPage?> NewOrderAsync(int studentId, MedicationOrderForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> CreateOrderAsync(MedicationOrderForm form, CancellationToken ct = default);
    Task<MedicationOrderPage?> OrderAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> ActivateAsync(int id, string? version, string? overrideReason, CancellationToken ct = default);
    Task<ServiceResult> SetStatusAsync(int id, MedicationAuthorizationStatus status, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> RecordDoseAsync(DoseForm form, CancellationToken ct = default);
    Task<ServiceResult> CorrectDoseAsync(long administrationId, DoseCorrectionForm form, CancellationToken ct = default);
    Task<StandingDosePage?> StandingDoseAsync(int standingOrderId, int studentId, CancellationToken ct = default);
    Task<ServiceResult> CreateStandingOrderAsync(StandingOrderForm form, CancellationToken ct = default);
    Task<ServiceResult> RevokeStandingOrderAsync(int id, string? reason, string? version, CancellationToken ct = default);
    Task<IReadOnlyList<ErrorRow>> ErrorsAsync(CancellationToken ct = default);
    Task<ServiceResult> CreateErrorAsync(MedicationErrorForm form, CancellationToken ct = default);
    Task<MedicationErrorPage?> ErrorAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> ReviewErrorAsync(int id, MedicationErrorReviewForm form, CancellationToken ct = default);
}

/// <summary>
/// Medication (blueprint §4.6, §7 F, D10, D12). No stock, quantities or dispensing (Inventory &amp; Assets owns stock; O14).
/// THRYD never suggests a dose: every clinical value is copied from the prescription or the doctor's signed standing order.
/// An order is authorized only by MedicationsAuthorize when it is complete (prescriber, guardian consent, original package and
/// label checked) and within its dates; nothing infers authorization. Doses are recorded only under an active order or a valid
/// standing order with the student's standing-medication consent (purpose 7); the record is append-only (a correction is a new
/// row and always opens a medication error report, so an error cannot be left unreported). Errors are for learning, not blame.
/// </summary>
public sealed class ClinicMedicationService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicHistory history, ICurrentUser user, ISerialNumberService serials, IClinicFileStore store, IStudentPhotoStore photos,
    IClinicWorkflowStore? workflow = null) : IClinicMedicationService
{
    private readonly IClinicWorkflowStore _workflow = workflow ?? new ClinicWorkflowStore(db);

    public const string OrderType = "MedicationAuthorization";
    public const string StandingType = "StandingOrder";
    public const string DoseType = "MedicationAdministration";
    public const string ErrorRecordType = "MedicationErrorReport";
    public const string ErrorSeries = "MAE";
    public const string StaleMessage = "Someone else changed this record. Reload the page and try again.";
    public const string DuplicateDose = "This dose was already recorded (the form was sent twice, or someone else recorded it). Nothing was recorded again.";
    private const string OrdersTable = "MedicationAuthorizations";
    private const string DosesTable = "MedicationAdministrations";
    private const string ErrorsTable = "MedicationErrorReports";

    private static readonly ClinicPermission[] Viewers = [ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsAuthorize];

    // ------------------------------------------------------------------ overview

    public async Task<MedicationsPage> PageAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var today = SchoolTime.Current.Today;
        var orders = await db.MedicationAuthorizations.AsNoTracking()
            .Where(o => o.Status == MedicationAuthorizationStatus.PendingAuthorization || (o.Status == MedicationAuthorizationStatus.Active && o.EndDate >= today))
            .OrderBy(o => o.Student.FullName)
            .Select(o => new
            {
                o.Id, o.StudentId, Name = o.Student.FullName, Class = o.Student.SchoolClass != null ? o.Student.SchoolClass.Name : null, o.DrugName, o.Strength, o.Dose, o.Route,
                o.Status, o.IsPrn, o.ScheduleTimes, o.StartDate, o.EndDate, o.IsControlled,
            }).ToListAsync(ct);
        var rows = orders.Select(o => new OrderRow(o.Id, o.StudentId, o.Name, o.Class, MedicationLabels.Order(o.DrugName, o.Strength, o.Dose, o.Route), o.Status, o.IsPrn,
            o.ScheduleTimes, o.StartDate, o.EndDate, o.IsControlled)).ToList();

        var activeToday = orders.Where(o => o.Status == MedicationAuthorizationStatus.Active && !o.IsPrn && o.StartDate <= today && o.EndDate >= today).ToList();
        var ids = activeToday.Select(o => o.Id).ToList();
        var dayStart = today.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var recorded = await db.MedicationAdministrations.AsNoTracking()
            .Where(a => a.AuthorizationId != null && ids.Contains(a.AuthorizationId.Value) && a.ScheduledFor >= dayStart && a.ScheduledFor < dayEnd && a.CorrectsId == null)
            .Select(a => new { a.Id, a.AuthorizationId, a.ScheduledFor, a.Outcome, a.GivenAt }).ToListAsync(ct);
        var corrections = await db.MedicationAdministrations.AsNoTracking().Where(a => a.CorrectsId != null && recorded.Select(r => r.Id).Contains(a.CorrectsId.Value))
            .Select(a => new { a.CorrectsId, a.Outcome, a.GivenAt }).ToListAsync(ct);
        var due = new List<DueDose>();
        foreach (var o in activeToday)
            foreach (var time in ParseSchedule(o.ScheduleTimes))
            {
                var at = today.ToDateTime(time);
                var r = recorded.FirstOrDefault(x => x.AuthorizationId == o.Id && x.ScheduledFor == at);
                var c = r is null ? null : corrections.FirstOrDefault(x => x.CorrectsId == r.Id);
                due.Add(new DueDose(o.Id, o.StudentId, o.Name, o.Class, MedicationLabels.Order(o.DrugName, o.Strength, o.Dose, o.Route), time, at,
                    c?.Outcome ?? r?.Outcome, c?.GivenAt ?? r?.GivenAt, o.IsControlled));
            }
        var standing = await db.StandingOrders.AsNoTracking().OrderByDescending(s => s.ValidUntil).Take(50).ToListAsync(ct);
        await recorder.RecordAsync("MedicationList", 0, "Medication overview", SensitiveAccessAction.View, null, ct: ct);
        return new MedicationsPage
        {
            Today = today, Due = due.OrderBy(d => d.Time).ThenBy(d => d.StudentName).ToList(),
            Active = rows.Where(r => r.Status == MedicationAuthorizationStatus.Active).ToList(),
            Pending = rows.Where(r => r.Status == MedicationAuthorizationStatus.PendingAuthorization).ToList(),
            StandingOrders = standing.Select(s => new StandingOrderRow(s.Id, MedicationLabels.Order(s.DrugName, s.Strength, s.Dose, s.Route), s.Indication, s.ApprovedByName,
                s.ValidFrom, s.ValidUntil, s.RevokedAt is not null, s.RevokedAt is null && s.ValidFrom <= today && s.ValidUntil >= today, SaVersion.Encode(s.RowVersion))).ToList(),
            CanRecord = await clinic.HasAsync(ClinicPermission.MedicationsAdminister, ct),
            CanAuthorize = await clinic.HasAsync(ClinicPermission.MedicationsAuthorize, ct),
            CanManageStanding = await clinic.HasAsync(ClinicPermission.StandingOrdersManage, ct),
            CanReportErrors = await clinic.HasAsync(ClinicPermission.MedicationErrorsReport, ct),
        };
    }

    private static readonly System.Text.RegularExpressions.Regex ScheduleToken = new(
        @"(?<h>\d{1,2}):(?<m>\d{2})(?:\s*(?<p>[ap])\.?\s*m\.?)?(?![\w:])",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// The schedule as a person typed it on the order form: "8:00 AM, 1:30 PM", "12:00 PM", or 24-hour "08:00; 13:30".
    /// Nothing is guessed or dropped: a piece that is not a time, or a one-digit hour without AM/PM ("8:00": morning
    /// or evening?), is refused with a message, because a dose at the wrong time is a medication error. Stored as "HH:mm".
    /// </summary>
    public static (List<TimeOnly> Times, string? Error) ReadScheduleInput(string? text)
    {
        var times = new List<TimeOnly>();
        text ??= "";
        foreach (System.Text.RegularExpressions.Match m in ScheduleToken.Matches(text))
        {
            var token = m.Value.Trim();
            var h = int.Parse(m.Groups["h"].Value, CultureInfo.InvariantCulture);
            var min = int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture);
            if (min > 59) return (times, $"“{token}” is not a time. Write times like 8:00 AM or 1:30 PM.");
            if (m.Groups["p"].Success)
            {
                if (h is < 1 or > 12) return (times, $"“{token}” is not a time. With AM or PM the hour is 1 to 12.");
                var pm = char.ToLowerInvariant(m.Groups["p"].Value[0]) == 'p';
                h = h % 12 + (pm ? 12 : 0);
            }
            else if (h > 23) return (times, $"“{token}” is not a time. Write times like 8:00 AM or 1:30 PM.");
            else if (m.Groups["h"].Value.Length == 1 && h != 0) return (times, $"Add AM or PM to {token}.");
            times.Add(new TimeOnly(h, min));
        }
        var rest = ScheduleToken.Replace(text, "").Trim(' ', ',', ';', '\t', '\r', '\n');
        if (rest.Length > 0 && rest.Any(c => !char.IsWhiteSpace(c) && c is not ',' and not ';'))
            return (times, "Write each time like 8:00 AM or 1:30 PM, separated by commas.");
        return (times.Distinct().OrderBy(t => t).ToList(), null);
    }

    /// <summary>A stored schedule ("HH:mm" separated by ';').</summary>
    public static List<TimeOnly> ParseSchedule(string? text) =>
        (text ?? "").Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => TimeOnly.TryParseExact(t, ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var x) ? x : (TimeOnly?)null)
            .Where(t => t is not null).Select(t => t!.Value).Distinct().OrderBy(t => t).ToList();

    // ------------------------------------------------------------------ orders

    public async Task<MedicationOrderFormPage?> NewOrderAsync(int studentId, MedicationOrderForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        if (await ClinicStudents.FindAsync(db, studentId, ct) is not { } student) return null;
        return new MedicationOrderFormPage { Form = posted ?? new MedicationOrderForm { StudentId = studentId }, Student = student, Guardians = await GuardiansAsync(studentId, ct) };
    }

    /// <summary>
    /// The chosen catalogue entry (active only), or null when none was chosen. With the "catalogue only" setting a missing choice
    /// adds an error to <paramref name="result"/>.
    /// </summary>
    private async Task<ClinicMedicine?> CatalogueAsync(int? medicineId, ServiceResult result, string key, CancellationToken ct)
    {
        if (medicineId is { } id)
        {
            var m = await db.ClinicMedicines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
            if (m is null) result.AddError(key, "Choose an active medicine from the school's list.");
            return m;
        }
        if ((await _workflow.GetAsync(ct)).CatalogueOnly)
            result.AddError(key, "Choose the medicine from the school's approved list (Health & Clinic → Settings → Medicine catalogue).");
        return null;
    }

    private async Task<List<(int, string)>> GuardiansAsync(int studentId, CancellationToken ct) =>
        (await StudentRecordService.GuardianLinksAsync(db, studentId, ct)).Select(g => (g.GuardianId, $"{g.FullName} ({SaLabels.Relationship(g.Relationship, g.RelationshipOther)})")).ToList();

    public async Task<ServiceResult> CreateOrderAsync(MedicationOrderForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var result = new ServiceResult();
        var student = await db.Students.AsNoTracking().Where(s => s.Id == form.StudentId).Select(s => new { s.Id, s.Status }).FirstOrDefaultAsync(ct);
        if (student is null || student.Status != StudentStatus.Active) return ServiceResult.Fail("", "The student is not an active student.");
        // The catalogue (Phase 1f): a chosen entry supplies the product; with "catalogue only" every new order must choose one.
        var medicine = await CatalogueAsync(form.MedicineId, result, nameof(form.MedicineId), ct);
        if (medicine is not null)
        {
            form.DrugName = medicine.Name;
            form.Strength = medicine.Strength;
            form.Form = medicine.Form;
            if (medicine.Route is not null) form.Route = medicine.Route;
            if (medicine.AllergyClass is not null) form.AllergyClass = medicine.AllergyClass;
            if (medicine.IsControlled) form.IsControlled = true;
        }
        var drug = SaText.Clean(form.DrugName, MedicationAuthorization.DrugMaxLength);
        var dosageForm = SaText.Clean(form.Form, MedicationAuthorization.ShortMaxLength);
        var dose = SaText.Clean(form.Dose, MedicationAuthorization.ShortMaxLength);
        var route = SaText.Clean(form.Route, MedicationAuthorization.ShortMaxLength);
        if (drug is null) result.AddError(nameof(form.DrugName), "Enter the medicine as written on the prescription.");
        if (dosageForm is null) result.AddError(nameof(form.Form), "Enter the form as written (for example tablet, syrup, inhaler).");
        if (dose is null) result.AddError(nameof(form.Dose), "Enter the dose exactly as written on the prescription.");
        if (route is null) result.AddError(nameof(form.Route), "Enter the route as written (for example by mouth).");
        var (schedule, scheduleError) = ReadScheduleInput(form.ScheduleTimes);
        if (scheduleError is not null) result.AddError(nameof(form.ScheduleTimes), scheduleError);
        else if (!form.IsPrn && schedule.Count == 0) result.AddError(nameof(form.ScheduleTimes), "Enter the scheduled times (for example 8:00 AM, 1:30 PM), or mark the order as needed (PRN).");
        if (form.IsPrn && SaText.Clean(form.PrnIndication, MedicationAuthorization.IndicationMaxLength) is null)
            result.AddError(nameof(form.PrnIndication), "Enter when an as-needed dose may be given, as written by the prescriber.");
        if (form.MinIntervalMinutes is { } mi && mi is < 1 or > 1440) result.AddError(nameof(form.MinIntervalMinutes), "Enter the minimum interval in minutes as written (1–1440), or leave it empty.");
        if (form.MaxDosesPerDay is { } md && md is < 1 or > 24) result.AddError(nameof(form.MaxDosesPerDay), "Enter the maximum doses a day as written (1–24), or leave it empty.");
        if (form.StartDate is null || form.EndDate is null) result.AddError(nameof(form.StartDate), "Enter the start and end dates of the order.");
        else if (form.EndDate < form.StartDate) result.AddError(nameof(form.EndDate), "The end date is before the start date.");
        if (form.Storage is { } st && !Enum.IsDefined(st)) result.AddError(nameof(form.Storage), "Choose where the medicine is kept.");
        int? consentGuardian = null;
        if (form.ConsentGuardianId is { } gid)
        {
            if ((await StudentRecordService.GuardianLinksAsync(db, student.Id, ct)).All(l => l.GuardianId != gid))
                result.AddError(nameof(form.ConsentGuardianId), "Choose one of the student's registered guardians.");
            else consentGuardian = gid;
        }
        if (form.ConsentOn is { } co && co > SchoolTime.Current.Today) result.AddError(nameof(form.ConsentOn), "The consent date cannot be in the future.");
        if (!result.Succeeded) return result;

        Stored? prescription = null, consentCopy = null;
        try
        {
            if (form.PrescriptionFile is { Length: > 0 } pf)
            {
                var (s, e) = await ClinicUploads.SaveAsync(store, pf, ct);
                if (e is not null) return ServiceResult.Fail(nameof(form.PrescriptionFile), e);
                prescription = s;
            }
            if (form.ConsentFile is { Length: > 0 } cf)
            {
                var (s, e) = await ClinicUploads.SaveAsync(store, cf, ct);
                if (e is not null) { if (prescription is not null) store.DeleteUnsaved(prescription.StoredName); return ServiceResult.Fail(nameof(form.ConsentFile), e); }
                consentCopy = s;
            }
            var order = new MedicationAuthorization
            {
                StudentId = student.Id, DrugName = drug!, Strength = SaText.Clean(form.Strength, MedicationAuthorization.ShortMaxLength), Form = dosageForm!, Dose = dose!, Route = route!,
                IsPrn = form.IsPrn, ScheduleTimes = schedule.Count == 0 ? null : string.Join(";", schedule.Select(t => t.ToString("HH:mm", CultureInfo.InvariantCulture))),
                MinIntervalMinutes = form.MinIntervalMinutes, MaxDosesPerDay = form.MaxDosesPerDay, StartDate = form.StartDate!.Value, EndDate = form.EndDate!.Value,
                PrescriberName = SaText.Clean(form.PrescriberName, MedicationAuthorization.NameMaxLength), ConsentGuardianId = consentGuardian, ConsentOn = form.ConsentOn,
                OriginalPackageVerified = form.OriginalPackageVerified, LabelExpiry = form.LabelExpiry,
                AllergyClass = SaText.Clean(form.AllergyClass, MedicationAuthorization.ShortMaxLength), SelfCarry = form.SelfCarry, BackupInClinic = form.BackupInClinic,
                Storage = form.Storage, IsControlled = form.IsControlled || form.Storage == MedicationStorage.Controlled, MedicineId = medicine?.Id,
                CreatedBy = history.Actor(), UpdatedBy = history.Actor(),
            };
            if (form.OriginalPackageVerified)
            {
                order.LabelCheckedAt = SchoolTime.Current.UtcNow;
                order.LabelCheckedBy = history.Actor();
                order.LabelCheckedByStaffId = user.StaffId;
            }
            order.PrnIndication = history.Seal(SaText.Clean(form.PrnIndication, MedicationAuthorization.IndicationMaxLength), OrdersTable, nameof(order.PrnIndication), order.RecordKey);
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.MedicationAuthorizations.Add(order);
            await db.SaveChangesAsync(ct);
            if (prescription is not null)
            {
                var f = prescription.ToFile(ClinicFileOwnerType.Prescription, order.Id, student.Id, null, null, null, user);
                db.ClinicFiles.Add(f);
                await db.SaveChangesAsync(ct);
                order.PrescriptionFileId = f.Id;
            }
            if (consentCopy is not null)
            {
                var f = consentCopy.ToFile(ClinicFileOwnerType.HealthConsent, order.Id, student.Id, null, null, "Medication order consent", user);
                db.ClinicFiles.Add(f);
                await db.SaveChangesAsync(ct);
                order.ConsentFileId = f.Id;
            }
            history.Add(student.Id, OrderType, order.Id, "Order", HealthRecordChangeKind.Created, null, MedicationLabels.Order(order.DrugName, order.Strength, order.Dose, order.Route));
            activity.Add(ErpModule.HealthClinic, OrderType, order.Id, "Recorded", "Medication order recorded · waiting for authorization");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await recorder.RecordAsync(OrderType, order.Id, "Medication order", SensitiveAccessAction.Edit, student.Id, ct: ct);
            return ServiceResult.Ok(order.Id);
        }
        catch
        {
            if (prescription is not null) store.DeleteUnsaved(prescription.StoredName);
            if (consentCopy is not null) store.DeleteUnsaved(consentCopy.StoredName);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    /// <summary>What still stops an order from being active (or from a dose being given) today. Empty when nothing does.</summary>
    public static List<string> Problems(MedicationAuthorization o, DateOnly today)
    {
        var list = new List<string>();
        if (o.PrescriberName is null) list.Add("The prescriber is not recorded.");
        if (o.ConsentGuardianId is null || o.ConsentOn is null) list.Add("The guardian's written consent for this order is not recorded.");
        if (!o.OriginalPackageVerified || o.LabelCheckedAt is null) list.Add("The original package and label have not been checked.");
        if (o.EndDate < today) list.Add($"The order ended on {o.EndDate:d MMM yyyy}.");
        if (o.LabelExpiry is { } exp && exp < today) list.Add($"The package label expired on {exp:d MMM yyyy}.");
        return list;
    }

    /// <summary>
    /// Whether the medicine's allergy class matches one of the student's active allergies. The check reads the health record
    /// only while the student's clinic-records consent is valid; otherwise it is reported as unavailable (never assumed clear).
    /// The allergy itself is not shown here.
    /// </summary>
    private async Task<(bool Available, bool Conflict)> AllergyAsync(int studentId, string? allergyClass, CancellationToken ct)
    {
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct)).IsValid) return (false, false);
        if (allergyClass is null) return (true, false);
        var conflict = await db.HealthConditions.AnyAsync(c => c.StudentId == studentId && c.Active && c.Category == HealthConditionCategory.Allergy
            && c.AllergyClass != null && c.AllergyClass == allergyClass, ct);
        return (true, conflict);
    }

    public async Task<MedicationOrderPage?> OrderAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var o = await db.MedicationAuthorizations.AsNoTracking().Include(x => x.ConsentGuardian).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return null;
        var student = (await ClinicStudents.FindAsync(db, o.StudentId, ct))!;
        var (available, conflict) = await AllergyAsync(o.StudentId, o.AllergyClass, ct);
        var mar = await MarAsync(db.MedicationAdministrations.Where(a => a.AuthorizationId == id), ct);
        string? controlledBlock = null;
        var witness = ControlledWitnessMode.None;
        IReadOnlyList<(int, string)> witnesses = [];
        if (o.IsControlled)
        {
            var w = await _workflow.GetAsync(ct);
            witness = w.ControlledWitness;
            controlledBlock = !w.ControlledEnabled ? MedicationLabels.ControlledUnavailable
                : !await clinic.HasAsync(ClinicPermission.MedicationsControlledAdminister, ct) ? MedicationLabels.ControlledPermission : null;
            if (controlledBlock is null && witness == ControlledWitnessMode.StaffWitness)
                witnesses = (await db.StaffMembers.AsNoTracking().Where(x => x.ArchivedAt == null && x.Id != user.StaffId).OrderBy(x => x.FullName)
                    .Select(x => new { x.Id, x.FullName }).ToListAsync(ct)).Select(x => (x.Id, x.FullName)).ToList();
        }
        await recorder.RecordAsync(OrderType, id, "Medication order", SensitiveAccessAction.View, o.StudentId, ct: ct);
        return new MedicationOrderPage
        {
            Order = o, Student = student, PrnIndication = history.Open(o.PrnIndication, OrdersTable, nameof(o.PrnIndication), o.RecordKey),
            ConsentGuardianName = o.ConsentGuardian?.FullName, AllergyConflict = conflict, AllergyCheckAvailable = available,
            Problems = Problems(o, SchoolTime.Current.Today), Mar = mar, Schedule = ParseSchedule(o.ScheduleTimes),
            CanRecord = await clinic.HasAsync(ClinicPermission.MedicationsAdminister, ct), CanAuthorize = await clinic.HasAsync(ClinicPermission.MedicationsAuthorize, ct),
            CanOverride = await clinic.HasAsync(ClinicPermission.MedicationsOverride, ct), HasPhoto = photos.Find(o.StudentId) is not null,
            Version = SaVersion.Encode(o.RowVersion), ControlledBlock = controlledBlock, ControlledWitness = witness,
            WitnessRequired = o.IsControlled && witness == ControlledWitnessMode.StaffWitness, WitnessOptions = witnesses,
        };
    }

    private async Task<List<MarRow>> MarAsync(IQueryable<MedicationAdministration> q, CancellationToken ct)
    {
        var rows = await q.AsNoTracking().OrderByDescending(a => a.GivenAt).Take(200).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var corrected = await db.MedicationAdministrations.Where(a => a.CorrectsId != null && ids.Contains(a.CorrectsId.Value)).Select(a => a.CorrectsId!.Value).ToListAsync(ct);
        var errors = await db.MedicationErrorReports.Where(e => e.AdministrationId != null && ids.Contains(e.AdministrationId.Value))
            .Select(e => new { e.AdministrationId, e.Number }).ToListAsync(ct);
        return rows.Select(a => new MarRow(a.Id, a.GivenAt, a.ScheduledFor, a.Outcome, a.DoseGiven,
            history.Open(a.Note, DosesTable, nameof(a.Note), a.RecordKey), a.Overrides, a.OverrideReason, a.By, a.CorrectsId, a.CorrectionReason, corrected.Contains(a.Id),
            a.GuardianNotified, errors.FirstOrDefault(e => e.AdministrationId == a.Id)?.Number, a.WitnessName, a.ControlledStoreChecked)).ToList();
    }

    public async Task<ServiceResult> ActivateAsync(int id, string? version, string? overrideReason, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationsAuthorize, ct);
        var o = await db.MedicationAuthorizations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return ServiceResult.Fail("", "This order no longer exists.");
        if (o.Status is not (MedicationAuthorizationStatus.PendingAuthorization or MedicationAuthorizationStatus.Suspended))
            return ServiceResult.Fail("", o.Status == MedicationAuthorizationStatus.Active ? "This order is already active." : "An ended order cannot be activated again: record a new order.");
        if (!SaVersion.Expect(db, o, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        var problems = Problems(o, SchoolTime.Current.Today);
        if (problems.Count > 0) return ServiceResult.Fail("", "The order cannot be authorized: " + string.Join(" ", problems));
        var (available, conflict) = await AllergyAsync(o.StudentId, o.AllergyClass, ct);
        var reason = SaText.Clean(overrideReason, MedicationAuthorization.ReasonMaxLength);
        if (conflict)
        {
            if (!await clinic.HasAsync(ClinicPermission.MedicationsOverride, ct))
                return ServiceResult.Fail("", "This medicine matches one of the student's recorded allergies. Only someone allowed to override medication warnings can authorize it.");
            if (reason is null) return ServiceResult.Fail("overrideReason", "Give the reason for authorizing despite the allergy warning.");
        }
        var before = MedicationLabels.Status(o.Status);
        o.Status = MedicationAuthorizationStatus.Active;
        o.AuthorizedAt = SchoolTime.Current.UtcNow;
        o.AuthorizedBy = history.Actor();
        o.AuthorizedByStaffId = user.StaffId;
        o.StatusReason = conflict ? $"Authorized despite an allergy warning: {reason}" : null;
        o.UpdatedBy = history.Actor();
        return await SaveOrderAsync(o, "Status", before, MedicationLabels.Status(o.Status), "Authorized" + (available ? "" : " (allergy check unavailable: no clinic-records consent)"), ct);
    }

    public async Task<ServiceResult> SetStatusAsync(int id, MedicationAuthorizationStatus status, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationsAuthorize, ct);
        var o = await db.MedicationAuthorizations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return ServiceResult.Fail("", "This order no longer exists.");
        if (status is not (MedicationAuthorizationStatus.Suspended or MedicationAuthorizationStatus.Ended)) return ServiceResult.Fail("", "Choose suspend or end.");
        if (o.Status == MedicationAuthorizationStatus.Ended) return ServiceResult.Fail("", "This order has already ended.");
        if (status == MedicationAuthorizationStatus.Suspended && o.Status != MedicationAuthorizationStatus.Active) return ServiceResult.Fail("", "Only an active order can be suspended.");
        if (!SaVersion.Expect(db, o, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        reason = SaText.Clean(reason, MedicationAuthorization.ReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason.");
        var before = MedicationLabels.Status(o.Status);
        o.Status = status;
        o.StatusReason = reason;
        o.UpdatedBy = history.Actor();
        return await SaveOrderAsync(o, "Status", before, MedicationLabels.Status(status), $"{MedicationLabels.Status(status)} (reason kept on the order)", ct);
    }

    private async Task<ServiceResult> SaveOrderAsync(MedicationAuthorization o, string field, string? before, string? after, string summary, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(o.StudentId, OrderType, o.Id, field, HealthRecordChangeKind.Changed, before, after);
            activity.Add(ErpModule.HealthClinic, OrderType, o.Id, MedicationLabels.Status(o.Status), ModuleActivityLog.Cut(summary, 200) ?? "");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(OrderType, o.Id, "Medication order", SensitiveAccessAction.Edit, o.StudentId, ct: ct);
        return ServiceResult.Ok(o.Id);
    }

    // ------------------------------------------------------------------ the administration record

    public async Task<ServiceResult> RecordDoseAsync(DoseForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
        if (form.SubmissionKey == Guid.Empty) return ServiceResult.Fail("", "Reload the page and try again.");
        if (await db.MedicationAdministrations.AnyAsync(a => a.SubmissionKey == form.SubmissionKey, ct)) return ServiceResult.Fail("", DuplicateDose);
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) return ServiceResult.Fail(nameof(form.Outcome), "Choose what happened.");
        if ((form.AuthorizationId is null) == (form.StandingOrderId is null)) return ServiceResult.Fail("", "A dose is recorded under one order or one standing order.");
        var now = SchoolTime.Current.UtcNow;
        var today = SchoolTime.Current.Today;
        var given = MedicationLabels.IsGiven(outcome);
        var result = new ServiceResult();

        int studentId;
        string? allergyClass;
        int? minInterval, maxPerDay;
        string orderDose;
        DateTime? scheduledFor = null;
        bool controlled = false;
        if (form.AuthorizationId is { } aid)
        {
            var o = await db.MedicationAuthorizations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == aid, ct);
            if (o is null) return ServiceResult.Fail("", "This order no longer exists.");
            // Never inferred: only an active, complete order within its dates.
            if (o.Status != MedicationAuthorizationStatus.Active) return ServiceResult.Fail("", $"No dose can be recorded: the order is {MedicationLabels.Status(o.Status).ToLowerInvariant()}.");
            if (o.StartDate > today) return ServiceResult.Fail("", $"The order starts on {o.StartDate:d MMM yyyy}.");
            var problems = Problems(o, today);
            if (problems.Count > 0 && given) return ServiceResult.Fail("", "The dose cannot be given: " + string.Join(" ", problems));
            if (o.EndDate < today) return ServiceResult.Fail("", $"The order ended on {o.EndDate:d MMM yyyy}.");
            studentId = o.StudentId;
            allergyClass = o.AllergyClass;
            (minInterval, maxPerDay) = (o.MinIntervalMinutes, o.MaxDosesPerDay);
            orderDose = o.Dose;
            controlled = o.IsControlled;
            if (!o.IsPrn)
            {
                var schedule = ParseSchedule(o.ScheduleTimes);
                if (!TimeOnly.TryParseExact(form.ScheduledTime ?? "", "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) || !schedule.Contains(t))
                    return ServiceResult.Fail(nameof(form.ScheduledTime), "Choose one of today's scheduled times of this order.");
                scheduledFor = today.ToDateTime(t);
                if (await db.MedicationAdministrations.AnyAsync(a => a.AuthorizationId == aid && a.ScheduledFor == scheduledFor && a.CorrectsId == null, ct))
                    return ServiceResult.Fail("", DuplicateDose);
            }
        }
        else
        {
            var s = await db.StandingOrders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == form.StandingOrderId, ct);
            if (s is null) return ServiceResult.Fail("", "This standing order no longer exists.");
            if (s.RevokedAt is not null) return ServiceResult.Fail("", "This standing order was revoked.");
            if (s.ValidFrom > today || s.ValidUntil < today) return ServiceResult.Fail("", $"This standing order is valid from {s.ValidFrom:d MMM yyyy} to {s.ValidUntil:d MMM yyyy}.");
            if (form.StudentId is not { } sid) return ServiceResult.Fail("", "Choose the student.");
            var consent = await HealthConsentGate.CheckAsync(db, sid, ConsentPurpose.StandingMedication, null, ct);
            if (!consent.IsValid) return ServiceResult.Fail("", "No dose can be given under a standing order: " + HealthConsentGate.Describe(consent.State));
            studentId = sid;
            allergyClass = s.AllergyClass;
            (minInterval, maxPerDay) = (s.MinIntervalMinutes, s.MaxPerDay);
            orderDose = s.Dose;
        }
        if (!await db.Students.AnyAsync(x => x.Id == studentId && x.Status == StudentStatus.Active, ct)) return ServiceResult.Fail("", "The student is not an active student.");
        // Controlled medicines (owner's procedure, Settings → Workflows): switched on, the dedicated permission, the locked-store
        // check and, when the setting asks for one, a named staff witness who is not the giver.
        int? witnessId = null;
        string? witnessName = null;
        if (given && controlled)
        {
            var w = await _workflow.GetAsync(ct);
            if (!w.ControlledEnabled) return ServiceResult.Fail("", MedicationLabels.ControlledUnavailable);
            if (!await clinic.HasAsync(ClinicPermission.MedicationsControlledAdminister, ct)) return ServiceResult.Fail("", MedicationLabels.ControlledPermission);
            if (!form.ControlledStoreChecked)
                result.AddError(nameof(form.ControlledStoreChecked), "Confirm the dose was taken from the locked controlled-medicine store and the package returned to it.");
            if (w.ControlledWitness == ControlledWitnessMode.StaffWitness)
            {
                if (form.WitnessStaffId is not { } wid) result.AddError(nameof(form.WitnessStaffId), "Choose the staff member who witnessed the dose.");
                else if (wid == user.StaffId) result.AddError(nameof(form.WitnessStaffId), "The witness must be someone other than the person giving the dose.");
                else
                {
                    witnessName = await db.StaffMembers.AsNoTracking().Where(x => x.Id == wid && x.ArchivedAt == null).Select(x => x.FullName).FirstOrDefaultAsync(ct);
                    if (witnessName is null) result.AddError(nameof(form.WitnessStaffId), "Choose an active staff member as the witness.");
                    else witnessId = wid;
                }
            }
        }

        var rights = form.Rights.Aggregate(MedicationRights.None, (a, r) => a | r);
        if (given && rights != MedicationRights.All) result.AddError(nameof(form.Rights), "Confirm the right student, medicine, dose, route and time before giving a dose.");
        var note = SaText.Clean(form.Note, MedicationAdministration.NoteMaxLength);
        if (MedicationLabels.NeedsNote(outcome) && note is null) result.AddError(nameof(form.Note), "Write what happened and why.");
        var doseGiven = given ? SaText.Clean(form.DoseGiven, MedicationAdministration.DoseMaxLength) ?? orderDose : null;
        if (form.ClinicVisitId is { } vid && !await db.ClinicVisits.AnyAsync(v => v.Id == vid && v.StudentId == studentId, ct))
            result.AddError(nameof(form.ClinicVisitId), "The visit is not this student's.");
        if (!result.Succeeded) return result;

        // Safety rules: allergy (override permission and reason), interval and daily maximum as written (reason). No threshold is invented.
        var overrides = MedicationOverride.None;
        var reason = SaText.Clean(form.OverrideReason, MedicationAdministration.ReasonMaxLength);
        if (given)
        {
            var (_, conflict) = await AllergyAsync(studentId, allergyClass, ct);
            if (conflict)
            {
                if (!await clinic.HasAsync(ClinicPermission.MedicationsOverride, ct))
                    return ServiceResult.Fail("", "This medicine matches one of the student's recorded allergies. Only someone allowed to override medication warnings can give it.");
                overrides |= MedicationOverride.AllergyConflict;
            }
            var basis = db.MedicationAdministrations.Where(a => a.StudentId == studentId && a.CorrectsId == null
                && (a.Outcome == MedicationOutcome.Given || a.Outcome == MedicationOutcome.GivenLate)
                && (form.AuthorizationId != null ? a.AuthorizationId == form.AuthorizationId : a.StandingOrderId == form.StandingOrderId))
                .Where(a => !db.MedicationAdministrations.Any(c => c.CorrectsId == a.Id));
            if (minInterval is { } minutes && await basis.AnyAsync(a => a.GivenAt > now.AddMinutes(-minutes), ct)) overrides |= MedicationOverride.Interval;
            var dayStart = SchoolTime.Current.StartOfDayUtc(today);
            if (maxPerDay is { } max && await basis.CountAsync(a => a.GivenAt >= dayStart, ct) >= max) overrides |= MedicationOverride.DailyMax;
            if (overrides != MedicationOverride.None && reason is null)
            {
                var what = new List<string>();
                if (overrides.HasFlag(MedicationOverride.AllergyConflict)) what.Add("it matches a recorded allergy");
                if (overrides.HasFlag(MedicationOverride.Interval)) what.Add($"the last dose was less than {minInterval} minutes ago");
                if (overrides.HasFlag(MedicationOverride.DailyMax)) what.Add($"the maximum of {maxPerDay} doses today is reached");
                return ServiceResult.Fail(nameof(form.OverrideReason), $"Warning: {string.Join("; ", what)}. Give the reason to continue, or do not give the dose.");
            }
        }

        var row = new MedicationAdministration
        {
            SubmissionKey = form.SubmissionKey, StudentId = studentId, AuthorizationId = form.AuthorizationId, StandingOrderId = form.StandingOrderId, ClinicVisitId = form.ClinicVisitId,
            ScheduledFor = scheduledFor, GivenAt = now, DoseGiven = doseGiven, Outcome = outcome, RightsConfirmed = rights, LabelRechecked = form.LabelRechecked,
            PhotoShown = form.PhotoShown, Overrides = overrides, OverrideReason = overrides == MedicationOverride.None ? null : reason,
            OverrideByStaffId = overrides == MedicationOverride.None ? null : user.StaffId, OverrideBy = overrides == MedicationOverride.None ? null : history.Actor(),
            GuardianNotified = form.GuardianNotified, ByStaffId = user.StaffId, By = history.Actor(), CreatedAt = now,
            ControlledStoreChecked = given && controlled && form.ControlledStoreChecked, WitnessStaffId = witnessId,
            WitnessName = witnessName is null ? null : ModuleActivityLog.Cut(witnessName, MedicationAdministration.ActorMaxLength),
        };
        row.Note = history.Seal(note, DosesTable, nameof(row.Note), row.RecordKey);
        try
        {
            db.MedicationAdministrations.Add(row);
            // Logged against the order (no clinical text): the dose row itself is the record.
            activity.Add(ErpModule.HealthClinic, form.AuthorizationId is not null ? OrderType : StandingType, form.AuthorizationId ?? form.StandingOrderId!.Value,
                "Dose recorded", MedicationLabels.Outcome(outcome));
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", DuplicateDose);
        }
        await recorder.RecordAsync(DoseType, (int)row.Id, "Medication administration", SensitiveAccessAction.Edit, studentId, ct: ct);
        return ServiceResult.Ok((int)row.Id);
    }

    public async Task<ServiceResult> CorrectDoseAsync(long administrationId, DoseCorrectionForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
        if (form.SubmissionKey == Guid.Empty) return ServiceResult.Fail("", "Reload the page and try again.");
        if (await db.MedicationAdministrations.AnyAsync(a => a.SubmissionKey == form.SubmissionKey, ct)) return ServiceResult.Fail("", DuplicateDose);
        var original = await db.MedicationAdministrations.AsNoTracking().FirstOrDefaultAsync(a => a.Id == administrationId, ct);
        if (original is null) return ServiceResult.Fail("", "This record no longer exists.");
        if (original.CorrectsId is not null) return ServiceResult.Fail("", "A correction cannot itself be corrected: record a medication error report instead.");
        if (await db.MedicationAdministrations.AnyAsync(a => a.CorrectsId == administrationId, ct)) return ServiceResult.Fail("", "This record was already corrected.");
        var result = new ServiceResult();
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) { result.AddError(nameof(form.Outcome), "Choose what really happened."); outcome = default; }
        var reason = SaText.Clean(form.CorrectionReason, MedicationAdministration.ReasonMaxLength);
        if (reason is null) result.AddError(nameof(form.CorrectionReason), "Give the reason for the correction.");
        // Every correction opens a medication error report (learning, not blame), so no error is left unreported.
        if (form.ErrorType is not { } type || !Enum.IsDefined(type)) { result.AddError(nameof(form.ErrorType), "Choose the kind of error for the medication error report."); type = default; }
        var rights = form.Rights.Aggregate(MedicationRights.None, (a, r) => a | r);
        if (result.Succeeded && MedicationLabels.IsGiven(outcome) && rights != MedicationRights.All)
            result.AddError(nameof(form.Rights), "Confirm the right student, medicine, dose, route and time of the dose that was given.");
        var note = SaText.Clean(form.Note, MedicationAdministration.NoteMaxLength);
        if (result.Succeeded && MedicationLabels.NeedsNote(outcome) && note is null) result.AddError(nameof(form.Note), "Write what happened and why.");
        if (!result.Succeeded) return result;

        var now = SchoolTime.Current.UtcNow;
        var row = new MedicationAdministration
        {
            SubmissionKey = form.SubmissionKey, StudentId = original.StudentId, AuthorizationId = original.AuthorizationId, StandingOrderId = original.StandingOrderId,
            ClinicVisitId = original.ClinicVisitId, ScheduledFor = original.ScheduledFor, GivenAt = original.GivenAt, Outcome = outcome,
            DoseGiven = MedicationLabels.IsGiven(outcome) ? SaText.Clean(form.DoseGiven, MedicationAdministration.DoseMaxLength) ?? original.DoseGiven : null,
            RightsConfirmed = rights, CorrectsId = original.Id, CorrectionReason = reason, ByStaffId = user.StaffId, By = history.Actor(), CreatedAt = now,
        };
        row.Note = history.Seal(note, DosesTable, nameof(row.Note), row.RecordKey);
        var report = new MedicationErrorReport
        {
            StudentId = original.StudentId, AuthorizationId = original.AuthorizationId, StandingOrderId = original.StandingOrderId, AdministrationId = original.Id,
            ClinicVisitId = original.ClinicVisitId, OccurredAt = original.GivenAt, ReportedAt = now, ReportedByStaffId = user.StaffId, ReportedBy = history.Actor(),
            ErrorType = type, CreatedBy = history.Actor(), UpdatedBy = history.Actor(),
        };
        report.Description = history.Seal(SaText.Clean(form.ErrorDescription, MedicationErrorReport.TextMaxLength) ?? $"Administration record corrected: {reason}",
            ErrorsTable, nameof(report.Description), report.RecordKey);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            report.Number = await serials.NextAsync(ErrorSeries, SchoolTime.Current.Today.Year, ct);
            db.MedicationAdministrations.Add(row);
            db.MedicationErrorReports.Add(report);
            await db.SaveChangesAsync(ct);
            history.Add(report.StudentId, ErrorRecordType, report.Id, "Report", HealthRecordChangeKind.Created, null, MedicationLabels.ErrorType(type));
            activity.Add(ErpModule.HealthClinic, ErrorRecordType, report.Id, "Reported", $"{report.Number} · {MedicationLabels.ErrorType(type)} · opened by a dose correction");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "This record was already corrected, or the form was sent twice. Reload the page.");
        }
        await recorder.RecordAsync(DoseType, (int)original.Id, "Medication administration (correction)", SensitiveAccessAction.Edit, original.StudentId, ct: ct);
        return ServiceResult.Ok(report.Id);
    }

    // ------------------------------------------------------------------ standing orders

    public async Task<StandingDosePage?> StandingDoseAsync(int standingOrderId, int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
        var s = await db.StandingOrders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == standingOrderId, ct);
        if (s is null || await ClinicStudents.FindAsync(db, studentId, ct) is not { } student) return null;
        var (available, conflict) = await AllergyAsync(studentId, s.AllergyClass, ct);
        var dayStart = SchoolTime.Current.StartOfDayUtc(SchoolTime.Current.Today);
        var today = await MarAsync(db.MedicationAdministrations.Where(a => a.StandingOrderId == standingOrderId && a.StudentId == studentId && a.GivenAt >= dayStart), ct);
        await recorder.RecordAsync(StandingType, s.Id, "Standing order dose", SensitiveAccessAction.View, studentId, ct: ct);
        return new StandingDosePage
        {
            Order = s, Student = student, Consent = await HealthConsentGate.CheckAsync(db, studentId, ConsentPurpose.StandingMedication, null, ct),
            AllergyConflict = conflict, AllergyCheckAvailable = available, CanOverride = await clinic.HasAsync(ClinicPermission.MedicationsOverride, ct),
            HasPhoto = photos.Find(studentId) is not null, Today = today,
        };
    }

    public async Task<ServiceResult> CreateStandingOrderAsync(StandingOrderForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.StandingOrdersManage, ct);
        var result = new ServiceResult();
        var medicine = await CatalogueAsync(form.MedicineId, result, nameof(form.MedicineId), ct);
        if (medicine is { IsControlled: true })
            return ServiceResult.Fail(nameof(form.MedicineId), "A controlled medicine needs the student's own prescription order; it cannot be a standing order.");
        if (medicine is not null)
        {
            form.DrugName = medicine.Name;
            form.Strength = medicine.Strength;
            form.Form = medicine.Form;
            if (medicine.Route is not null) form.Route = medicine.Route;
            if (medicine.AllergyClass is not null) form.AllergyClass = medicine.AllergyClass;
        }
        string? Need(string? v, int max, string key, string msg) { var c = SaText.Clean(v, max); if (c is null) result.AddError(key, msg); return c; }
        var drug = Need(form.DrugName, StandingOrder.DrugMaxLength, nameof(form.DrugName), "Enter the medicine as written on the signed standing order.");
        var dosageForm = Need(form.Form, StandingOrder.ShortMaxLength, nameof(form.Form), "Enter the form as written.");
        var dose = Need(form.Dose, StandingOrder.ShortMaxLength, nameof(form.Dose), "Enter the dose exactly as written by the approving doctor.");
        var route = Need(form.Route, StandingOrder.ShortMaxLength, nameof(form.Route), "Enter the route as written.");
        var indication = Need(form.Indication, StandingOrder.IndicationMaxLength, nameof(form.Indication), "Enter when it may be given, as written.");
        var approver = Need(form.ApprovedByName, StandingOrder.NameMaxLength, nameof(form.ApprovedByName), "Enter the approving doctor's name as signed.");
        var today = SchoolTime.Current.Today;
        if (form.ApprovedOn is not { } approvedOn) result.AddError(nameof(form.ApprovedOn), "Enter the date the doctor signed the order.");
        else if (approvedOn > today) result.AddError(nameof(form.ApprovedOn), "The approval date cannot be in the future.");
        if (form.ValidFrom is null || form.ValidUntil is null) result.AddError(nameof(form.ValidUntil), "Enter the dates the order is valid, as signed.");
        else if (form.ValidUntil < form.ValidFrom) result.AddError(nameof(form.ValidUntil), "The end of validity is before its start.");
        if (form.MinIntervalMinutes is { } mi && mi is < 1 or > 1440) result.AddError(nameof(form.MinIntervalMinutes), "Enter the minimum interval in minutes as written (1–1440), or leave it empty.");
        if (form.MaxPerDay is { } mx && mx is < 1 or > 24) result.AddError(nameof(form.MaxPerDay), "Enter the maximum doses a day as written (1–24), or leave it empty.");
        if (!result.Succeeded) return result;
        var s = new StandingOrder
        {
            DrugName = drug!, Strength = SaText.Clean(form.Strength, StandingOrder.ShortMaxLength), Form = dosageForm!, Dose = dose!, Route = route!, Indication = indication!,
            MinIntervalMinutes = form.MinIntervalMinutes, MaxPerDay = form.MaxPerDay, AllergyClass = SaText.Clean(form.AllergyClass, StandingOrder.ShortMaxLength),
            ApprovedByName = approver!, ApprovedOn = form.ApprovedOn!.Value, ValidFrom = form.ValidFrom!.Value, ValidUntil = form.ValidUntil!.Value,
            MedicineId = medicine?.Id, CreatedBy = history.Actor(), UpdatedBy = history.Actor(),
        };
        db.StandingOrders.Add(s);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.HealthClinic, StandingType, s.Id, "Recorded", $"{MedicationLabels.Order(s.DrugName, s.Strength, s.Dose, s.Route)} · approved by {s.ApprovedByName} · valid {s.ValidFrom:d MMM yyyy}–{s.ValidUntil:d MMM yyyy}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> RevokeStandingOrderAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.StandingOrdersManage, ct);
        var s = await db.StandingOrders.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return ServiceResult.Fail("", "This standing order no longer exists.");
        if (s.RevokedAt is not null) return ServiceResult.Fail("", "This standing order was already revoked.");
        if (!SaVersion.Expect(db, s, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        reason = SaText.Clean(reason, StandingOrder.ReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason.");
        s.RevokedAt = SchoolTime.Current.UtcNow;
        s.RevokedBy = history.Actor();
        s.RevokedReason = reason;
        activity.Add(ErpModule.HealthClinic, StandingType, s.Id, "Revoked", "Standing order revoked (reason kept on the order)");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        return ServiceResult.Ok(s.Id);
    }

    // ------------------------------------------------------------------ medication error reports

    public async Task<IReadOnlyList<ErrorRow>> ErrorsAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationErrorsReport, ClinicPermission.MedicationErrorsReview);
        var rows = await db.MedicationErrorReports.AsNoTracking().OrderByDescending(e => e.OccurredAt).Take(200)
            .Select(e => new ErrorRow(e.Id, e.Number, e.StudentId, e.Student.FullName, e.OccurredAt, e.ErrorType, e.Status)).ToListAsync(ct);
        await recorder.RecordAsync("MedicationErrorList", 0, "Medication error reports", SensitiveAccessAction.View, null, ct: ct);
        return rows;
    }

    public async Task<ServiceResult> CreateErrorAsync(MedicationErrorForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationErrorsReport, ct);
        var result = new ServiceResult();
        if (form.StudentId is not { } sid || !await db.Students.AnyAsync(s => s.Id == sid, ct)) return ServiceResult.Fail(nameof(form.StudentId), "Choose the student.");
        if (form.ErrorType is not { } type || !Enum.IsDefined(type)) result.AddError(nameof(form.ErrorType), "Choose the kind of error.");
        var now = SchoolTime.Current.UtcNow;
        DateTime occurred = default;
        if (form.OccurredAt is not { } local) result.AddError(nameof(form.OccurredAt), "Enter when the error happened.");
        else
        {
            occurred = SchoolTime.Current.ToUtc(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));
            if (occurred > now) result.AddError(nameof(form.OccurredAt), "The time of the error cannot be in the future.");
        }
        var description = SaText.Clean(form.Description, MedicationErrorReport.TextMaxLength);
        if (description is null) result.AddError(nameof(form.Description), "Describe what happened (facts, not blame).");
        if (form.AuthorizationId is { } aid && !await db.MedicationAuthorizations.AnyAsync(a => a.Id == aid && a.StudentId == sid, ct))
            result.AddError(nameof(form.AuthorizationId), "The order is not this student's.");
        if (form.ClinicVisitId is { } vid && !await db.ClinicVisits.AnyAsync(v => v.Id == vid && v.StudentId == sid, ct))
            result.AddError(nameof(form.ClinicVisitId), "The visit is not this student's.");
        if (form.StandingOrderId is { } soid && !await db.StandingOrders.AnyAsync(s => s.Id == soid, ct)) result.AddError(nameof(form.StandingOrderId), "Choose an existing standing order.");
        if (!result.Succeeded) return result;
        var report = new MedicationErrorReport
        {
            StudentId = sid, AuthorizationId = form.AuthorizationId, StandingOrderId = form.StandingOrderId, ClinicVisitId = form.ClinicVisitId, OccurredAt = occurred,
            ReportedAt = now, ReportedByStaffId = user.StaffId, ReportedBy = history.Actor(), ErrorType = form.ErrorType!.Value, CreatedBy = history.Actor(), UpdatedBy = history.Actor(),
        };
        report.Description = history.Seal(description, ErrorsTable, nameof(report.Description), report.RecordKey);
        report.ImmediateResponse = history.Seal(SaText.Clean(form.ImmediateResponse, MedicationErrorReport.TextMaxLength), ErrorsTable, nameof(report.ImmediateResponse), report.RecordKey);
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            report.Number = await serials.NextAsync(ErrorSeries, SchoolTime.Current.Today.Year, ct);
            db.MedicationErrorReports.Add(report);
            await db.SaveChangesAsync(ct);
            history.Add(sid, ErrorRecordType, report.Id, "Report", HealthRecordChangeKind.Created, null, MedicationLabels.ErrorType(report.ErrorType));
            activity.Add(ErpModule.HealthClinic, ErrorRecordType, report.Id, "Reported", $"{report.Number} · {MedicationLabels.ErrorType(report.ErrorType)}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        await recorder.RecordAsync(ErrorRecordType, report.Id, "Medication error report", SensitiveAccessAction.Edit, sid, ct: ct);
        return ServiceResult.Ok(report.Id);
    }

    public async Task<MedicationErrorPage?> ErrorAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationErrorsReport, ClinicPermission.MedicationErrorsReview);
        var e = await db.MedicationErrorReports.AsNoTracking().Include(x => x.Authorization).Include(x => x.StandingOrder).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;
        var student = (await ClinicStudents.FindAsync(db, e.StudentId, ct))!;
        await recorder.RecordAsync(ErrorRecordType, id, "Medication error report", SensitiveAccessAction.View, e.StudentId, ct: ct);
        string? related = e.Authorization is { } a ? $"Order: {MedicationLabels.Order(a.DrugName, a.Strength, a.Dose, a.Route)}"
            : e.StandingOrder is { } s ? $"Standing order: {MedicationLabels.Order(s.DrugName, s.Strength, s.Dose, s.Route)}" : null;
        return new MedicationErrorPage
        {
            Report = e, Student = student, Related = related,
            Description = history.Open(e.Description, ErrorsTable, nameof(e.Description), e.RecordKey),
            ImmediateResponse = history.Open(e.ImmediateResponse, ErrorsTable, nameof(e.ImmediateResponse), e.RecordKey),
            FollowUp = history.Open(e.FollowUp, ErrorsTable, nameof(e.FollowUp), e.RecordKey),
            ReviewNote = history.Open(e.ReviewNote, ErrorsTable, nameof(e.ReviewNote), e.RecordKey),
            CanReview = await clinic.HasAsync(ClinicPermission.MedicationErrorsReview, ct), Version = SaVersion.Encode(e.RowVersion),
        };
    }

    public async Task<ServiceResult> ReviewErrorAsync(int id, MedicationErrorReviewForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationErrorsReview, ct);
        var e = await db.MedicationErrorReports.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ServiceResult.Fail("", "This report no longer exists.");
        if (e.Status == MedicationErrorStatus.Closed) return ServiceResult.Fail("", "This report is closed.");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);
        if (form.Status is not { } status || status == MedicationErrorStatus.Open || !Enum.IsDefined(status)) return ServiceResult.Fail(nameof(form.Status), "Choose the review state.");
        var note = SaText.Clean(form.ReviewNote, MedicationErrorReport.TextMaxLength);
        if (status is MedicationErrorStatus.Reviewed or MedicationErrorStatus.Closed && note is null)
            return ServiceResult.Fail(nameof(form.ReviewNote), "Write the review (what is learned and what changes).");
        var now = SchoolTime.Current.UtcNow;
        var actor = history.Actor(MedicationErrorReport.NameMaxLength);
        var before = MedicationLabels.ErrorStatus(e.Status);
        var oldNote = history.Open(e.ReviewNote, ErrorsTable, nameof(e.ReviewNote), e.RecordKey);
        e.Status = status;
        if (note != oldNote) e.ReviewNote = history.Seal(note, ErrorsTable, nameof(e.ReviewNote), e.RecordKey);
        var followUp = SaText.Clean(form.FollowUp, MedicationErrorReport.TextMaxLength);
        e.FollowUp = history.Seal(followUp, ErrorsTable, nameof(e.FollowUp), e.RecordKey);
        e.FollowUpDueOn = form.FollowUpDueOn;
        if (form.FollowUpDone && e.FollowUpDoneAt is null) e.FollowUpDoneAt = now;
        // Recorded facts only: THRYD sends no message to the doctor, the principal or the guardian.
        if (form.DoctorInformed && e.DoctorInformedAt is null) (e.DoctorInformedAt, e.DoctorInformedBy) = (now, actor);
        if (form.PrincipalInformed && e.PrincipalInformedAt is null) (e.PrincipalInformedAt, e.PrincipalInformedBy) = (now, actor);
        if (form.GuardianInformed && e.GuardianInformedAt is null) (e.GuardianInformedAt, e.GuardianInformedBy) = (now, actor);
        e.ReviewedAt = now;
        e.ReviewedBy = history.Actor();
        e.ReviewedByStaffId = user.StaffId;
        e.UpdatedBy = history.Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(e.StudentId, ErrorRecordType, e.Id, "Status", HealthRecordChangeKind.Changed, before, MedicationLabels.ErrorStatus(status));
            if (note != oldNote) history.Add(e.StudentId, ErrorRecordType, e.Id, "ReviewNote", HealthRecordChangeKind.Changed, oldNote, note);
            activity.Add(ErpModule.HealthClinic, ErrorRecordType, e.Id, MedicationLabels.ErrorStatus(status), e.Number);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(ErrorRecordType, e.Id, "Medication error report", SensitiveAccessAction.Edit, e.StudentId, ct: ct);
        return ServiceResult.Ok(e.Id);
    }
}
