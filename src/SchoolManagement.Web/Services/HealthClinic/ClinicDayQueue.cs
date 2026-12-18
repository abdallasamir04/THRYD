using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ live queue

public sealed record QueueRow(int VisitId, string Number, int StudentId, string StudentName, string? ClassName, ClinicVisitStatus Status, ClinicVisitStage Stage,
    ClinicUrgency Urgency, DateTime ArrivedAt, DateTime? StageChangedAt, string? Nurse, string? Doctor, string? Bed, bool WaitingTooLong, string? PickupIssue,
    bool EmergencyOpen, bool ReferralPending, bool ObservationDue, string Version)
{
    public string Waiting => ClinicDayKit.Minutes(ArrivedAt);
    public string InStage => ClinicDayKit.Minutes(StageChangedAt ?? ArrivedAt);
}

public sealed class QueuePage
{
    public required IReadOnlyList<QueueRow> Rows { get; init; }
    public required IReadOnlyList<OnDutyPerson> OnDuty { get; init; }
    public required ClinicProfileView Clinic { get; init; }
    public bool CanManage { get; init; }
    public bool CanEmergency { get; init; }
    public IReadOnlyList<(int Id, string Name, ClinicStaffRole Role)> Assignable { get; init; } = [];
    public int WaitingAlertMinutes { get; init; }
}

/// <summary>The dashboard figures (no student's health details: names only on the parts that need BoardView).</summary>
public sealed class ClinicDashboard
{
    public required ClinicProfileView Clinic { get; init; }
    public int VisitsToday { get; init; }
    public int InClinicNow { get; init; }
    public int Waiting { get; init; }
    public int Emergencies { get; init; }
    public int Urgent { get; init; }
    public int WithNurse { get; init; }
    public int WithDoctor { get; init; }
    public int WaitingForDoctor { get; init; }
    public int InObservation { get; init; }
    public int BedsTotal { get; init; }
    public int BedsFree { get; init; }
    public int BedsCleaning { get; init; }
    public int AwaitingGuardian { get; init; }
    public int ReferralsPending { get; init; }
    public int ReturnedToClassToday { get; init; }
    public int SentHomeToday { get; init; }
    public int ReferredToday { get; init; }
    public int NotificationsFailed { get; init; }
    public int NotificationsPending { get; init; }
    public int MedicationAlerts { get; init; }
    public int LowStock { get; init; }
    public int ExpiringStock { get; init; }
    public int ExpiredStock { get; init; }
    public int FollowUpsDue { get; init; }
    public int EssentialOutOfService { get; init; }
    public string? AverageWait { get; init; }
    public required IReadOnlyList<OnDutyPerson> OnDuty { get; init; }
    public bool NoDoctorOnDuty => OnDuty.All(p => p.Role != ClinicStaffRole.Doctor);
    public bool NoNurseOnDuty => OnDuty.All(p => p.Role != ClinicStaffRole.Nurse);
    public IReadOnlyList<QueueRow> Queue { get; init; } = [];
    public IReadOnlyList<ClinicBedRow> Beds { get; init; } = [];
    public IReadOnlyList<string> Overdue { get; init; } = [];
    public bool ShowNames { get; init; }
}

public sealed record EmergencyActionRow(DateTime At, EmergencyActionKind Kind, string? Note, string? By);

public sealed class EmergencyPage
{
    public required int VisitId { get; init; }
    public required string Number { get; init; }
    public required string StudentName { get; init; }
    public string? ClassName { get; init; }
    public required ClinicUrgency Urgency { get; init; }
    public required ClinicVisitStage Stage { get; init; }
    public DateTime? DeclaredAt { get; init; }
    public string? DeclaredBy { get; init; }
    public string? Responsible { get; init; }
    public DateTime? ClosedAt { get; init; }
    public string? Review { get; init; }
    public DateTime? BasisAt { get; init; }
    public string? BasisBy { get; init; }
    public string? BasisReason { get; init; }
    public bool ConsentValid { get; init; }
    public required ClinicProfileView Clinic { get; init; }
    public required IReadOnlyList<EmergencyActionRow> Actions { get; init; }
    public required IReadOnlyList<VisitGuardian> Guardians { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Staff { get; init; }
    public bool CanManage { get; init; }
    public required string Version { get; init; }
    public bool HasReferral { get; init; }
}

public interface IClinicQueueService
{
    Task<QueuePage> QueueAsync(CancellationToken ct = default);
    Task<ClinicDashboard> DashboardAsync(CancellationToken ct = default);
    Task<ServiceResult> SetStageAsync(int visitId, ClinicVisitStage stage, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> SetUrgencyAsync(int visitId, ClinicUrgency urgency, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> AssignAsync(int visitId, int? nurseProfileId, int? doctorProfileId, string? version, CancellationToken ct = default);
    Task<EmergencyPage?> EmergencyAsync(int visitId, CancellationToken ct = default);
    Task<ServiceResult> DeclareEmergencyAsync(int visitId, int? responsibleStaffId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> AddEmergencyActionAsync(int visitId, EmergencyActionKind kind, string? note, CancellationToken ct = default);
    Task<ServiceResult> RecordEmergencyBasisAsync(int visitId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> CloseEmergencyAsync(int visitId, string? review, CancellationToken ct = default);
}

public sealed class ClinicQueueService(ClinicDayKit kit, IClinicSetupService setup, IClinicStaffService staff) : IClinicQueueService
{
    public const string RecordType = ClinicVisitService.RecordType;
    private const string Table = "ClinicVisits";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    private static readonly ClinicVisitStatus[] Open = [ClinicVisitStatus.EnRoute, ClinicVisitStatus.InClinic, ClinicVisitStatus.Observation, ClinicVisitStatus.AwaitingPickup];

    /// <summary>The steps staff can choose by hand. Observation, waiting for the guardian, referral and completion follow their own actions.</summary>
    public static readonly ClinicVisitStage[] ManualStages =
        [ClinicVisitStage.Waiting, ClinicVisitStage.NurseAssessment, ClinicVisitStage.WaitingForDoctor, ClinicVisitStage.WithDoctor, ClinicVisitStage.Treatment, ClinicVisitStage.ReadyForDischarge];

    private static readonly Dictionary<ClinicVisitStage, ClinicVisitStage[]> Allowed = new()
    {
        [ClinicVisitStage.Waiting] = [ClinicVisitStage.NurseAssessment, ClinicVisitStage.WaitingForDoctor, ClinicVisitStage.WithDoctor],
        [ClinicVisitStage.NurseAssessment] = [ClinicVisitStage.Waiting, ClinicVisitStage.WaitingForDoctor, ClinicVisitStage.Treatment, ClinicVisitStage.ReadyForDischarge],
        [ClinicVisitStage.WaitingForDoctor] = [ClinicVisitStage.NurseAssessment, ClinicVisitStage.WithDoctor, ClinicVisitStage.Treatment],
        [ClinicVisitStage.WithDoctor] = [ClinicVisitStage.WaitingForDoctor, ClinicVisitStage.Treatment, ClinicVisitStage.ReadyForDischarge],
        [ClinicVisitStage.Treatment] = [ClinicVisitStage.NurseAssessment, ClinicVisitStage.WaitingForDoctor, ClinicVisitStage.ReadyForDischarge],
        [ClinicVisitStage.ReadyForDischarge] = [ClinicVisitStage.Treatment, ClinicVisitStage.WaitingForDoctor],
        [ClinicVisitStage.WaitingForGuardian] = [ClinicVisitStage.Treatment, ClinicVisitStage.ReadyForDischarge],
    };

    /// <summary>Whether a hand-chosen step is allowed from the current one (an emergency may go to any manual step).</summary>
    public static bool CanMove(ClinicVisitStage from, ClinicVisitStage to, ClinicUrgency urgency) =>
        ManualStages.Contains(to) && from != to && from is not (ClinicVisitStage.Observation or ClinicVisitStage.HospitalReferral or ClinicVisitStage.Completed)
        && (urgency == ClinicUrgency.Emergency || (Allowed.TryGetValue(from, out var to2) && to2.Contains(to)));

    public async Task<QueuePage> QueueAsync(CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.BoardView, ct);
        var profile = await setup.ProfileAsync(ct);
        var rows = await RowsAsync(profile.Profile, ct);
        var canManage = await kit.Clinic.HasAsync(ClinicPermission.QueueManage, ct);
        var assignable = canManage
            ? (await Db.ClinicStaffProfiles.AsNoTracking().Where(p => p.IsActive && (p.Role == ClinicStaffRole.Nurse || p.Role == ClinicStaffRole.Doctor))
                .OrderBy(p => p.Role).ThenBy(p => p.StaffMember.FullName).Select(p => new { p.Id, p.StaffMember.FullName, p.Role }).ToListAsync(ct))
                .Select(p => (p.Id, p.FullName, p.Role)).ToList()
            : [];
        await kit.Recorder.RecordAsync("ClinicQueue", 0, "Clinic queue", SensitiveAccessAction.View, null, ct: ct);
        return new QueuePage
        {
            Rows = rows, OnDuty = await staff.OnDutyAsync(ct), Clinic = profile, CanManage = canManage,
            CanEmergency = await kit.Clinic.HasAsync(ClinicPermission.EmergencyManage, ct), Assignable = assignable, WaitingAlertMinutes = profile.Profile.WaitingAlertMinutes,
        };
    }

    private async Task<List<QueueRow>> RowsAsync(ClinicProfile profile, CancellationToken ct)
    {
        var now = SchoolTime.Current.UtcNow;
        var raw = await Db.ClinicVisits.AsNoTracking().Where(v => Open.Contains(v.Status))
            .Select(v => new
            {
                v.Id, v.Number, v.StudentId, Name = v.Student.FullName, Class = v.SchoolClass != null ? v.SchoolClass.Name : null, v.Status, v.Stage, v.Urgency, v.ArrivedAt,
                v.StageChangedAt, v.AssignedNurseName, v.AssignedDoctorName, v.PickupIssue, v.EmergencyDeclaredAt, v.EmergencyClosedAt, v.RowVersion,
                Obs = Db.ClinicObservationSessions.Where(s => s.VisitId == v.Id && s.EndedAt == null)
                    .Select(s => new { s.Bed.Label, s.IntervalMinutes, s.StartedAt, Last = Db.ClinicObservationReadings.Where(r => r.SessionId == s.Id).Max(r => (DateTime?)r.At) }).FirstOrDefault(),
                Referral = Db.ClinicHospitalReferrals.Any(r => r.VisitId == v.Id && r.Status == HospitalReferralStatus.Recommended),
            }).ToListAsync(ct);
        return raw.Select(v =>
            {
                var waitingStage = v.Stage is ClinicVisitStage.Waiting or ClinicVisitStage.WaitingForDoctor;
                var since = v.StageChangedAt ?? v.ArrivedAt;
                var obsDue = v.Obs is { } o && (now - (o.Last ?? o.StartedAt)).TotalMinutes >= o.IntervalMinutes;
                return new QueueRow(v.Id, v.Number, v.StudentId, v.Name, v.Class, v.Status, v.Stage, v.Urgency, v.ArrivedAt, v.StageChangedAt, v.AssignedNurseName, v.AssignedDoctorName,
                    v.Obs?.Label, waitingStage && (now - since).TotalMinutes >= profile.WaitingAlertMinutes, v.PickupIssue,
                    v.EmergencyDeclaredAt is not null && v.EmergencyClosedAt is null, v.Referral, obsDue, SaVersion.Encode(v.RowVersion));
            })
            .OrderByDescending(r => r.Urgency).ThenBy(r => r.ArrivedAt).ToList();
    }

    public async Task<ClinicDashboard> DashboardAsync(CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.OverviewView, ct);
        var profile = await setup.ProfileAsync(ct);
        var now = SchoolTime.Current.UtcNow;
        var today = SchoolTime.Current.Today;
        var start = SchoolTime.Current.StartOfDayUtc(today);
        var showNames = await kit.Clinic.HasAsync(ClinicPermission.BoardView, ct);
        var rows = await RowsAsync(profile.Profile, ct);
        var todays = await Db.ClinicVisits.AsNoTracking().Where(v => v.ArrivedAt >= start && v.Status != ClinicVisitStatus.Voided)
            .Select(v => new { v.Disposition, v.Status, v.ArrivedAt, v.Id }).ToListAsync(ct);
        var firstSeen = await Db.ClinicVisitStepLogs.AsNoTracking().Where(l => l.At >= start && l.Kind == ClinicStepKind.Stage && l.FromValue == (int)ClinicVisitStage.Waiting)
            .GroupBy(l => l.VisitId).Select(g => new { g.Key, At = g.Min(x => x.At) }).ToListAsync(ct);
        var waits = firstSeen.Join(todays, f => f.Key, v => v.Id, (f, v) => (f.At - v.ArrivedAt).TotalMinutes).ToList();
        var beds = await setup.BedsAsync(ct);
        var batches = await Db.ClinicStockBatches.AsNoTracking().Where(b => b.Balance > 0 && b.Medicine.IsActive)
            .Select(b => new { b.MedicineId, b.Balance, b.ExpiresOn, b.Medicine.MinimumStock }).ToListAsync(ct);
        var lowStock = batches.Where(b => b.ExpiresOn >= today).GroupBy(b => new { b.MedicineId, b.MinimumStock })
            .Count(g => g.Key.MinimumStock is { } min && g.Sum(b => b.Balance) < min);
        lowStock += await Db.ClinicMedicines.AsNoTracking().CountAsync(m => m.IsActive && m.MinimumStock > 0 && !Db.ClinicStockBatches.Any(b => b.MedicineId == m.Id && b.Balance > 0 && b.ExpiresOn >= today), ct);
        var overdue = new List<string>();
        foreach (var r in rows)
        {
            if (r.WaitingTooLong) overdue.Add($"{(showNames ? r.StudentName : r.Number)}: waiting {r.InStage} ({ClinicDayLabels.Stage(r.Stage)})");
            if (r.ObservationDue) overdue.Add($"{(showNames ? r.StudentName : r.Number)}: observation reading due ({r.Bed})");
            if (r.PickupIssue is not null) overdue.Add($"{(showNames ? r.StudentName : r.Number)}: pickup problem");
        }
        return new ClinicDashboard
        {
            Clinic = profile, VisitsToday = todays.Count, InClinicNow = rows.Count(r => r.Status != ClinicVisitStatus.EnRoute),
            Waiting = rows.Count(r => r.Stage == ClinicVisitStage.Waiting), Emergencies = rows.Count(r => r.Urgency == ClinicUrgency.Emergency),
            Urgent = rows.Count(r => r.Urgency == ClinicUrgency.Urgent), WithNurse = rows.Count(r => r.Stage == ClinicVisitStage.NurseAssessment),
            WithDoctor = rows.Count(r => r.Stage == ClinicVisitStage.WithDoctor), WaitingForDoctor = rows.Count(r => r.Stage == ClinicVisitStage.WaitingForDoctor),
            InObservation = rows.Count(r => r.Stage == ClinicVisitStage.Observation), BedsTotal = beds.Count(b => b.Status != ClinicBedStatus.OutOfService),
            BedsFree = beds.Count(b => b.Status == ClinicBedStatus.Free), BedsCleaning = beds.Count(b => b.Status == ClinicBedStatus.Cleaning),
            AwaitingGuardian = rows.Count(r => r.Stage == ClinicVisitStage.WaitingForGuardian || r.Status == ClinicVisitStatus.AwaitingPickup),
            ReferralsPending = rows.Count(r => r.ReferralPending),
            ReturnedToClassToday = todays.Count(v => v.Disposition == ClinicDisposition.ReturnedToClass),
            SentHomeToday = todays.Count(v => v.Disposition == ClinicDisposition.SentHome),
            ReferredToday = todays.Count(v => v.Disposition is ClinicDisposition.Referred or ClinicDisposition.Ambulance),
            NotificationsFailed = await Db.GuardianNotifications.CountAsync(n => n.Status == NotificationStatus.Failed && n.ManualContactAt == null, ct),
            NotificationsPending = await Db.GuardianNotifications.CountAsync(n => (n.Status == NotificationStatus.Pending || n.Status == NotificationStatus.Prepared) && n.ManualContactAt == null, ct),
            MedicationAlerts = await Db.ClinicAdverseReactions.CountAsync(r => r.ObservedAt >= start, ct)
                + await Db.MedicationErrorReports.CountAsync(e => e.ReportedAt >= start, ct),
            LowStock = lowStock,
            ExpiringStock = batches.Count(b => b.ExpiresOn >= today && b.ExpiresOn <= today.AddDays(30)),
            ExpiredStock = batches.Count(b => b.ExpiresOn < today),
            FollowUpsDue = await Db.ClinicFollowUps.CountAsync(f => f.Status == FollowUpStatus.Open && f.DueOn <= today, ct),
            EssentialOutOfService = await Db.ClinicFacilities.CountAsync(f => f.ArchivedAt == null && f.IsEssential && f.Condition == ClinicEquipmentCondition.OutOfService, ct),
            AverageWait = waits.Count == 0 ? null : $"{Math.Round(waits.Average()):0} min",
            OnDuty = await staff.OnDutyAsync(ct), Queue = showNames ? rows : [], Beds = showNames ? beds : [], Overdue = overdue, ShowNames = showNames,
        };
    }

    public async Task<ServiceResult> SetStageAsync(int visitId, ClinicVisitStage stage, string? reason, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.QueueManage, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!SaVersion.Expect(Db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        if (v.Status == ClinicVisitStatus.EnRoute) return ServiceResult.Fail("", "The student has not arrived yet: record the arrival on the visit first.");
        if (v.Status == ClinicVisitStatus.AwaitingPickup) return ServiceResult.Fail("", "The student is waiting for pickup through Student Affairs: the queue step follows the pickup.");
        if (!CanMove(v.Stage, stage, v.Urgency))
            return ServiceResult.Fail("", stage switch
            {
                ClinicVisitStage.Observation => "Observation starts when a bed is assigned (Observation & beds).",
                ClinicVisitStage.WaitingForGuardian => "Waiting for the guardian starts from Discharge → Guardian collection.",
                ClinicVisitStage.HospitalReferral => "A hospital referral is recorded on Discharge → Hospital referral.",
                ClinicVisitStage.Completed => "A visit is completed by discharging the student.",
                _ => $"The visit cannot move from \"{ClinicDayLabels.Stage(v.Stage)}\" to \"{ClinicDayLabels.Stage(stage)}\".",
            });
        var clean = SaText.Clean(reason, ClinicVisitStepLog.ReasonMaxLength);
        var from = v.Stage;
        kit.SetStage(v, stage, clean);
        if (stage == ClinicVisitStage.NurseAssessment && v.AssignedNurseStaffId is null && await kit.MyProfileAsync(ct) is { Role: ClinicStaffRole.Nurse } me)
        {
            v.AssignedNurseStaffId = me.StaffMemberId;
            v.AssignedNurseName = me.StaffMember.FullName;
            kit.Step(v, ClinicStepKind.NurseAssigned, null, me.StaffMemberId, "Took the assessment");
        }
        if (stage == ClinicVisitStage.WithDoctor && v.AssignedDoctorStaffId is null && await kit.MyProfileAsync(ct) is { Role: ClinicStaffRole.Doctor } doc)
        {
            v.AssignedDoctorStaffId = doc.StaffMemberId;
            v.AssignedDoctorName = doc.StaffMember.FullName;
            kit.Step(v, ClinicStepKind.DoctorAssigned, null, doc.StaffMemberId, "Took the consultation");
        }
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.QueueChanged, $"Queue: {ClinicDayLabels.Stage(from)} → {ClinicDayLabels.Stage(stage)}");
        return await SaveAsync(v, ct);
    }

    private async Task<ServiceResult> SaveAsync(ClinicVisit v, CancellationToken ct)
    {
        try { await Db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", SaVersion.StaleMessage); }
        catch (DbUpdateException) { Db.ChangeTracker.Clear(); return ServiceResult.Fail("", "This change could not be saved. Reload the page and try again."); }
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> SetUrgencyAsync(int visitId, ClinicUrgency urgency, string? reason, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.QueueManage, ClinicPermission.AssessmentRecord, ClinicPermission.EmergencyManage);
        if (!Enum.IsDefined(urgency)) return ServiceResult.Fail("urgency", "Choose the urgency.");
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!SaVersion.Expect(Db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        if (v.Urgency == urgency) return ServiceResult.Ok(v.Id);
        var clean = SaText.Clean(reason, ClinicVisitStepLog.ReasonMaxLength);
        // Raising to an emergency never waits for typing: a reason is required only to lower the urgency.
        if (urgency < v.Urgency && clean is null) return ServiceResult.Fail("reason", "Give the reason the urgency is lowered.");
        var from = v.Urgency;
        kit.SetUrgency(v, urgency, clean);
        if (urgency == ClinicUrgency.Emergency && v.EmergencyDeclaredAt is null)
        {
            v.EmergencyDeclaredAt = SchoolTime.Current.UtcNow;
            v.EmergencyDeclaredBy = kit.Actor();
            kit.Event(v, ClinicVisitEventKind.EmergencyDeclared, "Emergency declared");
        }
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.QueueChanged, $"Urgency: {ClinicDayLabels.Urgency(from)} → {ClinicDayLabels.Urgency(urgency)}");
        return await SaveAsync(v, ct);
    }

    public async Task<ServiceResult> AssignAsync(int visitId, int? nurseProfileId, int? doctorProfileId, string? version, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.QueueManage, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (!SaVersion.Expect(Db, v, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        async Task<(int StaffId, string Name)?> PickAsync(int? id, ClinicStaffRole role)
        {
            if (id is not { } pid) return null;
            var p = await Db.ClinicStaffProfiles.AsNoTracking().Where(x => x.Id == pid && x.IsActive && x.Role == role)
                .Select(x => new { x.StaffMemberId, x.StaffMember.FullName }).FirstOrDefaultAsync(ct);
            return p is null ? (-1, "") : (p.StaffMemberId, p.FullName);
        }
        var nurse = await PickAsync(nurseProfileId, ClinicStaffRole.Nurse);
        var doctor = await PickAsync(doctorProfileId, ClinicStaffRole.Doctor);
        if (nurse is { StaffId: -1 }) return ServiceResult.Fail("nurseProfileId", "Choose an active nurse.");
        if (doctor is { StaffId: -1 }) return ServiceResult.Fail("doctorProfileId", "Choose an active doctor.");
        if (nurse is { } n && n.StaffId != v.AssignedNurseStaffId)
        {
            kit.Step(v, ClinicStepKind.NurseAssigned, v.AssignedNurseStaffId, n.StaffId, null);
            v.AssignedNurseStaffId = n.StaffId;
            v.AssignedNurseName = n.Name;
        }
        if (doctor is { } d && d.StaffId != v.AssignedDoctorStaffId)
        {
            kit.Step(v, ClinicStepKind.DoctorAssigned, v.AssignedDoctorStaffId, d.StaffId, null);
            v.AssignedDoctorStaffId = d.StaffId;
            v.AssignedDoctorName = d.Name;
        }
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.QueueChanged, $"Assigned · nurse: {v.AssignedNurseName ?? "none"} · doctor: {v.AssignedDoctorName ?? "none"}");
        return await SaveAsync(v, ct);
    }

    // ------------------------------------------------------------------ emergency

    public async Task<EmergencyPage?> EmergencyAsync(int visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.EmergencyManage, ClinicPermission.BoardView);
        var v = await Db.ClinicVisits.AsNoTracking().Include(x => x.Student).ThenInclude(s => s.SchoolClass).FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return null;
        var actions = (await Db.ClinicEmergencyActions.AsNoTracking().Where(a => a.VisitId == visitId).OrderBy(a => a.At).ToListAsync(ct))
            .Select(a => new EmergencyActionRow(a.At, a.Kind, kit.Open(a.Note, "ClinicEmergencyActions", nameof(a.Note), a.RecordKey), a.By)).ToList();
        var guardians = (await StudentRecordService.GuardianLinksAsync(Db, v.StudentId, ct))
            .OrderByDescending(l => l.IsEmergencyContact).ThenBy(l => l.EmergencyOrder ?? 99)
            .Select(l => new VisitGuardian(l.GuardianId, l.FullName, l.RelationshipLabel, l.Phone, l.CanPickUp, l.PickupRestricted, l.RestrictionNote, l.IsEmergencyContact)).ToList();
        var consent = (await HealthConsentGate.ClinicRecordsAsync(Db, v.StudentId, ct)).IsValid;
        var canManage = await kit.Clinic.HasAsync(ClinicPermission.EmergencyManage, ct);
        await kit.Recorder.RecordAsync(RecordType, v.Id, "Emergency panel", SensitiveAccessAction.View, v.StudentId, ct: ct);
        return new EmergencyPage
        {
            VisitId = v.Id, Number = v.Number, StudentName = v.Student.FullName, ClassName = v.Student.SchoolClass?.Name, Urgency = v.Urgency, Stage = v.Stage,
            DeclaredAt = v.EmergencyDeclaredAt, DeclaredBy = v.EmergencyDeclaredBy, Responsible = v.EmergencyResponsibleName, ClosedAt = v.EmergencyClosedAt,
            Review = canManage && (consent || v.EmergencyBasisAt is not null) ? kit.Open(v.EmergencyReview, Table, nameof(v.EmergencyReview), v.RecordKey) : null,
            BasisAt = v.EmergencyBasisAt, BasisBy = v.EmergencyBasisBy, BasisReason = v.EmergencyBasisReason, ConsentValid = consent,
            Clinic = await setup.ProfileAsync(ct), Actions = actions, Guardians = guardians, CanManage = canManage, Version = SaVersion.Encode(v.RowVersion),
            Staff = canManage ? (await Db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct))
                .Select(s => (s.Id, s.FullName)).ToList() : [],
            HasReferral = await Db.ClinicHospitalReferrals.AnyAsync(r => r.VisitId == v.Id && r.Status != HospitalReferralStatus.Cancelled, ct),
        };
    }

    public async Task<ServiceResult> DeclareEmergencyAsync(int visitId, int? responsibleStaffId, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.EmergencyManage, ClinicPermission.QueueManage);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        var now = SchoolTime.Current.UtcNow;
        kit.SetUrgency(v, ClinicUrgency.Emergency, SaText.Clean(reason, ClinicVisitStepLog.ReasonMaxLength) ?? "Emergency declared");
        if (v.EmergencyDeclaredAt is null || v.EmergencyClosedAt is not null)
        {
            v.EmergencyDeclaredAt = now;
            v.EmergencyDeclaredBy = kit.Actor();
            v.EmergencyClosedAt = null;
            v.EmergencyClosedBy = null;
            kit.Event(v, ClinicVisitEventKind.EmergencyDeclared, "Emergency declared");
        }
        if (responsibleStaffId is { } rid)
        {
            var name = await Db.StaffMembers.AsNoTracking().Where(s => s.Id == rid && s.ArchivedAt == null).Select(s => s.FullName).FirstOrDefaultAsync(ct);
            if (name is null) return ServiceResult.Fail("responsibleStaffId", "Choose a current staff member.");
            v.EmergencyResponsibleStaffId = rid;
            v.EmergencyResponsibleName = name;
            AddAction(v, EmergencyActionKind.ResponsibleAssigned, $"Responsible: {name}");
        }
        v.UpdatedBy = kit.Actor();
        var r = await SaveAsync(v, ct);
        if (r.Succeeded) kit.Activity.Add(ErpModule.HealthClinic, RecordType, v.Id, "Emergency declared", v.Number);
        if (r.Succeeded) await Db.SaveChangesAsync(ct);
        return r;
    }

    private void AddAction(ClinicVisit v, EmergencyActionKind kind, string? note)
    {
        var a = new ClinicEmergencyAction { VisitId = v.Id, StudentId = v.StudentId, Kind = kind, At = SchoolTime.Current.UtcNow, ByStaffId = kit.User.StaffId, By = kit.Actor() };
        a.Note = kit.Seal(note, "ClinicEmergencyActions", nameof(a.Note), a.RecordKey);
        Db.ClinicEmergencyActions.Add(a);
    }

    public async Task<ServiceResult> AddEmergencyActionAsync(int visitId, EmergencyActionKind kind, string? note, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.EmergencyManage, ct);
        if (!Enum.IsDefined(kind)) return ServiceResult.Fail("kind", "Choose the action.");
        var v = await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.EmergencyDeclaredAt is null) return ServiceResult.Fail("", "Declare the emergency first.");
        var clean = SaText.Clean(note, ClinicEmergencyAction.NoteMaxLength);
        // The note can be clinical: kept only with the consent or the emergency basis.
        if (clean is not null && !await kit.ClinicalAllowedAsync(v, ct)) clean = null;
        AddAction(v, kind, clean);
        kit.Event(v, ClinicVisitEventKind.EmergencyAction, ClinicDayLabels.EmergencyAction(kind));
        await Db.SaveChangesAsync(ct);
        await kit.Recorder.RecordAsync(RecordType, v.Id, "Emergency action", SensitiveAccessAction.Edit, v.StudentId, ct: ct);
        return ServiceResult.Ok(v.Id);
    }

    public async Task<ServiceResult> RecordEmergencyBasisAsync(int visitId, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.EmergencyManage, ct);
        var v = await kit.OpenVisitAsync(visitId, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.Urgency != ClinicUrgency.Emergency || v.EmergencyDeclaredAt is null || v.EmergencyClosedAt is not null)
            return ServiceResult.Fail("", "The emergency basis is available only during a declared emergency.");
        if (v.EmergencyBasisAt is not null) return ServiceResult.Ok(v.Id);
        var clean = SaText.Clean(reason, ClinicVisit.NoteMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Say why clinical information must be recorded now without a consent (the student's vital interest).");
        v.EmergencyBasisAt = SchoolTime.Current.UtcNow;
        v.EmergencyBasisBy = kit.Actor();
        v.EmergencyBasisReason = clean;
        v.RecordedWithoutConsent = false;
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.EmergencyAction, "Emergency basis recorded: clinical recording enabled for this visit");
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, v.Id, "Emergency basis recorded", v.Number);
        var r = await SaveAsync(v, ct);
        if (r.Succeeded) await kit.Recorder.RecordAsync(RecordType, v.Id, "Emergency basis", SensitiveAccessAction.Edit, v.StudentId, reason: clean, ct: ct);
        return r;
    }

    public async Task<ServiceResult> CloseEmergencyAsync(int visitId, string? review, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.EmergencyManage, ct);
        var v = await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided, ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (v.EmergencyDeclaredAt is null || v.EmergencyClosedAt is not null) return ServiceResult.Fail("", "There is no open emergency on this visit.");
        var clean = SaText.Clean(review, ClinicProfile.TextMaxLength);
        if (clean is null) return ServiceResult.Fail("review", "Write the short review of the emergency (what happened, what went well, what to improve).");
        v.EmergencyClosedAt = SchoolTime.Current.UtcNow;
        v.EmergencyClosedBy = kit.Actor();
        if (await kit.ClinicalAllowedAsync(v, ct)) v.EmergencyReview = kit.Seal(clean, Table, nameof(v.EmergencyReview), v.RecordKey);
        v.UpdatedBy = kit.Actor();
        kit.Event(v, ClinicVisitEventKind.EmergencyAction, "Emergency completed and reviewed");
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, v.Id, "Emergency closed", v.Number);
        return await SaveAsync(v, ct);
    }
}
