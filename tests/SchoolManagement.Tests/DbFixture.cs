using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Import;

namespace SchoolManagement.Tests;

/// <summary>
/// A real SQL Server test database (SchoolManagementDb_Tests), deleted and re-created by the app's
/// own startup migration at the start of each test run. The development database is never touched.
/// </summary>
public sealed class DbFixture : IAsyncLifetime
{
    public static readonly string ConnectionString =
        $"Server=.;Database={TestDatabaseName()};Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>
    /// SchoolManagementDb_Tests, or another isolated test database named by THRYD_TEST_DB (used when an orphaned
    /// SchoolManagementDb_Tests.mdf blocks the default name). Only SchoolManagementDb_Test* names are accepted, so a run can
    /// never point at the live SchoolManagementDb or another database.
    /// </summary>
    private static string TestDatabaseName()
    {
        var name = Environment.GetEnvironmentVariable("THRYD_TEST_DB");
        if (string.IsNullOrWhiteSpace(name)) return "SchoolManagementDb_Tests";
        if (!name.StartsWith("SchoolManagementDb_Test", StringComparison.Ordinal) || !name.All(c => char.IsLetterOrDigit(c) || c == '_'))
            throw new InvalidOperationException("THRYD_TEST_DB must name an isolated test database (SchoolManagementDb_Test…).");
        return name;
    }

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    /// <summary>Where this test run stores encrypted clinic files.</summary>
    public static readonly string ClinicFileRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "clinic-files-run");

    /// <summary>Where this test run stores School Policies attachments.</summary>
    public static readonly string PolicyFileRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "policy-files");

    /// <summary>Where this test run stores task attachment files.</summary>
    public static readonly string AttachmentRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "task-attachments");

    public async Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__SchoolDb", ConnectionString);
        // The existing suite exercises the modules without signing in ("Working as" / Administration mode); the sign-in and
        // least-privilege tests use their own host with sign-in required (AuthTests).
        Environment.SetEnvironmentVariable("Authentication__Enabled", "false");
        // appsettings.json no longer migrates on startup (pending migrations need the owner's approval for the live database);
        // the isolated test database is always built by the migrations.
        Environment.SetEnvironmentVariable("Database__MigrateOnStartup", "true");
        // The background alert sweep would add alerts to other tests' data while they run.
        Environment.SetEnvironmentVariable("Attendance__AlertSweep", "false");
        // Automatic finalization would record other tests' unrecorded students as absent.
        Environment.SetEnvironmentVariable("Attendance__AutoFinalize", "false");
        Environment.SetEnvironmentVariable("StaffAttendance__AutoFinalize", "false");
        // Task attachments of the test run go to a temporary folder, never the development App_Data.
        Environment.SetEnvironmentVariable("Storage__TaskAttachments", AttachmentRoot);
        // Staff document files (HR → Documents) likewise.
        Environment.SetEnvironmentVariable("Storage__StaffDocuments", Path.Combine(Path.GetTempPath(), "thryd-tests", "staff-documents"));
        // Student profile photos likewise (the test database's student ids would otherwise match real students' photo files).
        Environment.SetEnvironmentVariable("Storage__StudentPhotos", PhotoRoot);
        // Student Affairs document files likewise.
        Environment.SetEnvironmentVariable("Storage__StudentDocuments", Path.Combine(Path.GetTempPath(), "thryd-tests", "student-documents"));
        // School Policies attachments likewise.
        Environment.SetEnvironmentVariable("Storage__PolicyFiles", PolicyFileRoot);
        // Health & Clinic: encrypted clinic files and the development key of the test run, never the development App_Data or key.
        Environment.SetEnvironmentVariable("Storage__ClinicFiles", ClinicFileRoot);
        Environment.SetEnvironmentVariable("HealthClinic__DevelopmentKeyDirectory", Path.Combine(Path.GetTempPath(), "thryd-tests", "clinic-dev-keys"));
        // appsettings.json switches Health & Clinic on with clinical records locked (the live school). The test database is synthetic,
        // so the suite records clinic data under the test run's development key; the locked mode has its own hosts and tests.
        Environment.SetEnvironmentVariable("HealthClinic__SyntheticDataOnly", "true");
        // The synthetic test run never approves real data and never names a production key ring, whatever appsettings.json says.
        Environment.SetEnvironmentVariable("HealthClinic__RealDataApproved", "false");
        Environment.SetEnvironmentVariable("HealthClinic__KeyRing__Directory", "");
        Environment.SetEnvironmentVariable("HealthClinic__KeyRing__CertificateThumbprint", "");
        await using (var db = NewContext()) await db.Database.EnsureDeletedAsync();
        Factory = new WebApplicationFactory<Program>();
        _ = Factory.Server; // starts the app: applies both migrations to the empty test database
        // Health & Clinic O11: the migration leaves every document type "Not assessed" (protected, no uploads). The test run
        // classifies the synthetic seeded types as not health documents here, in the isolated test database only; health
        // tests classify their own types explicitly.
        await using (var db = NewContext())
            await db.Database.ExecuteSqlRawAsync("UPDATE [StudentDocumentTypes] SET [IsHealthDocument] = 0 WHERE [IsHealthDocument] IS NULL");
    }

    public async Task DisposeAsync()
    {
        if (_audit is { } audit) await audit.Factory.DisposeAsync();
        await Factory.DisposeAsync();
    }

    // ------------------------------------------------------------------ Duty Audit access

    private readonly SemaphoreSlim _auditGate = new(1, 1);
    private (WebApplicationFactory<Program> Factory, int Auditor, int PositionHolder)? _audit;

    /// <summary>
    /// A second instance of the app whose "DutyAudit" configuration authorizes one staff member by id (Auditor) and one
    /// school-added Management Team position (held by PositionHolder). <see cref="Factory"/> authorizes nobody, like a
    /// fresh installation.
    /// </summary>
    public async Task<(WebApplicationFactory<Program> Factory, int Auditor, int PositionHolder)> DutyAuditFactoryAsync()
    {
        await _auditGate.WaitAsync();
        try
        {
            if (_audit is { } ready) return ready;
            var (auditor, _) = await NewTeacherAsync("Duty Auditor");
            var title = "Duty Audit Lead " + Unique();
            int holder;
            await using (var db = NewContext())
                holder = (await Management(db).CreateAsync(new ManagementMemberInput { FullName = "Audit Lead " + Unique(), NewPositionTitle = title })).EntityId!.Value;
            var factory = Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DutyAudit:AuthorizedStaffIds:0"] = auditor.ToString(CultureInfo.InvariantCulture),
                ["DutyAudit:AuthorizedPositions:0"] = title,
            })));
            _audit = (factory, auditor, holder);
            return _audit.Value;
        }
        finally { _auditGate.Release(); }
    }

    /// <summary>A client of <paramref name="factory"/> working as a staff member (the "Working as" cookie).</summary>
    public HttpClient ClientAs(WebApplicationFactory<Program> factory, int staffId, bool follow = true)
    {
        var cookies = new CookieContainer();
        cookies.Add(new Uri("http://localhost"), new Cookie(HttpCurrentUser.OperatorCookie, staffId.ToString(CultureInfo.InvariantCulture)));
        DelegatingHandler[] handlers = follow ? [new RedirectHandler(), new CookieContainerHandler(cookies)] : [new CookieContainerHandler(cookies)];
        return factory.CreateDefaultClient(new Uri("http://localhost"), handlers);
    }

    /// <summary>A client authorized for Duty Audit (the configured auditor).</summary>
    public async Task<HttpClient> DutyAuditClientAsync(bool follow = true)
    {
        var (factory, auditor, _) = await DutyAuditFactoryAsync();
        return ClientAs(factory, auditor, follow);
    }

    public SchoolDbContext NewContext() =>
        new(new DbContextOptionsBuilder<SchoolDbContext>().UseSqlServer(ConnectionString).Options);

    public static WorkloadService Workload(SchoolDbContext db) => new(db, new NoUser(), NullLogger<WorkloadService>.Instance);
    public static DutyService Duties(SchoolDbContext db) => new(db, new NoUser(), auditAccess: TrustedDutyAuditAccess.Instance);
    public static TeacherService Teachers(SchoolDbContext db) => new(db);
    public static StudentService Students(SchoolDbContext db) => new(db);
    public static ClassService Classes(SchoolDbContext db) => new(db);
    public static ImportService Import(SchoolDbContext db, IMemoryCache cache) => new(db, cache, NullLogger<ImportService>.Instance);
    public static SettingsService Settings(SchoolDbContext db) => new(db, new MemoryCache(new MemoryCacheOptions()));
    public static StaffDutyService StaffDuty(SchoolDbContext db) => new(db, new NoUser(), auditAccess: TrustedDutyAuditAccess.Instance);
    public static ArrivalService Arrivals(SchoolDbContext db) => new(db, Settings(db), new NoUser());
    public static TimetableService Timetable(SchoolDbContext db) => new(db, Workload(db), new NoUser());
    public static PeriodService Periods(SchoolDbContext db) => new(db, new NoUser());
    public static DepartmentService Departments(SchoolDbContext db) => new(db, new NoUser());
    public static ManagementService Management(SchoolDbContext db) => new(db, new NoUser());
    public static AttendanceAlertService Alerts(SchoolDbContext db) => new(db, new NoUser());
    public static ArrivalService SchoolAttendance(SchoolDbContext db) => new(db, Settings(db), new NoUser(), Alerts(db));

    /// <summary>School attendance on a given school clock (e.g. a fixed instant, to test the cutoff in Cairo time).</summary>
    public static ArrivalService SchoolAttendanceAt(SchoolDbContext db, SchoolManagement.Web.Common.ISchoolTimeService time) => new(db, Settings(db), new NoUser(), Alerts(db), time);
    /// <summary>School attendance on a given school clock with automatic absences after the cutoff (from <see cref="AttendanceOptions.From"/>).</summary>
    public static ArrivalService SchoolAttendanceWith(SchoolDbContext db, SchoolManagement.Web.Common.ISchoolTimeService time, AttendanceOptions options) =>
        new(db, Settings(db), new NoUser(), Alerts(db), time, options);
    /// <summary>Session attendance on a given school clock, reading School Attendance on the same clock (optionally with automatic absences).</summary>
    public static SessionAttendanceService SessionsAt(SchoolDbContext db, SchoolManagement.Web.Common.ISchoolTimeService time, AttendanceOptions? options = null) =>
        new(db, new NoUser(), Alerts(db), new ArrivalService(db, Settings(db), new NoUser(), Alerts(db), time, options), time);
    /// <summary>Duty schedules, calculated statuses and coverage reports on a given school clock.</summary>
    public static DutyBoardService DutyBoard(SchoolDbContext db, SchoolManagement.Web.Common.ISchoolTimeService? time = null) => new(db, new NoUser(), time);
    public static SessionAttendanceService Sessions(SchoolDbContext db) => new(db, new NoUser(), Alerts(db));
    public static AttendanceCalendarService Calendar(SchoolDbContext db) => new(db, new NoUser(), Alerts(db));

    /// <summary>Creates a student with a unique name in the given class.</summary>
    public async Task<(int Id, string Name)> NewStudentAsync(int classId)
    {
        await using var db = NewContext();
        var name = "Student " + Unique();
        var result = await Students(db).CreateAsync(name, classId);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Value)));
        return (result.EntityId!.Value, name);
    }

    /// <summary>
    /// Opens or locks a grade (G11, G12) directly. The test database is shared, so a test that activates a grade puts it back
    /// with <c>SetGradeAsync(code, false)</c> in a finally block: locked again, as seeded (no activation record).
    /// </summary>
    public async Task SetGradeAsync(string code, bool active)
    {
        await using var db = NewContext();
        var changed = await db.SchoolGrades.Where(g => g.Code == code).ExecuteUpdateAsync(u => u
            .SetProperty(g => g.IsActive, active)
            .SetProperty(g => g.ActivatedAt, active ? DateTime.UtcNow : null)
            .SetProperty(g => g.ActivatedBy, active ? "Test runner" : null)
            .SetProperty(g => g.ActivatedByStaffId, (int?)null));
        Assert.Equal(1, changed);
    }

    /// <summary>Creates a new active class (so a test can count exactly its own students).</summary>
    public async Task<int> NewClassAsync()
    {
        await using var db = NewContext();
        var result = await Classes(db).CreateAsync("T" + Unique()[..8], null, true);
        Assert.True(result.Succeeded);
        return result.EntityId!.Value;
    }

    /// <summary>Creates a teacher with a unique name and returns (id, name).</summary>
    public async Task<(int Id, string Name)> NewTeacherAsync(string? jobTitle = "Test Teacher")
    {
        await using var db = NewContext();
        var name = "Teacher " + Unique();
        var result = await Teachers(db).CreateAsync(name, jobTitle, null);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Value)));
        return (result.EntityId!.Value, name);
    }

    /// <summary>A unique, letters-only suffix (names must contain letters; digits are fine too).</summary>
    /// <summary>
    /// For tests that edit a school-wide period: such an edit is checked against every class's own periods, and other tests
    /// leave timed class-only periods on their classes (e.g. 12:00–12:45) that would overlap it or break its display order.
    /// Switches those off until the returned handle is disposed, then restores exactly those (the "db" collection runs one
    /// test at a time).
    /// </summary>
    public async Task<IAsyncDisposable> SchoolWidePeriodsOnlyAsync()
    {
        await using var db = NewContext();
        var others = await db.TimeSlots.Where(s => s.SchoolClassId != null && s.IsActive && s.ArchivedAt == null).Select(s => s.Id).ToListAsync();
        await db.TimeSlots.Where(s => others.Contains(s.Id)).ExecuteUpdateAsync(u => u.SetProperty(s => s.IsActive, false));
        return new Restore(async () =>
        {
            await using var reset = NewContext();
            await reset.TimeSlots.Where(s => others.Contains(s.Id)).ExecuteUpdateAsync(u => u.SetProperty(s => s.IsActive, true));
        });
    }

    private sealed class Restore(Func<Task> restore) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await restore();
    }

    public static string Unique() => new string(Guid.NewGuid().ToString("N").Take(10).Select(c => char.IsDigit(c) ? (char)('g' + (c - '0')) : c).ToArray());

    /// <summary>Where the test run's student photos are kept (never the development App_Data).</summary>
    public static readonly string PhotoRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "student-photos");

    private sealed class NoUser : ICurrentUser
    {
        public string? Name => "Test runner";
        public int? StaffId => null;
        public bool IsVerified => false;
    }
}

[CollectionDefinition("db")]
public sealed class DbCollection : ICollectionFixture<DbFixture>;
