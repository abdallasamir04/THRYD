using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.Pdf;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

public static class InjuryLabels
{
    public static string Location(InjuryLocationKind k) => k switch
    {
        InjuryLocationKind.Classroom => "Classroom",
        InjuryLocationKind.Yard => "Yard",
        InjuryLocationKind.Pitch => "Sports pitch",
        InjuryLocationKind.Lab => "Laboratory",
        InjuryLocationKind.Bus => "School bus",
        InjuryLocationKind.Trip => "School trip",
        InjuryLocationKind.Stairs => "Stairs",
        _ => "Other",
    };

    public static string Type(InjuryType? t) => t switch
    {
        null => HealthLabels.NotRecorded,
        InjuryType.Cut => "Cut",
        InjuryType.Bruise => "Bruise",
        InjuryType.Sprain => "Sprain",
        InjuryType.SuspectedFracture => "Suspected fracture",
        InjuryType.Burn => "Burn",
        InjuryType.Bite => "Bite",
        InjuryType.Head => "Head injury",
        InjuryType.Eye => "Eye injury",
        InjuryType.Dental => "Dental injury",
        _ => "Other",
    };

    public static string Severity(InjurySeverity? s) => s switch
    {
        null => HealthLabels.NotRecorded,
        InjurySeverity.Minor => "Minor",
        InjurySeverity.Moderate => "Moderate",
        InjurySeverity.Serious => "Serious",
        _ => HealthLabels.NotRecorded,
    };

    public static string Status(InjuryReportStatus s) => s switch
    {
        InjuryReportStatus.Draft => "Draft",
        InjuryReportStatus.Submitted => "Submitted",
        InjuryReportStatus.Reviewed => "Reviewed",
        InjuryReportStatus.Closed => "Closed",
        _ => HealthLabels.NotRecorded,
    };
}

public sealed class InjuryForm
{
    public int? StudentId { get; set; }
    public int? ClinicVisitId { get; set; }
    public string? Version { get; set; }
    public DateTime? OccurredAt { get; set; }
    public InjuryLocationKind? LocationKind { get; set; }
    public int? FloorAreaId { get; set; }
    [StringLength(InjuryReport.ShortMaxLength)] public string? LocationText { get; set; }
    [StringLength(InjuryReport.ShortMaxLength)] public string? Activity { get; set; }
    public int? SupervisingStaffId { get; set; }
    public List<int> WitnessStaffIds { get; set; } = [];

    /// <summary>Other witnesses, one name per line.</summary>
    public string? WitnessNames { get; set; }

    // Clinical (needs the clinic-records consent).
    public InjuryType? InjuryType { get; set; }
    public InjurySeverity? Severity { get; set; }
    [StringLength(1000)] public string? BodyParts { get; set; }
    [StringLength(InjuryReport.TextMaxLength)] public string? HowItHappened { get; set; }
    [StringLength(InjuryReport.TextMaxLength)] public string? FirstAid { get; set; }
    public bool HospitalReferral { get; set; }
    public bool HeadInjury { get; set; }
}

public sealed record InjuryRow(int Id, string Number, int StudentId, string StudentName, string? ClassName, DateTime OccurredAt, InjuryLocationKind Location,
    InjuryReportStatus Status, string? IncidentReference);

public sealed class InjuryFormPage
{
    public required InjuryForm Form { get; init; }
    public required ClinicStudent Student { get; init; }
    public required HealthConsentCheck Consent { get; init; }
    public required IReadOnlyList<(int Id, string Label)> Areas { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Staff { get; init; }
    public int? EditId { get; init; }
    public string? Number { get; init; }
}

public sealed class InjuryPage
{
    public required InjuryReport Report { get; init; }
    public required ClinicStudent Student { get; init; }
    public required HealthConsentCheck Consent { get; init; }
    public required bool ClinicalShown { get; init; }
    public string? BodyParts { get; init; }
    public string? HowItHappened { get; init; }
    public string? FirstAid { get; init; }
    public string? ReviewNote { get; init; }
    public string? AreaName { get; init; }
    public string? SupervisingStaff { get; init; }
    public required IReadOnlyList<string> Witnesses { get; init; }
    public string? IncidentReference { get; init; }

    /// <summary>
    /// O9 (owner decision, 15 Dec 2026): the submitted incidents that list this student, reference and date only, so the report can
    /// be linked by choosing one. Empty when the report cannot be linked by this user.
    /// </summary>
    public IReadOnlyList<IncidentChoice> IncidentChoices { get; init; } = [];
    public bool CanLink { get; init; }
    public bool CanUnlink { get; init; }
    public string? VisitNumber { get; init; }
    public required bool CanEdit { get; init; }
    public required bool CanReview { get; init; }
    public required string Version { get; init; }
}

/// <summary>A submitted incident that lists the student: its reference and date only (D7).</summary>
public sealed record IncidentChoice(string Reference, DateOnly Date);

public interface IClinicInjuryService
{
    Task<IReadOnlyList<InjuryRow>> ListAsync(CancellationToken ct = default);
    Task<InjuryFormPage?> FormAsync(int studentId, int? visitId, int? editId, InjuryForm? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(int? id, InjuryForm form, CancellationToken ct = default);
    Task<InjuryPage?> GetAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> SubmitAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> ReviewAsync(int id, string? note, bool close, string? version, CancellationToken ct = default);
    Task<ServiceResult> LinkIncidentAsync(int id, string? reference, string? version, CancellationToken ct = default);
    Task<ServiceResult> UnlinkIncidentAsync(int id, string? reason, string? version, CancellationToken ct = default);
    Task<ClinicPdf?> PdfAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Injury reports (blueprint §4.7, §7 G; D7, D11). Operational facts are always recordable; the clinical part needs a valid
/// clinic-records consent at the time (O20). No classification beyond the blueprint's lists and no medical advice. The incident
/// link reuses Incidents by reference only: THRYD never creates an incident from an injury and copies nothing either way.
/// O9, decided by the owner (15 Dec 2026): anyone holding InjuriesReport or InjuriesReview links a report that is not closed,
/// either by choosing one of the submitted incidents that list the student (reference and date only) or by typing a reference;
/// any role on the incident qualifies. A badly formed reference is named as such; an unknown reference, a draft and an incident
/// that does not list the student share one explanatory answer, so nothing more about other incidents is revealed. A reviewer
/// (InjuriesReview) can remove a wrong link with a reason; both steps are kept in the report's history.
/// </summary>
public sealed class ClinicInjuryService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicHistory history, ICurrentUser user, ISerialNumberService serials, IPdfExportService pdf, IOptionsMonitor<HealthClinicOptions> options)
    : IClinicInjuryService
{
    public const string RecordType = "InjuryReport";
    public const string Series = "INJ";
    public const string LinkRefused = "No submitted incident with this reference lists this student.";
    public const string LinkRefusedHelp =
        " Check the reference with the discipline team: the incident must be submitted (not a draft) and list this student in any role.";
    public const string ReferenceFormat = "An incident reference has letters, digits and dashes only, for example INC-2026-0001.";
    private static readonly System.Text.RegularExpressions.Regex ReferencePattern = new(@"^[A-Z0-9][A-Z0-9-]{0,19}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private const string Table = "InjuryReports";

    private static readonly ClinicPermission[] Viewers = [ClinicPermission.InjuriesReport, ClinicPermission.InjuriesReview];

    public async Task<IReadOnlyList<InjuryRow>> ListAsync(CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var rows = await db.InjuryReports.AsNoTracking().OrderByDescending(r => r.OccurredAt).Take(200)
            .Select(r => new InjuryRow(r.Id, r.Number, r.StudentId, r.Student.FullName, r.Student.SchoolClass != null ? r.Student.SchoolClass.Name : null, r.OccurredAt,
                r.LocationKind, r.Status, r.Incident != null ? r.Incident.ReferenceId : null)).ToListAsync(ct);
        await recorder.RecordAsync("InjuryList", 0, "Injury reports", SensitiveAccessAction.View, null, ct: ct);
        return rows;
    }

    public async Task<InjuryFormPage?> FormAsync(int studentId, int? visitId, int? editId, InjuryForm? posted = null, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.InjuriesReport, ct);
        InjuryForm form;
        string? number = null;
        if (editId is { } id)
        {
            var r = await db.InjuryReports.AsNoTracking().Include(x => x.Witnesses).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (r is null || r.Status != InjuryReportStatus.Draft) return null;
            studentId = r.StudentId;
            number = r.Number;
            var shown = (await HealthConsentGate.ClinicRecordsAsync(db, r.StudentId, ct)).IsValid;
            form = posted ?? new InjuryForm
            {
                StudentId = r.StudentId, ClinicVisitId = r.ClinicVisitId, Version = SaVersion.Encode(r.RowVersion), OccurredAt = SchoolTime.Current.ToLocal(r.OccurredAt),
                LocationKind = r.LocationKind, FloorAreaId = r.FloorAreaId, LocationText = r.LocationText, Activity = r.Activity, SupervisingStaffId = r.SupervisingStaffId,
                WitnessStaffIds = r.Witnesses.Where(w => w.StaffMemberId != null).Select(w => w.StaffMemberId!.Value).ToList(),
                WitnessNames = string.Join("\n", r.Witnesses.Where(w => w.Name != null).Select(w => w.Name)),
                InjuryType = shown ? r.InjuryType : null, Severity = shown ? r.Severity : null, HospitalReferral = shown && r.HospitalReferral, HeadInjury = shown && r.HeadInjury,
                BodyParts = shown ? history.Open(r.BodyParts, Table, nameof(r.BodyParts), r.RecordKey) : null,
                HowItHappened = shown ? history.Open(r.HowItHappened, Table, nameof(r.HowItHappened), r.RecordKey) : null,
                FirstAid = shown ? history.Open(r.FirstAid, Table, nameof(r.FirstAid), r.RecordKey) : null,
            };
        }
        else form = posted ?? new InjuryForm { StudentId = studentId, ClinicVisitId = visitId, OccurredAt = SchoolTime.Current.Now };
        if (await ClinicStudents.FindAsync(db, studentId, ct) is not { } student) return null;
        var areas = (await db.FloorAreas.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.Floor.SortOrder).ThenBy(a => a.SortOrder)
                .Select(a => new { a.Id, Name = a.Name ?? (a.SchoolClass != null ? a.SchoolClass.Name : "Area"), Floor = a.Floor.Name }).ToListAsync(ct))
            .Select(a => (a.Id, $"{a.Name} ({a.Floor})")).ToList();
        var staff = (await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct))
            .Select(s => (s.Id, s.FullName)).ToList();
        return new InjuryFormPage
        {
            Form = form, Student = student, Consent = await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct), Areas = areas, Staff = staff, EditId = editId, Number = number,
        };
    }

    public async Task<ServiceResult> SaveAsync(int? id, InjuryForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.InjuriesReport, ct);
        InjuryReport? r = null;
        if (id is { } existing)
        {
            r = await db.InjuryReports.Include(x => x.Witnesses).FirstOrDefaultAsync(x => x.Id == existing, ct);
            if (r is null) return ServiceResult.Fail("", "This report no longer exists.");
            if (r.Status != InjuryReportStatus.Draft) return ServiceResult.Fail("", "A submitted report cannot be changed.");
            if (!SaVersion.Expect(db, r, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", "Someone else changed this report. Reload the page and try again.");
            form.StudentId = r.StudentId;
        }
        var result = new ServiceResult();
        if (form.StudentId is not { } sid || !await db.Students.AnyAsync(s => s.Id == sid, ct)) return ServiceResult.Fail(nameof(form.StudentId), "Choose the student.");
        var now = SchoolTime.Current.UtcNow;
        DateTime occurred = default;
        if (form.OccurredAt is not { } local) result.AddError(nameof(form.OccurredAt), "Enter when the injury happened.");
        else
        {
            occurred = SchoolTime.Current.ToUtc(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));
            if (occurred > now.AddMinutes(1)) result.AddError(nameof(form.OccurredAt), "The time of the injury cannot be in the future.");
        }
        if (form.LocationKind is not { } loc || !Enum.IsDefined(loc)) result.AddError(nameof(form.LocationKind), "Choose where it happened.");
        if (form.FloorAreaId is { } area && !await db.FloorAreas.AnyAsync(a => a.Id == area, ct)) result.AddError(nameof(form.FloorAreaId), "Choose an existing area.");
        if (form.SupervisingStaffId is { } sup && !await db.StaffMembers.AnyAsync(s => s.Id == sup, ct)) result.AddError(nameof(form.SupervisingStaffId), "Choose a staff member.");
        var witnessIds = form.WitnessStaffIds.Distinct().ToList();
        if (witnessIds.Count > 0 && await db.StaffMembers.CountAsync(s => witnessIds.Contains(s.Id), ct) != witnessIds.Count)
            result.AddError(nameof(form.WitnessStaffIds), "Choose witnesses from the staff list.");
        var names = ClinicText.Lines(form.WitnessNames)?.Split('\n').Select(n => SaText.Clean(n, InjuryWitness.NameMaxLength)!).Distinct().ToList() ?? [];
        if (form.ClinicVisitId is { } vid)
        {
            if (!await db.ClinicVisits.AnyAsync(v => v.Id == vid && v.StudentId == sid && v.Status != ClinicVisitStatus.Voided, ct))
                result.AddError(nameof(form.ClinicVisitId), "The visit is not this student's.");
            else if (await db.InjuryReports.AnyAsync(x => x.ClinicVisitId == vid && x.Id != (id ?? 0), ct))
                result.AddError(nameof(form.ClinicVisitId), "This visit already has an injury report.");
        }
        // O20: clinical facts only with a valid clinic-records consent; nothing is inferred.
        var consent = await HealthConsentGate.ClinicRecordsAsync(db, sid, ct);
        var bodyParts = SaText.Clean(form.BodyParts, 1000);
        var how = SaText.Clean(form.HowItHappened, InjuryReport.TextMaxLength);
        var firstAid = SaText.Clean(form.FirstAid, InjuryReport.TextMaxLength);
        var clinical = form.InjuryType is not null || form.Severity is not null || bodyParts is not null || how is not null || firstAid is not null || form.HospitalReferral || form.HeadInjury;
        if (clinical && !consent.IsValid) result.AddError("", ClinicVisitService.NoConsent);
        if (form.InjuryType is { } it && !Enum.IsDefined(it)) result.AddError(nameof(form.InjuryType), "Choose the injury type from the list.");
        if (form.Severity is { } sv && !Enum.IsDefined(sv)) result.AddError(nameof(form.Severity), "Choose the severity from the list.");
        if (!result.Succeeded) return result;

        var created = r is null;
        r ??= new InjuryReport { StudentId = sid, CreatedBy = history.Actor() };
        r.ClinicVisitId = form.ClinicVisitId;
        r.OccurredAt = occurred;
        r.LocationKind = form.LocationKind!.Value;
        r.FloorAreaId = form.FloorAreaId;
        r.LocationText = SaText.Clean(form.LocationText, InjuryReport.ShortMaxLength);
        r.Activity = SaText.Clean(form.Activity, InjuryReport.ShortMaxLength);
        r.SupervisingStaffId = form.SupervisingStaffId;
        if (consent.IsValid)
        {
            r.InjuryType = form.InjuryType;
            r.Severity = form.Severity;
            r.HospitalReferral = form.HospitalReferral;
            r.HeadInjury = form.HeadInjury;
            r.BodyParts = history.Seal(bodyParts, Table, nameof(r.BodyParts), r.RecordKey);
            r.HowItHappened = history.Seal(how, Table, nameof(r.HowItHappened), r.RecordKey);
            r.FirstAid = history.Seal(firstAid, Table, nameof(r.FirstAid), r.RecordKey);
        }
        r.UpdatedBy = history.Actor();
        // Replace the witness list: the old rows are deleted (the relationship is required, so they are never left orphaned).
        if (!created) db.InjuryWitnesses.RemoveRange(r.Witnesses.ToList());
        foreach (var w in witnessIds) r.Witnesses.Add(new InjuryWitness { StaffMemberId = w });
        foreach (var n in names) r.Witnesses.Add(new InjuryWitness { Name = n });
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (created)
            {
                r.Number = await serials.NextAsync(Series, SchoolTime.Current.Today.Year, ct);
                db.InjuryReports.Add(r);
            }
            await db.SaveChangesAsync(ct);
            history.Add(sid, RecordType, r.Id, "Report", created ? HealthRecordChangeKind.Created : HealthRecordChangeKind.Changed, null, created ? "Recorded" : "Draft updated");
            activity.Add(ErpModule.HealthClinic, RecordType, r.Id, created ? "Recorded" : "Draft updated", $"{r.Number} · {InjuryLabels.Location(r.LocationKind)}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "The report could not be saved (someone else changed it, or the visit already has a report). Reload the page.");
        }
        await recorder.RecordAsync(RecordType, r.Id, "Injury report", SensitiveAccessAction.Edit, sid, ct: ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<InjuryPage?> GetAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var r = await db.InjuryReports.AsNoTracking().Include(x => x.Witnesses).ThenInclude(w => w.StaffMember).Include(x => x.FloorArea).Include(x => x.SupervisingStaff)
            .Include(x => x.Incident).Include(x => x.ClinicVisit).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return null;
        var consent = await HealthConsentGate.ClinicRecordsAsync(db, r.StudentId, ct);
        var shown = consent.IsValid;
        await recorder.RecordAsync(RecordType, id, shown ? "Injury report" : "Injury report (clinical part withheld)", SensitiveAccessAction.View, r.StudentId, ct: ct);
        return new InjuryPage
        {
            Report = r, Student = (await ClinicStudents.FindAsync(db, r.StudentId, ct))!, Consent = consent, ClinicalShown = shown,
            BodyParts = shown ? history.Open(r.BodyParts, Table, nameof(r.BodyParts), r.RecordKey) : null,
            HowItHappened = shown ? history.Open(r.HowItHappened, Table, nameof(r.HowItHappened), r.RecordKey) : null,
            FirstAid = shown ? history.Open(r.FirstAid, Table, nameof(r.FirstAid), r.RecordKey) : null,
            ReviewNote = shown ? history.Open(r.ReviewNote, Table, nameof(r.ReviewNote), r.RecordKey) : null,
            AreaName = r.FloorArea?.Name, SupervisingStaff = r.SupervisingStaff?.FullName,
            Witnesses = r.Witnesses.Select(w => w.StaffMember?.FullName ?? w.Name ?? HealthLabels.NotRecorded).ToList(),
            IncidentReference = r.Incident?.ReferenceId, VisitNumber = r.ClinicVisit?.Number,
            CanLink = r.IncidentId is null && r.Status != InjuryReportStatus.Closed,
            IncidentChoices = r.IncidentId is null && r.Status != InjuryReportStatus.Closed ? await IncidentChoicesAsync(r.StudentId, ct) : [],
            CanUnlink = r.IncidentId is not null && await clinic.HasAsync(ClinicPermission.InjuriesReview, ct),
            CanEdit = r.Status == InjuryReportStatus.Draft && await clinic.HasAsync(ClinicPermission.InjuriesReport, ct),
            CanReview = await clinic.HasAsync(ClinicPermission.InjuriesReview, ct), Version = SaVersion.Encode(r.RowVersion),
        };
    }

    /// <summary>
    /// The printed injury report, for signing (blueprint HC-69, §7 G.7). Only a submitted report prints (a draft can still change).
    /// Built after the permission check, in memory, never stored; the print is logged and <see cref="InjuryReport.LastPrintedAt"/>
    /// set before the document is returned. The clinical part prints only while the clinic-records consent is valid, as on screen;
    /// the incident shows as its reference only. Signature lines are blank lines on paper: THRYD records no signature.
    /// </summary>
    public async Task<ClinicPdf?> PdfAsync(int id, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var r = await db.InjuryReports.Include(x => x.Witnesses).ThenInclude(w => w.StaffMember).Include(x => x.FloorArea).Include(x => x.SupervisingStaff)
            .Include(x => x.Incident).Include(x => x.ClinicVisit).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null || r.Status == InjuryReportStatus.Draft) return null;
        var student = (await ClinicStudents.FindAsync(db, r.StudentId, ct))!;
        var shown = (await HealthConsentGate.ClinicRecordsAsync(db, r.StudentId, ct)).IsValid;
        string Day(DateTime? utc) => utc is { } u ? ClinicVisitLabels.DateTime(u) : HealthLabels.NotRecorded;
        string Val(string? v) => string.IsNullOrWhiteSpace(v) ? HealthLabels.NotRecorded : v;

        var sections = new List<PdfSection>();
        if (!options.CurrentValue.RealDataApproved) sections.Add(new PdfNotice { Text = HealthClinicOptions.DevelopmentBanner, Tone = PdfTone.Warning });
        sections.Add(new PdfFields
        {
            Title = "What happened", Columns = 2,
            Items =
            [
                new PdfField("When", Day(r.OccurredAt)),
                new PdfField("Where", InjuryLabels.Location(r.LocationKind) + (r.FloorArea is { } a ? $" · {a.Name}" : "") + (r.LocationText is { } lt ? $" · {lt}" : "")),
                new PdfField("Activity", Val(r.Activity)),
                new PdfField("Supervising staff", r.SupervisingStaff?.FullName ?? HealthLabels.NotRecorded),
                new PdfField("Witnesses", r.Witnesses.Count == 0 ? "None recorded" : string.Join(", ", r.Witnesses.Select(w => w.StaffMember?.FullName ?? w.Name ?? HealthLabels.NotRecorded)), Wide: true),
                new PdfField("Clinic visit", r.ClinicVisit?.Number ?? "Not linked"),
                new PdfField("Linked incident", r.Incident?.ReferenceId ?? "Not linked"),
            ],
        });
        if (shown)
            sections.Add(new PdfFields
            {
                Title = "Injury and care (as recorded by the clinic)", Columns = 2,
                Items =
                [
                    new PdfField("Type", InjuryLabels.Type(r.InjuryType)),
                    new PdfField("Severity (as recorded)", InjuryLabels.Severity(r.Severity)),
                    new PdfField("Body parts", Val(history.Open(r.BodyParts, Table, nameof(r.BodyParts), r.RecordKey)), Wide: true),
                    new PdfField("How it happened", Val(history.Open(r.HowItHappened, Table, nameof(r.HowItHappened), r.RecordKey)), Wide: true),
                    new PdfField("First aid given", Val(history.Open(r.FirstAid, Table, nameof(r.FirstAid), r.RecordKey)), Wide: true),
                    new PdfField("Head injury", r.HeadInjury ? "Yes" : "No"),
                    new PdfField("Referred to hospital", r.HospitalReferral ? "Yes" : "No"),
                    new PdfField("Review note", Val(history.Open(r.ReviewNote, Table, nameof(r.ReviewNote), r.RecordKey)), Wide: true),
                ],
            });
        else
            sections.Add(new PdfNotice { Title = "Injury and care", Text = "Clinical details withheld: the clinic-records consent is not valid.", Tone = PdfTone.Warning });
        sections.Add(new PdfFields
        {
            Title = "Report", Columns = 3,
            Items =
            [
                new PdfField("Status", InjuryLabels.Status(r.Status)),
                new PdfField("Submitted", Day(r.SubmittedAt)),
                new PdfField("Reviewed", r.ReviewedAt is null ? "Not yet" : $"{Day(r.ReviewedAt)} · {r.ReviewedBy}"),
            ],
        });
        const string Line = "______________________________";
        sections.Add(new PdfFields
        {
            Title = "Signatures (on paper)", Columns = 3,
            Items = [new PdfField("Nurse or doctor", Line), new PdfField("Principal", Line), new PdfField("Guardian (seen)", Line)],
        });

        var actor = history.Actor();
        var report = new PdfReport
        {
            Title = $"Injury report {r.Number}", Subtitle = $"{student.FullName} · {student.ClassName ?? HealthLabels.NotRecorded}", Portrait = true, CompactHeader = true,
            Meta = [new PdfMeta("Reference", r.Number)], Sections = sections, FileNameParts = ["Injury report", r.Number],
            FooterNote = ClinicPrintMarks.Footer(actor, r.Number), Watermark = ClinicPrintMarks.Watermark(actor, r.Number),
        };
        // The print is recorded before anything is returned: no log row, no document.
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            r.LastPrintedAt = SchoolTime.Current.UtcNow;
            await db.SaveChangesAsync(ct);
            await recorder.RecordAsync(RecordType, r.Id, shown ? "Injury report (print)" : "Injury report (print, clinical part withheld)", SensitiveAccessAction.Print, r.StudentId, ct: ct);
            activity.Add(ErpModule.HealthClinic, RecordType, r.Id, "Printed", r.Number);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return new ClinicPdf(await pdf.RenderAsync(report, ct), report.FileName);
    }

    public async Task<ServiceResult> SubmitAsync(int id, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.InjuriesReport, ct);
        var r = await db.InjuryReports.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "This report no longer exists.");
        if (r.Status != InjuryReportStatus.Draft) return ServiceResult.Fail("", "This report was already submitted.");
        if (!SaVersion.Expect(db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this report. Reload the page.");
        r.Status = InjuryReportStatus.Submitted;
        r.SubmittedAt = SchoolTime.Current.UtcNow;
        r.UpdatedBy = history.Actor();
        return await SaveStatusAsync(r, "Draft", "Submitted", ct);
    }

    public async Task<ServiceResult> ReviewAsync(int id, string? note, bool close, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.InjuriesReview, ct);
        var r = await db.InjuryReports.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "This report no longer exists.");
        if (r.Status is InjuryReportStatus.Draft or InjuryReportStatus.Closed) return ServiceResult.Fail("", "Only a submitted or reviewed report can be reviewed.");
        if (!SaVersion.Expect(db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this report. Reload the page.");
        var clean = SaText.Clean(note, InjuryReport.TextMaxLength);
        if (clean is not null)
        {
            if (!(await HealthConsentGate.ClinicRecordsAsync(db, r.StudentId, ct)).IsValid) return ServiceResult.Fail("", ClinicVisitService.NoConsent);
            r.ReviewNote = history.Seal(clean, Table, nameof(r.ReviewNote), r.RecordKey);
        }
        var before = InjuryLabels.Status(r.Status);
        r.Status = close ? InjuryReportStatus.Closed : InjuryReportStatus.Reviewed;
        r.ReviewedAt = SchoolTime.Current.UtcNow;
        r.ReviewedBy = history.Actor();
        r.ReviewedByStaffId = user.StaffId;
        r.UpdatedBy = history.Actor();
        return await SaveStatusAsync(r, before, InjuryLabels.Status(r.Status), ct);
    }

    public async Task<ServiceResult> LinkIncidentAsync(int id, string? reference, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAnyAsync(ct, Viewers);
        var r = await db.InjuryReports.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "This report no longer exists.");
        if (r.IncidentId is not null) return ServiceResult.Fail("", "An incident is already linked to this report. A reviewer can remove a wrong link first.");
        if (r.Status == InjuryReportStatus.Closed) return ServiceResult.Fail("", "This report is closed, so its incident link cannot change.");
        if (!SaVersion.Expect(db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this report. Reload the page.");
        var clean = TextNormalizer.CleanText(reference).ToUpperInvariant().Replace(' ', '-');
        if (clean.Length == 0) return ServiceResult.Fail("reference", "Choose an incident from the list, or enter its reference (for example INC-2026-0001).");
        if (!ReferencePattern.IsMatch(clean)) return ServiceResult.Fail("reference", ReferenceFormat);
        // One answer for an unknown reference, a draft and an incident that does not list the student (nothing more is revealed).
        var incident = await db.Incidents.AsNoTracking().Where(i => i.ReferenceId == clean && !i.IsDraft)
            .Where(i => db.IncidentStudents.Any(s => s.IncidentId == i.Id && s.StudentId == r.StudentId)).Select(i => new { i.Id, i.ReferenceId }).FirstOrDefaultAsync(ct);
        if (incident is null) return ServiceResult.Fail("reference", LinkRefused + LinkRefusedHelp);
        r.IncidentId = incident.Id;
        r.IncidentLinkedAt = SchoolTime.Current.UtcNow;
        r.IncidentLinkedBy = history.Actor();
        r.IncidentLinkedByStaffId = user.StaffId;
        r.UpdatedBy = history.Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(r.StudentId, RecordType, r.Id, "Incident", HealthRecordChangeKind.Changed, null, incident.ReferenceId);
            activity.Add(ErpModule.HealthClinic, RecordType, r.Id, "Incident linked", $"{r.Number} ↔ {incident.ReferenceId}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Someone else changed this report. Reload the page."); }
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> UnlinkIncidentAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.InjuriesReview, ct);
        var r = await db.InjuryReports.Include(x => x.Incident).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ServiceResult.Fail("", "This report no longer exists.");
        if (r.IncidentId is null) return ServiceResult.Fail("", "No incident is linked to this report.");
        if (r.Status == InjuryReportStatus.Closed) return ServiceResult.Fail("", "This report is closed, so its incident link cannot change.");
        if (!SaVersion.Expect(db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this report. Reload the page.");
        var clean = SaText.Clean(reason, 300);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason the link is wrong.");
        var before = r.Incident?.ReferenceId;
        r.IncidentId = null;
        r.Incident = null;
        r.IncidentLinkedAt = null;
        r.IncidentLinkedBy = null;
        r.IncidentLinkedByStaffId = null;
        r.UpdatedBy = history.Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(r.StudentId, RecordType, r.Id, "Incident", HealthRecordChangeKind.Changed, before, "Link removed: " + clean);
            activity.Add(ErpModule.HealthClinic, RecordType, r.Id, "Incident link removed", $"{r.Number} ↮ {before}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Someone else changed this report. Reload the page."); }
        return ServiceResult.Ok(r.Id);
    }

    /// <summary>The submitted incidents that list the student (any role), newest first: reference and date only.</summary>
    private async Task<IReadOnlyList<IncidentChoice>> IncidentChoicesAsync(int studentId, CancellationToken ct)
    {
        if (!await clinic.HasAnyAsync(ct, Viewers)) return [];
        var rows = await db.Incidents.AsNoTracking().Where(i => !i.IsDraft && db.IncidentStudents.Any(s => s.IncidentId == i.Id && s.StudentId == studentId))
            .OrderByDescending(i => i.IncidentDate).ThenByDescending(i => i.Id).Take(25).Select(i => new { i.ReferenceId, i.IncidentDate }).ToListAsync(ct);
        return rows.Select(i => new IncidentChoice(i.ReferenceId, i.IncidentDate)).ToList();
    }

    private async Task<ServiceResult> SaveStatusAsync(InjuryReport r, string before, string after, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            history.Add(r.StudentId, RecordType, r.Id, "Status", HealthRecordChangeKind.Changed, before, after);
            activity.Add(ErpModule.HealthClinic, RecordType, r.Id, after, r.Number);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Someone else changed this report. Reload the page."); }
        await recorder.RecordAsync(RecordType, r.Id, "Injury report", SensitiveAccessAction.Edit, r.StudentId, ct: ct);
        return ServiceResult.Ok(r.Id);
    }
}

/// <summary>
/// The read-only line on an incident page (D7): the numbers of clinic injury reports linked to it, nothing else. Empty while
/// the clinic is off or the request is not a verified sign-in. Not logged: it reveals no clinical detail (S1).
/// </summary>
public interface IInjuryIncidentLinks
{
    Task<IReadOnlyList<string>> ForIncidentAsync(int incidentId, CancellationToken ct = default);
}

public sealed class InjuryIncidentLinks(SchoolDbContext db, IClinicAccess clinic) : IInjuryIncidentLinks
{
    public async Task<IReadOnlyList<string>> ForIncidentAsync(int incidentId, CancellationToken ct = default)
    {
        if (!clinic.Enabled || !clinic.Verified) return [];
        return await db.InjuryReports.AsNoTracking().Where(r => r.IncidentId == incidentId).OrderBy(r => r.Number).Select(r => r.Number).ToListAsync(ct);
    }
}
