using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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
/// Health &amp; Clinic Phase 1b through real requests (signed-in host, isolated test database, synthetic records): the clinic
/// pages follow permissions and answer 404 for unknown records; files download only as uncached attachments; staff notices
/// appear in the five places for a viewer in reach without any clinical detail, are logged, and reveal and print are logged;
/// with the module off or sign-in off nothing changes on those pages; Student Affairs shows metadata only for protected
/// documents; the admission health upload is reachable only with permission 56.
/// </summary>
[Collection("db")]
public sealed class HealthClinicPagesTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private const string AdminEmail = "superadmin@royalkings.com";
    private static WebApplicationFactory<Program>? _signedIn, _signInOff, _off;

    private WebApplicationFactory<Program> SignedInHost => _signedIn ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Enabled"] = "true", ["Accounts:SuperAdminOnly"] = "false", ["HealthClinic:Enabled"] = "true",
            ["PtcPortal:SubmitPermitLimit"] = "1000", ["RateLimits:Login:PerEmailPermitLimit"] = "1000",
        })));

    /// <summary>The module switched off (appsettings.json switches it on, records locked; the off state is tested explicitly).</summary>
    private WebApplicationFactory<Program> OffHost => _off ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?> { ["HealthClinic:Enabled"] = "false" })));

    private WebApplicationFactory<Program> SignInOffHost => _signInOff ??= fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
        c.AddInMemoryCollection(new Dictionary<string, string?> { ["HealthClinic:Enabled"] = "true" })));

    private sealed class Person(bool superAdmin) : ICurrentUser
    {
        public string? Name => "Super Admin";
        public int? StaffId => null;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => "acct-admin";
        public string? AccountUserName => AdminEmail;
    }

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private AccountProvisioningService Provisioning(IServiceProvider sp) => new(sp.GetRequiredService<SchoolDbContext>(), sp.GetRequiredService<UserManager<AppUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(), sp.GetRequiredService<IAccountAudit>(), new Person(true),
        sp.GetRequiredService<IOptions<AccountOptions>>(), sp.GetRequiredService<IPeopleDirectoryService>());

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

    private async Task<(HttpClient Client, int StaffId)> StaffAsync(ClinicPermission[] clinic, StudentAffairsPermission[]? studentAffairs = null)
    {
        var (staffId, _) = await fx.NewTeacherAsync();
        GeneratedCredential credential;
        using (var scope = SignedInHost.Services.CreateScope())
        {
            var (result, c) = await Provisioning(scope.ServiceProvider).CreateForPersonAsync(staffId, false);
            Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => e.Value)));
            credential = c!;
            var grants = new ModuleGrantService(scope.ServiceProvider.GetRequiredService<SchoolDbContext>(), new Person(true));
            if (clinic.Length > 0)
                Ok(await grants.GrantAsync(ClinicCatalog.Catalog, new ModuleGrantForm
                {
                    GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = clinic.Select(g => (int)g).ToList(),
                }));
            if (studentAffairs is { Length: > 0 })
                Ok(await grants.GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
                {
                    GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = studentAffairs.Select(g => (int)g).ToList(),
                }));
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

    private static async Task<string> TokenAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.Redirect) response = await client.GetAsync(response.Headers.Location!);   // a landing page
        var token = Token.Match(await response.Content.ReadAsStringAsync()).Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token), $"No antiforgery token on {url}");
        return token;
    }

    private static readonly ClinicPermission[] Doctor =
    [
        ClinicPermission.ProfilesView, ClinicPermission.ProfilesManage, ClinicPermission.StaffNoticesManage, ClinicPermission.ConsentsRecord,
        ClinicPermission.HealthDocumentsOpen, ClinicPermission.SetupManage,
    ];

    // ------------------------------------------------------------------ synthetic data

    private async Task<(int Student, string Name, int Class, int Guardian)> StudentAsync()
    {
        var cls = await fx.NewClassAsync();
        var (student, name) = await fx.NewStudentAsync(cls);
        await using var db = fx.NewContext();
        await db.Students.Where(s => s.Id == student).ExecuteUpdateAsync(u => u.SetProperty(s => s.CreatedAt, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique(), Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian { StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Mother, IsPrimary = true, HasEducationalGuardianship = true });
        await db.SaveChangesAsync();
        return (student, name, cls, guardian.Id);
    }

    private async Task ShareNoticeAsync(int student, int guardian, string condition)
    {
        await using var db = fx.NewContext();
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test",
            Scope = ConsentScopes.Validate([ConsentScopes.ClinicRecords, ConsentScopes.StaffSafetyNotices]).Canonical,
        });
        var now = DateTime.UtcNow;
        db.HealthConditions.Add(new HealthCondition
        {
            StudentId = student, Category = HealthConditionCategory.Allergy, Name = condition, Severity = ConditionSeverity.Critical, Source = ConditionSource.Guardian,
            StaffNotice = "Severe food allergy: see clinic", StaffAction = "Call the clinic at once", ShareWithStaff = true, ShareApprovedAt = now, ShareApprovedBy = "Synthetic Doctor",
            ClinicalDetail = null, CreatedAt = now, UpdatedAt = now,
        });
        await db.SaveChangesAsync();
    }

    private static MultipartFormDataContent Multipart(string token, Dictionary<string, string> fields, string fileField, string fileName)
    {
        var content = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (k, v) in fields) content.Add(new StringContent(v), k);
        var bytes = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\n% synthetic test file\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF\n"));
        bytes.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(bytes, fileField, fileName);
        return content;
    }

    // ------------------------------------------------------------------ clinic pages

    [Fact]
    public async Task Clinic_pages_follow_permissions_unknown_records_are_not_found_and_files_download_as_uncached_attachments()
    {
        var (student, _, _, guardian) = await StudentAsync();
        var (doctor, _) = await StaffAsync(Doctor);
        foreach (var url in new[] { "/clinic/students", $"/clinic/students/{student}", $"/clinic/students/{student}/consents", $"/clinic/students/{student}/documents",
                     "/clinic/documents", "/clinic/settings", $"/clinic/students/{student}/profile", $"/clinic/students/{student}/conditions/new",
                     $"/clinic/students/{student}/consents/new?purpose=HealthDataProcessing" })
        {
            var r = await doctor.GetAsync(url);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{url}: {r.StatusCode}");
            Assert.Contains("no-store", r.Headers.CacheControl!.ToString());
        }
        // The new-condition form carries an empty Id (the route's {id} is the student id and must not fill it: posting it back
        // turned a new condition into an edit of condition #studentId, refused as "no longer exists").
        var conditionForm = await doctor.GetStringAsync($"/clinic/students/{student}/conditions/new");
        Assert.Contains("name=\"Id\" value=\"\"", conditionForm);
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync("/clinic/students/99999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync("/clinic/students/99999999/consents")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync("/clinic/files/99999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync($"/clinic/students/{student}/consents/new?purpose=Vaccination")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync($"/clinic/students/{student}/consents/new?purpose=Photography")).StatusCode);

        // Record a consent with a signed copy through the form, then download it.
        var token = await TokenAsync(doctor, $"/clinic/students/{student}/consents/new?purpose=HealthDataProcessing");
        var post = await doctor.PostAsync($"/clinic/students/{student}/consents", Multipart(token, new Dictionary<string, string>
        {
            ["Purpose"] = "HealthDataProcessing", ["GuardianId"] = guardian.ToString(), ["Status"] = "Granted", ["WordingVersion"] = "Synthetic page v1",
            ["Method"] = "SignedPaper", ["Scopes"] = ConsentScopes.ClinicRecords, ["AnsweredOn"] = SchoolTime.Current.Today.ToString("yyyy-MM-dd"),
        }, "File", "signed.pdf"));
        Assert.True(post.StatusCode == HttpStatusCode.Redirect, Regex.Match(await post.Content.ReadAsStringAsync(), "validation-summary-errors[^>]*>(.{0,400})", RegexOptions.Singleline).Groups[1].Value);
        int fileId;
        await using (var db = fx.NewContext())
            fileId = await db.ClinicFiles.Where(f => f.StudentId == student && f.OwnerType == ClinicFileOwnerType.HealthConsent).Select(f => f.Id).SingleAsync();
        var file = await doctor.GetAsync($"/clinic/files/{fileId}");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("attachment", file.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("nosniff", string.Join(",", file.Headers.GetValues("X-Content-Type-Options")));
        Assert.Contains("no-store", file.Headers.CacheControl!.ToString());
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(await file.Content.ReadAsByteArrayAsync(), 0, 4));
        var consentsPage = await doctor.GetStringAsync($"/clinic/students/{student}/consents");
        Assert.Contains($"href=\"/clinic/files/{fileId}\"", consentsPage);

        // Without the permissions: 403 on every page and file; the Super Admin has no clinical access (settings only).
        var (viewer, _) = await StaffAsync([ClinicPermission.ProfilesView]);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"/clinic/students/{student}")).StatusCode);
        foreach (var url in new[] { $"/clinic/files/{fileId}", "/clinic/documents", "/clinic/settings", $"/clinic/students/{student}/documents", $"/clinic/students/{student}/profile" })
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(url)).StatusCode);
        var (none, _) = await StaffAsync([]);
        Assert.Equal(HttpStatusCode.Forbidden, (await none.GetAsync("/clinic/students")).StatusCode);
        var admin = await SuperAdminAsync();
        foreach (var url in new[] { "/clinic/students", $"/clinic/students/{student}", $"/clinic/files/{fileId}", "/clinic/documents" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic/settings")).StatusCode);
        var anonymous = SignedInHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Redirect, (await anonymous.GetAsync($"/clinic/files/{fileId}")).StatusCode);

        // A POST without the antiforgery token is refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await doctor.PostAsync($"/clinic/students/{student}/profile",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["DietaryNotes"] = "x" }))).StatusCode);
    }

    // ------------------------------------------------------------------ staff notices in the five places

    [Fact]
    public async Task Staff_notices_appear_in_the_five_places_without_clinical_detail_and_every_display_reveal_and_print_is_logged()
    {
        var (student, name, cls, guardian) = await StudentAsync();
        var condition = "Synthetic cashew allergy " + DbFixture.Unique();
        await ShareNoticeAsync(student, guardian, condition);
        int lesson;
        await using (var db = fx.NewContext())
        {
            var teacher = await fx.NewTeacherAsync();
            var row = new TimetableAssignment
            {
                SchoolClassId = cls, Day = DayOfWeek.Monday, TimeSlotId = 5, DepartmentId = 3, Subject = "Math", TeacherId = teacher.Id,
                StartsOn = SchoolWeek.StartOf(new DateOnly(2025, 6, 16)), CreatedBy = "Test",
            };
            db.TimetableAssignments.Add(row);
            var now = DateTime.UtcNow;
            db.StudentMovements.Add(new StudentMovement
            {
                StudentId = student, Date = SchoolWeek.Today, FromClassId = cls, ToName = "Synthetic library", IsCustomDestination = true, ExitAt = now,
                RecordedBy = "Test", CreatedAt = now, UpdatedAt = now,
            });
            await db.SaveChangesAsync();
            lesson = row.Id;
        }
        var admin = await SuperAdminAsync();
        var places = new (string Url, HealthNoticeLocation Place)[]
        {
            ($"/attendance/sessions/class/{cls}?date=2025-06-16&lesson={lesson}", HealthNoticeLocation.LessonRegister),
            ($"/arrivals?classId={cls}", HealthNoticeLocation.DailyAttendance),
            ($"/classes/{cls}", HealthNoticeLocation.ClassRoster),
            ($"/floor-audit/movements?class={cls}", HealthNoticeLocation.FloorClassView),
            ($"/students/profile/{student}", HealthNoticeLocation.ProfileHeader),
        };
        foreach (var (url, place) in places)
        {
            var response = await admin.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {response.StatusCode}");
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains($"data-hn-student=\"{student}\" data-hn-location=\"{(int)place}\"", html);
            Assert.Contains("data-hn-interaction=\"", html);
            Assert.DoesNotContain(condition, html);                                           // never the condition
            Assert.DoesNotContain("Severe food allergy", html);                                // the text comes only from the logged reveal
            await using var db = fx.NewContext();
            Assert.True(await db.SensitiveAccessLogs.AnyAsync(l => l.SubjectStudentId == student && l.Section == HealthNoticeLabels.IconSection(place)), url);
        }
        var classPage = await admin.GetStringAsync($"/classes/{cls}");
        Assert.Contains($"href=\"/health-notices/print/class/{cls}\"", classPage);

        // Reveal: antiforgery required, logged, minimum text only.
        var token = await TokenAsync(admin, $"/students/profile/{student}");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/health-notices/reveal", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["studentId"] = student.ToString(), ["location"] = ((int)HealthNoticeLocation.ProfileHeader).ToString(),
        }))).StatusCode);
        var reveal = await admin.PostAsync("/health-notices/reveal", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["studentId"] = student.ToString(), ["location"] = ((int)HealthNoticeLocation.ProfileHeader).ToString(),
        }));
        Assert.Equal(HttpStatusCode.OK, reveal.StatusCode);
        var json = await reveal.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(json))
        {
            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Severe food allergy: see clinic", doc.RootElement.GetProperty("notices")[0].GetProperty("notice").GetString());
        }
        Assert.DoesNotContain(condition, json);
        var none = await admin.PostAsync("/health-notices/reveal", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["studentId"] = "99999999", ["location"] = "5",
        }));
        Assert.Equal(HttpStatusCode.NotFound, none.StatusCode);

        // Print: logged, minimum text, never cached.
        var print = await admin.GetAsync($"/health-notices/print/class/{cls}");
        Assert.Equal(HttpStatusCode.OK, print.StatusCode);
        Assert.Contains("no-store", print.Headers.CacheControl!.ToString());
        var printHtml = await print.Content.ReadAsStringAsync();
        Assert.Contains("Severe food allergy: see clinic", printHtml);
        Assert.Contains(name, printHtml);
        Assert.DoesNotContain(condition, printHtml);
        await using (var db = fx.NewContext())
        {
            Assert.True(await db.SensitiveAccessLogs.AnyAsync(l => l.SubjectStudentId == student && l.Section == HealthNoticeLabels.TextSection(HealthNoticeLocation.ProfileHeader)));
            Assert.True(await db.SensitiveAccessLogs.AnyAsync(l => l.SubjectStudentId == student && l.Action == SensitiveAccessAction.Print));
            Assert.False(await db.SensitiveAccessLogs.AnyAsync(l => l.SubjectStudentId == student && l.Section.Contains("cashew")));
        }

        // A staff member out of reach sees no icon and cannot reveal or print.
        var (stranger, _) = await StaffAsync([]);
        var strangerToken = await TokenAsync(stranger, "/");
        var refused = await stranger.PostAsync("/health-notices/reveal", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = strangerToken, ["studentId"] = student.ToString(), ["location"] = "3",
        }));
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/health-notices/print/class/{cls}")).StatusCode);

        // Module off (the fixture's default) or sign-in off: the same pages carry no notice markup; the endpoints do not exist.
        var plain = OffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        foreach (var (url, _) in places)
        {
            var html = await plain.GetStringAsync(url);
            Assert.DoesNotContain("data-hn-", html);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await plain.GetAsync($"/health-notices/print/class/{cls}")).StatusCode);
        var off = SignInOffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.DoesNotContain("data-hn-", await off.GetStringAsync($"/classes/{cls}"));
        Assert.Equal(HttpStatusCode.Forbidden, (await off.GetAsync($"/health-notices/print/class/{cls}")).StatusCode);
    }

    // ------------------------------------------------------------------ Student Affairs metadata and the admission upload

    [Fact]
    public async Task Student_affairs_shows_protected_documents_as_metadata_only_and_the_admission_upload_needs_permission_56()
    {
        int healthType, appId;
        await using (var db = fx.NewContext())
        {
            var t = new StudentDocumentType { Name = "Synthetic medical form " + DbFixture.Unique(), IsActive = true, SortOrder = 960, IsHealthDocument = true };
            db.StudentDocumentTypes.Add(t);
            await db.SaveChangesAsync();
            healthType = t.Id;
            var year = await db.AcademicYears.OrderByDescending(y => y.Id).Select(y => (int?)y.Id).FirstOrDefaultAsync();
            if (year is null)
            {
                var y = new AcademicYear { Name = "Synthetic " + DbFixture.Unique()[..6] };
                db.AcademicYears.Add(y);
                await db.SaveChangesAsync();
                year = y.Id;
            }
            var app = new AdmissionApplication
            {
                Number = "SYN-" + DbFixture.Unique()[..6].ToUpperInvariant(), AcademicYearId = year.Value, TargetGrade = "G12", ApplicantName = "Applicant " + DbFixture.Unique(),
                Guardian1Name = "Guardian " + DbFixture.Unique(), Guardian1Relationship = GuardianRelationship.Mother, Guardian1Phone = "0101234567",
                Guardian1NormalizedPhone = "0101234567", Status = AdmissionStatus.Applied, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            db.AdmissionApplications.Add(app);
            await db.SaveChangesAsync();
            appId = app.Id;
        }
        var url = $"/student-affairs/admissions/{appId}";

        // Admissions staff without 56: no upload form; a direct POST is refused.
        var (clerk, _) = await StaffAsync([], [StudentAffairsPermission.AdmissionsView, StudentAffairsPermission.AdmissionsManage]);
        var page = await clerk.GetStringAsync(url);
        Assert.DoesNotContain("/health-documents\"", page);
        var token = Token.Match(page).Groups[1].Value;
        var refused = await clerk.PostAsync($"{url}/health-documents", Multipart(token, new() { ["typeId"] = healthType.ToString() }, "file", "x.pdf"));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        // With 56 and admission access: the form shows, the upload goes to clinic storage, and Student Affairs keeps metadata only.
        var (uploader, _) = await StaffAsync([ClinicPermission.HealthDocumentsAdmissionUpload], [StudentAffairsPermission.AdmissionsView, StudentAffairsPermission.AdmissionsManage]);
        page = await uploader.GetStringAsync(url);
        Assert.Contains($"action=\"{url}/health-documents\"", page);
        Assert.Equal(HttpStatusCode.Forbidden, (await uploader.GetAsync("/clinic")).StatusCode);              // 56 opens no clinic page
        Assert.DoesNotContain("href=\"/clinic\"", page[..page.IndexOf("</aside>", StringComparison.Ordinal)]);
        token = Token.Match(page).Groups[1].Value;
        var upload = await uploader.PostAsync($"{url}/health-documents", Multipart(token, new() { ["typeId"] = healthType.ToString() }, "file", "medical.pdf"));
        Assert.Equal(HttpStatusCode.Redirect, upload.StatusCode);
        int docId;
        await using (var db = fx.NewContext())
        {
            var file = await db.ClinicFiles.AsNoTracking().SingleAsync(f => f.ApplicationId == appId);
            docId = file.StudentDocumentId!.Value;
            Assert.Null((await db.StudentDocuments.AsNoTracking().SingleAsync(d => d.Id == docId)).StoredName);
        }
        var admin = await SuperAdminAsync();
        var adminPage = await admin.GetStringAsync(url);
        Assert.Contains("Kept by the clinic", adminPage);
        Assert.Contains("medical.pdf", adminPage);                                                  // metadata stays visible
        Assert.DoesNotContain($"/student-affairs/documents/{docId}/file", adminPage);                // no content link
        Assert.NotEqual(HttpStatusCode.OK, (await admin.GetAsync($"/student-affairs/documents/{docId}/file")).StatusCode);
        Assert.Contains("/health-documents\"", adminPage);                                         // the Super Admin holds 56 (every permission)
    }

    // ------------------------------------------------------------------ Phase 1c pages

    private static readonly ClinicPermission[] NurseVisits =
        [ClinicPermission.OverviewView, ClinicPermission.BoardView, ClinicPermission.VisitsView, ClinicPermission.VisitsLog];

    [Fact]
    public async Task Clinic_visit_pages_follow_permissions_and_the_board_shows_no_clinical_detail()
    {
        // The module off (the default host): the new pages do not exist.
        using (var off = OffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
        {
            Assert.Equal(HttpStatusCode.NotFound, (await off.GetAsync("/clinic/board")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await off.GetAsync("/clinic/visits")).StatusCode);
        }
        var (student, name, _, guardian) = await StudentAsync();
        await using (var db = fx.NewContext())
        {
            db.GuardianConsents.Add(new GuardianConsent
            {
                StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
                AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test", Scope = ConsentScopes.Validate([ConsentScopes.ClinicRecords]).Canonical,
            });
            await db.SaveChangesAsync();
        }
        var (nurse, _) = await StaffAsync(NurseVisits);
        var complaint = "Synthetic earache " + DbFixture.Unique();
        var token = await TokenAsync(nurse, $"/clinic/visits/new?studentId={student}");
        var checkIn = await nurse.PostAsync("/clinic/visits", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["StudentId"] = student.ToString(), ["Source"] = "WalkIn", ["ComplaintText"] = complaint,
        }));
        Assert.Equal(HttpStatusCode.Redirect, checkIn.StatusCode);
        var visitUrl = checkIn.Headers.Location!.OriginalString;
        Assert.StartsWith("/clinic/visits/", visitUrl);

        var board = await nurse.GetAsync("/clinic/board");
        Assert.Equal(HttpStatusCode.OK, board.StatusCode);
        Assert.Contains("no-store", board.Headers.CacheControl!.ToString());
        var boardHtml = await board.Content.ReadAsStringAsync();
        Assert.Contains(name, boardHtml);
        Assert.DoesNotContain(complaint, boardHtml);                                                   // names and times only
        var visitHtml = await nurse.GetStringAsync(visitUrl);
        Assert.Contains(complaint, visitHtml);                                                         // the clinic sees it with consent
        // Without antiforgery: refused.
        var forged = await nurse.PostAsync("/clinic/visits", new FormUrlEncodedContent(new Dictionary<string, string> { ["StudentId"] = student.ToString() }));
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);

        // A clinic viewer without VisitsLog sees the board but cannot check in; staff without clinic permissions and the Super
        // Admin (no clinical permission by role) are refused.
        var (viewer, _) = await StaffAsync([ClinicPermission.BoardView]);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/clinic/board")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/clinic/visits/new")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(visitUrl)).StatusCode);
        var (stranger, _) = await StaffAsync([]);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync("/clinic/board")).StatusCode);
        var admin = await SuperAdminAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic/board")).StatusCode);            // every clinic permission (role)
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(visitUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/clinic/settings/clinic")).StatusCode);
    }

    [Fact]
    public async Task Floor_management_shows_clinic_presence_times_without_clinical_detail()
    {
        var (student, _, cls, guardian) = await StudentAsync();
        int movement;
        var complaint = "Synthetic nosebleed " + DbFixture.Unique();
        await using (var db = fx.NewContext())
        {
            db.GuardianConsents.Add(new GuardianConsent
            {
                StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
                AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test", Scope = ConsentScopes.Validate([ConsentScopes.ClinicRecords]).Canonical,
            });
            var now = DateTime.UtcNow;
            var m = new StudentMovement
            {
                StudentId = student, Date = SchoolWeek.Today, FromClassId = cls, ToName = "Synthetic clinic", IsCustomDestination = true, ExitAt = now.AddMinutes(-3),
                RecordedBy = "Test", CreatedAt = now, UpdatedAt = now,
            };
            db.StudentMovements.Add(m);
            await db.SaveChangesAsync();
            movement = m.Id;
            db.ClinicVisits.Add(new ClinicVisit
            {
                Number = "CV-PAGE-" + DbFixture.Unique()[..6], StudentId = student, SchoolClassId = cls, Source = ClinicVisitSource.FloorMovement, StudentMovementId = movement,
                ArrivedAt = now.AddMinutes(-2), ComplaintCategory = complaint, CreatedAt = now, UpdatedAt = now,
            });
            await db.SaveChangesAsync();
        }
        var admin = await SuperAdminAsync();
        var html = await admin.GetStringAsync($"/floor-audit/movements?class={cls}");
        Assert.Contains("In the clinic since", html);
        Assert.DoesNotContain(complaint, html);
        // With the module off, Floor Management is unchanged.
        using var off = SignInOffHost.CreateClient();
        var plain = await off.GetStringAsync($"/floor-audit/movements?class={cls}");
        Assert.DoesNotContain("In the clinic since", plain);
    }

    // ------------------------------------------------------------------ Phase 1d pages

    private static readonly ClinicPermission[] CareLead =
    [
        ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsAuthorize, ClinicPermission.StandingOrdersManage, ClinicPermission.MedicationErrorsReport,
        ClinicPermission.MedicationErrorsReview, ClinicPermission.InjuriesReport, ClinicPermission.InjuriesReview, ClinicPermission.SickLeaveReceive, ClinicPermission.SickLeaveReview,
    ];

    [Fact]
    public async Task Clinic_care_pages_render_for_their_permissions_and_refuse_everyone_else()
    {
        using (var off = OffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
            foreach (var url in new[] { "/clinic/medications", "/clinic/injuries", "/clinic/sick-leave" })
                Assert.Equal(HttpStatusCode.NotFound, (await off.GetAsync(url)).StatusCode);

        var (student, name, cls, guardian) = await StudentAsync();
        var (lead, _) = await StaffAsync(CareLead);
        var today = SchoolTime.Current.Today;

        // A medication order through the page (no file needed), then every Phase 1d page renders.
        var token = await TokenAsync(lead, $"/clinic/medications/orders/new?studentId={student}");
        var drug = "Synthetic medicine " + DbFixture.Unique()[..5];
        var created = await lead.PostAsync("/clinic/medications/orders", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["StudentId"] = student.ToString(), ["DrugName"] = drug, ["Form"] = "Tablet", ["Dose"] = "1 tablet", ["Route"] = "By mouth",
            ["ScheduleTimes"] = "10:00", ["StartDate"] = today.ToString("yyyy-MM-dd"), ["EndDate"] = today.AddDays(5).ToString("yyyy-MM-dd"),
        }));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var orderUrl = created.Headers.Location!.OriginalString;
        Assert.StartsWith("/clinic/medications/orders/", orderUrl);
        var orderHtml = await lead.GetStringAsync(orderUrl);
        Assert.Contains(drug, orderHtml);
        Assert.Contains("No dose can be given under this order until", orderHtml);                     // incomplete: never inferred
        // The property named Form (dosage form) binds correctly.
        await using (var db = fx.NewContext())
            Assert.Equal("Tablet", (await db.MedicationAuthorizations.AsNoTracking().OrderByDescending(o => o.Id).FirstAsync(o => o.StudentId == student)).Form);

        int standing, injury, certificate;
        await using (var db = fx.NewContext())
        {
            var so = new StandingOrder
            {
                DrugName = "Synthetic standing", Form = "Tablet", Dose = "1", Route = "By mouth", Indication = "Synthetic", ApprovedByName = "Dr Synthetic", ApprovedOn = today,
                ValidFrom = today, ValidUntil = today.AddDays(10), CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            db.StandingOrders.Add(so);
            var inj = new InjuryReport
            {
                Number = "INJ-T-" + DbFixture.Unique()[..6], StudentId = student, OccurredAt = DateTime.UtcNow.AddMinutes(-10), LocationKind = InjuryLocationKind.Yard,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            db.InjuryReports.Add(inj);
            var cert = new SickLeaveCertificate
            {
                Number = "SLC-T-" + DbFixture.Unique()[..6], StudentId = student, FromDate = today.AddDays(-2), ToDate = today.AddDays(-1), IssuerType = CertificateIssuerType.SchoolDoctor,
                IssuerName = "Synthetic doctor", ReceivedAt = DateTime.UtcNow, ReceivedChannel = CertificateChannel.Clinic, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            db.SickLeaveCertificates.Add(cert);
            await db.SaveChangesAsync();
            (standing, injury, certificate) = (so.Id, inj.Id, cert.Id);
        }
        foreach (var url in new[]
        {
            "/clinic/medications", "/clinic/medications/standing/new", $"/clinic/medications/standing/{standing}/give?studentId={student}", "/clinic/medications/errors",
            $"/clinic/medications/errors/new?studentId={student}", "/clinic/injuries", $"/clinic/injuries/new?studentId={student}", $"/clinic/injuries/{injury}",
            $"/clinic/injuries/{injury}/edit", "/clinic/sick-leave", $"/clinic/sick-leave/new?studentId={student}", $"/clinic/sick-leave/{certificate}",
            "/clinic/pick/medication", $"/clinic/pick/injury?q={Uri.EscapeDataString(name)}", $"/clinic/pick/standing?standingOrderId={standing}",
        })
        {
            var response = await lead.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode}");
            Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        }
        Assert.Contains(name, await lead.GetStringAsync($"/clinic/pick/injury?q={Uri.EscapeDataString(name)}"));
        Assert.Equal(HttpStatusCode.NotFound, (await lead.GetAsync($"/clinic/sick-leave/{certificate}/file")).StatusCode);   // no scan stored
        // A POST without the antiforgery token is refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await lead.PostAsync("/clinic/medications/doses", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);

        // Intake only: the list shows no dates; the review page and the file are refused.
        var (desk, _) = await StaffAsync([ClinicPermission.SickLeaveReceive]);
        Assert.Equal(HttpStatusCode.OK, (await desk.GetAsync("/clinic/sick-leave")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync($"/clinic/sick-leave/{certificate}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync($"/clinic/sick-leave/{certificate}/file")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync("/clinic/medications")).StatusCode);

        // No clinic permission: refused. The Super Admin holds every clinic permission through the role.
        var (stranger, _) = await StaffAsync([]);
        var admin = await SuperAdminAsync();
        foreach (var url in new[] { "/clinic/medications", orderUrl, "/clinic/injuries", $"/clinic/injuries/{injury}", "/clinic/sick-leave", $"/clinic/students/{student}/photo" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync(url)).StatusCode);
            Assert.NotEqual(HttpStatusCode.Forbidden, (await admin.GetAsync(url)).StatusCode);
        }
        _ = (cls, guardian);
    }

    [Fact]
    public async Task Attendance_excuses_are_for_the_Super_Admin_and_the_incident_page_shows_only_the_linked_injury_number()
    {
        var (student, _, cls, _) = await StudentAsync();
        int incidentId;
        string injuryNumber = "INJ-T-" + DbFixture.Unique()[..6];
        var secret = "Synthetic first aid " + DbFixture.Unique();
        await using (var db = fx.NewContext())
        {
            var incident = new Incident { ReferenceId = "T" + DbFixture.Unique()[..8].ToUpperInvariant(), Category = "Test", ReportingDepartment = "Test", IncidentDate = SchoolTime.Current.Today };
            db.Incidents.Add(incident);
            await db.SaveChangesAsync();
            db.IncidentStudents.Add(new IncidentStudent { IncidentId = incident.Id, StudentId = student, SchoolClassId = cls, Role = IncidentRole.AffectedStudent });
            db.InjuryReports.Add(new InjuryReport
            {
                Number = injuryNumber, StudentId = student, OccurredAt = DateTime.UtcNow.AddMinutes(-10), LocationKind = InjuryLocationKind.Yard, IncidentId = incident.Id,
                IncidentLinkedAt = DateTime.UtcNow, Activity = secret, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            db.AttendanceExcuses.Add(new AttendanceExcuse
            {
                StudentId = student, FromDate = SchoolTime.Current.Today, ToDate = SchoolTime.Current.Today, ReasonCategory = AttendanceExcuseReason.MedicalCertificate,
                SupportingReferenceType = AttendanceExcuse.SickLeaveReference, SupportingReferenceId = 800_000 + Random.Shared.Next(1, 99_999), SupportingReferenceNumber = "SLC-PAGE-1",
                CreatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
            incidentId = incident.Id;
        }
        var admin = await SuperAdminAsync();
        var excuses = await admin.GetAsync("/attendance/excuses");
        Assert.Equal(HttpStatusCode.OK, excuses.StatusCode);
        Assert.Contains("SLC-PAGE-1", await excuses.Content.ReadAsStringAsync());
        var (staff, _) = await StaffAsync(CareLead);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/attendance/excuses")).StatusCode);   // clinic staff do not approve attendance

        var incidentHtml = await admin.GetStringAsync($"/students/behaviour/incidents/{incidentId}");
        Assert.Contains(injuryNumber, incidentHtml);
        Assert.DoesNotContain(secret, incidentHtml);
        // The module off: no clinic line on the incident page.
        using var off = SignInOffHost.CreateClient();
        Assert.DoesNotContain(injuryNumber, await off.GetStringAsync($"/students/behaviour/incidents/{incidentId}"));
    }

    // ------------------------------------------------------------------ Phase 1e pages

    [Fact]
    public async Task Clinic_printouts_are_streamed_once_with_no_store_and_only_for_their_permissions()
    {
        using (var off = OffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
            foreach (var url in new[] { "/clinic/daily-log", "/clinic/reports", "/clinic/students/1/emergency-card" })
                Assert.Equal(HttpStatusCode.NotFound, (await off.GetAsync(url)).StatusCode);

        var (student, _, _, _) = await StudentAsync();
        var (printer, _) = await StaffAsync([ClinicPermission.EmergencyCardsPrint, ClinicPermission.VisitsView, ClinicPermission.ReportsView, ClinicPermission.ReportsExport]);
        var card = await printer.GetAsync($"/clinic/students/{student}/emergency-card");
        Assert.Equal(HttpStatusCode.OK, card.StatusCode);
        Assert.Equal("application/pdf", card.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", card.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Contains("no-store", card.Headers.CacheControl!.ToString());
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString((await card.Content.ReadAsByteArrayAsync())[..4]));
        foreach (var url in new[] { "/clinic/daily-log", "/clinic/reports" })
        {
            var page = await printer.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            Assert.Contains("no-store", page.Headers.CacheControl!.ToString());
        }
        foreach (var url in new[] { "/clinic/daily-log/pdf", "/clinic/reports/pdf" })
        {
            var pdf = await printer.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
            Assert.Contains("no-store", pdf.Headers.CacheControl!.ToString());
        }
        Assert.Equal(HttpStatusCode.NotFound, (await printer.GetAsync("/clinic/students/999999999/emergency-card")).StatusCode);

        // View without export: the report page, not its PDF; the Super Admin role and staff without permissions: nothing.
        var (viewer, _) = await StaffAsync([ClinicPermission.ReportsView]);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/clinic/reports")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/clinic/reports/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync($"/clinic/students/{student}/emergency-card")).StatusCode);
        var admin = await SuperAdminAsync();
        var (stranger, _) = await StaffAsync([]);
        foreach (var url in new[] { $"/clinic/students/{student}/emergency-card", "/clinic/daily-log", "/clinic/daily-log/pdf", "/clinic/reports", "/clinic/reports/pdf" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);                  // the Super Admin holds every permission
        }
    }

    [Fact]
    public async Task The_injury_report_prints_once_submitted_and_the_overview_shows_counts_without_names()
    {
        var (student, name, _, _) = await StudentAsync();
        int draft, submitted;
        await using (var db = fx.NewContext())
        {
            InjuryReport Report(InjuryReportStatus status) => new()
            {
                Number = "INJ-T-" + DbFixture.Unique()[..8], StudentId = student, OccurredAt = DateTime.UtcNow.AddMinutes(-20), LocationKind = InjuryLocationKind.Yard,
                Status = status, SubmittedAt = status == InjuryReportStatus.Draft ? null : DateTime.UtcNow, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            var a = Report(InjuryReportStatus.Draft);
            var b = Report(InjuryReportStatus.Submitted);
            db.InjuryReports.AddRange(a, b);
            await db.SaveChangesAsync();
            (draft, submitted) = (a.Id, b.Id);
        }
        var (nurse, _) = await StaffAsync([ClinicPermission.InjuriesReport, ClinicPermission.OverviewView]);
        var pdf = await nurse.GetAsync($"/clinic/injuries/{submitted}/pdf");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", pdf.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Contains("no-store", pdf.Headers.CacheControl!.ToString());
        Assert.Contains("/clinic/injuries/" + submitted + "/pdf", await (await nurse.GetAsync($"/clinic/injuries/{submitted}")).Content.ReadAsStringAsync());
        Assert.DoesNotContain("/pdf\"", await (await nurse.GetAsync($"/clinic/injuries/{draft}")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"/clinic/injuries/{draft}/pdf")).StatusCode);

        // The Super Admin holds every clinic permission through the role (owner decision, 16 Dec 2026), the injury PDF included.
        var admin = await SuperAdminAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/clinic/injuries/{submitted}/pdf")).StatusCode);
        var overview = await admin.GetAsync("/clinic");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.Contains("Injury reports to review", html);
        Assert.Contains("<span class=\"hc-kpi__value\">", html);
        Assert.DoesNotContain(name, html);                                                        // counts only (S0)
        var sidebar = html[..html.IndexOf("</aside>", StringComparison.Ordinal)];
        Assert.Contains("href=\"/clinic\"", sidebar);                                               // switched on: an active entry
        Assert.DoesNotContain("switched off on this server", sidebar);
    }

    [Fact]
    public async Task The_clinic_interface_is_English_only_and_its_dashboards_use_the_shared_layout_system()
    {
        // Owner decision (16 Dec 2026): no Arabic label, translation or right-to-left markup anywhere in Health & Clinic. Pages
        // whose text is all interface text carry no Arabic letter at all; others (names are data) carry no Arabic markup.
        var admin = await SuperAdminAsync();
        static string Page(string html) => html[html.IndexOf("class=\"hc-page", StringComparison.Ordinal)..];
        foreach (var url in new[] { "/clinic", "/clinic/today", "/clinic/setup", "/clinic/queue", "/clinic/reports", "/clinic/settings/workflows" })
        {
            var r = await admin.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var page = Page(await r.Content.ReadAsStringAsync());
            Assert.DoesNotContain(page, ch => ch is >= '؀' and <= 'ۿ');
            Assert.DoesNotContain("lang=\"ar\"", page);
        }
        foreach (var url in new[] { "/clinic/permissions", "/clinic/visits", "/clinic/students", "/clinic/access-log" })
        {
            var page = Page(await (await admin.GetAsync(url)).Content.ReadAsStringAsync());
            Assert.DoesNotContain("lang=\"ar\"", page);
            Assert.DoesNotContain("class=\"hc-ar\"", page);
        }

        // Guardian messages and their templates are English only.
        foreach (var ev in Enum.GetValues<ClinicNotificationEvent>())
            Assert.DoesNotContain(ClinicNotificationService.DefaultTemplate(ev, "ar"), ch => ch is >= '؀' and <= 'ۿ');

        // The dashboards: rows of paired panels, one KPI component, shortcuts in full rows.
        var overview = await (await admin.GetAsync("/clinic")).Content.ReadAsStringAsync();
        Assert.Equal(4, Regex.Matches(overview, "<div class=\"hc-row\">").Count);
        Assert.DoesNotContain("hc-kpi--lead", overview);
        Assert.Contains("class=\"hc-balanced hc-shortcuts\"", overview);

        // The School Clinic card (Overview and Today): icon + name | hours + status, four compact tiles, the actions in its foot.
        // The clinic name appears once (no "School clinic" eyebrow), no location, and the tiles carry no explanatory sentences.
        // The Super Admin may open the figures' pages, so every tile is a link (Observation, Staff & duty, Queue).
        foreach (var url in new[] { "/clinic", "/clinic/today" })
        {
            var html = await (await admin.GetAsync(url)).Content.ReadAsStringAsync();
            Assert.Matches("<section class=\"hc-clinic hc-clinic--(open|limited|closed|unset)\"", html);
            var card = html[html.IndexOf("<section class=\"hc-clinic ", StringComparison.Ordinal)..];
            card = card[..(card.IndexOf("</section>", StringComparison.Ordinal) + 10)];
            Assert.Equal(4, Regex.Matches(card, "<div class=\"hc-clinic__tile").Count);
            foreach (var label in new[] { "Beds available", "Nurses on duty", "Doctors on duty", "Students in the clinic" }) Assert.Contains(label, card);
            foreach (var filler in new[] { "hc-clinic__eyebrow", "hc-clinic__where", "No nurse checked in", "No doctor checked in", "No beds set up", "Checked in now" })
                Assert.DoesNotContain(filler, card);
            Assert.Single(Regex.Matches(card, "<h2 "));
            Assert.Contains("class=\"hc-clinic__actions\"", card);
            Assert.Equal(4, Regex.Matches(card, "class=\"hc-clinic__go\"").Count);
            foreach (var href in new[] { "/clinic/observation", "/clinic/staff", "/clinic/queue" }) Assert.Contains($"class=\"hc-clinic__go\" href=\"{href}\"", card);
        }
        // Overview: no breadcrumb / title / description block (the module header names the page); the card goes straight under it
        // and holds Receive a student as its primary action.
        Assert.DoesNotContain("class=\"page-head\"", overview);
        Assert.DoesNotContain("A clear overview of clinic activity", overview);
        Assert.Contains("<h1 class=\"visually-hidden\">Health &amp; Clinic overview</h1>", overview);
        Assert.Contains("<a class=\"btn btn--primary hc-clinic__primary\" href=\"/clinic/visits/new\">", overview);

        // Times are 12-hour everywhere in the clinic's visible text (posted values stay "HH:mm" in attributes).
        foreach (var url in new[] { "/clinic", "/clinic/today", "/clinic/queue", "/clinic/board", "/clinic/visits", "/clinic/staff", "/clinic/setup", "/clinic/access-log", "/clinic/daily-log", "/clinic/medications" })
        {
            var text = Regex.Replace(Page(await (await admin.GetAsync(url)).Content.ReadAsStringAsync()), "<[^>]+>", " ");
            Assert.DoesNotMatch(@"\b([01]?\d|2[0-3]):[0-5]\d(:[0-5]\d)?\b(?!\s*(AM|PM|:))", System.Net.WebUtility.HtmlDecode(text));
        }
    }

    [Theory]
    [InlineData(1, "hc-w12")]
    [InlineData(2, "hc-w6 hc-w6")]
    [InlineData(3, "hc-w4 hc-w4 hc-w4")]
    [InlineData(4, "hc-w6 hc-w6 hc-w6 hc-w6")]
    [InlineData(5, "hc-w4 hc-w4 hc-w4 hc-w6 hc-w6")]
    [InlineData(6, "hc-w4 hc-w4 hc-w4 hc-w4 hc-w4 hc-w4")]
    [InlineData(7, "hc-w4 hc-w4 hc-w4 hc-w6 hc-w6 hc-w6 hc-w6")]
    public void Balanced_grid_widths_fill_every_row_and_never_leave_a_card_alone(int count, string expected)
    {
        var widths = SchoolManagement.Web.Common.ClinicUi.Widths(count);
        Assert.Equal(expected, string.Join(' ', widths));
        Assert.Equal(0, widths.Sum(w => int.Parse(w[4..])) % 12);                                   // whole rows only
    }

    [Fact]
    public async Task Permissions_given_on_the_page_are_the_only_clinic_access_an_account_has_and_direct_urls_enforce_them()
    {
        // A signed-in employee with no clinic grant: every clinic page and action is refused, whatever the URL.
        var (helper, helperId) = await StaffAsync([]);
        foreach (var url in new[] { "/clinic", "/clinic/today", "/clinic/queue", "/clinic/visits", "/clinic/students", "/clinic/medications", "/clinic/injuries",
                     "/clinic/reports", "/clinic/access-log", "/clinic/settings", "/clinic/permissions", $"/clinic/permissions?staff={helperId}" })
        {
            var r = await helper.GetAsync(url);
            Assert.True(r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound, $"{url}: {r.StatusCode}");
        }

        // The Super Admin gives two permissions on the Permissions page.
        var admin = await SuperAdminAsync();
        var page = await admin.GetStringAsync($"/clinic/permissions?staff={helperId}");
        Assert.Contains("id=\"pa-form\"", page);
        var token = Token.Match(page).Groups[1].Value;
        var save = await admin.PostAsync($"/clinic/permissions/accounts/{helperId}", new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", token), new("Stamp", ""), new("TemplateKey", ""),
            new("Permissions", ((int)ClinicPermission.OverviewView).ToString()), new("Permissions", ((int)ClinicPermission.VisitsView).ToString()),
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        Assert.Equal($"/clinic/permissions?staff={helperId}", save.Headers.Location?.OriginalString);

        Assert.Equal(HttpStatusCode.OK, (await helper.GetAsync("/clinic")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await helper.GetAsync("/clinic/visits")).StatusCode);
        foreach (var url in new[] { "/clinic/medications", "/clinic/injuries", "/clinic/reports", "/clinic/access-log", "/clinic/permissions", "/clinic/settings/workflows" })
            Assert.Equal(HttpStatusCode.Forbidden, (await helper.GetAsync(url)).StatusCode);
        var nav = await helper.GetStringAsync("/clinic");
        Assert.DoesNotContain("href=\"/clinic/permissions\"", nav);                                     // and the navigation agrees

        // The employee cannot give itself more: the save endpoint is the Super Admin's alone.
        var ownToken = await TokenAsync(helper, "/clinic");
        var self = await helper.PostAsync($"/clinic/permissions/accounts/{helperId}", new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", ownToken), new("Stamp", ""), new("Permissions", ((int)ClinicPermission.AccessLogView).ToString()),
        }));
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);

        await using var db = fx.NewContext();
        var held = await db.ModuleAccessGrants.AsNoTracking()
            .Where(g => g.Module == ErpModule.HealthClinic && g.StaffMemberId == helperId && g.RevokedAt == null).Select(g => g.Permission).OrderBy(p => p).ToListAsync();
        Assert.Equal(new[] { (int)ClinicPermission.OverviewView, (int)ClinicPermission.VisitsView }.OrderBy(p => p), held);
        Assert.True(await db.ModuleActivities.AnyAsync(a => a.RecordType == ClinicPermissionsWorkspaceService.RecordType && a.RecordId == helperId));
    }

    [Fact]
    public async Task Phase_1f_owner_pages_open_for_the_Super_Admin_and_setup_managers_only()
    {
        using (var off = OffHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
            foreach (var url in new[] { "/clinic/settings/workflows", "/clinic/settings/medicines", "/clinic/settings/readiness" })
                Assert.Equal(HttpStatusCode.NotFound, (await off.GetAsync(url)).StatusCode);

        var admin = await SuperAdminAsync();
        foreach (var url in new[] { "/clinic/settings/workflows", "/clinic/settings/medicines", "/clinic/settings/readiness", "/clinic/permissions", "/clinic/access-log", "/clinic/settings" })
        {
            var response = await admin.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {response.StatusCode}");
        }
        var permissions = await admin.GetStringAsync("/clinic/permissions");
        Assert.Contains("through the Super Admin role", permissions);                                // the Super Admin's own access: automatic
        Assert.DoesNotContain("id=\"own-access\"", permissions);                                      // no self-grant form any more
        var readiness = await admin.GetStringAsync("/clinic/settings/readiness");
        Assert.Contains("G2", readiness);
        Assert.Contains("151", readiness);                                                              // Law 151/2020 named precisely
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/clinic/permissions/own")).StatusCode);   // the old self-grant route is gone

        var (nurse, _) = await StaffAsync([ClinicPermission.VisitsView, ClinicPermission.MedicationsAdminister]);
        foreach (var url in new[] { "/clinic/settings/workflows", "/clinic/settings/readiness" })
            Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync(url)).StatusCode);
        var (setup, _) = await StaffAsync([ClinicPermission.SetupManage]);
        Assert.Equal(HttpStatusCode.OK, (await setup.GetAsync("/clinic/settings/workflows")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await setup.GetAsync("/clinic/settings/medicines")).StatusCode);

        // The catalogue form binds its fields, including the one named Form (the dosage form).
        var name = "Synthetic page medicine " + DbFixture.Unique()[..6];
        var medToken = await TokenAsync(setup, "/clinic/settings/medicines");
        var added = await setup.PostAsync("/clinic/settings/medicines", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = medToken, ["Name"] = name, ["Strength"] = "250 mg", ["Form"] = "Syrup",
        }));
        Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
        await using (var db = fx.NewContext())
        {
            var m = await db.ClinicMedicines.SingleAsync(x => x.Name == name);
            Assert.Equal("Syrup", m.Form);
            m.IsActive = false;                                                                     // leave no active synthetic entry
            await db.SaveChangesAsync();
        }
    }
}
