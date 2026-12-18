using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic in the main application, on the isolated test database: the module needs only its switch on every server
/// (no key ring, certificate, approval or synthetic mode), every clinical page opens to the people the permissions allow, settings
/// left over from the former key ring change nothing, individual Super Admin identity (O15) and the opt-in Data Protection key ring
/// of the sign-in cookies (D14 Part 1).
/// </summary>
[Collection("db")]
public sealed class HealthClinicProductionTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _server;

    /// <summary>
    /// The application as it runs on any server: sign-in on and nothing else set for the clinic, so the module is configured only by
    /// appsettings.json (HealthClinic:Enabled).
    /// </summary>
    private WebApplicationFactory<Program> Server => _server ??= Host(new Dictionary<string, string?>());

    private WebApplicationFactory<Program> Host(Dictionary<string, string?> extra) =>
        fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        }.Concat(extra))));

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

    /// <summary>A fake application folder (…/repo/src/app) inside a fresh temporary folder, and a folder beside the repository.</summary>
    private static (string ContentRoot, string Outside) Folders()
    {
        var root = Path.Combine(Path.GetTempPath(), "thryd-tests", "prod-" + DbFixture.Unique());
        var contentRoot = Path.Combine(root, "repo", "src", "app");
        Directory.CreateDirectory(contentRoot);
        return (contentRoot, Path.Combine(root, "outside"));
    }

    // ------------------------------------------------------------------ signing in

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Person(superAdmin: true),
        sp.GetRequiredService<IOptions<AccountOptions>>(), sp.GetRequiredService<IPeopleDirectoryService>());

    private static async Task<HttpClient> SignInAsync(WebApplicationFactory<Program> host, string email, string password)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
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

    private async Task<HttpClient> SuperAdminAsync(WebApplicationFactory<Program> host)
    {
        string password;
        using (var scope = host.Services.CreateScope())
        {
            var id = await SharedSuperAdminIdAsync(scope.ServiceProvider);
            var (result, reset) = await Provisioning(scope.ServiceProvider).ResetPasswordAsync(id);
            Assert.True(result.Succeeded);
            password = reset!;
        }
        return await SignInAsync(host, AdminEmail, password);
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

    /// <summary>Every clinic page a Super Admin opens without choosing a record first.</summary>
    private static string[] ClinicPages(int student) =>
    [
        "/clinic", "/clinic/today", "/clinic/board", "/clinic/queue", "/clinic/visits", "/clinic/visits/new", $"/clinic/visits/new?studentId={student}",
        "/clinic/daily-log", "/clinic/follow-ups", "/clinic/observation", "/clinic/notifications", "/clinic/students", $"/clinic/students/{student}",
        $"/clinic/students/{student}/conditions/new", "/clinic/medications", "/clinic/medications/orders/new", "/clinic/medications/standing/new",
        "/clinic/medications/errors", "/clinic/medications/errors/new", "/clinic/stock", "/clinic/injuries", "/clinic/injuries/new",
        "/clinic/sick-leave", "/clinic/sick-leave/new", "/clinic/reports", "/clinic/register", "/clinic/documents", "/clinic/staff", "/clinic/setup",
        "/clinic/settings", "/clinic/settings/clinic", "/clinic/settings/medicines", "/clinic/settings/workflows", "/clinic/settings/readiness",
        "/clinic/permissions", "/clinic/access-log", $"/clinic/break-glass/{student}",
    ];

    // ------------------------------------------------------------------ the module on any server

    [Fact]
    public async Task On_any_server_the_module_needs_only_its_switch_and_every_clinical_page_opens()
    {
        var o = Server.Services.GetRequiredService<IOptionsMonitor<HealthClinicOptions>>().CurrentValue;   // the application started
        Assert.True(o.Enabled);
        Assert.IsType<ClinicFileStore>(Server.Services.GetRequiredService<IClinicFileStore>());

        var cls = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(cls);
        var admin = await SuperAdminAsync(Server);

        // The rest of THRYD works, and the module is in the sidebar.
        Assert.Contains("href=\"/clinic\"", Sidebar(await LandingAsync(admin)));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/timetables")).StatusCode);

        // Every clinical page opens: no records lock, no key, no setup-only mode.
        foreach (var url in ClinicPages(student))
        {
            var response = await admin.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.Redirect)
            {
                // A page that first needs a choice (for example a visit) sends the person to another clinic page, never to sign-in.
                var to = response.Headers.Location!.ToString();
                Assert.True(to.StartsWith("/clinic", StringComparison.Ordinal), $"{url} -> {to}");
                response = await admin.GetAsync(to);
            }
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode}");
            var html = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("Records locked", html);
            Assert.DoesNotContain("Setup only", html);
            Assert.DoesNotContain("encryption key", html, StringComparison.OrdinalIgnoreCase);
        }
        var overview = await admin.GetStringAsync("/clinic");
        Assert.Contains("Records open", overview);
        Assert.Contains("Open to permitted staff", overview);
        var readiness = await admin.GetStringAsync("/clinic/settings/readiness");
        Assert.Contains("Clinical records are open to permitted staff", readiness);
        Assert.DoesNotContain("key ring", readiness.Replace("Data Protection key ring", ""), StringComparison.OrdinalIgnoreCase);

        // Permissions still decide: a staff account without a clinic grant is refused everywhere.
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        using (var scope = Server.Services.CreateScope())
        {
            var (result, c) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
        }
        var staff = await SignInAsync(Server, credential.Email, credential.Password);
        foreach (var url in new[] { "/clinic", "/clinic/board", "/clinic/visits", $"/clinic/students/{student}", "/clinic/medications", "/clinic/injuries", "/clinic/sick-leave", "/clinic/reports" })
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Settings_left_over_from_the_former_key_ring_change_nothing()
    {
        var (_, outside) = Folders();
        var keys = Path.Combine(outside, "keys-never-installed");
        // A server whose environment still carries the former settings: they are not read.
        await using var host = Host(new Dictionary<string, string?>
        {
            ["HealthClinic:RealDataApproved"] = "false", ["HealthClinic:SyntheticDataOnly"] = "false",
            ["HealthClinic:KeyRing:Directory"] = keys, ["HealthClinic:KeyRing:CertificateThumbprint"] = string.Concat(Enumerable.Repeat("AB", 20)),
            ["HealthClinic:KeyRing:CertificateFile"] = Path.Combine(outside, "missing.pfx"), ["HealthClinic:DevelopmentKeyDirectory"] = Path.Combine(outside, "dev"),
        });
        var cls = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(cls);
        var admin = await SuperAdminAsync(host);
        foreach (var url in new[] { "/clinic", "/clinic/board", "/clinic/visits", $"/clinic/students/{student}", "/clinic/medications", "/clinic/injuries", "/clinic/reports" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        Assert.False(Directory.Exists(outside));                                               // nothing created, nothing looked for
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

    // ------------------------------------------------------------------ the Data Protection key ring (sign-in cookies, D14 Part 1)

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
