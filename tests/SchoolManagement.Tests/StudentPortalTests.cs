using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Controllers;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.StudentPortal;

namespace SchoolManagement.Tests;

/// <summary>
/// Student accounts and the Student Portal over HTTP, on a host with sign-in required, the Super-Admin-only portal and the
/// Student Portal open: login e-mail rules, the credentials workbook (25 class sheets + Summary, passwords only there, formula-
/// safe), creator-only download and any-Super-Admin delete, student sign-in and routing, isolation from every staff/admin page,
/// leavers, the approved sign-in limits, calendar visibility and photo metadata. Test database only; workbooks go to a
/// temporary folder.
/// </summary>
[Collection("db")]
public class StudentPortalTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static readonly string ExportRoot = Path.Combine(Path.GetTempPath(), "thryd-tests", "secure-exports");
    private static WebApplicationFactory<Program>? _host;

    private static Dictionary<string, string?> Settings(int perIp = 100000, int perEmail = 100000) => new()
    {
        ["Authentication:Enabled"] = "true", ["Accounts:StudentPortalEnabled"] = "true", ["PtcPortal:SubmitPermitLimit"] = "1000",
        ["RateLimits:Login:PerIpPermitLimit"] = perIp.ToString(), ["RateLimits:Login:PerEmailPermitLimit"] = perEmail.ToString(),
        ["Storage:CredentialExports"] = ExportRoot,
    };

    private WebApplicationFactory<Program> Host => _host ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(Settings())));

    private static HttpClient Client(WebApplicationFactory<Program> host) => host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private sealed class Admin : ICurrentUser
    {
        public string? Name => "Super Admin";
        public int? StaffId => null;
        public bool IsVerified => true;
        public bool IsSuperAdmin => true;
    }

    private static AccountProvisioningService StaffProvisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Admin(), sp.GetRequiredService<IOptions<AccountOptions>>(),
        sp.GetRequiredService<IPeopleDirectoryService>());

    /// <summary>The test database's Super Admin: its account id and a fresh password.</summary>
    private async Task<(string Id, string Password)> AdminAsync(WebApplicationFactory<Program>? host = null)
    {
        host ??= Host;
        using var scope = host.Services.CreateScope();
        var created = await StaffProvisioning(scope.ServiceProvider).EnsureSuperAdminAsync();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var id = (await users.FindByEmailAsync(AdminEmail))!.Id;
        if (created is not null) return (id, created.Password);
        using var again = host.Services.CreateScope();
        var (result, password) = await StaffProvisioning(again.ServiceProvider).ResetPasswordAsync(id);
        Assert.True(result.Succeeded);
        return (id, password!);
    }

    /// <summary>A second Super Admin account (another person with the role).</summary>
    private async Task<Actor> OtherAdminAsync()
    {
        using var scope = Host.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"admin.{DbFixture.Unique()}@test.local";
        var user = new AppUser { UserName = email, Email = email, DisplayName = "Second Admin", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, "Zx9!" + Guid.NewGuid().ToString("N"))).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, AppRoles.SuperAdmin)).Succeeded);
        return new Actor(user.Id, user.DisplayName);
    }

    private async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string email, string password)
    {
        var page = await (await client.GetAsync("/account/login")).Content.ReadAsStringAsync();
        return await client.PostAsync("/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token.Match(page).Groups[1].Value, ["Email"] = email, ["Password"] = password, ["RememberMe"] = "true",
        }));
    }

    private static async Task<string> TokenAsync(HttpClient client, string page) =>
        Token.Match(await (await client.GetAsync(page)).Content.ReadAsStringAsync()).Groups[1].Value;

    /// <summary>A new class with <paramref name="count"/> new students.</summary>
    private async Task<(int ClassId, List<(int Id, string Name)> Students)> ClassAsync(int count)
    {
        var classId = await fx.NewClassAsync();
        var list = new List<(int, string)>();
        for (var i = 0; i < count; i++) list.Add(await fx.NewStudentAsync(classId));
        return (classId, list);
    }

    /// <summary>Reads (e-mail, password) of a class's rows from a stored workbook (the only place passwords exist).</summary>
    private static Dictionary<string, (string Email, string Password)> Credentials(byte[] workbook)
    {
        using var wb = new XLWorkbook(new MemoryStream(workbook));
        var result = new Dictionary<string, (string, string)>();
        foreach (var ws in wb.Worksheets.Where(w => w.Name != StudentCredentialsWorkbook.SummarySheet))
            for (var r = 3; r <= (ws.LastRowUsed()?.RowNumber() ?? 2); r++)
                result[ws.Cell(r, 1).GetString()] = (ws.Cell(r, 2).GetString(), ws.Cell(r, 3).GetString());
        return result;
    }

    /// <summary>Creates one student's account as the Super Admin and returns their e-mail and password (from the workbook).</summary>
    private async Task<(string Email, string Password, string ExportId)> StudentAccountAsync(int studentId, string name, Actor admin)
    {
        using var scope = Host.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IStudentAccountService>();
        var result = await service.CreateOneAsync(studentId, admin);
        Assert.True(result.Ok, result.Error);
        Assert.Null(result.Verification);
        var (file, error) = await service.DownloadAsync(result.ExportId!, admin, null);
        Assert.Null(error);
        var (email, password) = Credentials(file!.Content)[name];
        return (email, password, result.ExportId!);
    }

    // ------------------------------------------------------------------ e-mail rules (Decisions 2 and 12)

    [Theory]
    [InlineData("Omar Hassan Mahmoud", "omar.hassan")]
    [InlineData("Abd El Rahman Hassan", "abdelrahman.hassan")]
    [InlineData("Abu Bakr Mohamed", "abubakr.mohamed")]
    [InlineData("Abd Allah Samir", "abdallah.samir")]
    [InlineData("Abdel Rahman Ali", "abdelrahman.ali")]
    [InlineData("Abdul Aziz Fathy", "abdulaziz.fathy")]
    [InlineData("Abdal Rahim Saad", "abdalrahim.saad")]
    [InlineData("Abo El Ela Kamal", "aboelela.kamal")]
    [InlineData("Mona Al Sayed", "mona.alsayed")]
    [InlineData("Youssef El Sayed Ahmed", "youssef.elsayed")]
    [InlineData("Karim Abd El Aziz", "karim.abdelaziz")]
    [InlineData("Mariam  Abdel-Rahman", "mariam.abdelrahman")]
    [InlineData("Éloïse O'Brien", "eloise.obrien")]
    [InlineData("Sara Abd", "sara.abd")]
    public void Login_e_mails_follow_the_approved_compound_name_rules(string name, string expected) =>
        Assert.Equal(expected, StudentLoginEmails.LocalPart(name));

    [Fact]
    public void Names_without_two_latin_components_need_review_and_duplicates_are_numbered()
    {
        Assert.Null(StudentLoginEmails.LocalPart("Omar"));
        Assert.Null(StudentLoginEmails.LocalPart("محمد علي"));
        Assert.Null(StudentLoginEmails.LocalPart("Abu Bakr"));
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "omar.hassan@royalkings.com" };
        Assert.Equal("omar.hassan2@royalkings.com", LoginEmails.Unique("omar.hassan", "royalkings.com", taken));
        Assert.Equal("omar.hassan3@royalkings.com", LoginEmails.Unique("omar.hassan", "royalkings.com", taken));
    }

    // ------------------------------------------------------------------ workbook

    [Fact]
    public void The_workbook_has_one_sheet_per_class_then_Summary_with_text_passwords_and_none_in_the_summary()
    {
        var classes = Enumerable.Range(1, 25).Select(i => new WorkbookClass(i, $"C{i}")).ToList();
        var issued = new List<IssuedCredential>
        {
            new(1, 2, "Alpha One", 2, "alpha.one@royalkings.com", "=SUM(A1)+Xy9!abcde"),
            new(2, 2, "Beta Two", 1, "beta.two@royalkings.com", "+Qw8@bcdefghijk"),
            new(3, 5, "Gamma Three", null, "gamma.three@royalkings.com", "@Hn7-ijklmnopqr"),
            new(4, 5, "Delta Four", null, "delta.four@royalkings.com", "-Kp6#mnopqrstuv"),
        };
        var summary = new CredentialSummary
        {
            Kind = CredentialExportKind.ClassReset, GeneratedAtUtc = DateTime.UtcNow, GeneratedBy = "Super Admin", Considered = 4, Active = 4, Issued = 4,
            PerClass = classes.Select(c => new ClassCount(c.Id, c.Name, c.Id is 2 or 5 ? 2 : 0, c.Id is 2 or 5 ? 2 : 0, c.Id is 2 or 5 ? 2 : 0, 0, 0, 0, 0)).ToList(),
        };
        var bytes = StudentCredentialsWorkbook.Build(classes, issued, summary);
        Assert.Null(StudentCredentialsWorkbook.Verify(bytes, classes, issued));

        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var sheets = wb.Worksheets.OrderBy(w => w.Position).ToList();
        Assert.Equal(26, sheets.Count);
        Assert.Equal("Summary", sheets[^1].Name);
        Assert.Equal(classes.Select(c => c.Name), sheets.Take(25).Select(s => s.Name));
        var c2 = sheets[1];
        Assert.Equal(["Student Name", "Login Email", "Password"], new[] { c2.Cell(2, 1).GetString(), c2.Cell(2, 2).GetString(), c2.Cell(2, 3).GetString() });
        Assert.Equal("Beta Two", c2.Cell(3, 1).GetString()); // list number order
        foreach (var cell in sheets.SelectMany(s => s.CellsUsed()).Where(c => issued.Any(i => i.Password == c.GetString())))
        {
            Assert.False(cell.HasFormula);
            Assert.Equal(XLDataType.Text, cell.DataType);
            Assert.True(cell.Style.IncludeQuotePrefix);
        }
        Assert.Equal(4, sheets.SelectMany(s => s.CellsUsed()).Count(c => issued.Any(i => i.Password == c.GetString())));
        Assert.Equal(2, sheets[0].LastRowUsed()!.RowNumber()); // a class without credentials: banner and headers only
        Assert.DoesNotContain(sheets[^1].CellsUsed(), c => issued.Any(i => c.GetString().Contains(i.Password)));
    }

    // ------------------------------------------------------------------ accounts and exports

    [Fact]
    public async Task Creating_and_resetting_accounts_puts_passwords_only_in_the_creator_only_workbook_that_any_super_admin_may_delete()
    {
        var (adminId, adminPassword) = await AdminAsync();
        var admin = new Actor(adminId, "Super Admin");
        var other = await OtherAdminAsync();
        var (classId, students) = await ClassAsync(2);
        var (email, password, exportId) = await StudentAccountAsync(students[0].Id, students[0].Name, admin);
        Assert.StartsWith("student.", email);

        await using (var db = fx.NewContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.StudentId == students[0].Id);
            Assert.Equal(email, user.Email);
            Assert.DoesNotContain(password, user.PasswordHash ?? "");
            Assert.False(await db.AccountAuditEvents.AnyAsync(e => (e.Detail ?? "").Contains(password) || (e.NewValue ?? "").Contains(password)));
            var export = await db.CredentialExports.AsNoTracking().SingleAsync(e => e.Id == exportId);
            Assert.Equal((CredentialExportStatus.Ready, 1, adminId), (export.Status, export.CredentialCount, export.CreatedByUserId));
        }
        // The file is outside the web root.
        Assert.True(File.Exists(Path.Combine(ExportRoot, exportId + ".xlsx")));
        Assert.DoesNotContain("wwwroot", Path.GetFullPath(ExportRoot));

        using (var scope = Host.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IStudentAccountService>();
            Assert.False((await service.CreateOneAsync(students[0].Id, admin)).Ok);           // one account per student
            var (_, error) = await service.DownloadAsync(exportId, other, null);              // another Super Admin cannot download
            Assert.NotNull(error);
            var (again, _) = await service.DownloadAsync(exportId, admin, null);              // the creator, again and again
            Assert.NotNull(again);
        }

        // Over HTTP: the creator downloads (no-store, attachment), a staff account is refused, the page never shows a password.
        var client = Client(Host);
        Assert.Equal(HttpStatusCode.Redirect, (await PostLoginAsync(client, AdminEmail, adminPassword)).StatusCode);
        var download = await client.GetAsync($"/students/accounts/exports/{exportId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Contains("no-store", download.Headers.CacheControl!.ToString());
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal(password, Credentials(await download.Content.ReadAsByteArrayAsync())[students[0].Name].Password);
        var page = await (await client.GetAsync("/students/accounts")).Content.ReadAsStringAsync();
        Assert.Contains(email, page);
        Assert.DoesNotContain(password, page);
        Assert.DoesNotContain(password, await (await client.GetAsync($"/students/accounts/{students[0].Id}")).Content.ReadAsStringAsync());

        // Class reset: every sheet + Summary, only that class's students with new passwords; the old password stops working.
        string resetExport;
        using (var scope = Host.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IStudentAccountService>();
            Assert.True((await service.CreateOneAsync(students[1].Id, admin)).Ok);
            var reset = await service.ResetClassAsync(classId, admin);
            Assert.True(reset.Ok, reset.Error);
            Assert.Equal(2, reset.Issued);
            resetExport = reset.ExportId!;
            var (file, _) = await service.DownloadAsync(resetExport, admin, null);
            using var wb = new XLWorkbook(new MemoryStream(file!.Content));
            await using var db = fx.NewContext();
            var classCount = await db.Classes.CountAsync(c => c.IsActive || c.Students.Any());
            Assert.Equal(classCount + 1, wb.Worksheets.Count);
            Assert.Equal("Summary", wb.Worksheets.OrderBy(w => w.Position).Last().Name);
            var creds = Credentials(file.Content);
            Assert.Equal(2, creds.Count);
            Assert.NotEqual(password, creds[students[0].Name].Password);
        }
        var studentClient = Client(Host);
        Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync(studentClient, email, password)).StatusCode); // old password: refused (page again)

        // Any Super Admin may delete (with confirmation); afterwards nobody can download it.
        using (var scope = Host.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IStudentAccountService>();
            Assert.True((await service.DeleteExportAsync(resetExport, other, null)).Succeeded);
            Assert.False(File.Exists(Path.Combine(ExportRoot, resetExport + ".xlsx")));
            var (gone, _) = await service.DownloadAsync(resetExport, admin, null);
            Assert.Null(gone);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/students/accounts/exports/{resetExport}")).StatusCode);
        await using (var db = fx.NewContext())
        {
            var row = await db.CredentialExports.AsNoTracking().SingleAsync(e => e.Id == resetExport);
            Assert.Equal((CredentialExportStatus.Deleted, other.UserId), (row.Status, row.DeletedByUserId));
            Assert.True(await db.AccountAuditEvents.AnyAsync(e => e.Action == AccountAuditAction.CredentialsExportDeleted && e.ActorUserId == other.UserId));
            var prefix = exportId[..8];
            Assert.True(await db.AccountAuditEvents.CountAsync(e => e.Action == AccountAuditAction.CredentialsDownloaded && (e.Detail ?? "").Contains(prefix)) >= 3);
        }
    }

    [Fact]
    public async Task The_dry_run_plans_addresses_without_creating_anything()
    {
        var (_, students) = await ClassAsync(1);
        await using var db = fx.NewContext();
        var before = await db.Users.CountAsync();
        using var scope = Host.Services.CreateScope();
        var preview = await scope.ServiceProvider.GetRequiredService<IStudentAccountService>().PreviewAsync();
        var row = preview.Rows.Single(r => r.StudentId == students[0].Id);
        Assert.Equal("Create", row.Outcome);
        Assert.StartsWith("student.", row.Email);
        Assert.Equal(before, await db.Users.CountAsync());
        Assert.Equal(preview.Considered, preview.ToCreate + preview.Existing + preview.Skipped + preview.NeedsReview);
    }

    // ------------------------------------------------------------------ the portal

    [Fact]
    public async Task A_student_signs_in_to_their_own_portal_and_can_open_nothing_else()
    {
        var (adminId, _) = await AdminAsync();
        var (_, students) = await ClassAsync(2);
        var (email, password, _) = await StudentAccountAsync(students[0].Id, students[0].Name, new Actor(adminId, "Super Admin"));

        var client = Client(Host);
        var login = await PostLoginAsync(client, email, password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/student", login.Headers.Location!.OriginalString);
        var cookie = login.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("thryd.auth="));
        Assert.DoesNotContain("expires=", cookie, StringComparison.OrdinalIgnoreCase); // never persistent, even with "remember me"

        foreach (var page in new[] { "/student", "/student/profile", "/student/attendance", "/student/timetable", "/student/calendar" })
        {
            var r = await client.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.Contains("no-store", r.Headers.CacheControl!.ToString());
            var html = await r.Content.ReadAsStringAsync();
            Assert.DoesNotContain(students[1].Name, html);   // never another student
            Assert.DoesNotContain("/students/accounts", html); // no admin navigation
        }
        Assert.Contains(students[0].Name, await (await client.GetAsync("/student/profile")).Content.ReadAsStringAsync());

        // Every staff / admin page sends a student back to the portal; posts are refused.
        foreach (var page in new[] { "/", "/students/hub", $"/students/profile/{students[1].Id}/personal", "/students/accounts", "/staff/accounts", "/hr",
                     "/account/password", $"/students/photo/{students[1].Id}", "/me" })
        {
            var r = await client.GetAsync(page);
            Assert.True(r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.OriginalString == "/student", $"{page}: {r.StatusCode}");
        }
        var token = await TokenAsync(client, "/student/profile");
        var post = await client.PostAsync("/students/accounts/provision", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token, ["confirmed"] = "true" }));
        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);

        // A student id in the request is never used: the portal has no such parameter.
        Assert.Contains(students[0].Name, await (await client.GetAsync($"/student/profile?studentId={students[1].Id}&id={students[1].Id}")).Content.ReadAsStringAsync());

        // Date of birth: saved and logged for review; the student cannot change anything else.
        var birth = await client.PostAsync("/student/profile/birthdate", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["birthDate"] = "2012-03-04", ["FullName"] = "Hacked", ["SchoolClassId"] = "1", ["ParentContactNumber"] = "000",
        }));
        Assert.Equal(HttpStatusCode.Redirect, birth.StatusCode);
        await using (var db = fx.NewContext())
        {
            var s = await db.Students.AsNoTracking().SingleAsync(x => x.Id == students[0].Id);
            Assert.Equal((new DateOnly(2012, 3, 4), students[0].Name, (string?)null), (s.BirthDate!.Value, s.FullName, s.ParentContactNumber));
            var change = await db.StudentProfileChanges.AsNoTracking().SingleAsync(c => c.StudentId == students[0].Id);
            Assert.Equal((StudentProfileField.BirthDate, StudentChangeSource.Student, (DateTime?)null), (change.Field, change.Source, change.ReviewedAt));
        }

        // Sign out works for a student.
        var logout = await client.PostAsync("/account/logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = await TokenAsync(client, "/student") }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/student")).StatusCode);
    }

    [Fact]
    public async Task Students_cannot_sign_in_while_the_portal_is_closed_or_after_leaving_and_staff_routes_refuse_student_accounts()
    {
        var (adminId, _) = await AdminAsync();
        var (_, students) = await ClassAsync(1);
        var (email, password, _) = await StudentAccountAsync(students[0].Id, students[0].Name, new Actor(adminId, "Super Admin"));

        // Portal closed (default): the same answer as a wrong password.
        var closed = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>(Settings())
        {
            ["Accounts:StudentPortalEnabled"] = "false",
        })));
        var refused = await PostLoginAsync(Client(closed), email, password);
        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        Assert.Contains("The e-mail or password is not correct.", await refused.Content.ReadAsStringAsync());

        // Staff account routes never touch a student account (no password on screen).
        using (var scope = Host.Services.CreateScope())
        {
            var userId = (await scope.ServiceProvider.GetRequiredService<SchoolDbContext>().Users.SingleAsync(u => u.StudentId == students[0].Id)).Id;
            var (result, shown) = await StaffProvisioning(scope.ServiceProvider).ResetPasswordAsync(userId);
            Assert.False(result.Succeeded);
            Assert.Null(shown);
            Assert.False((await StaffProvisioning(scope.ServiceProvider).SetRoleAsync(userId, AppRoles.Student)).Succeeded);
        }

        // Leaving: the account is disabled and sign-in refused.
        using (var scope = Host.Services.CreateScope())
        {
            var status = new StudentStatusService(scope.ServiceProvider.GetRequiredService<SchoolDbContext>(), new Admin(),
                scope.ServiceProvider.GetRequiredService<IAccountAudit>(), new Microsoft.AspNetCore.Http.HttpContextAccessor());
            Assert.True((await status.ChangeAsync(students[0].Id, StudentStatus.Left, SchoolManagement.Web.Common.SchoolTime.Today, "Moved abroad")).Ok);
        }
        var left = await PostLoginAsync(Client(Host), email, password);
        Assert.Equal(HttpStatusCode.OK, left.StatusCode);
        Assert.Contains("This account is disabled. Please contact the school.", await left.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sign_in_limits_refuse_with_one_generic_message_and_never_lock_the_account()
    {
        var host = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(Settings(perIp: 6, perEmail: 3))));
        var (adminId, _) = await AdminAsync(host);
        var (_, students) = await ClassAsync(1);
        var (email, _, _) = await StudentAccountAsync(students[0].Id, students[0].Name, new Actor(adminId, "Super Admin"));
        var client = Client(host);

        // Per e-mail: 3 attempts, then refused (429) with one message; the lockout counter only saw the 3 real attempts.
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync(client, email, "Wrong-password-1")).StatusCode);
        var limited = await PostLoginAsync(client, email, "Wrong-password-1");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        var text = await limited.Content.ReadAsStringAsync();
        Assert.Contains("Too many sign-in attempts. Please wait a few minutes and try again.", text);
        await using (var db = fx.NewContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
            Assert.Equal(3, user.AccessFailedCount);
            Assert.Null(user.LockoutEnd);
            Assert.True(await db.AccountAuditEvents.AnyAsync(e => e.Action == AccountAuditAction.LoginRateLimited));
        }

        // Per IP: 6 attempts in all from this address; an unknown address gets the same answer.
        var unknown = await PostLoginAsync(client, $"nobody.{DbFixture.Unique()}@royalkings.com", "Wrong-password-1");
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync(client, $"nobody.{DbFixture.Unique()}@royalkings.com", "x")).StatusCode);
        var ipLimited = await PostLoginAsync(client, $"nobody.{DbFixture.Unique()}@royalkings.com", "x");
        Assert.Equal(HttpStatusCode.TooManyRequests, ipLimited.StatusCode);
        Assert.Contains("Too many sign-in attempts. Please wait a few minutes and try again.", await ipLimited.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/account/login")).StatusCode); // the page itself is not limited
    }

    [Fact]
    public void No_portal_action_accepts_a_student_id_from_the_request()
    {
        var actions = typeof(StudentPortalController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().OfType<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any()).ToList();
        Assert.NotEmpty(actions);
        foreach (var a in actions)
            foreach (var p in a.GetParameters().Where(p => p.ParameterType != typeof(CancellationToken)))
            {
                Assert.False(p.Name!.EndsWith("id", StringComparison.OrdinalIgnoreCase), $"{a.Name}({p.Name})");
                Assert.DoesNotContain(p.ParameterType.GetProperties(), x => x.Name.EndsWith("Id", StringComparison.Ordinal) && p.ParameterType != typeof(string));
            }
        Assert.NotNull(typeof(StudentPortalController).GetCustomAttribute<StudentPortalAttribute>());
    }

    // ------------------------------------------------------------------ calendar and photos

    [Fact]
    public async Task Events_hidden_from_students_never_reach_the_portal()
    {
        await using var db = fx.NewContext();
        using var scope = Host.Services.CreateScope();
        var calendar = scope.ServiceProvider.GetRequiredService<ISchoolCalendarService>();
        var (year, before) = await calendar.StudentEventsAsync();
        if (year is null) return; // no academic year in the test database: nothing to show
        var yearId = await db.AcademicYears.Where(y => y.Name == year).Select(y => y.Id).FirstAsync();
        var title = "Hidden " + DbFixture.Unique();
        var month = new DateOnly(2027, 1, 1);
        db.SchoolCalendarEvents.Add(new SchoolCalendarEvent { AcademicYearId = yearId, Title = title, ListMonth = month, StartDate = month, HiddenFromStudents = true });
        db.SchoolCalendarEvents.Add(new SchoolCalendarEvent { AcademicYearId = yearId, Title = title + " shown", ListMonth = month, StartDate = month });
        await db.SaveChangesAsync();
        try
        {
            var (_, after) = await calendar.StudentEventsAsync();
            Assert.DoesNotContain(after, e => e.Title == title);
            Assert.Contains(after, e => e.Title == title + " shown");
        }
        finally
        {
            await db.SchoolCalendarEvents.Where(e => e.Title.StartsWith(title)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public void Photo_metadata_is_removed_and_dimensions_are_read_from_the_header()
    {
        // A minimal JPEG: SOI, APP0 (JFIF), APP1 (EXIF with "GPS"), COM, SOF0 300x200, SOS + data, EOI.
        byte[] Seg(byte marker, byte[] body) => [0xFF, marker, (byte)((body.Length + 2) >> 8), (byte)((body.Length + 2) & 0xFF), .. body];
        byte[] jpeg = [0xFF, 0xD8,
            .. Seg(0xE0, "JFIF\0\u0001\u0001\0\0\u0001\0\u0001\0\0"u8.ToArray()),
            .. Seg(0xE1, "Exif\0\0GPS-LOCATION"u8.ToArray()),
            .. Seg(0xFE, "camera comment"u8.ToArray()),
            .. Seg(0xC0, [8, 0, 200, 1, 44, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1]),
            .. Seg(0xDA, [3, 1, 0, 2, 0x11, 3, 0x11, 0, 0x3F, 0]), 0x12, 0x34, 0xFF, 0xD9];
        Assert.Equal((300, 200), ImageHeader.Dimensions(jpeg, "jpg"));
        var clean = ImageHeader.StripJpeg(jpeg)!;
        var text = System.Text.Encoding.ASCII.GetString(clean);
        Assert.DoesNotContain("GPS", text);
        Assert.DoesNotContain("camera", text);
        Assert.Contains("JFIF", text);
        Assert.Equal((300, 200), ImageHeader.Dimensions(clean, "jpg"));
        Assert.Equal(jpeg[^6..], clean[^6..]); // image data unchanged
    }
}
