using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// "clinic-setup [--apply]": the clinic's starting configuration taken from facts already in THRYD, never invented. Without
/// --apply it only prints what it would do. It never overwrites anything already configured:
/// <list type="bullet">
/// <item>the clinic location: the school's single active Floor Management area of type Nurse room, when exactly one exists and none is chosen;</item>
/// <item>the clinic profile (only when none exists): working days = the days the official timetable has lessons; hours = from 30 minutes
/// before the first lesson to 30 minutes after the last (a school-operational default, editable on Setup); the national ambulance
/// number 123; observation every 15 minutes and a waiting alert after 15 minutes (the application's defaults).</item>
/// </list>
/// It sets nothing a person must supply: beds, equipment, staff, credentials, contacts, the emergency procedure, alert ranges,
/// medicines, doses, stock and message providers stay open on Settings → Readiness.
/// </summary>
public static class ClinicSetupCommand
{
    public const string Name = "clinic-setup";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        using var scope = app.Services.CreateScope();
        var r = await new ClinicSetupDefaults(scope.ServiceProvider.GetRequiredService<SchoolDbContext>()).RunAsync(args.Contains("--apply"));
        foreach (var line in r.Lines) Console.WriteLine(line);
        return 0;
    }
}

public sealed class ClinicSetupReport
{
    public List<string> Lines { get; } = [];
    public bool AreaSet { get; set; }
    public bool ProfileCreated { get; set; }
}

public sealed class ClinicSetupDefaults(SchoolDbContext db)
{
    public const string Actor = "clinic-setup (THRYD rollout)";
    public const string NationalAmbulance = "123";
    public static readonly TimeSpan Margin = TimeSpan.FromMinutes(30);

    public async Task<ClinicSetupReport> RunAsync(bool apply, CancellationToken ct = default)
    {
        var r = new ClinicSetupReport();
        r.Lines.Add($"Database: {db.Database.GetDbConnection().Database} · mode: {(apply ? "APPLY" : "preview (nothing is written; add --apply)")}");
        var now = SchoolTime.Current.UtcNow;

        // 1. Location.
        var areaSetting = await db.Settings.FirstOrDefaultAsync(s => s.Key == ClinicSettingsService.AreaKey, ct);
        if (!string.IsNullOrWhiteSpace(areaSetting?.Value)) r.Lines.Add($"Location: already chosen (area {areaSetting.Value}); unchanged.");
        else
        {
            var rooms = await db.FloorAreas.AsNoTracking()
                .Where(a => a.IsActive && a.Kind == FloorAreaKind.Facility && a.FacilityType == FacilityType.NurseRoom)
                .Select(a => new { a.Id, a.Name, Floor = a.Floor.Name }).ToListAsync(ct);
            if (rooms.Count != 1) r.Lines.Add($"Location: {rooms.Count} active Nurse room areas; not chosen automatically (choose one on Settings).");
            else
            {
                var room = rooms[0];
                r.Lines.Add($"Location: Floor Management area #{room.Id} \"{room.Name}\" ({room.Floor}).");
                if (apply)
                {
                    var value = room.Id.ToString(CultureInfo.InvariantCulture);
                    if (areaSetting is null) db.Settings.Add(new AppSetting { Key = ClinicSettingsService.AreaKey, Value = value, UpdatedAt = now });
                    else { areaSetting.Value = value; areaSetting.UpdatedAt = now; }
                    Log(ClinicSettingsService.RecordType, 0, "Settings changed", "ClinicAreaId (clinic-setup)");
                    r.AreaSet = true;
                }
            }
        }

        // 2. Profile.
        if (await db.ClinicProfiles.AnyAsync(ct)) r.Lines.Add("Profile: already exists; unchanged.");
        else
        {
            var lessons = await db.TimetableAssignments.AsNoTracking()
                .Where(a => a.EndedOn == null && a.TimeSlot.StartTime != null && a.TimeSlot.EndTime != null)
                .Select(a => new { a.Day, Start = a.TimeSlot.StartTime!.Value, End = a.TimeSlot.EndTime!.Value }).ToListAsync(ct);
            var p = new ClinicProfile { Id = 1, Name = "School clinic", CreatedBy = Actor, UpdatedBy = Actor, AmbulanceNumber = NationalAmbulance };
            if (lessons.Count == 0) r.Lines.Add("Profile: no timetable lessons, so working days and hours are left for the school to enter.");
            else
            {
                p.WorkingDays = lessons.Select(l => (int)l.Day).Distinct().Aggregate(0, (acc, d) => acc | (1 << d));
                var first = lessons.Min(l => l.Start);
                var last = lessons.Max(l => l.End);
                p.OpensAt = first.ToTimeSpan() > Margin ? first.Add(-Margin) : first;
                p.ClosesAt = last.ToTimeSpan() + Margin < TimeSpan.FromHours(24) ? last.Add(Margin) : last;
                r.Lines.Add($"Profile: lessons {TimeText.Range(first, last)} on {ClinicDayLabels.Days(p.WorkingDays)} → clinic {TimeText.Range(p.OpensAt, p.ClosesAt, "hours not set")}.");
            }
            var room = await AreaNameAsync(areaSetting?.Value, ct);
            if (room is not null) p.RoomNote = room;
            r.Lines.Add($"Profile: name \"{p.Name}\", ambulance {p.AmbulanceNumber}, observation every {p.ObservationIntervalMinutes} min, waiting alert {p.WaitingAlertMinutes} min{(room is null ? "" : $", room {room}")}.");
            if (apply)
            {
                db.ClinicProfiles.Add(p);
                Log(ClinicSetupService.RecordType, 1, "Clinic profile created", "From the official timetable (clinic-setup)");
                r.ProfileCreated = true;
            }
        }

        r.Lines.Add("Not set (a person supplies them, see Settings → Readiness): beds, equipment, clinic team and credentials, emergency contact, "
                    + "nearest hospital, emergency procedure, alert ranges, medicines and dose limits, stock, message providers.");
        if (apply && (r.AreaSet || r.ProfileCreated)) { await db.SaveChangesAsync(ct); r.Lines.Add("Saved."); }
        else if (apply) r.Lines.Add("Nothing to save.");
        return r;

        void Log(string recordType, int id, string action, string summary) => db.ModuleActivities.Add(new ModuleActivity
        {
            Module = ErpModule.HealthClinic, RecordType = recordType, RecordId = id, Action = action, Summary = summary, Actor = Actor, At = now,
        });
    }

    private async Task<string?> AreaNameAsync(string? settingValue, CancellationToken ct)
    {
        var id = int.TryParse(settingValue, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : (int?)null;
        var q = db.FloorAreas.AsNoTracking().Where(a => a.IsActive && a.Kind == FloorAreaKind.Facility && a.FacilityType == FacilityType.NurseRoom);
        var rooms = await (id is { } x ? q.Where(a => a.Id == x) : q).Select(a => a.Name + ", " + a.Floor.Name).Take(2).ToListAsync(ct);
        return rooms.Count == 1 ? rooms[0] : null;
    }
}
