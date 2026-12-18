using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Controllers;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1a on the isolated test database with synthetic records only: the clinic access policy (sign-in
/// required, no "Working as" bypass, no implicit Super Admin clinical access, service-level checks, flags off by default),
/// break-glass (account identity only, reason and acknowledgement, one student, expiry and end, logging with the session id,
/// notices and review, refusal of non-individual accounts with real data), the extended access log (legacy calls unchanged,
/// action values, indexes, no commit of pending clinic writes, no edit or delete), the consent schema (purposes, scope and
/// validity constraints, Student Affairs kept to purposes 1–5) and the migration's protected rollback.
/// </summary>
[Collection("db")]
public sealed class HealthClinicSecurityTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _signedIn, _signInOff;

    // ------------------------------------------------------------------ hosts and doubles

    /// <summary>Sign-in required, staff sign-in allowed, Health &amp; Clinic switched on (development data).</summary>
    private WebApplicationFactory<Program> SignedInHost => _signedIn ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["HealthClinic:Enabled"] = "true",
            ["PtcPortal:SubmitPermitLimit"] = "1000", ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        })));

    /// <summary>Sign-in switched off (the fixture's mode) with the clinic switched on.</summary>
    private WebApplicationFactory<Program> SignInOffHost => _signInOff ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?> { ["HealthClinic:Enabled"] = "true" })));

    private sealed class Person(int? staffId = null, bool superAdmin = false, bool verified = true, string? accountId = null, string? name = null) : ICurrentUser
    {
        public string? Name => name ?? (superAdmin ? null : $"Staff {staffId}");
        public int? StaffId => staffId;
        public bool IsVerified => verified;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => verified ? accountId ?? "acct-" + (staffId?.ToString() ?? "admin") : null;
        public string? AccountUserName => verified ? (superAdmin ? AdminEmail : $"staff{staffId}@example.test") : null;
    }

    private sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class Individual(bool yes) : IIndividualAccountPolicy
    {
        public Task<bool> IsIndividualAsync(ICurrentUser user, CancellationToken ct = default) => Task.FromResult(yes);
    }

    /// <summary>Test-only module access: a fixed whole-school reach for the listed clinic permissions (never registered in the app).</summary>
    private sealed class FixedModules(ICurrentUser user, params ClinicPermission[] held) : IModuleAccess
    {
        public int? StaffId => user.StaffId;
        public bool IsSuperAdmin => user.IsSuperAdmin;
        public Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) => Task.FromResult(true);   // the Super Admin shortcut: must not matter
        public Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default) =>
            Task.FromResult(module == ErpModule.HealthClinic && held.Contains((ClinicPermission)permission) ? ModuleReach.Everyone : ModuleReach.None);
        public Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) => Task.FromResult(true);
    }

    private static AccountOptions SignInOn => new() { RequireAuthentication = true };

    private static ClinicAccess Clinic(ICurrentUser user, IModuleAccess modules, bool enabled = true, bool signIn = true) =>
        new(modules, user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = signIn }), new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = enabled }));

    private sealed record Clinical(IServiceScope Scope, SchoolDbContext Db, BreakGlassService BreakGlass, ClinicAccessLogService Log, ClinicAccessRecorder Recorder) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Clinical As(ICurrentUser user, IClinicAccess clinic, bool individual = true)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var recorder = new ClinicAccessRecorder(db, new SensitiveAccessLogger(db, user, sp.GetRequiredService<IHttpContextAccessor>()));
        var options = new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true });
        return new Clinical(scope, db, new BreakGlassService(db, clinic, user, new Individual(individual), options, new ModuleActivityLog(db, user), recorder),
            new ClinicAccessLogService(db, clinic, user), recorder);
    }

    /// <summary>A verified Super Admin; an individual (one person's) account unless <paramref name="individual"/> is false.</summary>
    private Clinical AsSuperAdmin(string account, bool individual = true)
    {
        var admin = new Person(superAdmin: true, accountId: account, name: "Super Admin");
        return As(admin, Clinic(admin, new FixedModules(admin)), individual);
    }

    private Clinical AsStaff(int staffId, params ClinicPermission[] held)
    {
        var staff = new Person(staffId);
        return As(staff, Clinic(staff, new FixedModules(staff, held)));
    }

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private async Task<int> StudentAsync()
    {
        await using var db = fx.NewContext();
        var classId = await db.Classes.Where(c => c.IsActive).Select(c => c.Id).FirstAsync();
        return (await fx.NewStudentAsync(classId)).Item1;
    }

    private const string GoodReason = "Synthetic emergency: student collapsed in the gym";

    // ------------------------------------------------------------------ access policy (service level)

    [Fact]
    public async Task Clinic_access_needs_a_verified_sign_in_and_gives_the_super_admin_every_clinic_permission()
    {
        var admin = new Person(superAdmin: true);
        var all = Enum.GetValues<ClinicPermission>();

        // Signed-in, verified Super Admin: every clinic permission, from the role (owner decision, 16 Dec 2026), whatever the grants say.
        var verified = Clinic(admin, new FixedModules(admin));
        var held = new List<ClinicPermission>();
        foreach (var p in all) if (await verified.HasAsync(p)) held.Add(p);
        Assert.Equal(all, held);
        Assert.True(verified.IsVerifiedSuperAdmin);
        await verified.EnsureAsync(ClinicPermission.VisitsView);
        await verified.EnsureAsync(ClinicPermission.HealthDocumentsOpen);

        // Sign-in switched off, an anonymous or "Working as" request (never verified): nothing at all, for anyone.
        foreach (var user in new ICurrentUser[] { new Person(superAdmin: true, verified: false), new Person(7, verified: false) })
        {
            var anon = Clinic(user, new FixedModules(user, all));
            Assert.False(anon.Verified);
            Assert.False(anon.IsVerifiedSuperAdmin);
            Assert.False(await anon.AnyAsync());
            foreach (var p in all) Assert.False(await anon.HasAsync(p));
            var denied = await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => anon.EnsureAsync(ClinicPermission.OverviewView));
            Assert.Equal(ClinicAccess.SignInRequired, denied.Message);
        }
        var signInOff = Clinic(admin, new FixedModules(admin, all), signIn: false);           // a signed-in claim without sign-in required
        Assert.False(await signInOff.HasAsync(ClinicPermission.OverviewView));
        Assert.False(signInOff.IsVerifiedSuperAdmin);

        // A staff account holds exactly its whole-school grants; none means none.
        var staff = new Person(11);
        var nurse = Clinic(staff, new FixedModules(staff, ClinicPermission.VisitsView));
        Assert.True(await nurse.HasAsync(ClinicPermission.VisitsView));
        Assert.False(await nurse.HasAsync(ClinicPermission.ProfilesView));
        Assert.False(await Clinic(staff, new FixedModules(staff)).AnyAsync());
        Assert.False(await Clinic(staff, new FixedModules(staff)).HasAsync(ClinicPermission.OverviewView));

        // Switched off: nothing, and the services answer "not found".
        var off = Clinic(admin, new FixedModules(admin), enabled: false);
        Assert.False(await off.HasAsync(ClinicPermission.OverviewView));
        Assert.Throws<ClinicDisabledException>(() => off.EnsureVerified());
    }

    [Fact]
    public async Task A_stage_scoped_grant_gives_no_clinic_permission()
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        await using (var db = fx.NewContext())
        {
            db.ModuleAccessGrants.Add(new ModuleAccessGrant
            {
                Module = ErpModule.HealthClinic, Permission = (int)ClinicPermission.VisitsView, GranteeKind = HrGranteeKind.StaffMember,
                StaffMemberId = staffId, Scope = ModuleGrantScope.Stage, ScopeValue = "primary", GrantedBy = "Test",
            });
            await db.SaveChangesAsync();
        }
        using var scope = fx.Factory.Services.CreateScope();
        var db2 = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var staff = new Person(staffId);
        var clinic = Clinic(staff, new ModuleAccess(db2, staff));
        Assert.False(await clinic.HasAsync(ClinicPermission.VisitsView));                   // clinic grants count only for the whole school
    }

    [Fact]
    public void The_application_uses_the_real_clinic_policy_and_the_switches_are_off_by_default()
    {
        using var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        Assert.IsType<ClinicAccess>(sp.GetRequiredService<IClinicAccess>());
        Assert.IsType<LinkedPersonSuperAdminPolicy>(sp.GetRequiredService<IIndividualAccountPolicy>());
        Assert.IsType<ClinicFileStore>(sp.GetRequiredService<IClinicFileStore>());
        // ClinicAccess is the application's only clinic policy (full-access doubles live in the tests).
        Assert.Equal([typeof(ClinicAccess)], typeof(Program).Assembly.GetTypes().Where(t => t.IsClass && typeof(IClinicAccess).IsAssignableFrom(t)).ToArray());
        // The code default is off; the application (appsettings.json, the same everywhere) switches the module on.
        Assert.False(new HealthClinicOptions().Enabled);
        Assert.True(sp.GetRequiredService<IOptions<HealthClinicOptions>>().Value.Enabled);
        Assert.Equal(8, (int)StaffAccessRule.HealthClinic);
        Assert.Equal(7, (int)StaffAccessRule.StudentAffairs);
    }

    [Fact]
    public async Task No_account_is_an_individual_super_admin_account_yet()
    {
        var policy = new NoIndividualAccountsYet();
        Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: true, name: "Super Admin")));
        Assert.False(await policy.IsIndividualAsync(new Person(superAdmin: true, name: "A typed personal name")));
    }

    // ------------------------------------------------------------------ routes

    [Fact]
    public async Task While_switched_off_every_clinic_address_is_not_found()
    {
        var off = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["HealthClinic:Enabled"] = "false" })));
        var client = off.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var url in new[] { "/clinic", "/clinic/permissions", "/clinic/access-log", "/clinic/break-glass/1", "/clinic/break-glass/sessions/1", "/attendance/excuses" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync("/clinic/break-glass/1", new FormUrlEncodedContent([]))).StatusCode);
        // Signed-out visitors of a sign-in host cannot tell it from any unknown address either (both lead to the sign-in page).
        var anonymous = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:Enabled"] = "true", ["HealthClinic:Enabled"] = "false" })))
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var clinic = await anonymous.GetAsync("/clinic");
        var unknown = await anonymous.GetAsync("/no-such-page-" + DbFixture.Unique());
        Assert.Equal(unknown.StatusCode, clinic.StatusCode);
        Assert.Equal(unknown.Headers.Location?.GetLeftPart(UriPartial.Path) ?? unknown.Headers.Location?.ToString().Split('?')[0],
            clinic.Headers.Location?.GetLeftPart(UriPartial.Path) ?? clinic.Headers.Location?.ToString().Split('?')[0]);
        // The sidebar keeps the muted entry (no link).
        var html = await off.CreateClient().GetStringAsync("/");
        var sidebar = html[..html.IndexOf("</aside>", StringComparison.Ordinal)];
        Assert.Contains("<span>Health &amp; Clinic</span>", sidebar);
        Assert.DoesNotContain("href=\"/clinic\"", sidebar);
        Assert.Contains("switched off on this server", sidebar);                                     // "Off", not "Soon"
    }

    [Fact]
    public async Task Switched_on_the_clinic_refuses_to_start_on_a_database_missing_migrations_and_switched_off_reads_nothing()
    {
        static IServiceProvider Host(bool enabled, string database) => new ServiceCollection()
            .AddSingleton(Options.Create(new HealthClinicOptions { Enabled = enabled }))
            .AddDbContext<SchoolDbContext>(o => o.UseSqlServer($"Server=.;Database={database};Trusted_Connection=True;TrustServerCertificate=True"))
            .BuildServiceProvider();
        var missing = "SchoolManagementDb_NoSuchDatabase_" + DbFixture.Unique();               // never created: every migration is pending
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => HealthClinicStartup.EnsureSchemaAsync(Host(true, missing)));
        Assert.Contains("missing", ex.Message);
        Assert.Contains("20261218040517_Baseline", ex.Message);                                 // the single migration since the Baseline
        Assert.Contains("Nothing was changed", ex.Message);
        await HealthClinicStartup.EnsureSchemaAsync(Host(false, missing));                     // switched off: not even read
        await HealthClinicStartup.EnsureSchemaAsync(Host(true, new SqlConnectionStringBuilder(DbFixture.ConnectionString).InitialCatalog)); // migrated: starts
        await using var master = new SqlConnection("Server=.;Database=master;Trusted_Connection=True;TrustServerCertificate=True");
        await master.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @n", master);
        cmd.Parameters.AddWithValue("@n", missing);
        Assert.Equal(0, (int)(await cmd.ExecuteScalarAsync())!);                                    // the check created nothing
    }

    [Fact]
    public async Task With_sign_in_off_nobody_reaches_the_clinic_not_even_working_as_or_administration_mode()
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        var client = SignInOffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var url in new[] { "/clinic", "/clinic/permissions", "/clinic/access-log", "/clinic/break-glass/1" })
        {
            var r = await client.GetAsync(url);                                              // Administration mode (the old "Super Admin")
            Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
            Assert.Contains("Health &amp; Clinic requires sign-in", await r.Content.ReadAsStringAsync());
        }
        var workingAs = new HttpRequestMessage(HttpMethod.Get, "/clinic");
        workingAs.Headers.Add("Cookie", $"{HttpCurrentUser.OperatorCookie}={staffId}");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(workingAs)).StatusCode);
        var html = await SignInOffHost.CreateClient().GetStringAsync("/");
        Assert.DoesNotContain("href=\"/clinic\"", html[..html.IndexOf("</aside>", StringComparison.Ordinal)]);
        Assert.Contains("requires a verified sign-in", html[..html.IndexOf("</aside>", StringComparison.Ordinal)]);   // muted, not "Soon"
    }

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Person(superAdmin: true, name: "Super Admin"),
        sp.GetRequiredService<IOptions<AccountOptions>>(), sp.GetRequiredService<IPeopleDirectoryService>());

    private async Task<(HttpClient Client, string AccountId)> SuperAdminAsync()
    {
        string password, id;
        using (var scope = SignedInHost.Services.CreateScope())
        {
            var created = await Provisioning(scope.ServiceProvider).EnsureSuperAdminAsync();
            id = (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(AdminEmail))!.Id;
            password = created?.Password ?? "";
        }
        if (password.Length == 0)
        {
            using var scope = SignedInHost.Services.CreateScope();
            var (result, reset) = await Provisioning(scope.ServiceProvider).ResetPasswordAsync(id);
            Assert.True(result.Succeeded);
            password = reset!;
        }
        return (await SignInAsync(AdminEmail, password), id);
    }

    /// <summary>A signed-in individual Super Admin: a staff member's own account given the Super Admin role (the only kind that can
    /// use break-glass). Disposing it removes the role and disables the account, leaving the test database's one Super Admin.</summary>
    private sealed class IndividualAdmin(HttpClient client, string accountId, int staffId, string email, Func<Task> undo) : IAsyncDisposable
    {
        public HttpClient Client => client;
        public string AccountId => accountId;
        public int StaffId => staffId;
        public string Email => email;
        public async ValueTask DisposeAsync() => await undo();
    }

    private async Task<IndividualAdmin> IndividualSuperAdminAsync()
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        string id;
        using (var scope = SignedInHost.Services.CreateScope())
        {
            var provisioning = Provisioning(scope.ServiceProvider);
            var (result, c) = await provisioning.CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
            id = (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(credential.Email))!.Id;
            Assert.True((await provisioning.SetRoleAsync(id, AppRoles.SuperAdmin)).Succeeded);
        }
        var client = await SignInAsync(credential.Email, credential.Password);
        return new IndividualAdmin(client, id, staffId, credential.Email, async () =>
        {
            using var scope = SignedInHost.Services.CreateScope();
            var provisioning = Provisioning(scope.ServiceProvider);
            await provisioning.SetRoleAsync(id, AppRoles.Staff);
            await provisioning.SetDisabledAsync(id, true);
        });
    }

    private async Task<(HttpClient Client, int StaffId)> StaffAsync(params ClinicPermission[] grants)
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        using (var scope = SignedInHost.Services.CreateScope())
        {
            var (result, c) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
            if (grants.Length > 0)
                Ok(await new ModuleGrantService(scope.ServiceProvider.GetRequiredService<SchoolDbContext>(), new Person(superAdmin: true)).GrantAsync(ClinicCatalog.Catalog,
                    new ModuleGrantForm { GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = grants.Select(g => (int)g).ToList() }));
        }
        return (await SignInAsync(credential.Email, credential.Password), staffId);
    }

    private async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = SignedInHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var page = await (await client.GetAsync("/account/login")).Content.ReadAsStringAsync();
        var response = await client.PostAsync("/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token.Match(page).Groups[1].Value, ["Email"] = email, ["Password"] = password, ["RememberMe"] = "false",
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private static async Task<string> TokenAsync(HttpClient client, string url) =>
        Token.Match(await (await client.GetAsync(url)).Content.ReadAsStringAsync()).Groups[1].Value;

    [Fact]
    public async Task Signed_in_access_follows_the_grants_and_pages_are_never_cached()
    {
        var anonymous = SignedInHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var r0 = await anonymous.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.Redirect, r0.StatusCode);                                // sign in first
        Assert.Contains("/account/login", r0.Headers.Location!.ToString());

        var (none, _) = await StaffAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await none.GetAsync("/clinic")).StatusCode);   // no grant, no clinic
        Assert.Equal(HttpStatusCode.Forbidden, (await none.GetAsync("/clinic/access-log")).StatusCode);

        var (lead, _) = await StaffAsync(ClinicPermission.OverviewView, ClinicPermission.AccessLogView);
        var overview = await lead.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Development / test data only", html);                          // no development or lock banner
        Assert.DoesNotContain("Records locked", html);
        Assert.Contains("href=\"/clinic\"", html[..html.IndexOf("</aside>", StringComparison.Ordinal)]);   // sidebar: held permission
        Assert.Contains("no-store", overview.Headers.CacheControl!.ToString());
        Assert.Contains("noindex", string.Join(",", overview.Headers.GetValues("X-Robots-Tag")));
        Assert.Equal("no-cache", string.Join(",", overview.Headers.GetValues("Pragma")));
        Assert.Equal(HttpStatusCode.OK, (await lead.GetAsync("/clinic/access-log")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lead.GetAsync("/clinic/permissions")).StatusCode);       // Super Admin only
        var student = await StudentAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await lead.GetAsync($"/clinic/break-glass/{student}")).StatusCode);  // not grantable

        var (nurse, _) = await StaffAsync(ClinicPermission.VisitsView);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/clinic")).StatusCode);        // the overview needs its own permission
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/clinic/access-log")).StatusCode);

        var (admin, _) = await SuperAdminAsync();
        foreach (var url in new[] { "/clinic", "/clinic/permissions", "/clinic/access-log" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        var adminHtml = await admin.GetStringAsync("/clinic");
        Assert.Contains("href=\"/clinic\"", adminHtml[..adminHtml.IndexOf("</aside>", StringComparison.Ordinal)]);
        // The Super Admin cannot give a stage-limited clinic grant.
        var (target, _) = await fx.NewTeacherAsync();
        var grant = await admin.PostAsync("/clinic/permissions/grant", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await TokenAsync(admin, "/clinic/permissions"), ["GranteeKind"] = "StaffMember", ["StaffMemberId"] = target.ToString(),
            ["Scope"] = "Stage", ["Stage"] = "primary", ["Permissions"] = ((int)ClinicPermission.VisitsView).ToString(),
        }));
        Assert.Equal(HttpStatusCode.Redirect, grant.StatusCode);
        await using var db = fx.NewContext();
        Assert.False(await db.ModuleAccessGrants.AnyAsync(g => g.Module == ErpModule.HealthClinic && g.StaffMemberId == target));
    }

    // ------------------------------------------------------------------ break-glass

    [Fact]
    public async Task Break_glass_records_the_signed_in_account_never_a_typed_name_and_logs_each_access()
    {
        var student = await StudentAsync();
        // The shared Super Admin account is nobody's own account: the page says so and starting is refused.
        var (shared, _) = await SuperAdminAsync();
        Assert.Contains("not a verified individual account", await shared.GetStringAsync($"/clinic/break-glass/{student}"));
        var sharedStart = await shared.PostAsync($"/clinic/break-glass/{student}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await TokenAsync(shared, "/clinic/permissions"), ["Reason"] = GoodReason, ["Acknowledged"] = "true",
        }));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sharedStart.StatusCode);
        await using (var db = fx.NewContext()) Assert.False(await db.HealthBreakGlassSessions.AnyAsync(s => s.StudentId == student));

        await using var individual = await IndividualSuperAdminAsync();
        var admin = individual.Client;
        var accountId = individual.AccountId;
        var page = await admin.GetAsync($"/clinic/break-glass/{student}");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.DoesNotContain("name=\"ActorAccountName\"", html);
        Assert.DoesNotContain("name=\"Name\"", html);
        Assert.DoesNotContain("not a verified individual account", html);
        var token = Token.Match(html).Groups[1].Value;

        async Task<HttpResponseMessage> Start(Dictionary<string, string> fields)
        {
            fields["__RequestVerificationToken"] = token;
            return await admin.PostAsync($"/clinic/break-glass/{student}", new FormUrlEncodedContent(fields));
        }
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Start(new() { ["Reason"] = "Too short", ["Acknowledged"] = "true" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Start(new() { ["Reason"] = GoodReason })).StatusCode);       // no acknowledgement
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Start(new() { ["Reason"] = "                         ", ["Acknowledged"] = "true" })).StatusCode);
        await using (var db = fx.NewContext()) Assert.False(await db.HealthBreakGlassSessions.AnyAsync(s => s.StudentId == student));

        // Typed identity fields are ignored: the session names the signed-in account.
        var started = await Start(new()
        {
            ["Reason"] = GoodReason, ["Acknowledged"] = "true", ["ActorAccountName"] = "Dr Typed Name", ["ActorDisplayName"] = "Dr Typed Name",
            ["ActorUserAccountId"] = "someone-else", ["ActorIsIndividual"] = "true", ["Name"] = "Dr Typed Name", ["ActorStaffId"] = "1",
        });
        Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
        HealthBreakGlassSession session;
        await using (var db = fx.NewContext()) session = await db.HealthBreakGlassSessions.AsNoTracking().SingleAsync(s => s.StudentId == student);
        Assert.Equal(accountId, session.ActorUserAccountId);
        Assert.Equal(individual.Email, session.ActorAccountName);
        Assert.DoesNotContain("Typed", session.ActorDisplayName ?? "");
        Assert.Equal(individual.StaffId, session.ActorStaffId);                              // the account's own person, never the typed "1"
        Assert.True(session.ActorIsIndividual);
        Assert.Equal(GoodReason, session.Reason);
        Assert.True(session.ReasonAcknowledged);
        Assert.Equal(BreakGlassReviewStatus.Pending, session.ReviewStatus);
        Assert.Equal(TimeSpan.FromMinutes(30), session.ExpiresAt - session.StartedAt);
        Assert.Equal($"/clinic/break-glass/sessions/{session.Id}", started.Headers.Location!.ToString());

        // A second session for the same student is refused while this one runs.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Start(new() { ["Reason"] = GoodReason, ["Acknowledged"] = "true" })).StatusCode);

        // Each access is logged with the session id and the student.
        var view = await admin.GetAsync($"/clinic/break-glass/sessions/{session.Id}");
        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Contains("Break-glass access by", await view.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/clinic/break-glass/sessions/{session.Id}")).StatusCode);
        await using (var db = fx.NewContext())
        {
            var rows = await db.SensitiveAccessLogs.AsNoTracking().Where(l => l.BreakGlassSessionId == session.Id).ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.All(rows, l =>
            {
                Assert.Equal(ErpModule.HealthClinic, l.Module);
                Assert.Equal(SensitiveAccessAction.BreakGlassView, l.Action);
                Assert.Equal(student, l.SubjectStudentId);
                Assert.False(string.IsNullOrEmpty(l.Actor));
            });
        }

        // The Super Admin sees their own session in the access log.
        var log = await admin.GetStringAsync("/clinic/access-log");
        Assert.Contains($"data-session=\"{session.Id}\"", log);

        // Ended: not usable again (and no further access row).
        var end = await admin.PostAsync($"/clinic/break-glass/sessions/{session.Id}/end", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await TokenAsync(admin, $"/clinic/break-glass/sessions/{session.Id}"),
        }));
        Assert.Equal(HttpStatusCode.Redirect, end.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync($"/clinic/break-glass/sessions/{session.Id}")).StatusCode);
        await using (var db = fx.NewContext())
        {
            Assert.Equal(3, await db.SensitiveAccessLogs.CountAsync(l => l.BreakGlassSessionId == session.Id));   // the token fetch above was the third access
            Assert.NotNull((await db.HealthBreakGlassSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id)).EndedAt);
        }

        // Staff cannot open another account's session, even with every access-log permission.
        var (lead, _) = await StaffAsync(ClinicPermission.OverviewView, ClinicPermission.AccessLogView);
        Assert.Equal(HttpStatusCode.Forbidden, (await lead.GetAsync($"/clinic/break-glass/sessions/{session.Id}")).StatusCode);
    }

    [Fact]
    public async Task Only_a_verified_super_admin_starts_break_glass_and_expired_sessions_cannot_be_reused()
    {
        var student = await StudentAsync();
        var form = new BreakGlassForm { Reason = GoodReason, Acknowledged = true };

        using (var staff = AsStaff(21, Enum.GetValues<ClinicPermission>()))                   // every clinic permission: still no break-glass
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.BreakGlass.StartAsync(student, form));
        var unverifiedAdmin = new Person(superAdmin: true, verified: false);
        using (var anon = As(unverifiedAdmin, Clinic(unverifiedAdmin, new FixedModules(unverifiedAdmin))))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => anon.BreakGlass.StartAsync(student, form));

        var account = "acct-" + DbFixture.Unique();
        int id;
        using (var h = AsSuperAdmin(account))
        {
            var r = await h.BreakGlass.StartAsync(student, form);
            Ok(r);
            id = r.EntityId!.Value;
            Assert.NotNull(await h.BreakGlass.OpenAsync(id));
        }
        // Another Super Admin account cannot use it.
        using (var other = AsSuperAdmin("acct-other-" + DbFixture.Unique()))
            Assert.Null(await other.BreakGlass.OpenAsync(id));

        // Past its expiry: refused, and a new session needs a new reason.
        await using (var db = fx.NewContext())
            await db.HealthBreakGlassSessions.Where(s => s.Id == id).ExecuteUpdateAsync(u => u
                .SetProperty(s => s.StartedAt, s => s.StartedAt.AddHours(-2)).SetProperty(s => s.ExpiresAt, s => s.ExpiresAt.AddHours(-2)));
        using (var h = AsSuperAdmin(account))
        {
            await Assert.ThrowsAsync<BreakGlassExpiredException>(() => h.BreakGlass.OpenAsync(id));
            Ok(await h.BreakGlass.StartAsync(student, form));                                    // a fresh session is allowed
            Assert.Equal(1, await h.Db.SensitiveAccessLogs.CountAsync(l => l.BreakGlassSessionId == id));
        }
    }

    [Fact]
    public async Task A_non_individual_account_is_refused_break_glass()
    {
        var student = await StudentAsync();
        var form = new BreakGlassForm { Reason = GoodReason, Acknowledged = true };
        using (var shared = AsSuperAdmin("acct-shared-" + DbFixture.Unique(), individual: false))
        {
            var r = await shared.BreakGlass.StartAsync(student, form);
            Assert.False(r.Succeeded);
            Assert.Equal(BreakGlassService.NotIndividual, r.Errors.First().Value);
            Assert.False(await shared.Db.HealthBreakGlassSessions.AnyAsync(s => s.StudentId == student));
        }
        // A session cannot be used once the account is no longer an individual one.
        var account = "acct-was-ind-" + DbFixture.Unique();
        int id;
        using (var before = AsSuperAdmin(account))
        {
            var r = await before.BreakGlass.StartAsync(student, form);
            Ok(r);
            id = r.EntityId!.Value;
        }
        using (var later = AsSuperAdmin(account, individual: false))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => later.BreakGlass.OpenAsync(id));
        // An account Accounts has verified as individual (a test double here) is accepted and recorded as such.
        using (var individual = AsSuperAdmin("acct-ind-" + DbFixture.Unique()))
        {
            var r = await individual.BreakGlass.StartAsync(student, form);
            Ok(r);
            Assert.True((await individual.Db.HealthBreakGlassSessions.AsNoTracking().SingleAsync(s => s.Id == r.EntityId)).ActorIsIndividual);
        }
    }

    [Fact]
    public async Task Sessions_raise_a_notice_without_clinical_detail_and_are_reviewed_once_by_someone_else()
    {
        var student = await StudentAsync();
        var account = "acct-" + DbFixture.Unique();
        int id;
        using (var h = AsSuperAdmin(account))
        {
            var r = await h.BreakGlass.StartAsync(student, new BreakGlassForm { Reason = GoodReason + " (anaphylaxis suspected)", Acknowledged = true });
            Ok(r);
            id = r.EntityId!.Value;
            var mine = await h.BreakGlass.NoticesAsync();
            Assert.Contains(mine, n => n.SessionId == id);
            // The Super Admin holds the access log (every clinic permission), but no account reviews a session it used itself.
            var own = await h.BreakGlass.ReviewAsync(id, new BreakGlassReviewForm { Outcome = BreakGlassReviewOutcome.Justified });
            Assert.False(own.Succeeded);
            Assert.Contains(own.Errors, e => e.Value.Contains("account that used it", StringComparison.Ordinal));
            var page = await h.Log.PageAsync(new ClinicAccessLogQuery());
            Assert.False(page.OwnSessionsOnly);
            Assert.Contains(page.Sessions, s => s.Id == id);
            Assert.True(page.CanReview);
        }

        using (var reviewer = AsStaff(31, ClinicPermission.AccessLogView))
        {
            var notices = await reviewer.BreakGlass.NoticesAsync();
            var notice = Assert.Single(notices, n => n.SessionId == id);
            Assert.StartsWith("Break-glass access to a student's health record at ", notice.Text);
            Assert.DoesNotContain("anaphylaxis", notice.Text);                                     // no clinical detail
            Assert.DoesNotContain("collapsed", notice.Text);
            var studentName = await reviewer.Db.Students.Where(s => s.Id == student).Select(s => s.FullName).SingleAsync();
            Assert.DoesNotContain(studentName, notice.Text);                                      // nor the student

            Assert.False((await reviewer.BreakGlass.ReviewAsync(id, new BreakGlassReviewForm())).Succeeded);   // outcome required
            Assert.False((await reviewer.BreakGlass.ReviewAsync(id, new BreakGlassReviewForm { Outcome = BreakGlassReviewOutcome.Questioned })).Succeeded);   // note required
            Ok(await reviewer.BreakGlass.ReviewAsync(id, new BreakGlassReviewForm { Outcome = BreakGlassReviewOutcome.Questioned, Note = "Synthetic: ask why the nurse was not called" }));
            Assert.False((await reviewer.BreakGlass.ReviewAsync(id, new BreakGlassReviewForm { Outcome = BreakGlassReviewOutcome.Justified })).Succeeded);   // once only
            var row = await reviewer.Db.HealthBreakGlassSessions.AsNoTracking().SingleAsync(s => s.Id == id);
            Assert.Equal(BreakGlassReviewOutcome.Questioned, row.ReviewOutcome);
            Assert.Equal("Staff 31", row.ReviewedBy);
            Assert.DoesNotContain(await reviewer.BreakGlass.NoticesAsync(), n => n.SessionId == id);   // no longer pending
            Assert.True((await reviewer.Log.PageAsync(new ClinicAccessLogQuery())).CanReview);
        }

        using (var none = AsStaff(32))
        {
            Assert.Empty(await none.BreakGlass.NoticesAsync());
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => none.Log.PageAsync(new ClinicAccessLogQuery()));
        }
        // The account that used a session cannot review it, even holding the access-log permission.
        var staff = new Person(33, accountId: account);
        using (var self = As(staff, Clinic(staff, new FixedModules(staff, ClinicPermission.AccessLogView))))
        {
            int second;
            using (var h = AsSuperAdmin(account))
            {
                var r = await h.BreakGlass.StartAsync(await StudentAsync(), new BreakGlassForm { Reason = GoodReason, Acknowledged = true });
                Ok(r);
                second = r.EntityId!.Value;
            }
            Assert.False((await self.BreakGlass.ReviewAsync(second, new BreakGlassReviewForm { Outcome = BreakGlassReviewOutcome.Justified })).Succeeded);
        }
    }

    // ------------------------------------------------------------------ access log (D1, O1)

    [Fact]
    public async Task The_four_argument_logger_is_unchanged_and_the_new_overload_records_the_details()
    {
        // The Student Affairs signature still exists exactly as before.
        var legacy = typeof(ISensitiveAccessLogger).GetMethod(nameof(ISensitiveAccessLogger.RecordAsync),
            [typeof(ErpModule), typeof(string), typeof(int), typeof(string), typeof(CancellationToken)]);
        Assert.NotNull(legacy);
        Assert.Equal(2, typeof(ISensitiveAccessLogger).GetMethods().Length);

        var student = await StudentAsync();
        using var scope = fx.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
        var user = new Person(41);
        var logger = new SensitiveAccessLogger(db, user, scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>());
        var marker = "Synthetic-" + DbFixture.Unique();
        await logger.RecordAsync(ErpModule.StudentAffairs, marker, 1, "Identity numbers");
        await logger.RecordAsync(ErpModule.HealthClinic, marker, 2, "Health profile", SensitiveAccessAction.Print, student, "Trip pack", 77);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => logger.RecordAsync(ErpModule.HealthClinic, marker, 3, "x", (SensitiveAccessAction)9, null, null, null));
        var rows = await db.SensitiveAccessLogs.AsNoTracking().Where(l => l.RecordType == marker).OrderBy(l => l.RecordId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Null(rows[0].Action);                                                              // legacy rows: no action, subject, reason or session
        Assert.Null(rows[0].SubjectStudentId);
        Assert.Null(rows[0].Reason);
        Assert.Null(rows[0].BreakGlassSessionId);
        Assert.Equal("Staff 41", rows[0].Actor);
        Assert.Equal(SensitiveAccessAction.Print, rows[1].Action);
        Assert.Equal(student, rows[1].SubjectStudentId);
        Assert.Equal("Trip pack", rows[1].Reason);
        Assert.Equal(77, rows[1].BreakGlassSessionId);                                           // no foreign key: a log row stands alone
        Assert.Equal([1, 2, 3, 4, 5, 6], Enum.GetValues<SensitiveAccessAction>().Select(a => (int)a).ToArray());
    }

    [Fact]
    public async Task Recording_an_access_never_commits_a_pending_clinic_write()
    {
        var marker = "Synthetic-" + DbFixture.Unique();
        using (var h = AsStaff(51, ClinicPermission.AccessLogView))
        {
            // A pending write and no transaction: refused, and nothing is saved.
            h.Db.ModuleActivities.Add(new ModuleActivity { Module = ErpModule.HealthClinic, RecordType = marker, RecordId = 1, Action = "Pending", At = DateTime.UtcNow });
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => h.Recorder.RecordAsync(marker, 1, "Visit", SensitiveAccessAction.View, null));
            Assert.Equal(ClinicAccessRecorder.PendingChanges, ex.Message);
        }
        await using (var db = fx.NewContext())
        {
            Assert.False(await db.ModuleActivities.AnyAsync(a => a.RecordType == marker));
            Assert.False(await db.SensitiveAccessLogs.AnyAsync(l => l.RecordType == marker));
        }
        // Inside the caller's explicit transaction: the write and the access row commit or roll back together.
        using (var h = AsStaff(52, ClinicPermission.AccessLogView))
        {
            await using var tx = await h.Db.Database.BeginTransactionAsync();
            h.Db.ModuleActivities.Add(new ModuleActivity { Module = ErpModule.HealthClinic, RecordType = marker, RecordId = 2, Action = "In transaction", At = DateTime.UtcNow });
            await h.Recorder.RecordAsync(marker, 2, "Visit", SensitiveAccessAction.Edit, null);
            await tx.RollbackAsync();
        }
        await using (var db = fx.NewContext())
        {
            Assert.False(await db.ModuleActivities.AnyAsync(a => a.RecordType == marker));
            Assert.False(await db.SensitiveAccessLogs.AnyAsync(l => l.RecordType == marker));
        }
        // Saved first, then recorded: both kept.
        using (var h = AsStaff(53, ClinicPermission.AccessLogView))
        {
            h.Db.ModuleActivities.Add(new ModuleActivity { Module = ErpModule.HealthClinic, RecordType = marker, RecordId = 3, Action = "Saved", At = DateTime.UtcNow });
            await h.Db.SaveChangesAsync();
            await h.Recorder.RecordAsync(marker, 3, "Visit", SensitiveAccessAction.View, null);
            Assert.True(await h.Db.SensitiveAccessLogs.AnyAsync(l => l.RecordType == marker && l.Action == SensitiveAccessAction.View));
        }
    }

    [Fact]
    public async Task The_access_log_has_its_indexes_and_constraint_and_nothing_can_edit_or_delete_it()
    {
        await using var db = fx.NewContext();
        var indexes = await db.Database.SqlQueryRaw<string>(
            "SELECT i.name AS [Value] FROM sys.indexes i WHERE i.object_id = OBJECT_ID(N'dbo.SensitiveAccessLogs') AND i.name IS NOT NULL").ToListAsync();
        Assert.Contains("IX_SensitiveAccessLogs_Module_Subject_At", indexes);
        Assert.Contains("IX_SensitiveAccessLogs_BreakGlass", indexes);
        Assert.Contains("IX_SensitiveAccessLogs_Module_At", indexes);
        var filter = await db.Database.SqlQueryRaw<string>(
            "SELECT filter_definition AS [Value] FROM sys.indexes WHERE name = N'IX_SensitiveAccessLogs_BreakGlass'").SingleAsync();
        Assert.Contains("IS NOT NULL", filter);
        var included = await db.Database.SqlQueryRaw<string>("""
            SELECT c.name AS [Value] FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.name = N'IX_SensitiveAccessLogs_Module_At' AND ic.is_included_column = 1
            """).ToListAsync();
        Assert.Equal(["Action", "Actor"], included.Order().ToArray());
        var checks = await db.Database.SqlQueryRaw<string>("SELECT name AS [Value] FROM sys.check_constraints").ToListAsync();
        foreach (var name in new[] { "CK_SensitiveAccessLogs_Action", "CK_GuardianConsents_Purpose", "CK_GuardianConsents_Scope", "CK_GuardianConsents_ScopePurpose",
                     "CK_GuardianConsents_Validity", "CK_HealthBreakGlassSessions_Reason", "CK_HealthBreakGlassSessions_Acknowledged" })
            Assert.Contains(name, checks);
        // No foreign key ties a log row or a session to another record.
        var fks = await db.Database.SqlQueryRaw<string>("""
            SELECT OBJECT_NAME(parent_object_id) AS [Value] FROM sys.foreign_keys
            WHERE parent_object_id IN (OBJECT_ID(N'dbo.SensitiveAccessLogs'), OBJECT_ID(N'dbo.HealthBreakGlassSessions'))
            """).ToListAsync();
        Assert.Empty(fks);
        // An action outside 1–6 is refused by the database.
        db.SensitiveAccessLogs.Add(new SensitiveAccessLog { Module = ErpModule.HealthClinic, RecordType = "Synthetic", RecordId = 1, Section = "x", At = DateTime.UtcNow, Action = (SensitiveAccessAction)7 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        // The application offers no way to change or delete a log row.
        var verbs = new[] { "Update", "Delete", "Remove", "Edit", "Change", "Purge", "Clear" };
        foreach (var type in new[] { typeof(ISensitiveAccessLogger), typeof(IClinicAccessLogService), typeof(SensitiveAccessLogger), typeof(ClinicAccessLogService), typeof(ClinicAccessRecorder) })
            Assert.DoesNotContain(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), m => verbs.Any(v => m.Name.StartsWith(v, StringComparison.Ordinal)));
        var posts = typeof(HealthClinicController).GetMethods().SelectMany(m => m.GetCustomAttributes<HttpPostAttribute>()).Select(a => a.Template).ToList();
        Assert.Equal(["permissions/accounts/{staffId:int}", "permissions/grant", "permissions/{id:int}/revoke", "break-glass/sessions/{id:int}/review", "break-glass/{studentId:int}", "break-glass/sessions/{id:int}/end"], posts);
        Assert.Empty(typeof(HealthClinicController).GetMethods().SelectMany(m => m.GetCustomAttributes<HttpDeleteAttribute>()));
        Assert.Empty(typeof(HealthClinicController).GetMethods().SelectMany(m => m.GetCustomAttributes<HttpPutAttribute>()));
    }

    // ------------------------------------------------------------------ consents (D2, O4)

    private async Task<(int StudentId, int GuardianId)> StudentWithGuardianAsync()
    {
        var student = await StudentAsync();
        await using var db = fx.NewContext();
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique(), Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian { StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Mother, IsPrimary = true });
        await db.SaveChangesAsync();
        return (student, guardian.Id);
    }

    private static GuardianConsent Consent(int student, int guardian, ConsentPurpose purpose, string? scope = null, DateOnly? from = null, DateOnly? until = null) => new()
    {
        StudentId = student, GuardianId = guardian, Purpose = purpose, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
        AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, Scope = scope, ValidFrom = from, ValidUntil = until, RecordedBy = "Test",
    };

    [Fact]
    public async Task The_database_accepts_only_canonical_scopes_on_health_data_consents_and_ordered_validity()
    {
        var (student, guardian) = await StudentWithGuardianAsync();
        async Task Accepted(GuardianConsent c)
        {
            await using var db = fx.NewContext();
            db.GuardianConsents.Add(c);
            await db.SaveChangesAsync();
            await db.GuardianConsents.Where(x => x.Id == c.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.SupersededAt, DateTime.UtcNow));   // keep "one current" free
        }
        async Task Refused(GuardianConsent c)
        {
            await using var db = fx.NewContext();
            db.GuardianConsents.Add(c);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        var today = SchoolTime.Current.Today;
        await Accepted(Consent(student, guardian, ConsentPurpose.HealthDataProcessing, ConsentScopes.Validate([ConsentScopes.StaffSafetyNotices, ConsentScopes.ClinicRecords]).Canonical, today, today.AddYears(1)));
        await Accepted(Consent(student, guardian, ConsentPurpose.HealthDataProcessing));                // no scope: allowed, grants nothing
        await Accepted(Consent(student, guardian, ConsentPurpose.StandingMedication, from: today));
        await Accepted(Consent(student, guardian, ConsentPurpose.Vaccination));                        // the value exists (services refuse it)
        await Refused(Consent(student, guardian, (ConsentPurpose)9));
        await Refused(Consent(student, guardian, (ConsentPurpose)0));
        await Refused(Consent(student, guardian, ConsentPurpose.Photography, ConsentScopes.ClinicRecords));   // scope only on purpose 6
        await Refused(Consent(student, guardian, ConsentPurpose.StandingMedication, ConsentScopes.ClinicRecords));
        foreach (var bad in new[] { "Clinic Records", "ClinicRecords;", ";ClinicRecords", "ClinicRecords;;EmergencyCard", "", "Clinic-Records", "ClinicRecords,EmergencyCard", "سجلات", "ClinicRecordsé", "ClinicRécords" })
            await Refused(Consent(student, guardian, ConsentPurpose.HealthDataProcessing, bad));
        await Refused(Consent(student, guardian, ConsentPurpose.HealthDataProcessing, from: today, until: today.AddDays(-1)));
    }

    [Fact]
    public async Task Student_affairs_keeps_to_purposes_one_to_five_and_never_shows_or_changes_a_health_consent()
    {
        var (student, guardian) = await StudentWithGuardianAsync();
        int healthId;
        await using (var db = fx.NewContext())
        {
            var health = Consent(student, guardian, ConsentPurpose.HealthDataProcessing, ConsentScopes.ClinicRecords);
            health.StoredName = Guid.NewGuid().ToString("N");
            health.FileName = "synthetic.pdf";
            health.Extension = "pdf";
            db.GuardianConsents.Add(health);
            db.GuardianConsents.Add(Consent(student, guardian, ConsentPurpose.Photography));
            await db.SaveChangesAsync();
            healthId = health.Id;
        }
        using var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var sdb = sp.GetRequiredService<SchoolDbContext>();
        var admin = new Person(superAdmin: true, name: "Super Admin");
        var consents = new ConsentService(sdb, new StudentAffairsAccess(new ModuleAccess(sdb, admin), sdb), new ModuleActivityLog(sdb, admin),
            new SensitiveAccessLogger(sdb, admin, sp.GetRequiredService<IHttpContextAccessor>()), sp.GetRequiredService<StudentDocumentFiles>(), admin);

        var page = (await consents.StudentAsync(student))!;
        Assert.Equal(ConsentLabels.Purposes, page.Lines.Select(l => l.Purpose).ToArray());
        Assert.DoesNotContain(page.Lines.SelectMany(l => l.History), h => (int)h.Purpose > 5);
        Assert.Equal(ConsentState.Granted, page.Lines.Single(l => l.Purpose == ConsentPurpose.Photography).State);   // purposes 1–5 as before
        var name = await sdb.Students.Where(s => s.Id == student).Select(s => s.FullName).SingleAsync();
        var list = await consents.ListAsync(new ConsentQuery { Search = name });
        Assert.Equal(ConsentLabels.Purposes.Order().ToArray(), list.Counts.Keys.Order().ToArray());
        Assert.All(list.Rows.Items, r => Assert.DoesNotContain(r.States.Keys, p => (int)p > 5));
        var filtered = await consents.ListAsync(new ConsentQuery { Purpose = ConsentPurpose.HealthDataProcessing, State = "Granted", Search = name });
        Assert.Null(filtered.Query.State);                                                       // a health purpose is not a Student Affairs filter

        Assert.Null(await consents.FormAsync(student, ConsentPurpose.HealthDataProcessing));
        Assert.Null(await consents.FormAsync(student, ConsentPurpose.Vaccination));
        var record = await consents.RecordAsync(new ConsentForm
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.StandingMedication, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper,
        });
        Assert.False(record.Succeeded);
        Assert.False((await consents.RevokeAsync(healthId, null, "Synthetic revocation")).Succeeded);
        Assert.Null(await consents.OpenAsync(healthId));
        var kept = await sdb.GuardianConsents.AsNoTracking().SingleAsync(c => c.Id == healthId);
        Assert.Equal(ConsentStatus.Granted, kept.Status);                                       // untouched
        Assert.False(await sdb.GuardianConsents.AnyAsync(c => c.StudentId == student && c.Purpose == ConsentPurpose.StandingMedication));
    }

}
