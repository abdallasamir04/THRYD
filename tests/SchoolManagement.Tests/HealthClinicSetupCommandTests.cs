using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.HealthClinic;
using Xunit;

namespace SchoolManagement.Tests;

/// <summary>
/// "clinic-setup": previews without writing; with --apply creates the profile from the timetable (days, hours ± 30 minutes,
/// ambulance 123) and the location from the single Nurse room; never overwrites; invents nothing a person must supply.
/// Runs inside a transaction that is rolled back, so the shared test database keeps its own clinic setup.
/// </summary>
[Collection("db")]
public sealed class HealthClinicSetupCommandTests(DbFixture fx)
{
    [Fact]
    public async Task Clinic_setup_previews_then_configures_from_the_timetable_once_and_never_overwrites()
    {
        await using var db = fx.NewContext();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.ClinicProfiles.ExecuteDeleteAsync();
        await db.Settings.Where(s => s.Key == ClinicSettingsService.AreaKey).ExecuteDeleteAsync();
        var rooms = await db.FloorAreas.Where(a => a.IsActive && a.Kind == FloorAreaKind.Facility && a.FacilityType == FacilityType.NurseRoom).Select(a => a.Id).ToListAsync();
        var lessons = await db.TimetableAssignments.Where(a => a.EndedOn == null && a.TimeSlot.StartTime != null && a.TimeSlot.EndTime != null)
            .Select(a => new { a.Day, Start = a.TimeSlot.StartTime!.Value, End = a.TimeSlot.EndTime!.Value }).ToListAsync();
        var activityBefore = await db.ModuleActivities.CountAsync();

        var preview = await new ClinicSetupDefaults(db).RunAsync(apply: false);
        Assert.Contains(preview.Lines, l => l.Contains("preview", StringComparison.Ordinal));
        db.ChangeTracker.Clear();
        Assert.False(await db.ClinicProfiles.AnyAsync());
        Assert.False(await db.Settings.AnyAsync(s => s.Key == ClinicSettingsService.AreaKey));
        Assert.Equal(activityBefore, await db.ModuleActivities.CountAsync());

        var applied = await new ClinicSetupDefaults(db).RunAsync(apply: true);
        db.ChangeTracker.Clear();
        var p = await db.ClinicProfiles.SingleAsync();
        Assert.Equal("123", p.AmbulanceNumber);
        Assert.Equal(ClinicSetupDefaults.Actor, p.CreatedBy);
        if (lessons.Count > 0)
        {
            Assert.Equal(lessons.Select(l => (int)l.Day).Distinct().Aggregate(0, (acc, d) => acc | (1 << d)), p.WorkingDays);
            Assert.Equal(lessons.Min(l => l.Start).Add(TimeSpan.FromMinutes(-30)), p.OpensAt);
            Assert.Equal(lessons.Max(l => l.End).Add(TimeSpan.FromMinutes(30)), p.ClosesAt);
        }
        else Assert.True(p.WorkingDays == 0 && p.OpensAt is null && p.ClosesAt is null);
        // Nothing a person supplies is filled in.
        Assert.Null(p.EmergencyContactName); Assert.Null(p.EmergencyContactPhone); Assert.Null(p.NearestHospital); Assert.Null(p.EmergencyProcedure); Assert.Null(p.Phone);
        var area = await db.Settings.Where(s => s.Key == ClinicSettingsService.AreaKey).Select(s => s.Value).FirstOrDefaultAsync();
        if (rooms.Count == 1) Assert.Equal(rooms[0].ToString(System.Globalization.CultureInfo.InvariantCulture), area);
        else Assert.Null(area);
        Assert.True(applied.ProfileCreated);
        Assert.True(await db.ModuleActivities.CountAsync() > activityBefore);

        // A second run, and a run after the school edits the profile, change nothing.
        p.OpensAt = new TimeOnly(7, 0);
        await db.SaveChangesAsync();
        var again = await new ClinicSetupDefaults(db).RunAsync(apply: true);
        db.ChangeTracker.Clear();
        Assert.False(again.ProfileCreated);
        Assert.Equal(new TimeOnly(7, 0), (await db.ClinicProfiles.SingleAsync()).OpensAt);
        Assert.Contains(again.Lines, l => l == "Nothing to save.");

        await tx.RollbackAsync();
    }
}
