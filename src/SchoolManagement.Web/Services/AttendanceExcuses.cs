using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services;

public static class AttendanceExcuseLabels
{
    public static string Status(AttendanceExcuseStatus s) => s switch
    {
        AttendanceExcuseStatus.Pending => "Waiting for Attendance approval",
        AttendanceExcuseStatus.Approved => "Approved",
        AttendanceExcuseStatus.Rejected => "Rejected",
        AttendanceExcuseStatus.Revoked => "Revoked",
        _ => "Not recorded",
    };

    public static string Reason(AttendanceExcuseReason r) => r switch
    {
        AttendanceExcuseReason.MedicalCertificate => "Medical certificate",
        AttendanceExcuseReason.ClinicSentHome => "Sent home by the clinic",
        AttendanceExcuseReason.CommunicableExclusion => "Health exclusion",
        _ => "Other",
    };
}

public sealed record AttendanceExcuseRow(int Id, int StudentId, string StudentName, string? ClassName, DateOnly FromDate, DateOnly ToDate, AttendanceExcuseReason Reason,
    string ReferenceNumber, AttendanceExcuseStatus Status, DateTime CreatedAt, string? DecidedBy, string? Note, string Version);

public interface IAttendanceExcuseService
{
    Task<IReadOnlyList<AttendanceExcuseRow>> ListAsync(AttendanceExcuseStatus? status, CancellationToken ct = default);
    Task<ServiceResult> DecideAsync(int id, bool approve, string? note, string? version, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(int id, string? reason, string? version, CancellationToken ct = default);
}

/// <summary>
/// Attendance excuses (blueprint D3; Attendance owns them). O6, decided by the owner (15 Dec 2026): the verified Super Admin lists,
/// approves, rejects and revokes them, and Health &amp; Clinic → Settings → Workflows can make an accepted certificate approve its
/// excuse at once (<c>ClinicSickLeaveService.DecideAsync</c>); the Super Admin can still revoke such an excuse here. Approval never edits an arrival or lesson record: an approved
/// excuse only stops its days from counting towards a consecutive-absence alert (and clears an alert they completed). The
/// excuse shows the supporting reference number only; Attendance never opens the medical evidence.
/// </summary>
public sealed class AttendanceExcuseService(SchoolDbContext db, ICurrentUser user, IAttendanceAlertService alerts) : IAttendanceExcuseService
{
    public const string Restricted = "Attendance excuses are reviewed by the Super Admin. Health & Clinic → Settings → Workflows can make an accepted medical certificate approve its excuse directly.";

    private void Ensure()
    {
        if (!user.IsVerified || !user.IsSuperAdmin) throw new ModuleAccessDeniedException(Restricted);
    }

    public async Task<IReadOnlyList<AttendanceExcuseRow>> ListAsync(AttendanceExcuseStatus? status, CancellationToken ct = default)
    {
        Ensure();
        var q = db.AttendanceExcuses.AsNoTracking();
        if (status is { } s) q = q.Where(e => e.Status == s);
        var rows = await q.OrderBy(e => e.Status).ThenByDescending(e => e.CreatedAt).Take(300)
            .Select(e => new { e, Name = e.Student.FullName, Class = e.Student.SchoolClass != null ? e.Student.SchoolClass.Name : null }).ToListAsync(ct);
        return rows.Select(r => new AttendanceExcuseRow(r.e.Id, r.e.StudentId, r.Name, r.Class, r.e.FromDate, r.e.ToDate, r.e.ReasonCategory, r.e.SupportingReferenceNumber,
            r.e.Status, r.e.CreatedAt, r.e.DecidedBy ?? r.e.RevokedBy, r.e.RevokedReason ?? r.e.DecisionNote, SaVersion.Encode(r.e.RowVersion))).ToList();
    }

    public async Task<ServiceResult> DecideAsync(int id, bool approve, string? note, string? version, CancellationToken ct = default)
    {
        Ensure();
        var e = await db.AttendanceExcuses.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ServiceResult.Fail("", "This excuse no longer exists.");
        if (e.Status != AttendanceExcuseStatus.Pending) return ServiceResult.Fail("", "This excuse was already decided.");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this excuse. Reload the page.");
        var clean = SaText.Clean(note, AttendanceExcuse.NoteMaxLength);
        if (!approve && clean is null) return ServiceResult.Fail("note", "Give the reason the excuse is rejected.");
        e.Status = approve ? AttendanceExcuseStatus.Approved : AttendanceExcuseStatus.Rejected;
        e.DecidedAt = SchoolTime.Current.UtcNow;
        e.DecidedBy = ModuleActivityLog.Cut(user.AccountName(), AttendanceExcuse.ActorMaxLength);
        e.DecidedByStaffId = user.StaffId;
        e.DecisionNote = clean;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Someone else changed this excuse. Reload the page."); }
        if (approve) await alerts.SyncStudentDayAsync(e.StudentId, e.FromDate, ct);
        return ServiceResult.Ok(e.Id);
    }

    public async Task<ServiceResult> RevokeAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        Ensure();
        var e = await db.AttendanceExcuses.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ServiceResult.Fail("", "This excuse no longer exists.");
        if (e.Status != AttendanceExcuseStatus.Approved) return ServiceResult.Fail("", "Only an approved excuse can be revoked.");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, version)) return ServiceResult.Fail("", "Someone else changed this excuse. Reload the page.");
        var clean = SaText.Clean(reason, AttendanceExcuse.NoteMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason.");
        e.Status = AttendanceExcuseStatus.Revoked;
        e.RevokedAt = SchoolTime.Current.UtcNow;
        e.RevokedBy = ModuleActivityLog.Cut(user.AccountName(), AttendanceExcuse.ActorMaxLength);
        e.RevokedReason = clean;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", "Someone else changed this excuse. Reload the page."); }
        await alerts.SyncStudentDayAsync(e.StudentId, e.FromDate, ct);   // an alert the excuse had cleared comes back
        return ServiceResult.Ok(e.Id);
    }
}

/// <summary>
/// The label "Absent (excused – medical)" (blueprint D3, §7 F.4): the days of a student's approved attendance excuses, for pages
/// that show a student's own day records. A label only: arrival records stay Absent. Empty while Health &amp; Clinic is off
/// (excuses come only from the clinic), so those pages read exactly what they read before.
/// </summary>
public interface IAttendanceExcuseLabels
{
    public const string ExcusedMedical = "Absent (excused – medical)";
    Task<IReadOnlySet<DateOnly>> ExcusedDaysAsync(int studentId, CancellationToken ct = default);
}

public sealed class AttendanceExcuseDays(SchoolDbContext db, Microsoft.Extensions.Options.IOptionsMonitor<HealthClinic.HealthClinicOptions> clinic) : IAttendanceExcuseLabels
{
    public async Task<IReadOnlySet<DateOnly>> ExcusedDaysAsync(int studentId, CancellationToken ct = default)
    {
        var days = new HashSet<DateOnly>();
        if (!clinic.CurrentValue.Enabled) return days;
        var ranges = await db.AttendanceExcuses.AsNoTracking().Where(e => e.StudentId == studentId && e.Status == AttendanceExcuseStatus.Approved)
            .Select(e => new { e.FromDate, e.ToDate }).ToListAsync(ct);
        foreach (var r in ranges)
            for (var d = r.FromDate; d <= r.ToDate && days.Count < 4000; d = d.AddDays(1)) days.Add(d);
        return days;
    }
}
