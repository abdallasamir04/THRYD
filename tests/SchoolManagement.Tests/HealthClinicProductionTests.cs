using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic in the main application (production integration, 2026-12-15), on the isolated test database with synthetic
/// records only: the records-locked mode the live school runs in (module on, real medical data not approved, database not
/// synthetic), the key-ring choice (no key while locked; the development key only on a synthetic database; the certificate-wrapped
/// production key ring), the startup guards, individual Super Admin identity (O15) and the opt-in Data Protection key ring (D14
/// Part 1).
/// </summary>
[Collection("db")]
public sealed class HealthClinicProductionTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _locked;

    /// <summary>The live configuration: sign-in on, the module on, real data not approved and the database NOT declared synthetic.</summary>
    private WebApplicationFactory<Program> LockedHost => _locked ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["HealthClinic:Enabled"] = "true",
            ["HealthClinic:RealDataApproved"] = "false", ["HealthClinic:SyntheticDataOnly"] = "false",
            ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        })));

    // ------------------------------------------------------------------ doubles

    private sealed class Person(int? staffId = null, bool superAdmin = false, bool verified = true, string? accountId = null) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => verified;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => verified ? accountId ?? "acct-" + (staffId?.ToString() ?? "admin") : null;
        public string? AccountUserName => null;
    }

    private sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    /// <summary>Every clinic permission held for the whole school (test only).</summary>
    private sealed class AllModules(ICurrentUser user) : IModuleAccess
    {
        public int? StaffId => user.StaffId;
        public bool IsSuperAdmin => user.IsSuperAdmin;
        public Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) => Task.FromResult(true);
        public Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default) => Task.FromResult(ModuleReach.Everyone);
        public Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) => Task.FromResult(true);
    }

    private sealed class Env(string root) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "SchoolManagement.Web";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Production";
    }

    private static ClinicAccess Clinic(ICurrentUser user, HealthClinicOptions options) =>
        new(new AllModules(user), user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = true }), new Monitor<HealthClinicOptions>(options));

    /// <summary>A fake application folder (…/repo/src/app) inside a fresh temporary folder, and a key folder beside the repository.</summary>
    private static (string ContentRoot, string Outside) Folders()
    {
        var root = Path.Combine(Path.GetTempPath(), "thryd-tests", "prod-" + DbFixture.Unique());
        var contentRoot = Path.Combine(root, "repo", "src", "app");
        Directory.CreateDirectory(contentRoot);
        return (contentRoot, Path.Combine(root, "keys"));
    }

    private static byte[] NewCertificatePfx(int bits = 3072)
    {
        using var rsa = RSA.Create(bits);
        var request = new CertificateRequest("CN=THRYD clinic key ring (test)", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return certificate.Export(X509ContentType.Pkcs12);
    }

    private static Func<X509Certificate2?> Loader(byte[] pfx) => () => X509CertificateLoader.LoadPkcs12(pfx, null, X509KeyStorageFlags.EphemeralKeySet);

    // ------------------------------------------------------------------ records locked: the access policy

    [Fact]
    public async Task With_records_locked_only_overview_setup_and_the_access_log_open_whatever_is_granted()
    {
        var locked = new HealthClinicOptions { Enabled = true };
        Assert.True(locked.RecordsLocked);
        var nurse = Clinic(new Person(staffId: 7), locked);
        var admin = Clinic(new Person(superAdmin: true), locked);
        foreach (var p in Enum.GetValues<ClinicPermission>())
        {
            var open = ClinicAccess.AvailableWhileRecordsLocked.Contains(p);
            Assert.Equal(open, await nurse.HasAsync(p));
            Assert.Equal(open, await admin.HasAsync(p));                                         // the lock applies to the Super Admin too
            if (!open)
            {
                var denied = await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.EnsureAsync(p));
                Assert.Equal(HealthClinicOptions.RecordsLockedMessage, denied.Message);
            }
        }
        Assert.Equal([ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage], ClinicAccess.AvailableWhileRecordsLocked.Order());
        Assert.True(await nurse.AnyAsync());                                                   // the module still opens (overview)
        Assert.True(nurse.RecordsLocked);

        // Synthetic database or approved real data: unlocked, and the grants decide as before.
        Assert.False(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }.RecordsLocked);
        Assert.False(new HealthClinicOptions { Enabled = true, RealDataApproved = true }.RecordsLocked);
        Assert.True(await Clinic(new Person(staffId: 7), new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }).HasAsync(ClinicPermission.VisitsView));
        // Unlocked, the Super Admin holds every clinic permission through the role (owner decision, 16 Dec 2026).
        Assert.True(await Clinic(new Person(superAdmin: true), new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }).HasAsync(ClinicPermission.VisitsView));
    }

    // ------------------------------------------------------------------ records locked: the running application (live configuration)

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Person(superAdmin: true),
        sp.GetRequiredService<IOptions<AccountOptions>>(), sp.GetRequiredService<IPeopleDirectoryService>());

    private async Task<HttpClient> SignInAsync(string email, string password, WebApplicationFactory<Program>? host = null)
    {
        var client = (host ?? LockedHost).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var page = await (await client.GetAsync("/account/login")).Content.ReadAsStringAsync();
        var response = await client.PostAsync("/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token.Match(page).Groups[1].Value, ["Email"] = email, ["Password"] = password, ["RememberMe"] = "false",
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private async Task<string> SharedSuperAdminIdAsync(IServiceProvider sp)
    {
        await Provisioning(sp).EnsureSuperAdminAsync();
        return (await sp.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(AdminEmail))!.Id;
    }

    private async Task<HttpClient> SuperAdminAsync(WebApplicationFactory<Program>? host = null)
    {
        string password;
        using (var scope = (host ?? LockedHost).Services.CreateScope())
        {
            var id = await SharedSuperAdminIdAsync(scope.ServiceProvider);
            var (result, reset) = await Provisioning(scope.ServiceProvider).ResetPasswordAsync(id);
            Assert.True(result.Succeeded);
            password = reset!;
        }
        return await SignInAsync(AdminEmail, password, host);
    }

    private async Task<(HttpClient Client, int StaffId)> StaffAsync(params ClinicPermission[] clinic)
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        using (var scope = LockedHost.Services.CreateScope())
        {
            var (result, c) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
            var grants = new ModuleGrantService(scope.ServiceProvider.GetRequiredService<SchoolDbContext>(), new Person(superAdmin: true));
            var granted = await grants.GrantAsync(ClinicCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = clinic.Select(g => (int)g).ToList(),
            });
            Assert.True(granted.Succeeded);
        }
        return (await SignInAsync(credential.Email, credential.Password), staffId);
    }

    private static string Sidebar(string html) => html[..html.IndexOf("</aside>", StringComparison.Ordinal)];

    /// <summary>The page a signed-in person lands on from "/" (one redirect followed), which carries the sidebar.</summary>
    private static async Task<string> LandingAsync(HttpClient client)
    {
        var response = await client.GetAsync("/");
        if (response.StatusCode == HttpStatusCode.Redirect) response = await client.GetAsync(response.Headers.Location!);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("</aside>", html);
        return html;
    }

    [Fact]
    public async Task In_the_live_configuration_the_module_opens_for_setup_and_every_clinical_page_stays_locked()
    {
        var cls = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(cls);
        var lead = ClinicCatalog.Catalog.Templates.Single(t => t.Key == "clinic-lead").Permissions.Select(p => (ClinicPermission)p).ToArray();
        var (nurse, _) = await StaffAsync(lead);

        // The sidebar entry is a real link to the overview (no "Soon" / "Off").
        var home = Sidebar(await LandingAsync(nurse));
        Assert.Contains("href=\"/clinic\"", home);
        var overview = await nurse.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.Contains("Clinical records are locked until real medical data is approved", html);
        Assert.Contains("Locked until real medical data is approved: setup only", html);
        Assert.DoesNotContain(HealthClinicOptions.DevelopmentBanner, html);
        Assert.Contains("href=\"/clinic/settings\"", html);
        Assert.Contains("href=\"/clinic/access-log\"", html);
        foreach (var tab in new[] { "/clinic/board", "/clinic/visits", "/clinic/students", "/clinic/injuries", "/clinic/sick-leave", "/clinic/reports", "/clinic/documents" })
            Assert.DoesNotContain($"href=\"{tab}\"", html);

        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/clinic/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/clinic/access-log")).StatusCode);
        foreach (var url in new[]
                 {
                     "/clinic/board", "/clinic/visits", "/clinic/daily-log", "/clinic/students", $"/clinic/students/{student}", "/clinic/medications",
                     "/clinic/medications/errors", "/clinic/injuries", "/clinic/sick-leave", "/clinic/reports", "/clinic/documents",
                     $"/clinic/students/{student}/emergency-card", $"/clinic/visits/new?studentId={student}",
                 })
        {
            var response = await nurse.GetAsync(url);
            Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound, $"{url}: {response.StatusCode}");
            Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        }
        var board = await nurse.GetAsync("/clinic/board");
        Assert.Equal(HttpStatusCode.Forbidden, board.StatusCode);
        Assert.Contains("real medical data is not yet approved", await board.Content.ReadAsStringAsync());

        // A clinic grant that opens nothing while locked (sick-note intake only) gives no entry and no page.
        var (registrar, _) = await StaffAsync(ClinicPermission.SickLeaveReceive);
        Assert.DoesNotContain("href=\"/clinic\"", Sidebar(await LandingAsync(registrar)));
        Assert.Equal(HttpStatusCode.Forbidden, (await registrar.GetAsync("/clinic")).StatusCode);

        // The Super Admin: overview, permissions and setup; break-glass is unavailable (nothing to open, no student named).
        var admin = await SuperAdminAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic/permissions")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync($"/clinic/break-glass/{student}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/clinic/board")).StatusCode);
        await using var db = fx.NewContext();
        Assert.False(await db.HealthBreakGlassSessions.AnyAsync(s => s.StudentId == student));

        // No key is loaded or created while locked.
        Assert.IsType<UnavailableClinicKeyRing>(LockedHost.Services.GetRequiredService<IClinicKeyRing>());
        Assert.Throws<ClinicCryptoException>(() => LockedHost.Services.GetRequiredService<ClinicFieldCipher>().Encrypt("x", new ClinicFieldContext("T", "C", "1")));
    }

    // ------------------------------------------------------------------ choosing the key ring and the startup guards

    [Fact]
    public void The_key_ring_is_none_while_locked_development_only_on_a_synthetic_database_and_production_when_configured()
    {
        var (contentRoot, outside) = Folders();
        IClinicKeyRing Ring(HealthClinicOptions o) => ClinicKeyRings.Create(new ServiceCollection()
            .AddSingleton(Options.Create(o)).AddSingleton<IWebHostEnvironment>(new Env(contentRoot)).BuildServiceProvider());

        var devFolder = Path.Combine(outside, "dev");
        var locked = Ring(new HealthClinicOptions { Enabled = true, DevelopmentKeyDirectory = devFolder });
        Assert.IsType<UnavailableClinicKeyRing>(locked);
        Assert.False(locked.IsDevelopmentKey);
        Assert.Throws<ClinicCryptoException>(() => locked.Current());
        Assert.Throws<ClinicCryptoException>(() => locked.Find(1));
        Assert.False(Directory.Exists(devFolder));                                           // the development key was never created

        Assert.IsType<DevelopmentClinicKeyRing>(Ring(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true, DevelopmentKeyDirectory = devFolder }));
        var configured = new ClinicKeyRingOptions { Directory = Path.Combine(outside, "prod"), CertificateThumbprint = new string('A', 40) };
        // A synthetic database never uses the production keys, even when they are configured.
        Assert.IsType<DevelopmentClinicKeyRing>(Ring(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true, DevelopmentKeyDirectory = devFolder, KeyRing = configured }));
        // Configured but real data not approved (records locked): still no key at all.
        Assert.IsType<UnavailableClinicKeyRing>(Ring(new HealthClinicOptions { Enabled = true, KeyRing = configured }));
        var production = Ring(new HealthClinicOptions { Enabled = true, RealDataApproved = true, KeyRing = configured });
        Assert.IsType<ProductionClinicKeyRing>(production);
        Assert.False(production.IsDevelopmentKey);
    }

    [Fact]
    public void Startup_refuses_synthetic_mode_on_a_real_database_both_modes_at_once_and_real_data_without_the_production_key_ring()
    {
        static IServiceProvider Host(HealthClinicOptions o, string database, IClinicKeyRing ring, string? clinicFiles = "App_Data/clinic-dev/clinic-files") => new ServiceCollection()
            .AddSingleton(Options.Create(o))
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:ClinicFiles"] = clinicFiles }).Build())
            .AddDbContext<SchoolDbContext>(x => x.UseSqlServer($"Server=.;Database={database};Trusted_Connection=True;TrustServerCertificate=True"))
            .AddSingleton(ring)
            .BuildServiceProvider();
        var dev = InMemoryClinicKeyRing.Random();

        // Only the connection string is read: nothing is opened or created.
        foreach (var real in new[] { "SchoolManagementDb", "SchoolManagementDb_Rehearsal_HealthClinic", "SchoolManagementDb_Demo" })
        {
            var ex = Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(Host(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }, real, dev)));
            Assert.Contains("not a synthetic database", ex.Message);
        }
        HealthClinicStartup.Validate(Host(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }, "SchoolManagementDb_ClinicDev", dev));
        HealthClinicStartup.Validate(Host(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }, "SchoolManagementDb_TestsErp", dev));
        // Synthetic clinic files never go to the production folder: a synthetic installation must name its own.
        Assert.Contains("Storage:ClinicFiles", Assert.Throws<InvalidOperationException>(() =>
            HealthClinicStartup.Validate(Host(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true }, "SchoolManagementDb_ClinicDev", dev, clinicFiles: null))).Message);
        Assert.True(HealthClinicStartup.IsSyntheticDatabaseName("schoolmanagementdb_testsrun"));
        Assert.False(HealthClinicStartup.IsSyntheticDatabaseName("SchoolManagementDb"));
        Assert.False(HealthClinicStartup.IsSyntheticDatabaseName(null));

        Assert.Contains("both true", Assert.Throws<InvalidOperationException>(() =>
            HealthClinicStartup.Validate(Host(new HealthClinicOptions { SyntheticDataOnly = true, RealDataApproved = true }, "SchoolManagementDb_TestsErp", dev))).Message);
        Assert.Contains("production key ring", Assert.Throws<InvalidOperationException>(() =>
            HealthClinicStartup.Validate(Host(new HealthClinicOptions { RealDataApproved = true }, "SchoolManagementDb", new UnavailableClinicKeyRing()))).Message);
        // The live configuration (locked) starts.
        HealthClinicStartup.Validate(Host(new HealthClinicOptions { Enabled = true }, "SchoolManagementDb", new UnavailableClinicKeyRing()));
    }

    [Fact]
    public void The_live_settings_switch_the_module_on_never_claim_synthetic_data_and_approve_real_data_only_with_a_production_key_ring()
    {
        var web = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "SchoolManagement.Web"));
        if (!File.Exists(Path.Combine(web, "appsettings.json")))
            web = Directory.GetParent(typeof(Program).Assembly.Location)!.FullName;               // fall back to the copied settings
        var settings = JsonNode.Parse(File.ReadAllText(Path.Combine(web, "appsettings.json")))!;
        var clinic = settings["HealthClinic"]!.AsObject();
        Assert.True(clinic["Enabled"]!.GetValue<bool>());
        Assert.False(clinic.ContainsKey("SyntheticDataOnly"));
        Assert.False(clinic.ContainsKey("DevelopmentKeyDirectory"));
        if (clinic["RealDataApproved"]!.GetValue<bool>())
        {
            // Real data on the live school: the certificate-wrapped production key ring, in an absolute folder outside the repository.
            var ring = clinic["KeyRing"]!.AsObject();
            var folder = ring["Directory"]!.GetValue<string>();
            Assert.True(Path.IsPathFullyQualified(folder));
            Assert.False(Path.GetFullPath(folder).StartsWith(Path.GetFullPath(Path.Combine(web, "..", "..")), StringComparison.OrdinalIgnoreCase));
            Assert.Equal(40, ProductionClinicKeyRing.NormaliseThumbprint(ring["CertificateThumbprint"]!.GetValue<string>()).Length);
        }
        else Assert.False(clinic.ContainsKey("KeyRing"));                                       // records locked: no key named
        Assert.True(settings["Authentication"]!["Enabled"]!.GetValue<bool>());                // G9: sign-in stays required
        Assert.False(settings["Database"]!["MigrateOnStartup"]!.GetValue<bool>());
        var options = new ConfigurationBuilder().AddJsonFile(Path.Combine(web, "appsettings.json")).Build()
            .GetSection(HealthClinicOptions.Section).Get<HealthClinicOptions>()!;
        // Records are open exactly when the owner approved real data (15 Dec 2026) with the production key ring above.
        Assert.Equal(!clinic["RealDataApproved"]!.GetValue<bool>(), options.RecordsLocked);
    }

    // ------------------------------------------------------------------ the production key ring (D14 Part 2)

    [Fact]
    public async Task The_production_key_ring_wraps_each_key_with_the_certificate_rotates_and_refuses_a_wrong_certificate_or_a_damaged_file()
    {
        var (contentRoot, outside) = Folders();
        var pfx = NewCertificatePfx();
        var ring = new ProductionClinicKeyRing(outside, contentRoot, Loader(pfx));
        Assert.Empty(ring.VersionsOnDisk());
        Assert.Throws<ClinicCryptoException>(() => ring.Current());                          // no key yet: nothing is created implicitly
        Assert.Equal(1, ring.AddVersion(DateTime.UtcNow));
        var file = JsonNode.Parse(File.ReadAllText(Path.Combine(outside, "clinic-key-v1.json")))!;
        Assert.Equal(ProductionClinicKeyRing.Format, file["format"]!.GetValue<string>());
        Assert.Equal(384, Convert.FromBase64String(file["wrappedKey"]!.GetValue<string>()).Length);   // RSA-3072 ciphertext, never the raw key

        var context = new ClinicFieldContext("ClinicVisits", "Complaint", "1");
        var v1 = new ClinicFieldCipher(ring).Encrypt("synthetic complaint", context);
        Assert.StartsWith("v1:", v1);
        await using (var plain = new MemoryStream("synthetic file"u8.ToArray()))
        await using (var sealedFile = new MemoryStream())
        {
            var seal = await new ClinicFileCipher(ring).EncryptAsync(plain, sealedFile);
            sealedFile.Position = 0;
            using var back = await new ClinicFileCipher(new ProductionClinicKeyRing(outside, contentRoot, Loader(pfx))).DecryptAsync(sealedFile, seal.Sha256);
            Assert.Equal("synthetic file", System.Text.Encoding.UTF8.GetString(back.ToArray()));
        }

        // Rotation: version 2 encrypts, version 1 still decrypts (a fresh ring reads both from disk).
        Assert.Equal(2, ring.AddVersion(DateTime.UtcNow));
        var reloaded = new ProductionClinicKeyRing(outside, contentRoot, Loader(pfx));
        Assert.Equal([1, 2], reloaded.Verify());
        Assert.Equal(2, reloaded.Current().Version);
        Assert.StartsWith("v2:", new ClinicFieldCipher(reloaded).Encrypt("x", context));
        Assert.Equal("synthetic complaint", new ClinicFieldCipher(reloaded).Decrypt(v1, context));

        // Another certificate cannot read the ring, and cannot add to it.
        var stranger = new ProductionClinicKeyRing(outside, contentRoot, Loader(NewCertificatePfx()));
        Assert.Throws<ClinicCryptoException>(() => stranger.Current());
        Assert.Throws<ClinicCryptoException>(() => stranger.AddVersion(DateTime.UtcNow));
        Assert.Equal([1, 2], reloaded.VersionsOnDisk());

        // A damaged key check fails closed.
        var path = Path.Combine(outside, "clinic-key-v1.json");
        var damaged = JsonNode.Parse(File.ReadAllText(path))!;
        var check = Convert.FromBase64String(damaged["keyCheck"]!.GetValue<string>());
        check[0] ^= 1;
        damaged["keyCheck"] = Convert.ToBase64String(check);
        File.WriteAllText(path, damaged.ToJsonString());
        Assert.Throws<ClinicCryptoException>(() => new ProductionClinicKeyRing(outside, contentRoot, Loader(pfx)).Current());
    }

    [Fact]
    public void The_production_key_ring_refuses_a_weak_certificate_a_folder_inside_the_application_and_a_bad_thumbprint()
    {
        var (contentRoot, outside) = Folders();
        Assert.Throws<ClinicCryptoException>(() => new ProductionClinicKeyRing(outside, contentRoot, Loader(NewCertificatePfx(2048))).AddVersion(DateTime.UtcNow));
        Assert.False(Directory.Exists(outside));
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(Path.Combine(contentRoot, "App_Data", "keys"), contentRoot, Loader(NewCertificatePfx())));
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(Path.Combine(contentRoot, "..", "..", "keys"), contentRoot, Loader(NewCertificatePfx())));
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing("relative\\keys", contentRoot, Loader(NewCertificatePfx())));
        Assert.Throws<InvalidOperationException>(() => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions { Directory = outside, CertificateThumbprint = "not-hex" }, contentRoot));
        Assert.Throws<InvalidOperationException>(() => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions { Directory = outside }, contentRoot));
        Assert.Throws<InvalidOperationException>(() => ProductionClinicKeyRing.StoreLocationOf("Somewhere"));

        // The command does nothing without a configured ring.
        var output = new StringWriter();
        Assert.Equal(2, ClinicKeyRingCommand.Run(new ConfigurationBuilder().Build(), contentRoot, ["clinic-keyring", "init"], output));
        Assert.Contains("not configured", output.ToString());
    }

    // ------------------------------------------------------------------ real data approved, no key on this server (18 Dec 2026)

    private static readonly string FakeThumbprint = string.Concat(Enumerable.Repeat("AB", 20));

    /// <summary>The application's own wiring (Program.cs): options bound from configuration, the key presence check, the key ring, the cipher.</summary>
    private static ServiceProvider Wired(IEnumerable<KeyValuePair<string, string?>> settings, string contentRoot)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddSingleton<IWebHostEnvironment>(new Env(contentRoot));
        services.Configure<HealthClinicOptions>(configuration.GetSection(HealthClinicOptions.Section));
        services.AddSingleton<IPostConfigureOptions<HealthClinicOptions>, ClinicKeyRingPresence>();
        services.AddSingleton<IClinicKeyRing>(ClinicKeyRings.Create);
        services.AddSingleton<ClinicFieldCipher>();
        return services.BuildServiceProvider();
    }

    private static readonly KeyValuePair<string, string?>[] Approved =
        [new("HealthClinic:Enabled", "true"), new("HealthClinic:RealDataApproved", "true")];

    private static KeyValuePair<string, string?>[] With(params (string Key, string? Value)[] keyRing) =>
        [.. Approved, .. keyRing.Select(k => new KeyValuePair<string, string?>("HealthClinic:KeyRing:" + k.Key, k.Value))];

    [Fact]
    public async Task With_real_data_approved_and_no_key_on_this_server_the_application_starts_with_records_locked_and_loads_nothing()
    {
        var (contentRoot, outside) = Folders();
        var absent = Path.Combine(outside, "keys-not-installed");
        var empty = Directory.CreateDirectory(Path.Combine(outside, "empty")).FullName;
        var strays = Directory.CreateDirectory(Path.Combine(outside, "strays")).FullName;
        File.WriteAllText(Path.Combine(strays, "clinic-key-vX.json"), "{}");                  // not a key version
        File.WriteAllText(Path.Combine(strays, "readme.txt"), "");
        var context = new ClinicFieldContext("HealthStudentProfiles", "Allergies", "1");

        foreach (var settings in new[]
                 {
                     Approved,                                                               // no key ring configured at all (MonsterASP)
                     With(("Directory", absent), ("CertificateThumbprint", FakeThumbprint)),  // configured, folder not there (the 500.30)
                     With(("Directory", empty), ("CertificateThumbprint", FakeThumbprint)),
                     With(("Directory", strays), ("CertificateThumbprint", FakeThumbprint)),
                     // A certificate file is never opened while there is no key: no PFX is needed to start.
                     With(("Directory", absent), ("CertificateThumbprint", FakeThumbprint), ("CertificateFile", Path.Combine(outside, "missing.pfx")), ("CertificatePassword", "unused")),
                 })
        {
            using var sp = Wired(settings, contentRoot);
            var o = sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value;
            Assert.True(o.Enabled);                                                             // the module stays on
            Assert.True(o.RealDataApproved);
            Assert.True(o.ProductionKeysMissing);
            Assert.True(o.RecordsLocked);
            Assert.True(sp.GetRequiredService<IOptionsMonitor<HealthClinicOptions>>().CurrentValue.RecordsLocked);   // what the pages read
            Assert.Equal(HealthClinicOptions.KeysMissingMessage, o.LockedMessage);
            Assert.Equal(HealthClinicOptions.KeysMissingBanner, o.LockedBanner);

            HealthClinicStartup.Validate(sp);                                                   // starts (was: "has no key yet")
            Assert.IsType<UnavailableClinicKeyRing>(sp.GetRequiredService<IClinicKeyRing>());
            // Never a plaintext fallback: every encryption and decryption fails.
            var cipher = sp.GetRequiredService<ClinicFieldCipher>();
            Assert.Throws<ClinicCryptoException>(() => cipher.Encrypt("Peanut allergy", context));
            Assert.Throws<ClinicCryptoException>(() => cipher.Decrypt("v1:" + Convert.ToBase64String(new byte[64]), context));
        }
        Assert.False(Directory.Exists(absent));                                                 // nothing is created
        Assert.Empty(Directory.GetFileSystemEntries(empty));
        Assert.Equal(2, Directory.GetFiles(strays).Length);

        // The access policy is the existing lock: only overview, access log and setup, for everyone, with the reason.
        using (var sp = Wired(Approved, contentRoot))
        {
            var o = sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value;
            var admin = Clinic(new Person(superAdmin: true), o);
            foreach (var p in Enum.GetValues<ClinicPermission>())
                Assert.Equal(ClinicAccess.AvailableWhileRecordsLocked.Contains(p), await admin.HasAsync(p));
            Assert.Equal(HealthClinicOptions.KeysMissingMessage,
                (await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => admin.EnsureAsync(ClinicPermission.VisitsLog))).Message);
        }

        // Not approved: locked for the old reason, message unchanged. Synthetic: never "missing". Configuration cannot set the flag.
        using (var sp = Wired([new("HealthClinic:Enabled", "true")], contentRoot))
        {
            var o = sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value;
            Assert.False(o.ProductionKeysMissing);
            Assert.True(o.RecordsLocked);
            Assert.Equal(HealthClinicOptions.RecordsLockedMessage, o.LockedMessage);
            Assert.Equal(HealthClinicOptions.RecordsLockedBanner, o.LockedBanner);
        }
        using (var sp = Wired([new("HealthClinic:Enabled", "true"), new("HealthClinic:SyntheticDataOnly", "true")], contentRoot))
        {
            Assert.False(sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value.ProductionKeysMissing);
            Assert.False(sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value.RecordsLocked);
        }
        var bound = new HealthClinicOptions();
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ProductionKeysMissing"] = "true" }).Build().Bind(bound);
        Assert.False(bound.ProductionKeysMissing);

        // Configuration errors are not "no key": they still stop the application, as before.
        using (var half = Wired(With(("Directory", absent)), contentRoot))
            Assert.Contains("needs both", Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(half)).Message);
        using (var inside = Wired(With(("Directory", Path.Combine(contentRoot, "keys")), ("CertificateThumbprint", FakeThumbprint)), contentRoot))
            Assert.Contains("must be outside the application", Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(inside)).Message);
    }

    [Fact]
    public void With_keys_on_this_server_the_production_key_ring_is_used_and_checked_at_startup_exactly_as_before()
    {
        var (contentRoot, outside) = Folders();
        var keys = Path.Combine(outside, "keys");
        var pfx = Path.Combine(outside, "certificate", "ring.pfx");
        var thumbprint = WritePfx(pfx, "test-password");
        var settings = With(("Directory", keys), ("CertificateThumbprint", thumbprint), ("CertificateFile", pfx), ("CertificatePassword", "test-password"));
        var ringOptions = new ClinicKeyRingOptions { Directory = keys, CertificateThumbprint = thumbprint, CertificateFile = pfx, CertificatePassword = "test-password" };
        Assert.Equal(1, ProductionClinicKeyRing.FromOptions(ringOptions, contentRoot).AddVersion(DateTime.UtcNow));   // what 'clinic-keyring init' does
        var context = new ClinicFieldContext("HealthStudentProfiles", "Allergies", "1");

        string stored;
        using (var sp = Wired(settings, contentRoot))
        {
            var o = sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value;
            Assert.False(o.ProductionKeysMissing);
            Assert.False(o.RecordsLocked);                                                      // records open
            HealthClinicStartup.Validate(sp);                                                   // every key unwrapped and checked
            var ring = Assert.IsType<ProductionClinicKeyRing>(sp.GetRequiredService<IClinicKeyRing>());
            Assert.Equal([1], ring.Verify());
            stored = sp.GetRequiredService<ClinicFieldCipher>().Encrypt("Peanut allergy", context);
            Assert.StartsWith("v1:", stored);
            Assert.DoesNotContain("Peanut", stored);
        }
        using (var restarted = Wired(settings, contentRoot))
        {
            HealthClinicStartup.Validate(restarted);
            Assert.Equal("Peanut allergy", restarted.GetRequiredService<ClinicFieldCipher>().Decrypt(stored, context));
        }
        Assert.Single(Directory.GetFiles(keys));                                                // nothing added by the application

        // Keys that exist but cannot be read still stop the application at startup (never "locked" instead).
        var wrongPassword = settings.Select(kv => kv.Key.EndsWith("CertificatePassword") ? new KeyValuePair<string, string?>(kv.Key, "wrong") : kv).ToArray();
        using (var sp = Wired(wrongPassword, contentRoot))
        {
            Assert.False(sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value.ProductionKeysMissing);
            Assert.Contains("keys cannot be read", Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(sp)).Message);
        }
        var damaged = Path.Combine(outside, "damaged");
        Directory.CreateDirectory(damaged);
        var file = JsonNode.Parse(File.ReadAllText(Path.Combine(keys, "clinic-key-v1.json")))!;
        file["keyCheck"] = Convert.ToBase64String(new byte[32]);
        File.WriteAllText(Path.Combine(damaged, "clinic-key-v1.json"), file.ToJsonString());
        var damagedSettings = settings.Select(kv => kv.Key.EndsWith(":Directory") ? new KeyValuePair<string, string?>(kv.Key, damaged) : kv).ToArray();
        using (var sp = Wired(damagedSettings, contentRoot))
            Assert.Contains("keys cannot be read", Assert.Throws<InvalidOperationException>(() => HealthClinicStartup.Validate(sp)).Message);
    }

    private WebApplicationFactory<Program> ApprovedHost(params (string Key, string? Value)[] keyRing) =>
        fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["HealthClinic:Enabled"] = "true",
            ["HealthClinic:RealDataApproved"] = "true", ["HealthClinic:SyntheticDataOnly"] = "false",
            ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        }.Concat(keyRing.Select(k => new KeyValuePair<string, string?>("HealthClinic:KeyRing:" + k.Key, k.Value))))));

    [Fact]
    public async Task On_a_server_with_real_data_approved_and_no_key_THRYD_and_the_module_work_and_every_clinical_page_stays_locked()
    {
        var (_, outside) = Folders();
        var keys = Path.Combine(outside, "keys-not-installed");
        // The repository's settings on a new host: real data approved, a key folder that is not there (thumbprint never looked up).
        await using var host = ApprovedHost(("Directory", keys), ("CertificateThumbprint", FakeThumbprint));
        var o = host.Services.GetRequiredService<IOptionsMonitor<HealthClinicOptions>>().CurrentValue;   // the application started
        Assert.True(o.Enabled && o.RealDataApproved && o.ProductionKeysMissing && o.RecordsLocked);
        Assert.IsType<UnavailableClinicKeyRing>(host.Services.GetRequiredService<IClinicKeyRing>());

        var cls = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(cls);
        var admin = await SuperAdminAsync(host);

        // The rest of THRYD works, and the module is in the sidebar.
        var landing = await LandingAsync(admin);
        Assert.Contains("href=\"/clinic\"", Sidebar(landing));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/timetables")).StatusCode);

        // Overview, settings, readiness, permissions and the access log open, with the reason for the lock.
        var overview = await admin.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.Contains("encryption keys are installed. Setup only: no clinic record is stored or shown.", html);
        Assert.Contains("Locked until the encryption keys are installed on this server: setup only", html);
        Assert.Contains("Records locked", html);
        Assert.DoesNotContain("until real medical data is approved", html);
        foreach (var url in new[] { "/clinic/settings", "/clinic/permissions", "/clinic/access-log" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        var readiness = await admin.GetAsync("/clinic/settings/readiness");
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        var readinessHtml = await readiness.Content.ReadAsStringAsync();
        Assert.Contains("the production key ring is not installed here", readinessHtml);
        Assert.DoesNotContain("Clinical records are open", readinessHtml);

        // Everything that records or shows clinic data is refused, for the Super Admin too, with a clear message.
        var board = await admin.GetAsync("/clinic/board");
        Assert.Equal(HttpStatusCode.Forbidden, board.StatusCode);
        Assert.Contains("encryption keys are not installed here yet", await board.Content.ReadAsStringAsync());
        foreach (var url in new[]
                 {
                     "/clinic/visits", "/clinic/daily-log", "/clinic/students", $"/clinic/students/{student}", "/clinic/medications",
                     "/clinic/medications/errors", "/clinic/injuries", "/clinic/sick-leave", "/clinic/reports", "/clinic/documents",
                     $"/clinic/students/{student}/emergency-card", $"/clinic/visits/new?studentId={student}", $"/clinic/break-glass/{student}",
                 })
        {
            var response = await admin.GetAsync(url);
            Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound, $"{url}: {response.StatusCode}");
        }

        // Nothing was created or stored.
        Assert.False(Directory.Exists(keys));
        await using var db = fx.NewContext();
        Assert.False(await db.HealthBreakGlassSessions.AnyAsync(s => s.StudentId == student));
    }

    [Fact]
    public async Task On_a_server_with_real_data_approved_and_a_valid_key_ring_records_open_as_before()
    {
        var (contentRoot, outside) = Folders();
        var keys = Path.Combine(outside, "keys");
        var pfx = Path.Combine(outside, "certificate", "ring.pfx");
        var thumbprint = WritePfx(pfx, "test-password");
        Assert.Equal(1, ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = keys, CertificateThumbprint = thumbprint, CertificateFile = pfx, CertificatePassword = "test-password",
        }, contentRoot).AddVersion(DateTime.UtcNow));

        await using var host = ApprovedHost(("Directory", keys), ("CertificateThumbprint", thumbprint), ("CertificateFile", pfx), ("CertificatePassword", "test-password"));
        var o = host.Services.GetRequiredService<IOptionsMonitor<HealthClinicOptions>>().CurrentValue;   // started: the key was checked
        Assert.False(o.ProductionKeysMissing);
        Assert.False(o.RecordsLocked);
        var ring = Assert.IsType<ProductionClinicKeyRing>(host.Services.GetRequiredService<IClinicKeyRing>());
        Assert.Equal([1], ring.Verify());
        var cipher = host.Services.GetRequiredService<ClinicFieldCipher>();
        var context = new ClinicFieldContext("HealthStudentProfiles", "Allergies", "1");
        Assert.Equal("Peanut allergy", cipher.Decrypt(cipher.Encrypt("Peanut allergy", context), context));

        var admin = await SuperAdminAsync(host);
        var overview = await admin.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.Contains("Records open", html);
        Assert.DoesNotContain("Setup only", html);
        Assert.Single(Directory.GetFiles(keys));
    }

    // ------------------------------------------------------------------ the production key ring on shared hosting (MonsterASP)

    /// <summary>Writes a throwaway test certificate as a password-protected .pfx file; returns its thumbprint.</summary>
    private static string WritePfx(string path, string password, int bits = 3072)
    {
        using var rsa = RSA.Create(bits);
        var request = new CertificateRequest("CN=THRYD clinic key ring (test)", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pkcs12, password));
        return certificate.Thumbprint;
    }

    private static IConfiguration KeyRingConfig(Dictionary<string, string?> keyRing) => new ConfigurationBuilder()
        .AddInMemoryCollection(keyRing.ToDictionary(kv => "HealthClinic:KeyRing:" + kv.Key, kv => kv.Value)).Build();

    [Fact]
    public void On_shared_hosting_the_key_ring_reads_its_certificate_from_a_pinned_pfx_file_in_App_Data_and_survives_a_restart()
    {
        var (contentRoot, _) = Folders();
        var appData = Path.Combine(contentRoot, "App_Data", "clinic-keyring");
        var pfxPath = Path.Combine(contentRoot, "App_Data", "clinic-keyring-certificate", "keyring.pfx");
        const string password = "test-only-password";
        var thumbprint = WritePfx(pfxPath, password);
        var settings = new Dictionary<string, string?>
        {
            ["Directory"] = appData, ["CertificateThumbprint"] = thumbprint, ["CertificateFile"] = pfxPath,
            ["CertificatePassword"] = password, ["AllowInsideApplicationData"] = "true",
        };

        // Initialised once by the command; the application itself never creates a key.
        var output = new StringWriter();
        Assert.Equal(0, ClinicKeyRingCommand.Run(KeyRingConfig(settings), contentRoot, ["clinic-keyring", "init"], output));
        Assert.Equal(3, ClinicKeyRingCommand.Run(KeyRingConfig(settings), contentRoot, ["clinic-keyring", "init"], output));   // never twice
        Assert.Equal(0, ClinicKeyRingCommand.Run(KeyRingConfig(settings), contentRoot, ["clinic-keyring", "status"], output));
        Assert.Contains("All versions unwrap", output.ToString());
        Assert.DoesNotContain(password, output.ToString());
        Assert.Equal(new[] { "clinic-key-v1.json" }, Directory.GetFiles(appData).Select(Path.GetFileName).ToArray());

        // "Restart": a new ring from the same settings reads the same key; values encrypted before decrypt after.
        var options = KeyRingConfig(settings).GetSection(HealthClinicOptions.Section).Get<HealthClinicOptions>()!;
        var context = new ClinicFieldContext("ClinicVisits", "ComplaintText", "1");
        var stored = new ClinicFieldCipher(ProductionClinicKeyRing.FromOptions(options.KeyRing, contentRoot)).Encrypt("synthetic complaint", context);
        var restarted = ProductionClinicKeyRing.FromOptions(options.KeyRing, contentRoot);
        Assert.Equal([1], restarted.Verify());
        Assert.Equal("synthetic complaint", new ClinicFieldCipher(restarted).Decrypt(stored, context));

        // The startup validation reads the ring from the file (real data approved, not synthetic).
        var services = new ServiceCollection()
            .AddSingleton(Options.Create(new HealthClinicOptions { Enabled = true, RealDataApproved = true, KeyRing = options.KeyRing }))
            .AddSingleton<IWebHostEnvironment>(new TestHostEnvironment(contentRoot))
            .AddSingleton<IClinicKeyRing>(ClinicKeyRings.Create)
            .BuildServiceProvider();
        HealthClinicStartup.Validate(services);
        Assert.IsType<ProductionClinicKeyRing>(services.GetRequiredService<IClinicKeyRing>());
    }

    [Fact]
    public void On_shared_hosting_a_wrong_password_another_certificate_or_a_folder_outside_App_Data_is_refused_and_nothing_is_created()
    {
        var (contentRoot, outside) = Folders();
        var appData = Path.Combine(contentRoot, "App_Data", "clinic-keyring");
        var pfxPath = Path.Combine(contentRoot, "App_Data", "cert", "keyring.pfx");
        var thumbprint = WritePfx(pfxPath, "right");
        var ring = (string? password, string thumb) => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = appData, CertificateThumbprint = thumb, CertificateFile = pfxPath, CertificatePassword = password, AllowInsideApplicationData = true,
        }, contentRoot);

        Assert.Equal(1, ring("right", thumbprint).AddVersion(DateTime.UtcNow));
        var wrongPassword = Assert.Throws<ClinicCryptoException>(() => ring("wrong", thumbprint).Verify());
        Assert.Equal("The key-ring certificate file could not be opened (wrong password or damaged file).", wrongPassword.Message);   // fixed text, no password
        var otherPfx = Path.Combine(contentRoot, "App_Data", "cert", "other.pfx");
        var otherThumbprint = WritePfx(otherPfx, "right");
        Assert.Throws<ClinicCryptoException>(() => ring("right", otherThumbprint).Verify());              // pinned: the file must have the thumbprint
        Assert.Throws<ClinicCryptoException>(() => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = appData, CertificateThumbprint = thumbprint, CertificateFile = Path.Combine(contentRoot, "App_Data", "cert", "missing.pfx"),
            CertificatePassword = "right", AllowInsideApplicationData = true,
        }, contentRoot).Verify());

        // Inside the application only App_Data, and only with the opt-in; wwwroot, the app folder itself and App_Data itself never.
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(appData, contentRoot, Loader(NewCertificatePfx())));
        foreach (var refused in new[] { Path.Combine(contentRoot, "wwwroot", "keys"), Path.Combine(contentRoot, "keys"), Path.Combine(contentRoot, "App_Data") })
            Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(refused, contentRoot, Loader(NewCertificatePfx()), allowInsideApplicationData: true));
        Assert.Throws<InvalidOperationException>(() => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = appData, CertificateThumbprint = thumbprint, CertificateFile = Path.Combine(contentRoot, "wwwroot", "keyring.pfx"), AllowInsideApplicationData = true,
        }, contentRoot));
        Assert.Throws<InvalidOperationException>(() => ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = appData, CertificateThumbprint = thumbprint, CertificateFile = pfxPath,
        }, contentRoot));                                                                                  // without the opt-in: refused as before

        // With the opt-in, paths relative to the application folder (a shared host's absolute path is often unknown) read the same ring;
        // a relative path that leaves App_Data is refused, and without the opt-in relative paths stay refused.
        var relative = ProductionClinicKeyRing.FromOptions(new ClinicKeyRingOptions
        {
            Directory = Path.Combine("App_Data", "clinic-keyring"), CertificateThumbprint = thumbprint, CertificateFile = Path.Combine("App_Data", "cert", "keyring.pfx"),
            CertificatePassword = "right", AllowInsideApplicationData = true,
        }, contentRoot);
        Assert.Equal(Path.GetFullPath(appData), relative.Directory);
        Assert.Equal([1], relative.Verify());
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(Path.Combine("App_Data", "..", "keys"), contentRoot, Loader(NewCertificatePfx()), allowInsideApplicationData: true));
        Assert.Throws<InvalidOperationException>(() => new ProductionClinicKeyRing(Path.Combine("App_Data", "clinic-keyring"), contentRoot, Loader(NewCertificatePfx())));
        Assert.False(Directory.Exists(outside));
        Assert.Single(Directory.GetFiles(appData));
    }

    private sealed class TestHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Path.Combine(contentRoot, "wwwroot");
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "SchoolManagement.Web";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = contentRoot;
        public string EnvironmentName { get; set; } = "Production";
    }

    // ------------------------------------------------------------------ individual Super Admin identity (O15)

    [Fact]
    public async Task Only_a_super_admin_account_linked_to_one_active_person_is_individual_never_the_shared_account()
    {
        using var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var policy = new LinkedPersonSuperAdminPolicy(db, new Monitor<AccountOptions>(new AccountOptions { SuperAdminEmail = AdminEmail }));
        var provisioning = Provisioning(sp);
        var shared = await SharedSuperAdminIdAsync(sp);

        async Task<(string Id, int StaffId)> PersonAccountAsync()
        {
            var (staffId, _) = await fx.NewTeacherAsync();
            var (result, credential) = await provisioning.CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded);
            var id = (await sp.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(credential!.Email))!.Id;
            return (id, staffId);
        }

        var (personal, personalStaff) = await PersonAccountAsync();
        var (staffOnly, _) = await PersonAccountAsync();
        try
        {
            Assert.True((await provisioning.SetRoleAsync(personal, AppRoles.SuperAdmin)).Succeeded);
            Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: true, accountId: shared)));               // the shared account
            Assert.True(await policy.IsIndividualAsync(new Person(personalStaff, superAdmin: true, accountId: personal)));
            Assert.False(await policy.IsIndividualAsync(new Person(personalStaff, superAdmin: true, verified: false, accountId: personal)));
            Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: false, accountId: personal)));             // the request is not a Super Admin
            Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: true, accountId: staffOnly)));             // the account is not in the role
            Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: true, accountId: "no-such-account")));

            await db.StaffMembers.Where(s => s.Id == personalStaff).ExecuteUpdateAsync(u => u.SetProperty(s => s.ArchivedAt, DateTime.UtcNow));
            Assert.False(await policy.IsIndividualAsync(new Person(personalStaff, superAdmin: true, accountId: personal)));  // the person left
            await db.StaffMembers.Where(s => s.Id == personalStaff).ExecuteUpdateAsync(u => u.SetProperty(s => s.ArchivedAt, (DateTime?)null));
            Assert.True((await provisioning.SetDisabledAsync(personal, true)).Succeeded);
            Assert.False(await policy.IsIndividualAsync(new Person(personalStaff, superAdmin: true, accountId: personal)));  // disabled
        }
        finally
        {
            // Leave the test database with its one Super Admin, as other tests expect.
            await provisioning.SetDisabledAsync(personal, false);
            await provisioning.SetRoleAsync(personal, AppRoles.Staff);
            await provisioning.SetDisabledAsync(personal, true);
            await provisioning.SetDisabledAsync(staffOnly, true);
        }
    }

    // ------------------------------------------------------------------ the Data Protection key ring (D14 Part 1)

    [Fact]
    public void The_data_protection_key_ring_is_off_unless_configured_and_copied_keys_keep_protected_data_readable()
    {
        var (contentRoot, outside) = Folders();
        Assert.False(DataProtectionSetup.Configure(new ServiceCollection(), new ConfigurationBuilder().Build(), contentRoot));
        Assert.Throws<InvalidOperationException>(() => DataProtectionSetup.Configure(new ServiceCollection(),
            Config(Path.Combine(contentRoot, "App_Data", "dp-keys")), contentRoot));
        Assert.Throws<InvalidOperationException>(() => DataProtectionSetup.Configure(new ServiceCollection(), Config("relative"), contentRoot));

        var first = Path.Combine(outside, "dp-1");
        var protector = Provider(first).CreateProtector("THRYD.Test");
        var payload = protector.Protect("signed-in");
        Assert.NotEmpty(Directory.GetFiles(first, "key-*.xml"));

        // H-4: the keys copied into another folder unprotect what the first folder's keys protected.
        var second = Path.Combine(outside, "dp-2");
        Directory.CreateDirectory(second);
        foreach (var f in Directory.GetFiles(first)) File.Copy(f, Path.Combine(second, Path.GetFileName(f)));
        Assert.Equal("signed-in", Provider(second).CreateProtector("THRYD.Test").Unprotect(payload));
        // Another application name cannot read it: every instance must share "THRYD".
        Assert.ThrowsAny<CryptographicException>(() => Provider(second, "Other").CreateProtector("THRYD.Test").Unprotect(payload));

        IConfiguration Config(string dir, string? app = null) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["DataProtection:KeyDirectory"] = dir, ["DataProtection:ApplicationName"] = app }).Build();
        IDataProtectionProvider Provider(string dir, string? app = null)
        {
            var services = new ServiceCollection();
            Assert.True(DataProtectionSetup.Configure(services, Config(dir, app), contentRoot));
            return services.BuildServiceProvider().GetRequiredService<IDataProtectionProvider>();
        }
    }
}
