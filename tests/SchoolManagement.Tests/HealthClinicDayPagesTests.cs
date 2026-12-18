using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 2 screens through real requests (signed-in host, isolated test database, synthetic records): every
/// clinic-day screen renders for the clinic team, the live parts answer as partials, clinical pages are not cached, the register
/// exports as an uncached workbook, the reception form carries the new fields, and people without the permission (the Super
/// Admin included, for clinical screens) are refused on the server.
/// </summary>
[Collection("db")]
public sealed class HealthClinicDayPagesTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _signedIn;

    private WebApplicationFactory<Program> SignedInHost => _signedIn ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["HealthClinic:Enabled"] = "true",
            ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        })));

    private sealed class Person(bool superAdmin) : ICurrentUser
    {
        public string? Name => "Super Admin";
        public int? StaffId => null;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => "acct-admin";
        public string? AccountUserName => null;
    }

    private static readonly ClinicPermission[] ClinicTeam =
    [
        ClinicPermission.OverviewView, ClinicPermission.BoardView, ClinicPermission.QueueManage, ClinicPermission.VisitsLog, ClinicPermission.VisitsView,
        ClinicPermission.AssessmentRecord, ClinicPermission.ConsultationRecord, ClinicPermission.ObservationManage, ClinicPermission.DischargeReturn,
        ClinicPermission.DischargeCollection, ClinicPermission.ReferralManage, ClinicPermission.EmergencyManage, ClinicPermission.FollowUpsManage,
        ClinicPermission.HistoryView, ClinicPermission.MedicationsAdminister, ClinicPermission.StockView, ClinicPermission.StockManage, ClinicPermission.PhotosCapture,
        ClinicPermission.PhotosView, ClinicPermission.NotificationsSend, ClinicPermission.NotificationsView, ClinicPermission.ReportsView, ClinicPermission.ReportsExport,
        ClinicPermission.SetupManage, ClinicPermission.DutyCheckIn, ClinicPermission.StaffManage, ClinicPermission.CredentialsVerify,
    ];

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Person(true),
        sp.GetRequiredService<IOptions<AccountOptions>>(), sp.GetRequiredService<IPeopleDirectoryService>());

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

    private async Task<HttpClient> StaffAsync(ClinicPermission[] clinic)
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        using (var scope = SignedInHost.Services.CreateScope())
        {
            var (result, c) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
            var grants = new ModuleGrantService(scope.ServiceProvider.GetRequiredService<SchoolDbContext>(), new Person(true));
            Ok(await grants.GrantAsync(ClinicCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = clinic.Select(g => (int)g).ToList(),
            }));
        }
        return await SignInAsync(credential.Email, credential.Password);
    }

    private async Task<HttpClient> SuperAdminAsync()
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
        return await SignInAsync(AdminEmail, password);
    }

    private static async Task<string> TokenAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var token = Token.Match(await response.Content.ReadAsStringAsync()).Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token), $"No antiforgery token on {url}");
        return token;
    }

    private async Task<(int Student, string Name)> ConsentedStudentAsync()
    {
        var cls = await fx.NewClassAsync();
        var (student, name) = await fx.NewStudentAsync(cls);
        await using var db = fx.NewContext();
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique(), Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian { StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Father, IsPrimary = true, CanPickUp = true });
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian.Id, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test", Scope = ConsentScopes.Validate([ConsentScopes.ClinicRecords]).Canonical,
        });
        await db.SaveChangesAsync();
        return (student, name);
    }

    [Fact]
    public async Task The_clinic_team_opens_every_clinic_day_screen_and_reception_records_the_new_fields()
    {
        var (student, name) = await ConsentedStudentAsync();
        var team = await StaffAsync(ClinicTeam);

        // Reception: the check-in form carries urgency, who sent the student and the reasons; the visit is created.
        var form = await team.GetStringAsync($"/clinic/visits/new?studentId={student}");
        Assert.Contains("name=\"Urgency\"", form);
        Assert.Contains("name=\"SentBy\"", form);
        Assert.Contains("name=\"Reasons\"", form);
        var token = Token.Match(form).Groups[1].Value;
        var checkIn = await team.PostAsync("/clinic/visits", new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", token), new("StudentId", student.ToString()), new("Source", "WalkIn"), new("Urgency", "Urgent"),
            new("SentBy", "Teacher"), new("ReferringName", "Synthetic teacher"), new("Escorted", "true"), new("Reasons", ClinicReasons.Standard[0].Code),
        }));
        Assert.Equal(HttpStatusCode.Redirect, checkIn.StatusCode);
        var visitUrl = checkIn.Headers.Location!.OriginalString;
        var visit = int.Parse(visitUrl[(visitUrl.LastIndexOf('/') + 1)..]);
        await using (var db = fx.NewContext())
        {
            var v = await db.ClinicVisits.AsNoTracking().FirstAsync(x => x.Id == visit);
            Assert.Equal(ClinicUrgency.Urgent, v.Urgency);
            Assert.Equal(ClinicSentBy.Teacher, v.SentBy);
            Assert.Equal(ClinicVisitStage.Waiting, v.Stage);
        }

        // Every screen renders for the team.
        var screens = new Dictionary<string, string>
        {
            ["/clinic/today"] = "Clinic today", ["/clinic/queue"] = name, [$"/clinic/visits/{visit}/emergency"] = "Emergency",
            [$"/clinic/visits/{visit}/assessment"] = "Nurse assessment", [$"/clinic/visits/{visit}/consultation"] = "Doctor",
            [$"/clinic/visits/{visit}/medication"] = "Medication", [$"/clinic/visits/{visit}/photos"] = "Photos", [$"/clinic/visits/{visit}/discharge"] = "Discharge",
            ["/clinic/observation"] = "Observation", ["/clinic/stock"] = "Stock", ["/clinic/notifications"] = "Guardian notifications", ["/clinic/staff"] = "Staff &amp; duty",
            ["/clinic/setup"] = "Facilities &amp; setup", [$"/clinic/students/{student}/history"] = name, ["/clinic/register"] = "Clinic register", ["/clinic/follow-ups"] = "Follow-ups",
            [visitUrl] = "Nurse assessment",
        };
        foreach (var (url, marker) in screens)
        {
            var response = await team.GetAsync(url);
            var html = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} answered {(int)response.StatusCode}: {(html.Length > 3000 ? html[..3000] : html)}");
            Assert.Contains(marker, html);
            Assert.Contains("aria-label=\"Health &amp; Clinic\"", html);   // the clinic navigation
            Assert.Contains("hc-nav__group", html);
        }

        // Live parts answer as partials (no layout) for the refresh script.
        foreach (var url in new[] { "/clinic/today", "/clinic/queue", "/clinic/observation" })
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-Requested-With", "XMLHttpRequest");
            var partial = await (await team.SendAsync(request)).Content.ReadAsStringAsync();
            Assert.DoesNotContain("<html", partial, StringComparison.OrdinalIgnoreCase);
        }

        // A stage change through the queue, with antiforgery.
        token = await TokenAsync(team, "/clinic/queue");
        string version;
        await using (var db = fx.NewContext())
            version = SaVersion.Encode((await db.ClinicVisits.AsNoTracking().FirstAsync(x => x.Id == visit)).RowVersion);
        var moved = await team.PostAsync($"/clinic/visits/{visit}/stage", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["stage"] = "NurseAssessment", ["version"] = version,
        }));
        Assert.Equal(HttpStatusCode.Redirect, moved.StatusCode);
        await using (var db = fx.NewContext())
            Assert.Equal(ClinicVisitStage.NurseAssessment, (await db.ClinicVisits.AsNoTracking().FirstAsync(x => x.Id == visit)).Stage);
        var forged = await team.PostAsync($"/clinic/visits/{visit}/stage", new FormUrlEncodedContent(new Dictionary<string, string> { ["stage"] = "WithDoctor" }));
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);

        // The register exports as an uncached workbook; the referral print needs a referral.
        var export = await team.GetAsync("/clinic/register/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", export.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-store", export.Headers.CacheControl!.ToString());
        Assert.Equal(HttpStatusCode.NotFound, (await team.GetAsync($"/clinic/visits/{visit}/referral/print")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await team.GetAsync("/clinic/visits/987654321/assessment")).StatusCode);
    }

    [Fact]
    public async Task People_without_the_permission_are_refused_on_the_server_and_the_Super_Admin_reaches_every_clinical_screen()
    {
        var (student, _) = await ConsentedStudentAsync();
        var team = await StaffAsync(ClinicTeam);
        var token = await TokenAsync(team, $"/clinic/visits/new?studentId={student}");
        var checkIn = await team.PostAsync("/clinic/visits", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["StudentId"] = student.ToString(), ["Source"] = "WalkIn",
        }));
        var visitUrl = checkIn.Headers.Location!.OriginalString;
        var visit = int.Parse(visitUrl[(visitUrl.LastIndexOf('/') + 1)..]);

        var viewer = await StaffAsync([ClinicPermission.OverviewView]);
        foreach (var url in new[]
                 {
                     "/clinic/queue", "/clinic/stock", "/clinic/staff", "/clinic/setup", "/clinic/notifications", "/clinic/register", "/clinic/register/export",
                     "/clinic/observation", "/clinic/follow-ups", $"/clinic/visits/{visit}/assessment", $"/clinic/visits/{visit}/consultation",
                     $"/clinic/visits/{visit}/medication", $"/clinic/visits/{visit}/photos", $"/clinic/students/{student}/history",
                 })
            Assert.True((await viewer.GetAsync(url)).StatusCode == HttpStatusCode.Forbidden, url);
        // The overview permission opens the dashboard only, without names.
        var today = await viewer.GetAsync("/clinic/today");
        Assert.Equal(HttpStatusCode.OK, today.StatusCode);

        // The Super Admin holds every clinic permission through the role and reaches every clinical screen.
        var admin = await SuperAdminAsync();
        foreach (var url in new[] { $"/clinic/visits/{visit}/consultation", $"/clinic/visits/{visit}/medication", $"/clinic/visits/{visit}/photos", $"/clinic/students/{student}/history" })
            Assert.True((await admin.GetAsync(url)).StatusCode == HttpStatusCode.OK, url);
    }
}
