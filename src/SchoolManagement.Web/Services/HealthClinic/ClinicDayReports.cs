using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ student clinic history

public sealed record HistoryVisit(int Id, string Number, DateTime ArrivedAt, DateTime? LeftAt, ClinicVisitStatus Status, ClinicVisitStage Stage, ClinicUrgency Urgency,
    ClinicDisposition? Disposition, string? Reasons, string? Diagnosis, string? Plan, int Doses, int Vitals, bool Observation, string? Referral, bool HeadInjury,
    bool EmergencyBasis, int Photos);

public sealed record HistoryDose(DateTime At, string Medicine, MedicationOutcome Outcome, string? DoseGiven, string? By, string? VisitNumber);

public sealed class StudentHistoryPage
{
    public required ClinicStudent Student { get; init; }
    public required bool ClinicalAllowed { get; init; }
    public required string ConsentText { get; init; }
    public required IReadOnlyList<HistoryVisit> Visits { get; init; }
    public required IReadOnlyList<HistoryDose> Doses { get; init; }
    public required IReadOnlyList<(DateTime At, AdverseReactionSeverity Severity)> Reactions { get; init; }
    public required IReadOnlyList<(string Number, DateTime At, InjuryReportStatus Status)> Injuries { get; init; }
    public required IReadOnlyList<FollowUpRow> FollowUps { get; init; }
    public required int Notifications { get; init; }
}

public interface IClinicHistoryService
{
    Task<StudentHistoryPage?> StudentAsync(int studentId, CancellationToken ct = default);
}

public sealed class ClinicHistoryService(ClinicDayKit kit) : IClinicHistoryService
{
    public async Task<StudentHistoryPage?> StudentAsync(int studentId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.HistoryView, ct);
        var db = kit.Db;
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var consent = await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct);
        var clinical = consent.IsValid;
        var visits = await db.ClinicVisits.AsNoTracking().Where(v => v.StudentId == studentId && v.Status != ClinicVisitStatus.Voided).OrderByDescending(v => v.ArrivedAt)
            .Select(v => new
            {
                v.Id, v.Number, v.ArrivedAt, v.LeftAt, v.Status, v.Stage, v.Urgency, v.Disposition, v.Reasons, v.HeadInjury, v.EmergencyBasisAt,
                Doses = db.MedicationAdministrations.Count(a => a.ClinicVisitId == v.Id && a.CorrectsId == null),
                Vitals = db.ClinicVitalSigns.Count(s => s.VisitId == v.Id && s.StruckAt == null),
                Observation = db.ClinicObservationSessions.Any(s => s.VisitId == v.Id),
                Referral = db.ClinicHospitalReferrals.Where(r => r.VisitId == v.Id && r.Status != HospitalReferralStatus.Cancelled).Select(r => r.Destination).FirstOrDefault(),
                Photos = db.ClinicAttachments.Count(a => a.VisitId == v.Id && a.RemovedAt == null),
            }).Take(200).ToListAsync(ct);
        var ids = visits.Select(v => v.Id).ToList();
        var consultations = await db.DoctorConsultations.AsNoTracking().Where(c => ids.Contains(c.VisitId)).ToListAsync(ct);
        var rows = visits.Select(v =>
        {
            var c = consultations.FirstOrDefault(x => x.VisitId == v.Id);
            // Clinical detail of a visit shows with the clinic-records consent, or for a visit recorded under the emergency basis.
            var open = clinical || v.EmergencyBasisAt is not null;
            return new HistoryVisit(v.Id, v.Number, v.ArrivedAt, v.LeftAt, v.Status, v.Stage, v.Urgency, v.Disposition, open ? ClinicReasons.Text(v.Reasons) : null,
                open && c is not null ? kit.Open(c.Diagnosis ?? c.PreliminaryAssessment, "DoctorConsultations", c.Diagnosis is not null ? nameof(c.Diagnosis) : nameof(c.PreliminaryAssessment), c.RecordKey) : null,
                open && c is not null ? kit.Open(c.Plan, "DoctorConsultations", nameof(c.Plan), c.RecordKey) : null,
                v.Doses, v.Vitals, v.Observation, v.Referral, v.HeadInjury, v.EmergencyBasisAt is not null, v.Photos);
        }).ToList();
        var doses = clinical
            ? await db.MedicationAdministrations.AsNoTracking().Where(a => a.StudentId == studentId && a.CorrectsId == null).OrderByDescending(a => a.GivenAt).Take(100)
                .Select(a => new HistoryDose(a.GivenAt,
                    a.ClinicOrder != null ? a.ClinicOrder.Medicine.Name : a.Authorization != null ? a.Authorization.DrugName : a.StandingOrder != null ? a.StandingOrder.DrugName : "Not recorded",
                    a.Outcome, a.DoseGiven, a.By, a.ClinicVisit != null ? a.ClinicVisit.Number : null)).ToListAsync(ct)
            : [];
        var reactions = clinical
            ? (await db.ClinicAdverseReactions.AsNoTracking().Where(r => r.StudentId == studentId).OrderByDescending(r => r.ObservedAt).Select(r => new { r.ObservedAt, r.Severity }).ToListAsync(ct))
                .Select(r => (r.ObservedAt, r.Severity)).ToList()
            : [];
        var injuries = (await db.InjuryReports.AsNoTracking().Where(r => r.StudentId == studentId).OrderByDescending(r => r.OccurredAt).Select(r => new { r.Number, r.OccurredAt, r.Status }).ToListAsync(ct))
            .Select(r => (r.Number, r.OccurredAt, r.Status)).ToList();
        var followUps = new List<FollowUpRow>();
        foreach (var f in await db.ClinicFollowUps.AsNoTracking().Where(f => f.StudentId == studentId).OrderByDescending(f => f.DueOn).Take(50)
                     .Select(f => new { f, Number = f.Visit != null ? f.Visit.Number : null }).ToListAsync(ct))
            followUps.Add(new FollowUpRow(f.f.Id, studentId, student.FullName, f.f.VisitId, f.Number, f.f.DueOn,
                clinical ? kit.Open(f.f.What, "ClinicFollowUps", nameof(f.f.What), f.f.RecordKey) : null, f.f.Source, f.f.Status, f.f.DoneAt, f.f.DoneBy,
                clinical ? kit.Open(f.f.Outcome, "ClinicFollowUps", nameof(f.f.Outcome), f.f.RecordKey) : null, SaVersion.Encode(f.f.RowVersion)));
        await kit.Recorder.RecordAsync("ClinicHistory", studentId, clinical ? "Student clinic history" : "Student clinic history (clinical detail withheld: no consent)",
            SensitiveAccessAction.View, studentId, ct: ct);
        return new StudentHistoryPage
        {
            Student = student, ClinicalAllowed = clinical, ConsentText = HealthConsentGate.Describe(consent.State, ConsentScopes.ClinicRecords), Visits = rows, Doses = doses,
            Reactions = reactions, Injuries = injuries, FollowUps = followUps,
            Notifications = await db.GuardianNotifications.CountAsync(n => n.StudentId == studentId, ct),
        };
    }
}

// ============================================================================ clinic register and operational report

public sealed class RegisterQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public ClinicUrgency? Urgency { get; set; }
    public ClinicDisposition? Disposition { get; set; }
    public int? ClassId { get; set; }
    public string? Reason { get; set; }
}

public sealed record RegisterRow(int Id, string Number, DateTime ArrivedAt, DateTime? LeftAt, string Student, string? Class, ClinicUrgency Urgency, ClinicVisitStatus Status,
    ClinicDisposition? Disposition, string? Reasons, int? WaitMinutes, int? StayMinutes, string? Nurse, string? Doctor);

public sealed class RegisterReport
{
    public required DateOnly From { get; init; }
    public required DateOnly To { get; init; }
    public required RegisterQuery Query { get; init; }
    public required IReadOnlyList<RegisterRow> Rows { get; init; }
    public double? AverageWaitMinutes { get; init; }
    public double? AverageStayMinutes { get; init; }
    public required IReadOnlyList<CountRow> ByUrgency { get; init; }
    public required IReadOnlyList<CountRow> ByDisposition { get; init; }
    public required IReadOnlyList<CountRow> ByReason { get; init; }
    public required int ReasonsWithheld { get; init; }
    public required IReadOnlyList<CountRow> ByHour { get; init; }
    public required IReadOnlyList<CountRow> Injuries { get; init; }
    public required IReadOnlyList<CountRow> Medication { get; init; }
    public required IReadOnlyList<CountRow> Beds { get; init; }
    public required IReadOnlyList<CountRow> Notifications { get; init; }
    public required IReadOnlyList<CountRow> Stock { get; init; }
    public required IReadOnlyList<CountRow> Duty { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
    public bool CanExport { get; init; }
}

public interface IClinicRegisterService
{
    Task<RegisterReport> RegisterAsync(RegisterQuery query, CancellationToken ct = default);
    Task<(byte[] Content, string FileName)> ExportAsync(RegisterQuery query, CancellationToken ct = default);
}

public sealed class ClinicRegisterService(ClinicDayKit kit) : IClinicRegisterService
{
    public async Task<RegisterReport> RegisterAsync(RegisterQuery query, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReportsView, ct);
        var r = await BuildAsync(query, ct);
        await kit.Recorder.RecordAsync("ClinicRegister", 0, $"Clinic register {r.From:yyyy-MM-dd}–{r.To:yyyy-MM-dd}", SensitiveAccessAction.View, null, ct: ct);
        return r;
    }

    private static (DateOnly From, DateOnly To) Range(RegisterQuery q)
    {
        var today = SchoolTime.Current.Today;
        var to = q.To ?? today;
        var from = q.From ?? to.AddDays(-29);
        if (from > to) (from, to) = (to, from);
        if (to.DayNumber - from.DayNumber > 366) from = to.AddDays(-366);
        return (from, to);
    }

    private async Task<RegisterReport> BuildAsync(RegisterQuery query, CancellationToken ct)
    {
        var db = kit.Db;
        var (from, to) = Range(query);
        var start = SchoolTime.Current.StartOfDayUtc(from);
        var end = SchoolTime.Current.StartOfDayUtc(to.AddDays(1));
        var q = db.ClinicVisits.AsNoTracking().Where(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.Status != ClinicVisitStatus.Voided);
        if (query.Urgency is { } u) q = q.Where(v => v.Urgency == u);
        if (query.Disposition is { } d) q = q.Where(v => v.Disposition == d);
        if (query.ClassId is { } c) q = q.Where(v => v.Student.SchoolClassId == c);
        var visits = await q.OrderBy(v => v.ArrivedAt)
            .Select(v => new
            {
                v.Id, v.Number, v.ArrivedAt, v.LeftAt, v.StudentId, v.Student.FullName, Class = v.Student.SchoolClass != null ? v.Student.SchoolClass.Name : null, v.Urgency, v.Status,
                v.Disposition, v.Reasons, v.AssignedNurseName, v.AssignedDoctorName, v.EmergencyBasisAt,
                FirstCare = db.ClinicVisitStepLogs.Where(s => s.VisitId == v.Id && s.Kind == ClinicStepKind.Stage && s.FromValue == (int)ClinicVisitStage.Waiting)
                    .OrderBy(s => s.At).Select(s => (DateTime?)s.At).FirstOrDefault(),
            }).ToListAsync(ct);
        // Reasons are clinical: counted and shown only for students whose clinic-records consent is valid today.
        var studentIds = visits.Select(v => v.StudentId).Distinct().ToList();
        var today = SchoolTime.Current.Today;
        var consented = (await HealthConsentGate.Covering(db.GuardianConsents.AsNoTracking().Where(x => studentIds.Contains(x.StudentId)), ConsentScopes.ClinicRecords, today)
            .Select(x => x.StudentId).ToListAsync(ct)).ToHashSet();
        if (query.Reason is { Length: > 0 } reason)
            visits = visits.Where(v => (consented.Contains(v.StudentId) || v.EmergencyBasisAt != null) && ClinicReasons.Parse(v.Reasons).Contains(reason)).ToList();
        var rows = visits.Select(v =>
        {
            var show = consented.Contains(v.StudentId) || v.EmergencyBasisAt is not null;
            return new RegisterRow(v.Id, v.Number, v.ArrivedAt, v.LeftAt, v.FullName, v.Class, v.Urgency, v.Status, v.Disposition, show ? ClinicReasons.Text(v.Reasons) : null,
                v.FirstCare is { } f ? (int)Math.Max(0, (f - v.ArrivedAt).TotalMinutes) : null, v.LeftAt is { } l ? (int)Math.Max(0, (l - v.ArrivedAt).TotalMinutes) : null,
                v.AssignedNurseName, v.AssignedDoctorName);
        }).ToList();
        var reasonCounts = visits.Where(v => consented.Contains(v.StudentId) || v.EmergencyBasisAt != null).SelectMany(v => ClinicReasons.Parse(v.Reasons))
            .GroupBy(x => x).Select(g => new CountRow(ClinicReasons.Label(g.Key), g.Count())).OrderByDescending(x => x.Count).ToList();
        var withheld = visits.Count(v => !consented.Contains(v.StudentId) && v.EmergencyBasisAt == null && v.Reasons != null);

        var injuries = await db.InjuryReports.AsNoTracking().Where(i => i.OccurredAt >= start && i.OccurredAt < end).GroupBy(i => i.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var doses = await db.MedicationAdministrations.AsNoTracking().Where(a => a.GivenAt >= start && a.GivenAt < end && a.CorrectsId == null).GroupBy(a => a.Outcome)
            .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var reactions = await db.ClinicAdverseReactions.CountAsync(x => x.ObservedAt >= start && x.ObservedAt < end, ct);
        var orders = await db.ClinicMedicationOrders.AsNoTracking().Where(o => o.OrderedAt >= start && o.OrderedAt < end).GroupBy(o => o.Basis).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var sessions = await db.ClinicObservationSessions.AsNoTracking().Where(s => s.StartedAt >= start && s.StartedAt < end).Select(s => new { s.StartedAt, s.EndedAt, s.Decision }).ToListAsync(ct);
        var notifications = await db.GuardianNotifications.AsNoTracking().Where(n => n.CreatedAt >= start && n.CreatedAt < end).GroupBy(n => n.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var manual = await db.GuardianNotifications.CountAsync(n => n.CreatedAt >= start && n.CreatedAt < end && n.ManualContactAt != null, ct);
        var stock = await db.ClinicStockTransactions.AsNoTracking().Where(t => t.At >= start && t.At < end).GroupBy(t => t.Kind).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var shifts = await db.ClinicDutyShifts.AsNoTracking().Where(s => s.Date >= from && s.Date <= to)
            .Select(s => new { s.Status, s.CheckedInAt, s.CheckedOutAt, s.Unplanned, s.ReplacesShiftId }).ToListAsync(ct);
        var waits = rows.Where(r => r.WaitMinutes is not null).Select(r => (double)r.WaitMinutes!.Value).ToList();
        var stays = rows.Where(r => r.StayMinutes is not null).Select(r => (double)r.StayMinutes!.Value).ToList();
        var ended = sessions.Where(s => s.EndedAt is not null).ToList();
        return new RegisterReport
        {
            From = from, To = to, Query = query, Rows = rows, AverageWaitMinutes = waits.Count == 0 ? null : Math.Round(waits.Average(), 1),
            AverageStayMinutes = stays.Count == 0 ? null : Math.Round(stays.Average(), 1),
            ByUrgency = visits.GroupBy(v => v.Urgency).OrderByDescending(g => g.Key).Select(g => new CountRow(ClinicDayLabels.Urgency(g.Key), g.Count())).ToList(),
            ByDisposition = visits.GroupBy(v => v.Disposition).Select(g => new CountRow(g.Key is { } k ? ClinicVisitLabels.Disposition(k) : "Not closed yet", g.Count())).OrderByDescending(x => x.Count).ToList(),
            ByReason = reasonCounts, ReasonsWithheld = withheld,
            ByHour = visits.GroupBy(v => SchoolTime.Current.ToLocal(v.ArrivedAt).Hour).OrderBy(g => g.Key).Select(g => new CountRow(TimeText.Range(new TimeOnly(g.Key, 0), new TimeOnly(g.Key, 59)), g.Count())).ToList(),
            Injuries = injuries.Select(i => new CountRow(i.Key.ToString(), i.N)).ToList(),
            Medication = orders.Select(o => new CountRow($"Orders · {ClinicDayLabels.Basis(o.Key)}", o.N))
                .Concat(doses.Select(x => new CountRow($"Doses · {MedicationLabels.Outcome(x.Key)}", x.N))).Append(new CountRow("Adverse reactions", reactions)).ToList(),
            Beds =
            [
                new("Observation sessions", sessions.Count),
                new("Average observation (minutes)", ended.Count == 0 ? 0 : (int)Math.Round(ended.Average(s => (s.EndedAt!.Value - s.StartedAt).TotalMinutes))),
                .. ended.GroupBy(s => s.Decision).Where(g => g.Key is not null).Select(g => new CountRow($"Ended · {ClinicDayLabels.ObservationDecisionText(g.Key!.Value)}", g.Count())),
            ],
            Notifications = notifications.Select(n => new CountRow(ClinicDayLabels.NotificationStatusText(n.Key), n.N)).Append(new CountRow("Guardian contacted by phone (manual)", manual)).ToList(),
            Stock = stock.Select(s => new CountRow(ClinicDayLabels.StockKind(s.Key), s.N)).ToList(),
            Duty =
            [
                new("Shifts planned", shifts.Count(s => !s.Unplanned)),
                new("Unplanned check-ins", shifts.Count(s => s.Unplanned)),
                new("Absences", shifts.Count(s => s.Status == ClinicShiftStatus.Absent)),
                new("Replacement shifts", shifts.Count(s => s.ReplacesShiftId != null)),
                new("Hours checked in", (int)Math.Round(shifts.Where(s => s.CheckedInAt != null && s.CheckedOutAt != null).Sum(s => (s.CheckedOutAt!.Value - s.CheckedInAt!.Value).TotalHours))),
            ],
            Classes = (await db.Classes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct)).Select(x => (x.Id, x.Name)).ToList(),
            CanExport = await kit.Clinic.HasAsync(ClinicPermission.ReportsExport, ct),
        };
    }

    public async Task<(byte[] Content, string FileName)> ExportAsync(RegisterQuery query, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReportsView, ct);
        await kit.Clinic.EnsureAsync(ClinicPermission.ReportsExport, ct);
        var r = await BuildAsync(query, ct);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Register");
        string[] headers = ["Visit", "Arrived", "Left", "Student", "Class", "Urgency", "Status", "Outcome", "Reasons", "Wait (min)", "Stay (min)", "Nurse", "Doctor"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
        ws.Row(1).Style.Font.Bold = true;
        var row = 2;
        foreach (var x in r.Rows)
        {
            ws.Cell(row, 1).Value = x.Number;
            ws.Cell(row, 2).Value = SchoolTime.Current.ToLocal(x.ArrivedAt);
            if (x.LeftAt is { } l) ws.Cell(row, 3).Value = SchoolTime.Current.ToLocal(l);
            ws.Cell(row, 4).Value = x.Student;
            ws.Cell(row, 5).Value = x.Class ?? "Not recorded";
            ws.Cell(row, 6).Value = ClinicDayLabels.Urgency(x.Urgency);
            ws.Cell(row, 7).Value = ClinicVisitLabels.Status(x.Status);
            ws.Cell(row, 8).Value = x.Disposition is { } d ? ClinicVisitLabels.Disposition(d) : "Not closed yet";
            ws.Cell(row, 9).Value = x.Reasons ?? "Withheld (no consent)";
            if (x.WaitMinutes is { } w) ws.Cell(row, 10).Value = w;
            if (x.StayMinutes is { } s) ws.Cell(row, 11).Value = s;
            ws.Cell(row, 12).Value = x.Nurse ?? "";
            ws.Cell(row, 13).Value = x.Doctor ?? "";
            row++;
        }
        ws.Column(2).Style.DateFormat.Format = "dd/mm/yyyy h:mm AM/PM";
        ws.Column(3).Style.DateFormat.Format = "dd/mm/yyyy h:mm AM/PM";
        ws.Columns().AdjustToContents();
        var summary = wb.AddWorksheet("Summary");
        var line = 1;
        void Block(string title, IEnumerable<CountRow> rows)
        {
            summary.Cell(line, 1).Value = title;
            summary.Cell(line, 1).Style.Font.Bold = true;
            line++;
            foreach (var c in rows) { summary.Cell(line, 1).Value = c.Label; summary.Cell(line, 2).Value = c.Count; line++; }
            line++;
        }
        summary.Cell(line, 1).Value = $"Clinic register {r.From:dd/MM/yyyy} – {r.To:dd/MM/yyyy}";
        summary.Cell(line, 1).Style.Font.Bold = true;
        line += 2;
        Block("Totals", [new("Visits", r.Rows.Count), new("Average wait (min)", (int)Math.Round(r.AverageWaitMinutes ?? 0)), new("Average stay (min)", (int)Math.Round(r.AverageStayMinutes ?? 0))]);
        Block("By urgency", r.ByUrgency);
        Block("Outcomes", r.ByDisposition);
        Block($"Reasons (consented visits; {r.ReasonsWithheld} withheld)", r.ByReason);
        Block("By hour", r.ByHour);
        Block("Injury reports", r.Injuries);
        Block("Medication", r.Medication);
        Block("Observation beds", r.Beds);
        Block("Guardian notifications", r.Notifications);
        Block("Stock movements", r.Stock);
        Block("Staff duty", r.Duty);
        summary.Columns().AdjustToContents();
        await using var ms = new MemoryStream();
        wb.SaveAs(ms);
        await kit.Recorder.RecordAsync("ClinicRegister", 0, $"Clinic register exported {r.From:yyyy-MM-dd}–{r.To:yyyy-MM-dd} ({r.Rows.Count} visits)", SensitiveAccessAction.Export, null, ct: ct);
        return (ms.ToArray(), $"clinic-register-{r.From:yyyyMMdd}-{r.To:yyyyMMdd}.xlsx");
    }
}
