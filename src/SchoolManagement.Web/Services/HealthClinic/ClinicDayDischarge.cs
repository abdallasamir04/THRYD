using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ observation and beds

public sealed class ObservationReadingForm
{
    public decimal? TemperatureC { get; set; }
    public int? Pulse { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? SpO2 { get; set; }
    public int? PainScore { get; set; }
    public SymptomTrend Trend { get; set; } = SymptomTrend.Same;
    public string? Note { get; set; }
}

public sealed record ObservationReadingRow(DateTime At, string? By, SymptomTrend Trend, string? Note, VitalsRow? Vitals);

public sealed record ObservationSessionRow(int Id, int VisitId, string Number, int StudentId, string StudentName, string? ClassName, int BedId, string Bed, DateTime StartedAt,
    string Responsible, int IntervalMinutes, DateTime? LastReadingAt, bool ClinicalAllowed, IReadOnlyList<ObservationReadingRow> Readings, string Version)
{
    public DateTime NextDue => (LastReadingAt ?? StartedAt).AddMinutes(IntervalMinutes);
    public bool Due => SchoolTime.Current.UtcNow >= NextDue;
}

public sealed record ObservationCandidate(int VisitId, string Number, string StudentName, ClinicVisitStage Stage, ClinicUrgency Urgency);

public sealed class ObservationPage
{
    public required IReadOnlyList<ClinicBedRow> Beds { get; init; }
    public required IReadOnlyList<ObservationSessionRow> Sessions { get; init; }
    public required IReadOnlyList<ObservationCandidate> Candidates { get; init; }
    public required int DefaultInterval { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Staff { get; init; }
    public bool CanManage { get; init; }
    public int? FocusVisitId { get; init; }
    public IReadOnlyList<ObservationSessionRow> RecentEnded { get; init; } = [];
}

public interface IClinicObservationService
{
    Task<ObservationPage> PageAsync(int? visitId, CancellationToken ct = default);
    Task<ServiceResult> StartAsync(int visitId, int bedId, int? intervalMinutes, int? responsibleStaffId, CancellationToken ct = default);
    Task<ServiceResult> ReadingAsync(int sessionId, ObservationReadingForm form, CancellationToken ct = default);
    Task<ServiceResult> EndAsync(int sessionId, ObservationDecision decision, string? note, string? version, CancellationToken ct = default);
}

public sealed class ClinicObservationService(ClinicDayKit kit, IClinicSetupService setup, IClinicNotificationService notifications) : IClinicObservationService
{
    private const string SessionsTable = "ClinicObservationSessions";
    private const string ReadingsTable = "ClinicObservationReadings";
    public const string RecordType = "ClinicObservation";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public async Task<ObservationPage> PageAsync(int? visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.ObservationManage, ClinicPermission.BoardView);
        var open = await SessionsAsync(s => s.EndedAt == null, ct);
        var since = SchoolTime.Current.StartOfDayUtc(SchoolTime.Current.Today);
        var ended = await SessionsAsync(s => s.EndedAt != null && s.EndedAt >= since, ct);
        var candidates = await Db.ClinicVisits.AsNoTracking()
            .Where(v => (v.Status == ClinicVisitStatus.InClinic) && !Db.ClinicObservationSessions.Any(s => s.VisitId == v.Id && s.EndedAt == null))
            .OrderByDescending(v => v.Urgency).ThenBy(v => v.ArrivedAt)
            .Select(v => new ObservationCandidate(v.Id, v.Number, v.Student.FullName, v.Stage, v.Urgency)).ToListAsync(ct);
        var profile = await setup.ProfileAsync(ct);
        var canManage = await kit.Clinic.HasAsync(ClinicPermission.ObservationManage, ct);
        await kit.Recorder.RecordAsync(RecordType, 0, "Observation and beds", SensitiveAccessAction.View, null, ct: ct);
        return new ObservationPage
        {
            Beds = await setup.BedsAsync(ct), Sessions = open, Candidates = candidates, DefaultInterval = profile.Profile.ObservationIntervalMinutes, CanManage = canManage,
            FocusVisitId = visitId, RecentEnded = ended,
            Staff = canManage ? (await Db.ClinicStaffProfiles.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.StaffMember.FullName)
                .Select(p => new { p.StaffMemberId, p.StaffMember.FullName }).ToListAsync(ct)).Select(p => (p.StaffMemberId, p.FullName)).ToList() : [],
        };
    }

    private async Task<List<ObservationSessionRow>> SessionsAsync(System.Linq.Expressions.Expression<Func<ClinicObservationSession, bool>> where, CancellationToken ct)
    {
        var sessions = await Db.ClinicObservationSessions.AsNoTracking().Where(where).OrderBy(s => s.StartedAt)
            .Select(s => new { s, s.Visit.Number, Name = s.Visit.Student.FullName, Class = s.Visit.SchoolClass != null ? s.Visit.SchoolClass.Name : null, Bed = s.Bed.Label, Visit = s.Visit })
            .ToListAsync(ct);
        var ids = sessions.Select(x => x.s.Id).ToList();
        var readings = await Db.ClinicObservationReadings.AsNoTracking().Where(r => ids.Contains(r.SessionId)).OrderBy(r => r.At).ToListAsync(ct);
        var vitalIds = readings.Where(r => r.VitalSignId != null).Select(r => r.VitalSignId!.Value).ToList();
        var vitals = await Db.ClinicVitalSigns.AsNoTracking().Where(v => vitalIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, ct);
        var rows = new List<ObservationSessionRow>();
        foreach (var x in sessions)
        {
            var allowed = await kit.ClinicalAllowedAsync(x.Visit, ct);
            var of = readings.Where(r => r.SessionId == x.s.Id).ToList();
            rows.Add(new ObservationSessionRow(x.s.Id, x.s.VisitId, x.Number, x.s.StudentId, x.Name, x.Class, x.s.BedId, x.Bed, x.s.StartedAt, x.s.ResponsibleName, x.s.IntervalMinutes,
                of.Count == 0 ? null : of.Max(r => r.At), allowed,
                allowed ? of.Select(r => new ObservationReadingRow(r.At, r.By, r.Trend, kit.Open(r.Note, ReadingsTable, nameof(r.Note), r.RecordKey),
                    r.VitalSignId is { } vid && vitals.TryGetValue(vid, out var v)
                        ? new VitalsRow(v.Id, v.RecordedAt, v.TemperatureC, v.Systolic, v.Diastolic, v.Pulse, v.RespiratoryRate, v.SpO2, v.GlucoseMgDl, v.PainScore, v.By, v.StruckAt, v.StruckReason)
                        : null)).ToList() : [],
                SaVersion.Encode(x.s.RowVersion)));
        }
        return rows;
    }

    public async Task<ServiceResult> StartAsync(int visitId, int bedId, int? intervalMinutes, int? responsibleStaffId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ObservationManage, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.Status != ClinicVisitStatus.InClinic) return ServiceResult.Fail("", v.Status == ClinicVisitStatus.Observation
            ? "This student is already under observation." : "Only a student in the clinic (not on the way, not waiting for pickup) can be put on a bed.");
        var bed = await Db.ClinicBeds.FirstOrDefaultAsync(b => b.Id == bedId && b.ArchivedAt == null, ct);
        if (bed is null) return ServiceResult.Fail("bedId", "Choose an observation bed.");
        if (bed.Status != ClinicBedStatus.Free) return ServiceResult.Fail("bedId", $"Bed {bed.Label} is {ClinicDayLabels.Bed(bed.Status).ToLowerInvariant()}: choose a free bed.");
        var profile = await setup.ProfileAsync(ct);
        var interval = intervalMinutes ?? profile.Profile.ObservationIntervalMinutes;
        if (interval is < 1 or > 240) return ServiceResult.Fail("intervalMinutes", "The reading interval must be between 1 and 240 minutes.");
        string responsible;
        int? responsibleId;
        if (responsibleStaffId is { } rid)
        {
            responsible = await Db.StaffMembers.AsNoTracking().Where(s => s.Id == rid && s.ArchivedAt == null).Select(s => s.FullName).FirstOrDefaultAsync(ct) ?? "";
            if (responsible.Length == 0) return ServiceResult.Fail("responsibleStaffId", "Choose a current staff member.");
            responsibleId = rid;
        }
        else
        {
            responsible = (await kit.MyProfileAsync(ct))?.StaffMember.FullName ?? kit.Actor() ?? "Not recorded";
            responsibleId = kit.User.StaffId;
        }
        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        var session = new ClinicObservationSession
        {
            VisitId = v.Id, StudentId = v.StudentId, BedId = bed.Id, StartedAt = now, ResponsibleStaffId = responsibleId, ResponsibleName = responsible, IntervalMinutes = interval,
            CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
        };
        Db.ClinicObservationSessions.Add(session);
        bed.Status = ClinicBedStatus.Occupied;
        bed.UpdatedBy = kit.Actor();
        v.Status = ClinicVisitStatus.Observation;
        v.Location = ClinicVisitLocation.Bed;
        kit.SetStage(v, ClinicVisitStage.Observation, $"Bed {bed.Label}");
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.ObservationStarted, $"Observation started on bed {bed.Label} · readings every {interval} min · responsible: {responsible}");
        try
        {
            await Db.SaveChangesAsync(ct);
            kit.Activity.Add(ErpModule.HealthClinic, RecordType, session.Id, "Observation started", $"{v.Number} · bed {bed.Label}");
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two people chose the same bed (or the same student) at once: the database keeps one, the other is told.
            await tx.RollbackAsync(ct);
            Db.ChangeTracker.Clear();
            return ServiceResult.Fail("bedId", "This bed or this student was just assigned by someone else. Reload the page.");
        }
        await kit.Recorder.RecordAsync(RecordType, session.Id, "Observation started", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.Observation, false, ct);
        return ServiceResult.Ok(session.Id);
    }

    public async Task<ServiceResult> ReadingAsync(int sessionId, ObservationReadingForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ObservationManage, ct);
        var s = await Db.ClinicObservationSessions.Include(x => x.Visit).FirstOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null || s.EndedAt is not null) return ServiceResult.Fail("", "This observation has ended.");
        if (!await kit.ClinicalAllowedAsync(s.Visit, ct)) return ServiceResult.Fail("", ClinicDayKit.NoClinicalBasis);
        if (!Enum.IsDefined(form.Trend)) return ServiceResult.Fail(nameof(form.Trend), "Say how the symptoms changed.");
        var vitals = new VitalsForm
        {
            TemperatureC = form.TemperatureC, Pulse = form.Pulse, RespiratoryRate = form.RespiratoryRate, Systolic = form.Systolic, Diastolic = form.Diastolic, SpO2 = form.SpO2, PainScore = form.PainScore,
        };
        var any = form.TemperatureC is not null || form.Pulse is not null || form.RespiratoryRate is not null || form.Systolic is not null || form.Diastolic is not null || form.SpO2 is not null || form.PainScore is not null;
        if (any)
        {
            var check = ClinicVisitService.ValidateVitals(vitals);
            if (!check.Succeeded) return check;
        }
        var note = SaText.Clean(form.Note, ClinicObservationReading.NoteMaxLength);
        if (!any && note is null) return ServiceResult.Fail("", "Record at least one reading or a note.");
        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        ClinicVitalSign? sign = null;
        if (any)
        {
            sign = new ClinicVitalSign
            {
                VisitId = s.VisitId, StudentId = s.StudentId, RecordedAt = now, TemperatureC = form.TemperatureC, Pulse = form.Pulse, RespiratoryRate = form.RespiratoryRate,
                Systolic = form.Systolic, Diastolic = form.Diastolic, SpO2 = form.SpO2, PainScore = form.PainScore, ByStaffId = kit.User.StaffId, By = kit.Actor(),
            };
            Db.ClinicVitalSigns.Add(sign);
            await Db.SaveChangesAsync(ct);
        }
        var r = new ClinicObservationReading { SessionId = s.Id, VisitId = s.VisitId, StudentId = s.StudentId, At = now, VitalSignId = sign?.Id, Trend = form.Trend, ByStaffId = kit.User.StaffId, By = kit.Actor() };
        r.Note = kit.Seal(note, ReadingsTable, nameof(r.Note), r.RecordKey);
        Db.ClinicObservationReadings.Add(r);
        // A worsening student is flagged at once: the urgency rises (never lowered here).
        if (form.Trend == SymptomTrend.Worse && s.Visit.Urgency < ClinicUrgency.Urgent) kit.SetUrgency(s.Visit, ClinicUrgency.Urgent, "Worse during observation");
        kit.Event(s.Visit, ClinicVisitEventKind.VitalsRecorded, $"Observation reading · {ClinicDayLabels.Trend(form.Trend)}");
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await kit.Recorder.RecordAsync(RecordType, s.Id, "Observation reading", SensitiveAccessAction.Edit, s.StudentId, ct: ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> EndAsync(int sessionId, ObservationDecision decision, string? note, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ObservationManage, ct);
        if (!Enum.IsDefined(decision)) return ServiceResult.Fail("decision", "Choose what happens after the observation.");
        var s = await Db.ClinicObservationSessions.Include(x => x.Visit).Include(x => x.Bed).FirstOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null || s.EndedAt is not null) return ServiceResult.Fail("", "This observation has already ended.");
        if (!SaVersion.Expect(Db, s, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var now = SchoolTime.Current.UtcNow;
        var v = s.Visit;
        s.EndedAt = now;
        s.Decision = decision;
        if (await kit.ClinicalAllowedAsync(v, ct)) s.EndNote = kit.Seal(SaText.Clean(note, ClinicObservationSession.NoteMaxLength), SessionsTable, nameof(s.EndNote), s.RecordKey);
        s.UpdatedBy = kit.Actor();
        s.Bed.Status = ClinicBedStatus.Cleaning;
        s.Bed.UpdatedBy = kit.Actor();
        if (v.Status == ClinicVisitStatus.Observation)
        {
            v.Status = ClinicVisitStatus.InClinic;
            v.Location = ClinicVisitLocation.Assessment;
        }
        var next = decision switch
        {
            ObservationDecision.ReturnToClass => ClinicVisitStage.ReadyForDischarge,
            ObservationDecision.ToDoctor => ClinicVisitStage.WaitingForDoctor,
            ObservationDecision.Emergency => ClinicVisitStage.WaitingForDoctor,
            _ => ClinicVisitStage.Treatment,
        };
        kit.SetStage(v, next, $"Observation ended: {ClinicDayLabels.ObservationDecisionText(decision)}");
        if (decision == ObservationDecision.Emergency)
        {
            kit.SetUrgency(v, ClinicUrgency.Emergency, "Observation ended as an emergency");
            if (v.EmergencyDeclaredAt is null) { v.EmergencyDeclaredAt = now; v.EmergencyDeclaredBy = kit.Actor(); }
        }
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.ObservationEnded, $"Observation ended on bed {s.Bed.Label}: {ClinicDayLabels.ObservationDecisionText(decision)} · bed needs cleaning");
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, s.Id, "Observation ended", ClinicDayLabels.ObservationDecisionText(decision));
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(s.VisitId);
    }
}

// ============================================================================ discharge: return to class, guardian collection, hospital referral

public sealed class ReturnForm
{
    public int? ReturnClassId { get; set; }
    public string? Instructions { get; set; }
    public bool TeacherNotified { get; set; }
    public DateOnly? FollowUpOn { get; set; }
    public string? FollowUpWhat { get; set; }
    public string? Version { get; set; }
}

public sealed class CollectionForm
{
    public string? Reason { get; set; }
    public int? GuardianId { get; set; }
    public GuardianContactChannel? Channel { get; set; }
    public GuardianContactOutcome? Outcome { get; set; }
    public TimeOnly? ExpectedArrival { get; set; }
    public int? PickupGuardianId { get; set; }
    public string? ArrivedPersonName { get; set; }
}

public sealed class ReferralForm
{
    public string? Reason { get; set; }
    public string? Destination { get; set; }
    public string? DestinationPhone { get; set; }
    public ReferralTransport Transport { get; set; } = ReferralTransport.Ambulance;
    public int? EscortStaffId { get; set; }
    public bool AmbulanceCalled { get; set; }
    public bool GuardianContacted { get; set; }
    public string? GuardianResponse { get; set; }
    public string? EmergencyActions { get; set; }
    public string? ClinicalSummary { get; set; }
}

public sealed record CollectionView(int Id, string Reason, string? Guardian, DateTime? ContactedAt, DateTime? ExpectedArrivalAt, DateTime? ArrivedAt, string? ArrivedPerson);

public sealed record ReferralView(int Id, string Destination, string? DestinationPhone, DateTime ReferredAt, string Clinician, ReferralTransport Transport, string? Escort,
    DateTime? AmbulanceCalledAt, DateTime? GuardianContactedAt, string? GuardianResponse, HospitalReferralStatus Status, DateTime? DepartedAt, string? DepartedBy,
    string? Reason, string? EmergencyActions, string? ClinicalSummary, string Version);

public sealed class DischargePage
{
    public required CareHeader Visit { get; init; }
    public required IReadOnlyList<VisitGuardian> Guardians { get; init; }
    public CollectionView? Collection { get; init; }
    public ReferralView? Referral { get; init; }
    public bool? DoctorSaysCanReturn { get; init; }
    public bool? DoctorSaysCollection { get; init; }
    public ReferralDecision? DoctorReferral { get; init; }
    public bool OnBed { get; init; }
    public bool HasMovement { get; init; }
    public bool MovementOpen { get; init; }
    public int? StudentClassId { get; init; }
    public DismissalStatus? PickupStatus { get; init; }
    public string? PickupNumber { get; init; }
    public bool GuardianReached { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Staff { get; init; }
    public required ClinicProfileView Clinic { get; init; }
    public bool CanReturn { get; init; }
    public bool CanCollect { get; init; }
    public bool CanRefer { get; init; }
    public ClinicDisposition? Disposition { get; init; }
}

public interface IClinicDischargeService
{
    Task<DischargePage?> PageAsync(int visitId, CancellationToken ct = default);
    Task<ServiceResult> ReturnToClassAsync(int visitId, ReturnForm form, CancellationToken ct = default);
    Task<ServiceResult> StartCollectionAsync(int visitId, CollectionForm form, CancellationToken ct = default);
    Task<ServiceResult> RecordCallAsync(int visitId, CollectionForm form, CancellationToken ct = default);
    Task<ServiceResult> RequestPickupAsync(int visitId, CollectionForm form, CancellationToken ct = default);
    Task<ServiceResult> RecordArrivalAsync(int visitId, CollectionForm form, CancellationToken ct = default);
    Task<ServiceResult> ReferAsync(int visitId, ReferralForm form, CancellationToken ct = default);
    Task<ServiceResult> ConfirmDepartureAsync(int referralId, string? version, CancellationToken ct = default);
    Task<ServiceResult> CancelReferralAsync(int referralId, string? reason, string? version, CancellationToken ct = default);
    Task<ReferralPrint?> ReferralPrintAsync(int visitId, CancellationToken ct = default);
}

public sealed record ReferralPrint(string Number, string StudentName, string? ClassName, int? Age, string? StudentNumber, ReferralView Referral, ClinicProfileView Clinic,
    IReadOnlyList<string> Allergies, IReadOnlyList<VitalsRow> Vitals, IReadOnlyList<VisitGuardian> Guardians, DateTime PrintedAt, string? PrintedBy);

public sealed class ClinicDischargeService(ClinicDayKit kit, IClinicVisitService visits, IClinicSetupService setup, IClinicNotificationService notifications) : IClinicDischargeService
{
    private const string ReferralsTable = "ClinicHospitalReferrals";
    private const string VisitsTable = "ClinicVisits";
    public const string RecordType = ClinicVisitService.RecordType;
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    public async Task<DischargePage?> PageAsync(int visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.DischargeReturn, ClinicPermission.DischargeCollection, ClinicPermission.ReferralManage, ClinicPermission.VisitsView);
        await visits.SyncPickupsAsync(ct);
        var header = await CareHeaders.LoadAsync(kit, visitId, ct);
        if (header is null) return null;
        var v = await Db.ClinicVisits.AsNoTracking().Include(x => x.DismissalRequest).Include(x => x.Student).FirstAsync(x => x.Id == visitId, ct);
        var c = await Db.DoctorConsultations.AsNoTracking().Where(x => x.VisitId == visitId && x.Status == ConsultationStatus.Finalized)
            .Select(x => new { x.CanReturnToClass, x.GuardianCollectionRequired, x.Referral }).FirstOrDefaultAsync(ct);
        var col = await Db.ClinicGuardianCollections.AsNoTracking().Include(x => x.Guardian).FirstOrDefaultAsync(x => x.VisitId == visitId, ct);
        var guardians = (await StudentRecordService.GuardianLinksAsync(Db, v.StudentId, ct))
            .Select(l => new VisitGuardian(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, l.CanPickUp, l.PickupRestricted, l.RestrictionNote, l.IsEmergencyContact)).ToList();
        await kit.Recorder.RecordAsync(RecordType, visitId, "Discharge", SensitiveAccessAction.View, v.StudentId, ct: ct);
        return new DischargePage
        {
            Visit = header, Guardians = guardians,
            Collection = col is null ? null : new CollectionView(col.Id, col.Reason, col.Guardian?.FullName, col.ContactedAt, col.ExpectedArrivalAt, col.ArrivedAt, col.ArrivedPersonName),
            Referral = await ReferralViewAsync(visitId, header.ClinicalAllowed, ct),
            DoctorSaysCanReturn = header.ClinicalAllowed ? c?.CanReturnToClass : null, DoctorSaysCollection = header.ClinicalAllowed ? c?.GuardianCollectionRequired : null,
            DoctorReferral = header.ClinicalAllowed ? c?.Referral : null,
            OnBed = await Db.ClinicObservationSessions.AnyAsync(s => s.VisitId == visitId && s.EndedAt == null, ct),
            HasMovement = v.StudentMovementId is not null,
            MovementOpen = v.StudentMovementId is { } mid && await Db.StudentMovements.AnyAsync(m => m.Id == mid && m.ReturnAt == null && m.VoidedAt == null, ct),
            StudentClassId = v.Student.SchoolClassId, PickupStatus = v.DismissalRequest?.Status, PickupNumber = v.DismissalRequest?.Number,
            GuardianReached = v.GuardianContacted && v.ContactOutcome == GuardianContactOutcome.Reached,
            Classes = (await Db.Classes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct))
                .Select(x => (x.Id, x.Name)).ToList(),
            Staff = (await Db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct))
                .Select(s => (s.Id, s.FullName)).ToList(),
            Clinic = await setup.ProfileAsync(ct),
            CanReturn = await kit.Clinic.HasAsync(ClinicPermission.DischargeReturn, ct), CanCollect = await kit.Clinic.HasAsync(ClinicPermission.DischargeCollection, ct),
            CanRefer = await kit.Clinic.HasAsync(ClinicPermission.ReferralManage, ct), Disposition = v.Disposition,
        };
    }

    private async Task<ReferralView?> ReferralViewAsync(int visitId, bool clinical, CancellationToken ct)
    {
        var r = await Db.ClinicHospitalReferrals.AsNoTracking().Where(x => x.VisitId == visitId).OrderByDescending(x => x.Status != HospitalReferralStatus.Cancelled).ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);
        return r is null ? null : new ReferralView(r.Id, r.Destination, r.DestinationPhone, r.ReferredAt, r.ClinicianName, r.Transport, r.EscortName, r.AmbulanceCalledAt,
            r.GuardianContactedAt, r.GuardianResponse, r.Status, r.DepartedAt, r.DepartedConfirmedBy,
            clinical ? kit.Open(r.Reason, ReferralsTable, nameof(r.Reason), r.RecordKey) : null,
            clinical ? kit.Open(r.EmergencyActions, ReferralsTable, nameof(r.EmergencyActions), r.RecordKey) : null,
            clinical ? kit.Open(r.ClinicalSummary, ReferralsTable, nameof(r.ClinicalSummary), r.RecordKey) : null, SaVersion.Encode(r.RowVersion));
    }

    // ------------------------------------------------------------------ A. return to class

    public async Task<ServiceResult> ReturnToClassAsync(int visitId, ReturnForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.DischargeReturn, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.Status is not ClinicVisitStatus.InClinic)
            return ServiceResult.Fail("", v.Status switch
            {
                ClinicVisitStatus.Observation => "The student is under observation: end the observation first.",
                ClinicVisitStatus.AwaitingPickup => "The student is waiting for the guardian: the visit closes when the gate records the release.",
                _ => "The student has not arrived in the clinic yet.",
            });
        if (!SaVersion.Expect(Db, v, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        if (await Db.ClinicHospitalReferrals.AnyAsync(r => r.VisitId == v.Id && r.Status == HospitalReferralStatus.Recommended, ct))
            return ServiceResult.Fail("", "A hospital referral is open on this visit: cancel it (with the reason) before returning the student to class.");
        if (await Db.DoctorConsultations.AnyAsync(c => c.VisitId == v.Id && c.Status == ConsultationStatus.Finalized && c.CanReturnToClass == false, ct))
            return ServiceResult.Fail("", "The doctor recorded that the student cannot return to class. Use guardian collection, or ask the doctor to amend the consultation.");
        var classId = form.ReturnClassId ?? await Db.Students.Where(s => s.Id == v.StudentId).Select(s => (int?)s.SchoolClassId).FirstAsync(ct);
        if (classId is { } cid && !await Db.Classes.AnyAsync(c => c.Id == cid, ct)) return ServiceResult.Fail(nameof(form.ReturnClassId), "Choose the class.");
        if (form.FollowUpOn is { } due && due < SchoolTime.Current.Today) return ServiceResult.Fail(nameof(form.FollowUpOn), "The follow-up date cannot be in the past.");
        var clinical = await kit.ClinicalAllowedAsync(v, ct);
        var now = SchoolTime.Current.UtcNow;
        v.ReturnClassId = classId;
        v.TeacherNotified = form.TeacherNotified;
        v.DischargedAt = now;
        v.DischargedBy = kit.Actor();
        if (clinical) v.DischargeInstructions = kit.Seal(SaText.Clean(form.Instructions, ClinicVisit.ClinicalMaxLength), VisitsTable, nameof(v.DischargeInstructions), v.RecordKey);
        kit.Event(v, ClinicVisitEventKind.Discharged, $"Discharged to class{(form.TeacherNotified ? " · teacher informed" : "")}");
        if (form.FollowUpOn is { } d)
        {
            var fu = new ClinicFollowUp { StudentId = v.StudentId, VisitId = v.Id, DueOn = d, Source = FollowUpSource.Manual, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() };
            fu.What = kit.Seal(clinical ? SaText.Clean(form.FollowUpWhat, ClinicFollowUp.TextMaxLength) ?? "Follow-up after the clinic visit" : "Follow-up after the clinic visit",
                "ClinicFollowUps", nameof(fu.What), fu.RecordKey);
            Db.ClinicFollowUps.Add(fu);
        }
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        // Floor Management: the movement's return is confirmed by the existing clinic path, then the visit is closed (attendance follows its times).
        if (v.StudentMovementId is { } mid && await Db.StudentMovements.AnyAsync(m => m.Id == mid && m.ReturnAt == null && m.VoidedAt == null, ct))
        {
            var confirmed = await visits.ConfirmReturnAsync(v.Id, ct);
            if (!confirmed.Succeeded) return confirmed;
        }
        var version = await Db.ClinicVisits.AsNoTracking().Where(x => x.Id == v.Id).Select(x => x.RowVersion).FirstAsync(ct);
        Db.ChangeTracker.Clear();
        var closed = await visits.CloseAsync(v.Id, new CloseVisitForm { Disposition = ClinicDisposition.ReturnedToClass, Version = SaVersion.Encode(version) }, ct);
        if (!closed.Succeeded) return closed;
        await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.ReturnedToClass, false, ct);
        return ServiceResult.Ok(v.Id);
    }

    // ------------------------------------------------------------------ B. guardian collection

    private async Task<ClinicGuardianCollection?> CollectionAsync(int visitId, CancellationToken ct) =>
        await Db.ClinicGuardianCollections.FirstOrDefaultAsync(x => x.VisitId == visitId, ct);

    public async Task<ServiceResult> StartCollectionAsync(int visitId, CollectionForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.DischargeCollection, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.Status is not (ClinicVisitStatus.InClinic or ClinicVisitStatus.Observation)) return ServiceResult.Fail("", "Only a student in the clinic can be collected.");
        var reason = SaText.Clean(form.Reason, ClinicGuardianCollection.TextMaxLength);
        if (reason is null) return ServiceResult.Fail(nameof(form.Reason), "Give a general reason for the collection (no diagnosis: for example \"unwell, needs to rest at home\").");
        if (await CollectionAsync(visitId, ct) is not null) return ServiceResult.Fail("", "Guardian collection is already under way for this visit.");
        Db.ClinicGuardianCollections.Add(new ClinicGuardianCollection { VisitId = v.Id, StudentId = v.StudentId, Reason = reason, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor() });
        kit.SetStage(v, ClinicVisitStage.WaitingForGuardian, "Guardian collection started");
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.CollectionUpdated, "Guardian collection started");
        await Db.SaveChangesAsync(ct);
        await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.CollectionRequired, true, ct);
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> RecordCallAsync(int visitId, CollectionForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.DischargeCollection, ct);
        var v = await Db.ClinicVisits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        var r = await visits.RecordGuardianContactAsync(visitId, new GuardianContactForm
        {
            GuardianId = form.GuardianId, Channel = form.Channel, Outcome = form.Outcome, Version = SaVersion.Encode(v.RowVersion),
        }, ct);
        if (!r.Succeeded) return r;
        Db.ChangeTracker.Clear();
        var col = await CollectionAsync(visitId, ct);
        if (col is not null)
        {
            var now = SchoolTime.Current.UtcNow;
            col.GuardianId = form.GuardianId;
            col.ContactedAt = now;
            if (form.ExpectedArrival is { } t)
            {
                var local = SchoolTime.Current.ToLocal(now);
                col.ExpectedArrivalAt = SchoolTime.Current.ToUtc(DateOnly.FromDateTime(local).ToDateTime(t));
            }
            col.UpdatedBy = kit.Actor();
            await Db.SaveChangesAsync(ct);
        }
        return ServiceResult.Ok(visitId);
    }

    public async Task<ServiceResult> RequestPickupAsync(int visitId, CollectionForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.DischargeCollection, ct);
        var v = await Db.ClinicVisits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (await Db.ClinicObservationSessions.AnyAsync(s => s.VisitId == visitId && s.EndedAt == null, ct))
            return ServiceResult.Fail("", "End the observation first (the bed is released when the student leaves it).");
        // Student Affairs owns the early dismissal: identity check, authorized person and the gate release happen there.
        var r = await visits.SendHomeAsync(visitId, form.PickupGuardianId, SaVersion.Encode(v.RowVersion), ct);
        if (r.Succeeded && await CollectionAsync(visitId, ct) is null)
        {
            Db.ChangeTracker.Clear();
            Db.ClinicGuardianCollections.Add(new ClinicGuardianCollection
            {
                VisitId = visitId, StudentId = v.StudentId, Reason = "Sent home", GuardianId = v.ContactedGuardianId, ContactedAt = v.ContactedAt, CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
            });
            await Db.SaveChangesAsync(ct);
        }
        return r;
    }

    public async Task<ServiceResult> RecordArrivalAsync(int visitId, CollectionForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.DischargeCollection, ct);
        var col = await CollectionAsync(visitId, ct);
        if (col is null) return ServiceResult.Fail("", "Start the guardian collection first.");
        if (col.ArrivedAt is not null) return ServiceResult.Fail("", "The arrival is already recorded.");
        var name = SaText.Clean(form.ArrivedPersonName, ClinicVisit.NameMaxLength);
        if (name is null) return ServiceResult.Fail(nameof(form.ArrivedPersonName), "Name the person who arrived (the identity check is done at the gate by Student Affairs).");
        col.ArrivedAt = SchoolTime.Current.UtcNow;
        col.ArrivedPersonName = name;
        col.UpdatedBy = kit.Actor();
        if (await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == visitId, ct) is { } v) kit.Event(v, ClinicVisitEventKind.CollectionUpdated, $"Collector arrived: {name}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(visitId);
    }

    // ------------------------------------------------------------------ C. hospital referral

    public async Task<ServiceResult> ReferAsync(int visitId, ReferralForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReferralManage, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        var destination = SaText.Clean(form.Destination, ClinicHospitalReferral.ShortMaxLength);
        if (destination is null) return ServiceResult.Fail(nameof(form.Destination), "Name the hospital or service.");
        if (!Enum.IsDefined(form.Transport)) return ServiceResult.Fail(nameof(form.Transport), "Choose how the student goes.");
        if (await Db.ClinicHospitalReferrals.AnyAsync(r => r.VisitId == v.Id && r.Status != HospitalReferralStatus.Cancelled, ct))
            return ServiceResult.Fail("", "A referral is already recorded for this visit.");
        string? escort = null;
        if (form.EscortStaffId is { } eid)
        {
            escort = await Db.StaffMembers.AsNoTracking().Where(s => s.Id == eid && s.ArchivedAt == null).Select(s => s.FullName).FirstOrDefaultAsync(ct);
            if (escort is null) return ServiceResult.Fail(nameof(form.EscortStaffId), "Choose a current staff member as the escort.");
        }
        var clinical = await kit.ClinicalAllowedAsync(v, ct);
        var now = SchoolTime.Current.UtcNow;
        var me = await kit.MyProfileAsync(ct);
        var r = new ClinicHospitalReferral
        {
            VisitId = v.Id, StudentId = v.StudentId, Destination = destination, DestinationPhone = SaText.Clean(form.DestinationPhone, ClinicHospitalReferral.PhoneMaxLength),
            ReferredAt = now, ClinicianStaffId = kit.User.StaffId, ClinicianName = me?.StaffMember.FullName ?? kit.Actor() ?? "Not recorded", Transport = form.Transport,
            EscortStaffId = form.EscortStaffId, EscortName = escort, AmbulanceCalledAt = form.AmbulanceCalled ? now : null, GuardianContactedAt = form.GuardianContacted ? now : null,
            GuardianResponse = SaText.Clean(form.GuardianResponse, ClinicHospitalReferral.ShortMaxLength), CreatedBy = kit.Actor(), UpdatedBy = kit.Actor(),
        };
        // Clinical text is kept with the consent or the emergency basis; the operational referral is never blocked.
        if (clinical)
        {
            r.Reason = kit.Seal(SaText.Clean(form.Reason, ClinicHospitalReferral.TextMaxLength), ReferralsTable, nameof(r.Reason), r.RecordKey);
            r.EmergencyActions = kit.Seal(SaText.Clean(form.EmergencyActions, ClinicHospitalReferral.TextMaxLength), ReferralsTable, nameof(r.EmergencyActions), r.RecordKey);
            r.ClinicalSummary = kit.Seal(SaText.Clean(form.ClinicalSummary, ClinicHospitalReferral.TextMaxLength), ReferralsTable, nameof(r.ClinicalSummary), r.RecordKey);
        }
        Db.ClinicHospitalReferrals.Add(r);
        v.EscortStaffId = form.EscortStaffId ?? v.EscortStaffId;
        kit.SetStage(v, ClinicVisitStage.HospitalReferral, $"Referral to {destination}");
        if (form.AmbulanceCalled)
            Db.ClinicEmergencyActions.Add(new ClinicEmergencyAction { VisitId = v.Id, StudentId = v.StudentId, Kind = EmergencyActionKind.AmbulanceCalled, At = now, ByStaffId = kit.User.StaffId, By = kit.Actor() });
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.ReferralRecorded, $"Hospital referral recommended: {destination} · {ClinicDayLabels.Transport(form.Transport)} (not departed yet)");
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "A referral was just recorded by someone else. Reload the page."); }
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicHospitalReferral", r.Id, "Referral recommended", $"{v.Number} · {destination}");
        await Db.SaveChangesAsync(ct);
        await kit.Recorder.RecordAsync("ClinicHospitalReferral", r.Id, "Hospital referral", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        await notifications.PrepareForVisitAsync(v.Id, ClinicNotificationEvent.HospitalReferral, true, ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> ConfirmDepartureAsync(int referralId, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReferralManage, ct);
        var r = await Db.ClinicHospitalReferrals.Include(x => x.Visit).FirstOrDefaultAsync(x => x.Id == referralId, ct);
        if (r is null || r.Status != HospitalReferralStatus.Recommended) return ServiceResult.Fail("", "This referral is not waiting for departure.");
        if (!SaVersion.Expect(Db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var v = r.Visit;
        if (v.Status == ClinicVisitStatus.AwaitingPickup) return ServiceResult.Fail("", "A pickup request is open: ask Student Affairs to cancel it, then confirm the departure.");
        var now = SchoolTime.Current.UtcNow;
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        r.Status = HospitalReferralStatus.Departed;
        r.DepartedAt = now;
        r.DepartedConfirmedBy = kit.Actor();
        r.UpdatedBy = kit.Actor();
        // The student left: any bed is released for cleaning, and the visit closes with the referral as its outcome.
        var session = await Db.ClinicObservationSessions.Include(s => s.Bed).FirstOrDefaultAsync(s => s.VisitId == v.Id && s.EndedAt == null, ct);
        if (session is not null)
        {
            session.EndedAt = now;
            session.Decision = ObservationDecision.Emergency;
            session.Bed.Status = ClinicBedStatus.Cleaning;
        }
        if (v.IsOpen)
        {
            v.Status = ClinicVisitStatus.Closed;
            v.Disposition = r.Transport == ReferralTransport.Ambulance ? ClinicDisposition.Ambulance : ClinicDisposition.Referred;
            v.ReferralTarget = ClinicReferralTarget.Hospital;
            v.LeftAt = now;
            v.Location = ClinicVisitLocation.Assessment;
            v.DischargedAt = now;
            v.DischargedBy = kit.Actor();
            kit.SetStage(v, ClinicVisitStage.Completed, "Departed for hospital");
        }
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.ReferralRecorded, $"Departure for hospital confirmed at {ClinicDayKit.Time(now)} · visit closed");
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicHospitalReferral", r.Id, "Departed", v.Number);
        try
        {
            await Db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> CancelReferralAsync(int referralId, string? reason, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReferralManage, ct);
        var r = await Db.ClinicHospitalReferrals.Include(x => x.Visit).FirstOrDefaultAsync(x => x.Id == referralId, ct);
        if (r is null || r.Status != HospitalReferralStatus.Recommended) return ServiceResult.Fail("", "Only a referral that has not departed can be cancelled.");
        if (!SaVersion.Expect(Db, r, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var clean = SaText.Clean(reason, 300);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason the referral is cancelled.");
        r.Status = HospitalReferralStatus.Cancelled;
        r.CancelledReason = clean;
        r.UpdatedBy = kit.Actor();
        if (r.Visit.IsOpen && r.Visit.Stage == ClinicVisitStage.HospitalReferral) kit.SetStage(r.Visit, ClinicVisitStage.Treatment, "Referral cancelled");
        kit.Event(r.Visit, ClinicVisitEventKind.ReferralRecorded, "Hospital referral cancelled");
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicHospitalReferral", r.Id, "Cancelled", clean);
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(r.VisitId);
    }

    public async Task<ReferralPrint?> ReferralPrintAsync(int visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.ReferralManage, ct);
        var v = await Db.ClinicVisits.AsNoTracking().Include(x => x.Student).ThenInclude(s => s.SchoolClass).FirstOrDefaultAsync(x => x.Id == visitId, ct);
        if (v is null) return null;
        var clinical = await kit.ClinicalAllowedAsync(v, ct);
        var referral = await ReferralViewAsync(visitId, clinical, ct);
        if (referral is null || referral.Status == HospitalReferralStatus.Cancelled) return null;
        var today = SchoolTime.Current.Today;
        int? age = v.Student.BirthDate is { } b ? today.Year - b.Year - (today < b.AddYears(today.Year - b.Year) ? 1 : 0) : null;
        var allergies = clinical
            ? await Db.HealthConditions.AsNoTracking().Where(c => c.StudentId == v.StudentId && c.Active && c.Category == HealthConditionCategory.Allergy)
                .Select(c => c.AllergyClass == null ? c.Name : c.Name + " (" + c.AllergyClass + ")").ToListAsync(ct)
            : [];
        var vitals = clinical
            ? (await Db.ClinicVitalSigns.AsNoTracking().Where(x => x.VisitId == visitId && x.StruckAt == null).OrderBy(x => x.RecordedAt).ToListAsync(ct))
                .Select(x => new VitalsRow(x.Id, x.RecordedAt, x.TemperatureC, x.Systolic, x.Diastolic, x.Pulse, x.RespiratoryRate, x.SpO2, x.GlucoseMgDl, x.PainScore, x.By, null, null)).ToList()
            : [];
        var guardians = (await StudentRecordService.GuardianLinksAsync(Db, v.StudentId, ct))
            .Select(l => new VisitGuardian(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, l.CanPickUp, l.PickupRestricted, l.RestrictionNote, l.IsEmergencyContact)).ToList();
        await kit.Recorder.RecordAsync("ClinicHospitalReferral", referral.Id, "Referral document printed", SensitiveAccessAction.Export, v.StudentId, ct: ct);
        return new ReferralPrint(v.Number, v.Student.FullName, v.Student.SchoolClass?.Name, age, v.Student.StudentNumber, referral, await setup.ProfileAsync(ct), allergies, vitals, guardians,
            SchoolTime.Current.UtcNow, kit.Actor());
    }
}

// ============================================================================ follow-ups

public sealed record FollowUpRow(int Id, int StudentId, string StudentName, int? VisitId, string? VisitNumber, DateOnly DueOn, string? What, FollowUpSource Source, FollowUpStatus Status,
    DateTime? DoneAt, string? DoneBy, string? Outcome, string Version);

public interface IClinicFollowUpService
{
    Task<IReadOnlyList<FollowUpRow>> ListAsync(bool openOnly, CancellationToken ct = default);
    Task<ServiceResult> CompleteAsync(int id, FollowUpStatus status, string? outcome, string? version, CancellationToken ct = default);
}

public sealed class ClinicFollowUpService(ClinicDayKit kit) : IClinicFollowUpService
{
    private const string Table = "ClinicFollowUps";

    public async Task<IReadOnlyList<FollowUpRow>> ListAsync(bool openOnly, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.FollowUpsManage, ct);
        var q = kit.Db.ClinicFollowUps.AsNoTracking();
        if (openOnly) q = q.Where(f => f.Status == FollowUpStatus.Open);
        var rows = await q.OrderBy(f => f.Status).ThenBy(f => f.DueOn).Take(200)
            .Select(f => new { f, Name = f.Student.FullName, Number = f.Visit != null ? f.Visit.Number : null }).ToListAsync(ct);
        var result = new List<FollowUpRow>();
        foreach (var x in rows)
        {
            var allowed = (await HealthConsentGate.ClinicRecordsAsync(kit.Db, x.f.StudentId, ct)).IsValid
                || (x.f.VisitId is { } vid && await kit.Db.ClinicVisits.AnyAsync(v => v.Id == vid && v.EmergencyBasisAt != null, ct));
            result.Add(new FollowUpRow(x.f.Id, x.f.StudentId, x.Name, x.f.VisitId, x.Number, x.f.DueOn, allowed ? kit.Open(x.f.What, Table, nameof(x.f.What), x.f.RecordKey) : null,
                x.f.Source, x.f.Status, x.f.DoneAt, x.f.DoneBy, allowed ? kit.Open(x.f.Outcome, Table, nameof(x.f.Outcome), x.f.RecordKey) : null, SaVersion.Encode(x.f.RowVersion)));
        }
        await kit.Recorder.RecordAsync("ClinicFollowUp", 0, "Follow-ups", SensitiveAccessAction.View, null, ct: ct);
        return result;
    }

    public async Task<ServiceResult> CompleteAsync(int id, FollowUpStatus status, string? outcome, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.FollowUpsManage, ct);
        if (status is not (FollowUpStatus.Done or FollowUpStatus.Cancelled)) return ServiceResult.Fail("", "Choose done or cancelled.");
        var f = await kit.Db.ClinicFollowUps.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (f is null || f.Status != FollowUpStatus.Open) return ServiceResult.Fail("", "This follow-up is no longer open.");
        if (!SaVersion.Expect(kit.Db, f, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        var clean = SaText.Clean(outcome, ClinicFollowUp.TextMaxLength);
        if (clean is null) return ServiceResult.Fail("outcome", "Write the outcome (or why it is cancelled).");
        f.Status = status;
        f.DoneAt = SchoolTime.Current.UtcNow;
        f.DoneBy = kit.Actor();
        f.Outcome = kit.Seal(clean, Table, nameof(f.Outcome), f.RecordKey);
        f.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicFollowUp", f.Id, status == FollowUpStatus.Done ? "Follow-up done" : "Follow-up cancelled", null);
        try { await kit.Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { kit.Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        return ServiceResult.Ok(f.Id);
    }
}
