using System.Collections.Concurrent;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Tests;

/// <summary>
/// The five enum columns that have a database default (EF Core warning 20601, "BoolWithDefaultWarning", before the fix).
/// None of the five enums has a member 0, and every entity starts with a non-zero initial value that equals its database
/// default. Four of them have a real business default (Pending / To Do / Medium / Pending approval): 0 is their sentinel
/// ("not set: let the database default apply"). DutyType has none: it is the duty's main-duty catalog id, derived from the
/// section, so EF always writes it and never leaves it to the database default (which only backfilled pre-existing rows).
/// Runs on the isolated test database only.
/// </summary>
[Collection("db")]
public class EnumDefaultValueTests(DbFixture fx)
{
    // ------------------------------------------------------------------ logging capture

    private sealed class Capture : ILoggerProvider
    {
        public readonly ConcurrentQueue<(string Category, EventId Id, LogLevel Level, string Message)> Entries = new();
        public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);
        public void Dispose() { }

        private sealed class Logger(Capture owner, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                owner.Entries.Enqueue((category, eventId, logLevel, formatter(state, exception)));
        }
    }

    /// <summary>
    /// A context whose log is captured. With <paramref name="freshModel"/> it gets its own internal service provider, so EF
    /// builds and validates the model again (otherwise a model built earlier in the run is reused and nothing is logged).
    /// </summary>
    private static (SchoolDbContext Db, Capture Log) Logged(bool freshModel = false)
    {
        var capture = new Capture();
        var factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(capture));
        var options = new DbContextOptionsBuilder<SchoolDbContext>().UseSqlServer(DbFixture.ConnectionString).UseLoggerFactory(factory)
            .EnableServiceProviderCaching(!freshModel).Options;
        return (new SchoolDbContext(options), capture);
    }

    private static IProperty Prop<T>(SchoolDbContext db, string name) => db.Model.FindEntityType(typeof(T))!.FindProperty(name)!;

    // ------------------------------------------------------------------ model

    [Fact]
    public void Model_validation_has_no_enum_default_warning()
    {
        var (db, log) = Logged(freshModel: true);
        using (db) _ = db.Model.GetEntityTypes().Count(); // builds and validates the model

        Assert.Contains(log.Entries, e => e.Category == DbLoggerCategory.Model.Name); // the model really was built here
        var warnings = log.Entries.Where(e => e.Category == DbLoggerCategory.Model.Validation.Name && e.Level >= LogLevel.Warning).ToList();
        Assert.DoesNotContain(warnings, w => w.Id.Id == RelationalEventId.BoolWithDefaultWarning.Id);
        Assert.Empty(warnings.Select(w => $"{w.Id.Id}: {w.Message}"));
    }

    [Fact]
    public void Each_property_states_how_its_initial_value_is_provided()
    {
        using var db = fx.NewContext();

        // A business default: the application's initial value, the database default and "not set" (0) all agree.
        void BusinessDefault<T, TEnum>(string name, TEnum initial, TEnum dbDefault) where T : new() where TEnum : struct, Enum
        {
            var p = Prop<T>(db, name);
            Assert.Equal(dbDefault, p.GetDefaultValue());
            Assert.Equal(initial, typeof(T).GetProperty(name)!.GetValue(new T()));
            Assert.Equal(dbDefault, initial);
            Assert.Equal(ValueGenerated.OnAdd, p.ValueGenerated);
            Assert.Equal(Enum.ToObject(typeof(TEnum), 0), p.Sentinel);
            Assert.False(Enum.IsDefined(typeof(TEnum), 0)); // 0 is never a business value
        }
        BusinessDefault<DutyAssignment, DutyStatus>(nameof(DutyAssignment.Status), new DutyAssignment().Status, DutyStatus.Pending);
        BusinessDefault<Incident, IncidentApproval>(nameof(Incident.Approval), new Incident().Approval, IncidentApproval.Pending);
        BusinessDefault<ManagementTask, ManagementTaskStatus>(nameof(ManagementTask.Status), new ManagementTask().Status, ManagementTaskStatus.ToDo);
        BusinessDefault<ManagementTask, TaskPriority>(nameof(ManagementTask.Priority), new ManagementTask().Priority, TaskPriority.Medium);

        // DutyType: the application always writes it; the database default (1) stays only for rows written outside EF.
        var type = Prop<DutyAssignment>(db, nameof(DutyAssignment.DutyType));
        Assert.Equal(ValueGenerated.Never, type.ValueGenerated);
        Assert.Equal(DutyType.Morning, type.GetDefaultValue());
        Assert.False(Enum.IsDefined(typeof(DutyType), 0));
    }

    [Fact]
    public async Task Database_defaults_match_the_model_and_the_application()
    {
        await using var db = fx.NewContext();
        var rows = await db.Database.SqlQueryRaw<ColumnDefault>("""
            SELECT t.name AS [Table], c.name AS [Column], dc.definition AS [Definition]
            FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id
            LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
            WHERE (t.name = 'DutyAssignments' AND c.name IN ('DutyType', 'Status'))
               OR (t.name = 'Incidents' AND c.name = 'Approval')
               OR (t.name = 'ManagementTasks' AND c.name IN ('Status', 'Priority'))
            """).ToListAsync();
        var map = rows.ToDictionary(r => $"{r.Table}.{r.Column}", r => r.Definition);

        Assert.Equal($"(({(int)new DutyAssignment().DutyType}))", map["DutyAssignments.DutyType"]);
        Assert.Equal($"(({(int)new DutyAssignment().Status}))", map["DutyAssignments.Status"]);
        Assert.Equal($"(({(int)new Incident().Approval}))", map["Incidents.Approval"]);
        Assert.Equal($"(({(int)new ManagementTask().Status}))", map["ManagementTasks.Status"]);
        Assert.Equal($"(({(int)new ManagementTask().Priority}))", map["ManagementTasks.Priority"]);
    }

    private sealed record ColumnDefault(string Table, string Column, string? Definition);

    // ------------------------------------------------------------------ inserts

    private async Task<int> StaffAsync() => (await fx.NewTeacherAsync()).Id;

    private static ManagementTask Task(int staff, string title) => new() { AssignedToId = staff, Title = title };

    [Fact]
    public async Task Management_task_status_and_priority()
    {
        var staff = await StaffAsync();
        var tag = DbFixture.Unique();
        var (db, log) = Logged();
        int unset, chosen, zero;
        await using (db)
        {
            var a = Task(staff, "Defaults " + tag);
            var b = Task(staff, "Chosen " + tag);
            b.Status = ManagementTaskStatus.Completed; b.Priority = TaskPriority.Low;
            var c = Task(staff, "Zero " + tag);
            c.Status = 0; c.Priority = 0; // not a business value: "not set"
            db.ManagementTasks.AddRange(a, b, c);
            await db.SaveChangesAsync();
            (unset, chosen, zero) = (a.Id, b.Id, c.Id);
            // The value EF used is the stored one (no stale 0 in memory).
            Assert.Equal((ManagementTaskStatus.ToDo, TaskPriority.Medium), (c.Status, c.Priority));
        }
        // Both columns are sent with the insert whenever the application set them (it always does).
        Assert.Contains(log.Entries, e => e.Message.Contains("INSERT INTO [ManagementTasks]") && e.Message.Contains("[Priority]") && e.Message.Contains("[Status]"));

        await using var check = fx.NewContext();
        var stored = await check.ManagementTasks.Where(t => t.Id == unset || t.Id == chosen || t.Id == zero).ToDictionaryAsync(t => t.Id);
        Assert.Equal((ManagementTaskStatus.ToDo, TaskPriority.Medium), (stored[unset].Status, stored[unset].Priority));
        Assert.Equal((ManagementTaskStatus.Completed, TaskPriority.Low), (stored[chosen].Status, stored[chosen].Priority));
        Assert.Equal((ManagementTaskStatus.ToDo, TaskPriority.Medium), (stored[zero].Status, stored[zero].Priority));
    }

    [Fact]
    public async Task Incident_approval()
    {
        var tag = DbFixture.Unique();
        Incident New(string suffix) => new()
        {
            ReferenceId = $"T{tag}{suffix}", Category = "Test", ReportingDepartment = "Test", IncidentDate = new DateOnly(2026, 12, 1),
        };
        var unset = New("a");
        var chosen = New("b"); chosen.Approval = IncidentApproval.NotApproved;
        var zero = New("c"); zero.Approval = 0;
        await using (var db = fx.NewContext())
        {
            db.Incidents.AddRange(unset, chosen, zero);
            await db.SaveChangesAsync(); // CK_Incidents_Approval (1–4) would reject a stored 0
        }
        await using var check = fx.NewContext();
        var stored = await check.Incidents.Where(i => i.ReferenceId.StartsWith("T" + tag)).ToDictionaryAsync(i => i.ReferenceId, i => i.Approval);
        Assert.Equal(IncidentApproval.Pending, stored[unset.ReferenceId]);
        Assert.Equal(IncidentApproval.NotApproved, stored[chosen.ReferenceId]);
        Assert.Equal(IncidentApproval.Pending, stored[zero.ReferenceId]);
    }

    private static DutyAssignment Duty(int staff, string description) => new()
    {
        Component = DutyComponent.StudentsArrival, DutyDate = new DateOnly(2026, 12, 1), Description = description,
        StartTime = new TimeOnly(7, 30), EndTime = new TimeOnly(8, 0), PrimaryStaffId = staff,
    };

    [Fact]
    public async Task Duty_status_and_duty_type()
    {
        var staff = await StaffAsync();
        var tag = DbFixture.Unique();
        var unset = Duty(staff, "Defaults " + tag);
        var chosen = Duty(staff, "Chosen " + tag);
        chosen.Status = DutyStatus.Covered; chosen.DutyType = DutyType.Dismissal;
        var catalog = Duty(staff, "Catalog " + tag);
        catalog.DutyType = (DutyType)7; // a main duty added later with Add Duty (its catalog id)
        var zero = Duty(staff, "Zero " + tag);
        zero.Status = 0;

        var (db, log) = Logged();
        await using (db)
        {
            db.DutyAssignments.AddRange(unset, chosen, catalog, zero);
            await db.SaveChangesAsync();
        }
        Assert.Contains(log.Entries, e => e.Message.Contains("INSERT INTO [DutyAssignments]") && e.Message.Contains("[DutyType]") && e.Message.Contains("[Status]"));

        await using var check = fx.NewContext();
        var stored = await check.DutyAssignments.Where(d => d.Description.EndsWith(tag)).ToDictionaryAsync(d => d.Id, d => (d.DutyType, d.Status));
        Assert.Equal((DutyType.Morning, DutyStatus.Pending), stored[unset.Id]);
        Assert.Equal((DutyType.Dismissal, DutyStatus.Covered), stored[chosen.Id]);
        Assert.Equal(((DutyType)7, DutyStatus.Pending), stored[catalog.Id]);
        Assert.Equal(DutyStatus.Pending, stored[zero.Id].Status);
    }

    [Fact]
    public async Task Rows_written_outside_EF_still_get_the_database_defaults()
    {
        var staff = await StaffAsync();
        var tag = DbFixture.Unique();
        await using var db = fx.NewContext();
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO ManagementTasks (Title, AssignedToId, CreatedAt, UpdatedAt) VALUES (@title, @staff, SYSUTCDATETIME(), SYSUTCDATETIME());
            INSERT INTO DutyAssignments (Component, DutyDate, Description, StartTime, EndTime, PrimaryStaffId, PrimaryAttendance, BackupStatus,
                BackupAttendance, CreatedAt, UpdatedAt, FollowUpRequired)
            VALUES (1, '2026-12-01', @title, '07:30', '08:00', @staff, 0, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME(), 0);
            """, new SqlParameter("@title", "Raw " + tag), new SqlParameter("@staff", staff));

        var task = await db.ManagementTasks.AsNoTracking().SingleAsync(t => t.Title == "Raw " + tag);
        Assert.Equal((ManagementTaskStatus.ToDo, TaskPriority.Medium), (task.Status, task.Priority));
        var duty = await db.DutyAssignments.AsNoTracking().SingleAsync(d => d.Description == "Raw " + tag);
        Assert.Equal((DutyType.Morning, DutyStatus.Pending), (duty.DutyType, duty.Status));
    }

    [Fact]
    public async Task Existing_records_keep_their_values_when_edited()
    {
        var staff = await StaffAsync();
        var tag = DbFixture.Unique();
        var task = Task(staff, "Keep " + tag);
        task.Status = ManagementTaskStatus.OnHold; task.Priority = TaskPriority.Critical;
        var duty = Duty(staff, "Keep " + tag);
        duty.DutyType = DutyType.Midday; duty.Status = DutyStatus.NotCovered;
        var incident = new Incident { ReferenceId = $"K{tag}", Category = "Test", ReportingDepartment = "Test", IncidentDate = new DateOnly(2026, 12, 1), Approval = IncidentApproval.ApprovedWithConditions };
        await using (var db = fx.NewContext())
        {
            db.AddRange(task, duty, incident);
            await db.SaveChangesAsync();
        }

        // An unrelated edit in a new context must not touch the enum columns.
        await using (var db = fx.NewContext())
        {
            (await db.ManagementTasks.SingleAsync(t => t.Id == task.Id)).Notes = "edited";
            (await db.DutyAssignments.SingleAsync(d => d.Id == duty.Id)).Notes = "edited";
            (await db.Incidents.SingleAsync(i => i.Id == incident.Id)).ApprovalNotes = "edited";
            await db.SaveChangesAsync();
        }

        await using var check = fx.NewContext();
        var t2 = await check.ManagementTasks.AsNoTracking().SingleAsync(t => t.Id == task.Id);
        var d2 = await check.DutyAssignments.AsNoTracking().SingleAsync(d => d.Id == duty.Id);
        var i2 = await check.Incidents.AsNoTracking().SingleAsync(i => i.Id == incident.Id);
        Assert.Equal((ManagementTaskStatus.OnHold, TaskPriority.Critical, "edited"), (t2.Status, t2.Priority, t2.Notes));
        Assert.Equal((DutyType.Midday, DutyStatus.NotCovered, "edited"), (d2.DutyType, d2.Status, d2.Notes));
        Assert.Equal((IncidentApproval.ApprovedWithConditions, "edited"), (i2.Approval, i2.ApprovalNotes));
    }
}
