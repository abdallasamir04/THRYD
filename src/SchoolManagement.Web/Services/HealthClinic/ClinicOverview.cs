using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>Today's clinic figures for the Overview (blueprint HC-104, MVP subset; access matrix "Overview counts (S0)").</summary>
public sealed record ClinicOverviewCounts(int InClinicNow, int AwaitingPickup, int VisitsToday, int DosesDue, int DosesRecorded, int ErrorsOpen, int InjuriesToReview,
    int CertificatesToReview);

/// <summary>
/// Counts only: no student, class, complaint, medicine or condition is named, so the figures are S0 and carry no access-log
/// row. The caller checks <see cref="ClinicPermission.OverviewView"/>. Doses due are today's scheduled times on active,
/// non-PRN orders; a dose counts as recorded once any outcome is recorded for that time.
/// </summary>
public static class ClinicOverview
{
    private static readonly ClinicVisitStatus[] Open = [ClinicVisitStatus.EnRoute, ClinicVisitStatus.InClinic, ClinicVisitStatus.Observation, ClinicVisitStatus.AwaitingPickup];

    public static async Task<ClinicOverviewCounts> CountsAsync(SchoolDbContext db, CancellationToken ct = default)
    {
        var today = SchoolTime.Current.Today;
        var start = SchoolTime.Current.StartOfDayUtc(today);
        var end = SchoolTime.Current.StartOfDayUtc(today.AddDays(1));
        // A visit whose return to class was confirmed is no longer "in the clinic" (blueprint §C.4), though it stays open to be closed.
        var open = await db.ClinicVisits.AsNoTracking().Where(v => Open.Contains(v.Status) && v.ReturnConfirmedAt == null).GroupBy(v => v.Status == ClinicVisitStatus.AwaitingPickup)
            .Select(g => new { Pickup = g.Key, N = g.Count() }).ToListAsync(ct);
        var visitsToday = await db.ClinicVisits.AsNoTracking().CountAsync(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.Status != ClinicVisitStatus.Voided, ct);

        var schedules = await db.MedicationAuthorizations.AsNoTracking()
            .Where(o => o.Status == MedicationAuthorizationStatus.Active && !o.IsPrn && o.StartDate <= today && o.EndDate >= today)
            .Select(o => o.ScheduleTimes).ToListAsync(ct);
        var due = schedules.Sum(s => ClinicMedicationService.ParseSchedule(s).Count);
        var dayStart = today.ToDateTime(TimeOnly.MinValue);
        var recorded = await db.MedicationAdministrations.AsNoTracking()
            .Where(a => a.AuthorizationId != null && a.CorrectsId == null && a.ScheduledFor >= dayStart && a.ScheduledFor < dayStart.AddDays(1)
                && a.Authorization!.Status == MedicationAuthorizationStatus.Active && !a.Authorization.IsPrn)
            .Select(a => new { a.AuthorizationId, a.ScheduledFor }).Distinct().CountAsync(ct);

        return new ClinicOverviewCounts(
            InClinicNow: open.Where(x => !x.Pickup).Sum(x => x.N),
            AwaitingPickup: open.Where(x => x.Pickup).Sum(x => x.N),
            VisitsToday: visitsToday,
            DosesDue: due,
            DosesRecorded: Math.Min(recorded, due),
            ErrorsOpen: await db.MedicationErrorReports.AsNoTracking().CountAsync(e => e.Status == MedicationErrorStatus.Open || e.Status == MedicationErrorStatus.UnderReview, ct),
            InjuriesToReview: await db.InjuryReports.AsNoTracking().CountAsync(r => r.Status == InjuryReportStatus.Submitted, ct),
            CertificatesToReview: await db.SickLeaveCertificates.AsNoTracking().CountAsync(c => c.Status == SickLeaveStatus.Received, ct));
    }
}
