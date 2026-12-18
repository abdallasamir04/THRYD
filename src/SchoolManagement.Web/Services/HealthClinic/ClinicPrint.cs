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

// ============================================================================ pages

public sealed record DailyLogRow(int Id, string Number, string StudentName, string? ClassName, DateTime ArrivedAt, DateTime? LeftAt, ClinicVisitStatus Status,
    ClinicDisposition? Disposition, string? ComplaintCategory, bool OperationalOnly);

public sealed class DailyLogPage
{
    public required DateOnly Date { get; init; }
    public required IReadOnlyList<DailyLogRow> Visits { get; init; }
    public required int SentHome { get; init; }
    public required int StillOpen { get; init; }

    /// <summary>Counts by outcome; null when the reader holds no medication permission.</summary>
    public IReadOnlyList<(MedicationOutcome Outcome, int Count)>? Doses { get; init; }

    /// <summary>Injury reports of the day; null when the reader holds no injury permission.</summary>
    public int? Injuries { get; init; }
}

public sealed class ClinicReportQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public sealed record CountRow(string Label, int Count);

public sealed class ClinicReportsPage
{
    public required DateOnly From { get; init; }
    public required DateOnly To { get; init; }
    public required int Visits { get; init; }
    public required IReadOnlyList<(string Class, int Visits, int SentHome)> ByClass { get; init; }
    public required IReadOnlyList<CountRow> ByComplaint { get; init; }
    public required int WithoutCategory { get; init; }
    public required IReadOnlyList<CountRow> ByDisposition { get; init; }
    public required IReadOnlyList<CountRow> SentHome { get; init; }
    public required IReadOnlyList<CountRow> Doses { get; init; }
    public required IReadOnlyList<CountRow> ErrorsByType { get; init; }
    public required IReadOnlyList<CountRow> ErrorsByStatus { get; init; }
    public required IReadOnlyList<CountRow> InjuriesByLocation { get; init; }
    public required IReadOnlyList<CountRow> InjuriesByStatus { get; init; }
    public required IReadOnlyList<CountRow> Certificates { get; init; }
    public required IReadOnlyList<CountRow> Excuses { get; init; }
    public required bool CanExport { get; init; }
}

public sealed record ClinicPdf(byte[] Content, string FileName);

/// <summary>
/// The marks every clinic PDF carries (blueprint §6.7): a diagonal watermark "CONFIDENTIAL · {account} · {time} · {ref}" over
/// each page and the footer "Printed by {account} on {time}. Ref {ref}. Health record: …". Times are school time.
/// </summary>
public static class ClinicPrintMarks
{
    public const string Confidential = "CONFIDENTIAL";

    private static string Now() => TimeText.DateAndTime(SchoolTime.Now);

    public static string Watermark(string? actor, string reference) => $"{Confidential} · {actor ?? "unknown account"} · {Now()} · {reference}";

    public static string Footer(string? actor, string reference) =>
        $"Printed by {actor ?? "unknown account"} on {Now()}. Ref {reference}. Health record: handle under the school's health-records policy.";
}

public interface IClinicPrintService
{
    Task<ClinicPdf?> EmergencyCardAsync(int studentId, CancellationToken ct = default);
    Task<DailyLogPage> DailyLogAsync(DateOnly? date, CancellationToken ct = default);
    Task<ClinicPdf> DailyLogPdfAsync(DateOnly? date, CancellationToken ct = default);
    Task<ClinicReportsPage> ReportsAsync(ClinicReportQuery query, CancellationToken ct = default);
    Task<ClinicPdf> ReportsPdfAsync(ClinicReportQuery query, CancellationToken ct = default);
}

/// <summary>
/// Health &amp; Clinic printouts and reports (blueprint §4.9, §7 H; Phase 1e). Every document is built only after the server has
/// checked the permission, is logged (Print or Export) before it is returned, is generated in memory and streamed once (never
/// stored, never at a public URL, no path or key in it) and carries a confidential line naming the reader, the time and a
/// reference. While real data is not approved, every document says so. The emergency card shows health information only with
/// the guardian's health-data consent that covers emergency-card use; otherwise it says that it is withheld. Reports are counts;
/// a complaint category is counted only for visits recorded with, and still covered by, the clinic-records consent.
/// </summary>
public sealed class ClinicPrintService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicHistory history, IPdfExportService pdf, IOptionsMonitor<HealthClinicOptions> options, IClinicSettingsService settings,
    IStudentPhotoStore? photos = null) : IClinicPrintService
{
    /// <summary>Photos larger than this are left off the card (the upload rules keep profile photos well below it).</summary>
    public const long MaxPhotoBytes = 5 * 1024 * 1024;

    public const string Withheld = "Health information withheld: no consent for emergency-card use.";
    public const string Confidential = ClinicPrintMarks.Confidential;
    public const int MaxReportDays = 366;
    private const string ConditionsTable = "HealthConditions";

    private string FooterFor(string reference) => ClinicPrintMarks.Footer(history.Actor(), reference);
    private string WatermarkFor(string reference) => ClinicPrintMarks.Watermark(history.Actor(), reference);

    private PdfNotice? DevelopmentNotice() => options.CurrentValue.RealDataApproved ? null
        : new PdfNotice { Text = HealthClinicOptions.DevelopmentBanner, Tone = PdfTone.Warning };

    private static string Reference(string prefix) => $"{prefix}-{SchoolTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}";

    // ------------------------------------------------------------------ emergency card

    public async Task<ClinicPdf?> EmergencyCardAsync(int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.EmergencyCardsPrint, ct);
        if (await ClinicStudents.FindAsync(db, studentId, ct) is not { } student) return null;
        var reference = Reference($"EC-{studentId}");
        var consent = await HealthConsentGate.CheckAsync(db, studentId, ConsentScopes.ScopedPurpose, ConsentScopes.EmergencyCard, ct);
        var sections = new List<PdfSection>();
        if (DevelopmentNotice() is { } dev) sections.Add(dev);
        // The student's profile photo, for identification in an emergency (Phase 1f). Not health information: printed with or
        // without consent, like the contacts. Read from the photo store into memory; the card itself is never stored.
        if (photos?.Find(studentId) is { } photo && File.Exists(photo.Path) && new FileInfo(photo.Path).Length is > 0 and <= MaxPhotoBytes)
            sections.Add(new PdfImage { Title = "Photo", Content = await File.ReadAllBytesAsync(photo.Path, ct), Width = 84 });

        var guardians = await StudentRecordService.GuardianLinksAsync(db, studentId, ct);
        sections.Add(new PdfTable
        {
            Title = "Contacts", EmptyText = "No guardian recorded.",
            Columns = [new("Name", 2.2f), new("Relationship", 1.4f), new("Phone", 1.4f), new("Emergency contact", 1.1f), new("May collect", 1.1f)],
            Rows = guardians.OrderByDescending(g => g.IsEmergencyContact).Select(g => (IReadOnlyList<PdfCell>)
            [
                g.FullName, SaLabels.Relationship(g.Relationship, g.RelationshipOther), g.Phone ?? HealthLabels.NotRecorded, g.IsEmergencyContact ? "Yes" : "No",
                g.PickupRestricted ? PdfCell.Status("Restricted", PdfTone.Error) : g.CanPickUp ? "Yes" : "No",
            ]).ToList(),
        });
        // Emergency medical procedures consent (purpose 4): recorded by Student Affairs and read here as the 1b profile reads it
        // (status, guardian, date only). It is consent metadata, not health information, so it is printed with or without purpose 6.
        var emergency = await db.GuardianConsents.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.Purpose == ConsentPurpose.EmergencyMedical && c.SupersededAt == null)
            .Select(c => new { c.Status, c.Guardian.FullName, c.AnsweredOn }).FirstOrDefaultAsync(ct);
        sections.Add(new PdfFields
        {
            Title = "Emergency medical procedures consent (recorded by Student Affairs)", Columns = 3,
            Items =
            [
                new PdfField("Status", ConsentLabels.State(emergency is null ? ConsentState.Missing : ConsentLabels.StateOf(emergency.Status))),
                new PdfField("Guardian", emergency?.FullName ?? HealthLabels.NotRecorded),
                new PdfField("Answered", emergency?.AnsweredOn?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? HealthLabels.NotRecorded),
            ],
        });
        var numbers = ClinicText.Lines((await settings.GetAsync(ct)).EmergencyNumbers);
        sections.Add(new PdfFields { Title = "Emergency numbers", Columns = 1, Items = [new PdfField("Numbers", numbers ?? HealthLabels.NotRecorded, Wide: true)] });

        if (!consent.IsValid)
        {
            sections.Add(new PdfNotice { Title = "Health information", Text = $"{Withheld} ({HealthConsentGate.Describe(consent.State, ConsentScopes.EmergencyCard)})", Tone = PdfTone.Warning });
        }
        else
        {
            var profile = await db.StudentHealthProfiles.AsNoTracking().Where(p => p.StudentId == studentId)
                .Select(p => new { p.BloodGroup, p.Rh }).FirstOrDefaultAsync(ct);
            sections.Add(new PdfFields
            {
                Title = "Blood group", Columns = 1,
                Items = [new PdfField("Blood group (as recorded by the clinic)", HealthLabels.Blood(profile?.BloodGroup, profile?.Rh))],
            });
            var conditions = await db.HealthConditions.AsNoTracking().Where(c => c.StudentId == studentId && c.Active)
                .OrderByDescending(c => c.Severity).ThenBy(c => c.Category).ToListAsync(ct);
            sections.Add(new PdfTable
            {
                Title = "Health information (as recorded by the clinic)", EmptyText = "No active condition is recorded.",
                Columns = [new("Condition", 2f), new("Kind", 1.1f), new("Severity", 0.9f), new("Reaction", 2f), new("What to do", 2.4f)],
                Rows = conditions.Select(c => (IReadOnlyList<PdfCell>)
                [
                    new PdfCell(c.Name, c.RequiresEpinephrine ? $"Adrenaline auto-injector: {c.EpinephrineLocation ?? HealthLabels.NotRecorded}" : null, Strong: true),
                    HealthLabels.Category(c.Category), HealthLabels.Severity(c.Severity),
                    history.Open(c.Reaction, ConditionsTable, nameof(c.Reaction), c.RecordKey) ?? HealthLabels.NotRecorded,
                    c.StaffAction ?? HealthLabels.NotRecorded,
                ]).ToList(),
            });
            var today = SchoolTime.Current.Today;
            var orders = await db.MedicationAuthorizations.AsNoTracking()
                .Where(o => o.StudentId == studentId && o.Status == MedicationAuthorizationStatus.Active && o.StartDate <= today && o.EndDate >= today)
                .OrderBy(o => o.DrugName).ToListAsync(ct);
            sections.Add(new PdfTable
            {
                Title = "Authorized medicines", EmptyText = "No active medication order.",
                Columns = [new("Medicine", 3f), new("When", 2f), new("Kept in", 1.6f)],
                Rows = orders.Select(o => (IReadOnlyList<PdfCell>)
                [
                    MedicationLabels.Order(o.DrugName, o.Strength, o.Dose, o.Route),
                    o.IsPrn ? "As needed" : string.Join(", ", ClinicMedicationService.ParseSchedule(o.ScheduleTimes).Select(TimeText.Of)),
                    MedicationLabels.Storage(o.Storage) + (o.SelfCarry ? " · carried by the student" : ""),
                ]).ToList(),
            });
        }
        var report = new PdfReport
        {
            Title = "Emergency card", Subtitle = $"{student.FullName} · {student.ClassName ?? HealthLabels.NotRecorded}", Portrait = true, CompactHeader = true,
            Meta = [new PdfMeta("Reference", reference)], Sections = sections, FooterNote = FooterFor(reference), Watermark = WatermarkFor(reference), FileNameParts = ["Emergency card", reference],
        };
        // Logged before anything is returned: no log row, no document.
        await recorder.RecordAsync("EmergencyCard", studentId, consent.IsValid ? "Emergency card" : "Emergency card (health information withheld)", SensitiveAccessAction.Print, studentId, ct: ct);
        activity.Add(ErpModule.HealthClinic, "EmergencyCard", studentId, "Printed", reference);
        await db.SaveChangesAsync(ct);
        return new ClinicPdf(await pdf.RenderAsync(report, ct), report.FileName);
    }

    // ------------------------------------------------------------------ daily clinic log

    private async Task<HashSet<int>> ConsentedAsync(IEnumerable<int> studentIds, CancellationToken ct)
    {
        var ids = studentIds.Distinct().ToList();
        return (await HealthConsentGate.Covering(db.GuardianConsents, ConsentScopes.ClinicRecords, SchoolTime.Current.Today)
            .Where(c => ids.Contains(c.StudentId)).Select(c => c.StudentId).ToListAsync(ct)).ToHashSet();
    }

    private async Task<DailyLogPage> BuildDailyLogAsync(DateOnly date, CancellationToken ct)
    {
        var start = SchoolTime.Current.StartOfDayUtc(date);
        var end = SchoolTime.Current.StartOfDayUtc(date.AddDays(1));
        var visits = await db.ClinicVisits.AsNoTracking().Where(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.Status != ClinicVisitStatus.Voided)
            .OrderBy(v => v.ArrivedAt)
            .Select(v => new
            {
                v.Id, v.Number, v.StudentId, Name = v.Student.FullName, Class = v.Student.SchoolClass != null ? v.Student.SchoolClass.Name : null, v.ArrivedAt, v.LeftAt,
                v.Status, v.Disposition, v.ComplaintCategory, v.RecordedWithoutConsent,
            }).ToListAsync(ct);
        var consented = await ConsentedAsync(visits.Select(v => v.StudentId), ct);
        IReadOnlyList<(MedicationOutcome, int)>? doses = null;
        if (await clinic.HasAnyAsync(ct, ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsAuthorize))
            doses = (await db.MedicationAdministrations.AsNoTracking()
                    .Where(a => a.GivenAt >= start && a.GivenAt < end && !db.MedicationAdministrations.Any(c => c.CorrectsId == a.Id))
                    .GroupBy(a => a.Outcome).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
                .OrderBy(x => x.Key).Select(x => (x.Key, x.Count)).ToList();
        int? injuries = await clinic.HasAnyAsync(ct, ClinicPermission.InjuriesReport, ClinicPermission.InjuriesReview)
            ? await db.InjuryReports.CountAsync(r => r.OccurredAt >= start && r.OccurredAt < end, ct) : null;
        return new DailyLogPage
        {
            Date = date,
            Visits = visits.Select(v => new DailyLogRow(v.Id, v.Number, v.Name, v.Class, v.ArrivedAt, v.LeftAt, v.Status, v.Disposition,
                !v.RecordedWithoutConsent && consented.Contains(v.StudentId) ? v.ComplaintCategory : null, v.RecordedWithoutConsent)).ToList(),
            SentHome = visits.Count(v => v.Disposition == ClinicDisposition.SentHome || v.Status == ClinicVisitStatus.AwaitingPickup),
            StillOpen = visits.Count(v => v.Status is ClinicVisitStatus.EnRoute or ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation or ClinicVisitStatus.AwaitingPickup),
            Doses = doses, Injuries = injuries,
        };
    }

    public async Task<DailyLogPage> DailyLogAsync(DateOnly? date, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsView, ct);
        var page = await BuildDailyLogAsync(date ?? SchoolTime.Current.Today, ct);
        await recorder.RecordAsync("DailyClinicLog", 0, $"Daily clinic log {page.Date:yyyy-MM-dd}", SensitiveAccessAction.View, null, ct: ct);
        return page;
    }

    public async Task<ClinicPdf> DailyLogPdfAsync(DateOnly? date, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.VisitsView, ct);
        var page = await BuildDailyLogAsync(date ?? SchoolTime.Current.Today, ct);
        var reference = Reference("DCL");
        var sections = new List<PdfSection>();
        if (DevelopmentNotice() is { } dev) sections.Add(dev);
        var stats = new List<PdfStat> { new("Visits", page.Visits.Count.ToString(CultureInfo.InvariantCulture)), new("Sent home", page.SentHome.ToString(CultureInfo.InvariantCulture)),
            new("Still open", page.StillOpen.ToString(CultureInfo.InvariantCulture)) };
        if (page.Injuries is { } inj) stats.Add(new("Injury reports", inj.ToString(CultureInfo.InvariantCulture)));
        sections.Add(new PdfSummary { Items = stats });
        sections.Add(new PdfTable
        {
            Title = "Visits", EmptyText = "No visits on this day.", RowNumbers = true,
            Columns = [new("Visit", 1.1f), new("Student", 2.2f), new("Class", 1f), new("Arrived", 0.8f), new("Left", 0.8f), new("Status", 1.2f), new("Outcome", 1.3f), new("Complaint", 1.4f)],
            Rows = page.Visits.Select(v => (IReadOnlyList<PdfCell>)
            [
                v.Number, v.StudentName, v.ClassName ?? HealthLabels.NotRecorded, ClinicVisitLabels.Time(v.ArrivedAt), v.LeftAt is { } l ? ClinicVisitLabels.Time(l) : "—",
                ClinicVisitLabels.Status(v.Status), v.Disposition is { } d ? ClinicVisitLabels.Disposition(d) : "—",
                v.OperationalOnly ? "Operational record only" : v.ComplaintCategory ?? "—",
            ]).ToList(),
        });
        if (page.Doses is { } doses)
            sections.Add(new PdfTable
            {
                Title = "Medication administration (counts)", EmptyText = "No dose recorded.", Columns = [new("Outcome", 3f), new("Records", 1f, PdfAlign.End)],
                Rows = doses.Select(x => (IReadOnlyList<PdfCell>)[MedicationLabels.Outcome(x.Outcome), PdfCell.Num(x.Count)]).ToList(),
            });
        var report = new PdfReport
        {
            Title = "Daily clinic log", Subtitle = page.Date.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture), Meta = [new PdfMeta("Reference", reference)],
            Sections = sections, FooterNote = FooterFor(reference), Watermark = WatermarkFor(reference), FileNameParts = ["Daily clinic log", page.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)],
        };
        await recorder.RecordAsync("DailyClinicLog", 0, $"Daily clinic log {page.Date:yyyy-MM-dd} ({reference})", SensitiveAccessAction.Print, null, ct: ct);
        return new ClinicPdf(await pdf.RenderAsync(report, ct), report.FileName);
    }

    // ------------------------------------------------------------------ operational reports

    private static (DateOnly From, DateOnly To) Range(ClinicReportQuery q)
    {
        var to = q.To ?? SchoolTime.Current.Today;
        var from = q.From ?? to.AddDays(-29);
        if (from > to) (from, to) = (to, from);
        if (to.DayNumber - from.DayNumber >= MaxReportDays) from = to.AddDays(-(MaxReportDays - 1));
        return (from, to);
    }

    private static List<CountRow> Rows<T>(IEnumerable<(T Key, int Count)> groups, Func<T, string> label) =>
        groups.OrderByDescending(g => g.Count).Select(g => new CountRow(label(g.Key), g.Count)).ToList();

    private async Task<ClinicReportsPage> BuildReportsAsync(ClinicReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var start = SchoolTime.Current.StartOfDayUtc(from);
        var end = SchoolTime.Current.StartOfDayUtc(to.AddDays(1));
        var visits = await db.ClinicVisits.AsNoTracking().Where(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.Status != ClinicVisitStatus.Voided)
            .Select(v => new
            {
                v.StudentId, Class = v.Student.SchoolClass != null ? v.Student.SchoolClass.Name : null, v.Disposition, v.Status, v.ComplaintCategory, v.RecordedWithoutConsent,
                v.DismissalRequestId, Released = v.DismissalRequest != null && v.DismissalRequest.Status == DismissalStatus.Released,
                PickupIssue = v.PickupIssue != null,
            }).ToListAsync(ct);
        var consented = await ConsentedAsync(visits.Select(v => v.StudentId), ct);
        var counted = visits.Where(v => !v.RecordedWithoutConsent && v.ComplaintCategory != null && consented.Contains(v.StudentId)).ToList();

        var doses = await db.MedicationAdministrations.AsNoTracking()
            .Where(a => a.GivenAt >= start && a.GivenAt < end && !db.MedicationAdministrations.Any(c => c.CorrectsId == a.Id))
            .GroupBy(a => a.Outcome).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var errors = await db.MedicationErrorReports.AsNoTracking().Where(e => e.OccurredAt >= start && e.OccurredAt < end)
            .Select(e => new { e.ErrorType, e.Status }).ToListAsync(ct);
        var injuries = await db.InjuryReports.AsNoTracking().Where(r => r.OccurredAt >= start && r.OccurredAt < end)
            .Select(r => new { r.LocationKind, r.Status }).ToListAsync(ct);
        var certificates = await db.SickLeaveCertificates.AsNoTracking().Where(c => c.ReceivedAt >= start && c.ReceivedAt < end)
            .Select(c => new { c.Status, c.LateSubmission }).ToListAsync(ct);
        var excuses = await db.AttendanceExcuses.AsNoTracking().Where(e => e.FromDate <= to && e.ToDate >= from)
            .GroupBy(e => e.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);

        var sent = visits.Where(v => v.DismissalRequestId != null || v.Disposition == ClinicDisposition.SentHome).ToList();
        var certRows = Rows(certificates.GroupBy(c => c.Status).Select(g => (g.Key, g.Count())), SickLeaveStatusLabels.Status);
        if (certificates.Count(c => c.LateSubmission) is > 0 and var late) certRows.Add(new CountRow("Handed in after the deadline", late));
        return new ClinicReportsPage
        {
            From = from, To = to, Visits = visits.Count,
            ByClass = visits.GroupBy(v => v.Class ?? HealthLabels.NotRecorded).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .Select(g => (g.Key, g.Count(), g.Count(v => v.Disposition == ClinicDisposition.SentHome))).ToList(),
            ByComplaint = Rows(counted.GroupBy(v => v.ComplaintCategory!).Select(g => (g.Key, g.Count())), k => k),
            WithoutCategory = visits.Count - counted.Count,
            ByDisposition = Rows(visits.Where(v => v.Disposition != null).GroupBy(v => v.Disposition!.Value).Select(g => (g.Key, g.Count())), d => ClinicVisitLabels.Disposition(d)),
            SentHome =
            [
                new("Sent home (collected by a guardian)", sent.Count(v => v.Released || (v.Disposition == ClinicDisposition.SentHome && v.Status == ClinicVisitStatus.Closed))),
                new("Waiting for collection now", sent.Count(v => v.Status == ClinicVisitStatus.AwaitingPickup)),
                new("Request rejected or cancelled (back in the clinic)", sent.Count(v => v.PickupIssue)),
            ],
            Doses = Rows(doses.Select(d => (d.Key, d.Count)), MedicationLabels.Outcome),
            ErrorsByType = Rows(errors.GroupBy(e => e.ErrorType).Select(g => (g.Key, g.Count())), MedicationLabels.ErrorType),
            ErrorsByStatus = Rows(errors.GroupBy(e => e.Status).Select(g => (g.Key, g.Count())), MedicationLabels.ErrorStatus),
            InjuriesByLocation = Rows(injuries.GroupBy(i => i.LocationKind).Select(g => (g.Key, g.Count())), InjuryLabels.Location),
            InjuriesByStatus = Rows(injuries.GroupBy(i => i.Status).Select(g => (g.Key, g.Count())), InjuryLabels.Status),
            Certificates = certRows,
            Excuses = Rows(excuses.Select(e => (e.Key, e.Count)), AttendanceExcuseLabels.Status),
            CanExport = await clinic.HasAsync(ClinicPermission.ReportsExport, ct),
        };
    }

    public async Task<ClinicReportsPage> ReportsAsync(ClinicReportQuery query, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ReportsView, ct);
        var page = await BuildReportsAsync(query, ct);
        await recorder.RecordAsync("ClinicReports", 0, $"Clinic reports {page.From:yyyy-MM-dd}–{page.To:yyyy-MM-dd}", SensitiveAccessAction.View, null, ct: ct);
        return page;
    }

    public async Task<ClinicPdf> ReportsPdfAsync(ClinicReportQuery query, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ReportsView, ct);
        await clinic.EnsureAsync(ClinicPermission.ReportsExport, ct);
        var p = await BuildReportsAsync(query, ct);
        var reference = Reference("CR");
        static PdfTable Table(string title, IReadOnlyList<CountRow> rows, string? subtitle = null) => new()
        {
            Title = title, Subtitle = subtitle, EmptyText = "None in this period.", Compact = true, Columns = [new("", 3f), new("Count", 1f, PdfAlign.End)],
            Rows = rows.Select(r => (IReadOnlyList<PdfCell>)[r.Label, PdfCell.Num(r.Count)]).ToList(),
        };
        var sections = new List<PdfSection>();
        if (DevelopmentNotice() is { } dev) sections.Add(dev);
        sections.Add(new PdfSummary { Items = [new("Visits", p.Visits.ToString(CultureInfo.InvariantCulture))] });
        sections.Add(new PdfTable
        {
            Title = "Visits by class", EmptyText = "No visits in this period.", Compact = true,
            Columns = [new("Class", 3f), new("Visits", 1f, PdfAlign.End), new("Sent home", 1f, PdfAlign.End)],
            Rows = p.ByClass.Select(c => (IReadOnlyList<PdfCell>)[c.Class, PdfCell.Num(c.Visits), PdfCell.Num(c.SentHome)]).ToList(),
        });
        sections.Add(Table("Visits by complaint category", p.ByComplaint,
            $"Only visits recorded with, and still covered by, the clinic-records consent. {p.WithoutCategory} visit(s) are not counted by category."));
        sections.Add(Table("Visit outcomes", p.ByDisposition));
        sections.Add(Table("Sent home", p.SentHome));
        sections.Add(Table("Medication administration", p.Doses, "Corrected records are counted once, as corrected."));
        sections.Add(Table("Medication errors by kind", p.ErrorsByType));
        sections.Add(Table("Medication errors by review state", p.ErrorsByStatus));
        sections.Add(Table("Injuries by place", p.InjuriesByLocation));
        sections.Add(Table("Injury reports by state", p.InjuriesByStatus));
        sections.Add(Table("Sick-leave certificates", p.Certificates));
        sections.Add(Table("Attendance excuses", p.Excuses, "Attendance decides; approval changes no attendance record."));
        var report = new PdfReport
        {
            Title = "Clinic report", Subtitle = $"{p.From:d MMM yyyy} – {p.To:d MMM yyyy}", Portrait = true, Meta = [new PdfMeta("Reference", reference)],
            Sections = sections, FooterNote = FooterFor(reference), Watermark = WatermarkFor(reference),
            FileNameParts = ["Clinic report", p.From.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), p.To.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)],
        };
        await recorder.RecordAsync("ClinicReports", 0, $"Clinic report {p.From:yyyy-MM-dd}–{p.To:yyyy-MM-dd} ({reference})", SensitiveAccessAction.Export, null, ct: ct);
        return new ClinicPdf(await pdf.RenderAsync(report, ct), report.FileName);
    }
}
