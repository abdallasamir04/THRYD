using System.Net;
using System.Text.RegularExpressions;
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

namespace SchoolManagement.Tests;

/// <summary>
/// The THRYD sign-in portal with its default settings (sign-in required, Accounts:SuperAdminOnly): only the Super Admin
/// account signs in; every failure, including a staff account with its correct password, gets one generic answer; a staff
/// session opened earlier is ended; no open redirect; sign-out ends the session. The test database only: the Super Admin
/// here is the test database's own account with a password generated for the test.
/// </summary>
[Collection("db")]
public class SuperAdminPortalTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string Generic = "The e-mail or password is not correct.";
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _portal, _staffMode;

    /// <summary>The application as configured for the school: sign-in on, Super Admin portal (the default).</summary>
    private WebApplicationFactory<Program> Portal => _portal ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        // The Super-Admin-only mode is pinned here: appsettings.json now opens sign-in to every role (owner, 2026-12-06), and this
        // class tests the mode itself (still the code default, AccountOptions.SuperAdminOnly = true).
        c.AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "true", ["Accounts:StudentPortalEnabled"] = "false",
            ["PtcPortal:SubmitPermitLimit"] = "1000", ["RateLimits:Login:PerEmailPermitLimit"] = "1000" })));

    /// <summary>Staff sign-in allowed: only to open a staff session before the portal existed.</summary>
    private WebApplicationFactory<Program> StaffMode => _staffMode ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["PtcPortal:SubmitPermitLimit"] = "1000", ["RateLimits:Login:PerEmailPermitLimit"] = "1000" })));

    private sealed class Admin : ICurrentUser
    {
        public string? Name => "Super Admin";
        public int? StaffId => null;
        public bool IsVerified => true;
        public bool IsSuperAdmin => true;
    }

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Admin(), sp.GetRequiredService<IOptions<AccountOptions>>(),
        sp.GetRequiredService<IPeopleDirectoryService>());

    /// <summary>The test database's Super Admin with a fresh test password (and no lockout left by an earlier test).</summary>
    private async Task<string> AdminPasswordAsync()
    {
        string id;
        using (var scope = Portal.Services.CreateScope())
        {
            var created = await Provisioning(scope.ServiceProvider).EnsureSuperAdminAsync();
            if (created is not null) return created.Password;
            id = (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(AdminEmail))!.Id;
        }
        using (var scope = Portal.Services.CreateScope())
        {
            var (result, password) = await Provisioning(scope.ServiceProvider).ResetPasswordAsync(id);
            Assert.True(result.Succeeded);
            return password!;
        }
    }

    /// <summary>A new teacher's staff account and its generated password.</summary>
    private async Task<(int StaffId, GeneratedCredential Credential)> StaffAccountAsync()
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        using var scope = Portal.Services.CreateScope();
        var (result, credential) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
        Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
        return (staffId, credential!);
    }

    private static HttpClient Client(WebApplicationFactory<Program> host) => host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string email, string password, string? returnUrl = null)
    {
        var page = await (await client.GetAsync("/account/login")).Content.ReadAsStringAsync();
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token.Match(page).Groups[1].Value, ["Email"] = email, ["Password"] = password, ["RememberMe"] = "false",
        };
        if (returnUrl is not null) form["ReturnUrl"] = returnUrl;
        return await client.PostAsync("/account/login", new FormUrlEncodedContent(form));
    }

    private static bool SetsAuthCookie(HttpResponseMessage r) =>
        r.Headers.TryGetValues("Set-Cookie", out var set) && set.Any(c => c.StartsWith("thryd.auth=") && !c.StartsWith("thryd.auth=;"));

    [Fact]
    public async Task The_sign_in_page_is_one_role_neutral_page_with_no_registration_or_other_ways_in()
    {
        var html = await (await Client(Portal).GetAsync("/account/login")).Content.ReadAsStringAsync();
        Assert.Contains("Sign in to your account", html);
        Assert.Contains("Access your THRYD workspace.", html);                                      // one page for every role (owner, 2026-12-06)
        foreach (var role in new[] { "Super Admin", "Restricted area", "administrators only" })
            Assert.DoesNotContain(role, html, StringComparison.OrdinalIgnoreCase);                  // it never names or assumes a role
        Assert.Contains("Welcome back to", html);
        Assert.Contains("data-theme-toggle", html);
        Assert.Contains("js/theme-init.js", html);                                                  // the app's theme preference, before first paint
        Assert.Contains("name=\"__RequestVerificationToken\"", html);
        Assert.Contains("autocomplete=\"current-password\"", html);
        foreach (var absent in new[] { "/account/forgot", "Create account", "Register", "Sign up", "demo" })
            Assert.DoesNotContain(absent, html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_super_admin_signs_in_to_the_dashboard_and_signs_out()
    {
        var password = await AdminPasswordAsync();
        var client = Client(Portal);
        var login = await PostLoginAsync(client, AdminEmail, password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/", login.Headers.Location?.OriginalString);                                  // the existing dashboard
        Assert.True(SetsAuthCookie(login));
        var dashboard = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        var html = await dashboard.Content.ReadAsStringAsync();
        Assert.Contains("Super Admin", html);

        // Sign out: the session ends and the dashboard asks for sign-in again.
        var logout = await client.PostAsync("/account/logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token.Match(html).Groups[1].Value }));
        Assert.Equal("/account/login", logout.Headers.Location?.OriginalString);
        var after = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
        Assert.Contains("/account/login", after.Headers.Location!.ToString());
        Assert.Contains("You have signed out.", await (await client.GetAsync("/account/login")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Wrong_password_unknown_email_and_a_staff_account_all_get_the_same_generic_answer()
    {
        var password = await AdminPasswordAsync();
        var (staffId, staff) = await StaffAccountAsync();
        var unknown = "nobody-" + DbFixture.Unique() + "@royalkings.com";
        foreach (var (email, pw) in new[] { (AdminEmail, password + "x"), (unknown, password), (staff.Email, staff.Password) })
        {
            var r = await PostLoginAsync(Client(Portal), email, pw);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var html = await r.Content.ReadAsStringAsync();
            Assert.Contains(Generic, html);
            Assert.DoesNotContain("disabled", html, StringComparison.OrdinalIgnoreCase);
            Assert.False(SetsAuthCookie(r), email);
            Assert.DoesNotContain(pw, html);                                                       // the password is never sent back
        }

        // The staff account was refused before its password was checked: no success, no failed-attempt count, no lockout.
        await using var db = fx.NewContext();
        var account = await db.Users.SingleAsync(u => u.StaffMemberId == staffId);
        Assert.Equal(0, account.AccessFailedCount);
        Assert.Null(account.LockoutEnd);
        Assert.Null(account.LastLoginAt);
        Assert.False(await db.AccountAuditEvents.AnyAsync(e => e.TargetStaffMemberId == staffId && e.Action == AccountAuditAction.LoginSucceeded));
        Assert.True(await db.AccountAuditEvents.AnyAsync(e => e.TargetStaffMemberId == staffId && e.Action == AccountAuditAction.LoginFailed && e.Detail!.Contains("Not the Super Admin")));

        // Empty fields: asked for, nothing looked up.
        var empty = await PostLoginAsync(Client(Portal), "", "");
        Assert.Contains("Enter your e-mail address and password.", await empty.Content.ReadAsStringAsync());

        await AdminPasswordAsync();                                                                 // no failed attempts left on the test Super Admin
    }

    [Fact]
    public async Task Repeated_wrong_passwords_pause_super_admin_sign_in()
    {
        var password = await AdminPasswordAsync();
        HttpResponseMessage last = null!;
        for (var i = 0; i < 5; i++) last = await PostLoginAsync(Client(Portal), AdminEmail, password + i);
        Assert.Contains("sign-in is paused for 15 minutes", await last.Content.ReadAsStringAsync());
        var locked = await PostLoginAsync(Client(Portal), AdminEmail, password);                    // even the right password, while locked
        Assert.False(SetsAuthCookie(locked));
        await AdminPasswordAsync();                                                                 // unlock the test account
    }

    [Fact]
    public async Task Without_a_super_admin_session_nothing_opens_and_an_earlier_staff_session_is_ended()
    {
        foreach (var page in new[] { "/", "/settings", "/staff", "/students/hub", "/hr", "/me", "/ptc/my" })
        {
            var r = await Client(Portal).GetAsync(page);
            Assert.True(r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains("/account/login"), $"{page}: {r.StatusCode}");
        }
        Assert.Equal(HttpStatusCode.OK, (await Client(Portal).GetAsync("/css/login-portal.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client(Portal).GetAsync("/js/login-portal.js")).StatusCode);

        // A staff session opened while staff sign-in was allowed (same keys, same cookie)...
        var (_, staff) = await StaffAccountAsync();
        var staffLogin = await PostLoginAsync(Client(StaffMode), staff.Email, staff.Password);
        Assert.Equal(HttpStatusCode.Redirect, staffLogin.StatusCode);
        var cookie = staffLogin.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("thryd.auth=")).Split(';')[0];
        var asStaff = new HttpRequestMessage(HttpMethod.Get, "/me");
        asStaff.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await Client(StaffMode).SendAsync(asStaff)).StatusCode);

        // ...is ended by the portal: signed out on the server and sent to sign in.
        var refused = new HttpRequestMessage(HttpMethod.Get, "/me");
        refused.Headers.Add("Cookie", cookie);
        var r2 = await Client(Portal).SendAsync(refused);
        Assert.Equal(HttpStatusCode.Redirect, r2.StatusCode);
        Assert.Contains("/account/login", r2.Headers.Location!.ToString());
        Assert.Contains(r2.Headers.GetValues("Set-Cookie"), c => c.StartsWith("thryd.auth=;"));     // the cookie is removed
    }

    [Fact]
    public async Task After_sign_in_only_local_return_addresses_are_followed()
    {
        var password = await AdminPasswordAsync();
        Assert.Equal("/settings", (await PostLoginAsync(Client(Portal), AdminEmail, password, "/settings")).Headers.Location?.OriginalString);
        foreach (var evil in new[] { "https://evil.example/", "//evil.example", "/\\evil.example" })
            Assert.Equal("/", (await PostLoginAsync(Client(Portal), AdminEmail, password, evil)).Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Posting_without_the_antiforgery_token_is_refused()
    {
        var password = await AdminPasswordAsync();
        var client = Client(Portal);
        await client.GetAsync("/account/login");
        var r = await client.PostAsync("/account/login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = AdminEmail, ["Password"] = password }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.False(SetsAuthCookie(r));
    }
}
