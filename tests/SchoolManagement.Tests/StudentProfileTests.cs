using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;

namespace SchoolManagement.Tests;

/// <summary>
/// Student profiles: birth date, admission application date, dismissal method (Bus / Car) and the parent's contact number
/// with a WhatsApp chat link — stored, validated, shown on the profile / details / list, editable by authorized users only.
/// Existing students without this information stay valid and show "Not recorded" (nothing is invented).
/// </summary>
[Collection("db")]
public class StudentProfileTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

    private static string PageMain(string html) => WebUtility.HtmlDecode(html[html.IndexOf("<main", StringComparison.Ordinal)..]);

    // ================================================================== WhatsApp links

    [Theory]
    [InlineData("01001234567", "201001234567")]            // Egyptian mobile, local form
    [InlineData("0100 123 4567", "201001234567")]
    [InlineData("0122-888-4774", "201228884774")]
    [InlineData("(0155) 192 9597", "201551929597")]
    [InlineData("+20 100 123 4567", "201001234567")]       // international with +
    [InlineData("0020 100 123 4567", "201001234567")]      // international with 00
    [InlineData("201001234567", "201001234567")]           // Egyptian mobile with the country code, no +
    [InlineData("+971 50 123 4567", "971501234567")]       // another country, written internationally
    [InlineData("+44 7700 900123", "447700900123")]
    [InlineData("٠١٠٠١٢٣٤٥٦٧", "201001234567")]           // Arabic-Indic digits
    public void A_number_with_a_certain_country_gets_a_wa_me_link(string phone, string expected)
    {
        Assert.Equal(expected, WhatsApp.Number(phone));
        Assert.Equal("https://wa.me/" + expected, WhatsApp.Link(phone));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0223456789")]          // Cairo landline: not a mobile, no WhatsApp guess
    [InlineData("01301234567")]         // 013 is not an Egyptian mobile prefix
    [InlineData("050 123 4567")]        // local number of an unknown country
    [InlineData("123456")]
    [InlineData("+12")]                 // too short
    [InlineData("+1234567890123456")]   // too long
    [InlineData("0100abc4567")]         // not a phone number
    [InlineData("010+0123456")]         // + in the middle
    public void A_missing_invalid_or_ambiguous_number_gets_no_link(string? phone)
    {
        Assert.Null(WhatsApp.Number(phone));
        Assert.Null(WhatsApp.Link(phone));
    }

    // ================================================================== service

    [Fact]
    public async Task Details_are_saved_validated_and_kept_when_not_given()
    {
        var classId = await fx.NewClassAsync();
        await using var db = fx.NewContext();
        var students = DbFixture.Students(db);
        var details = new StudentDetailsInput
        {
            BirthDate = new DateOnly(2016, 3, 12), AdmissionApplicationDate = new DateOnly(2021, 5, 2), DismissalMethod = DismissalMethod.Bus,
            ParentContactNumber = " 0100  123 4567 ",
        };
        var created = await students.CreateAsync("Student " + DbFixture.Unique(), classId, default, details);
        Assert.True(created.Succeeded);
        var row = (await students.GetAsync(created.EntityId!.Value))!;
        Assert.Equal((new DateOnly(2016, 3, 12), new DateOnly(2021, 5, 2), DismissalMethod.Bus, "0100 123 4567"),
            (row.BirthDate!.Value, row.AdmissionApplicationDate!.Value, row.DismissalMethod!.Value, row.ParentContactNumber!));
        Assert.Equal("https://wa.me/201001234567", row.ParentWhatsApp);

        // Renaming without details (older callers, imports) keeps every detail.
        Assert.True((await students.UpdateAsync(row.Id, row.FullName + " X", classId)).Succeeded);
        var kept = (await students.GetAsync(row.Id))!;
        Assert.Equal((row.BirthDate, row.AdmissionApplicationDate, row.DismissalMethod, row.ParentContactNumber),
            (kept.BirthDate, kept.AdmissionApplicationDate, kept.DismissalMethod, kept.ParentContactNumber));

        // Updating with details changes them (Car, an international number).
        Assert.True((await students.UpdateAsync(row.Id, kept.FullName, classId, default, new StudentDetailsInput
        {
            BirthDate = row.BirthDate, AdmissionApplicationDate = row.AdmissionApplicationDate, DismissalMethod = DismissalMethod.Car, ParentContactNumber = "+971 50 123 4567",
        })).Succeeded);
        var changed = (await students.GetAsync(row.Id))!;
        Assert.Equal(DismissalMethod.Car, changed.DismissalMethod);
        Assert.Equal("https://wa.me/971501234567", changed.ParentWhatsApp);

        // Server-side rules.
        async Task<string?> Error(StudentDetailsInput d) =>
            (await students.CreateAsync("Student " + DbFixture.Unique(), classId, default, d)).Errors.Select(e => e.Key).FirstOrDefault();
        Assert.Equal("BirthDate", await Error(new() { BirthDate = SchoolWeek.Today.AddDays(1) }));
        Assert.Equal("BirthDate", await Error(new() { BirthDate = new DateOnly(1900, 1, 1) }));
        Assert.Equal("AdmissionApplicationDate", await Error(new() { BirthDate = new DateOnly(2018, 1, 1), AdmissionApplicationDate = new DateOnly(2017, 1, 1) }));
        Assert.Equal("AdmissionApplicationDate", await Error(new() { AdmissionApplicationDate = SchoolWeek.Today.AddYears(2) }));
        Assert.Equal("DismissalMethod", await Error(new() { DismissalMethod = (DismissalMethod)7 }));
        Assert.Equal("ParentContactNumber", await Error(new() { ParentContactNumber = "call me" }));
        Assert.Equal("ParentContactNumber", await Error(new() { ParentContactNumber = "123" }));
        // Legitimate international formats are accepted (even when no WhatsApp link can be made for them).
        foreach (var ok in new[] { "+44 (0) 20 7946 0958", "+1-202-555-0143", "0223456789" })
            Assert.Null(await Error(new() { ParentContactNumber = ok }));
        // Everything empty is valid: nothing is required beyond name and class.
        Assert.Null(await Error(new()));
    }

    // ================================================================== pages

    [Fact]
    public async Task Every_existing_student_opens_a_profile_and_missing_details_show_as_not_recorded()
    {
        var classId = await fx.NewClassAsync();
        var (plain, _) = await fx.NewStudentAsync(classId);
        await using var db = fx.NewContext();
        var client = fx.Factory.CreateClient();
        foreach (var id in await db.Students.Select(s => s.Id).ToListAsync())
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/students/profile/{id}")).StatusCode);

        var html = PageMain(await client.GetStringAsync($"/students/profile/{plain}"));
        foreach (var label in new[] { "Personal information", "Academic placement", "Parent / guardian contact", "Dismissal", "Enrollment", "Grade",
                     "Class", "Date of birth", "Admission application", "Dismissal method", "Parent contact number", "Missing information" })
            Assert.Contains(label, html);
        // Each information tab lists its fields, with the missing ones marked rather than hidden.
        var personal = PageMain(await client.GetStringAsync($"/students/profile/{plain}/personal"));
        foreach (var label in new[] { "Full name", "Date of birth", "Age", "Religion (REL)", "Student ID", "Profile photo" })
            Assert.Contains(label, personal);
        var academic = PageMain(await client.GetStringAsync($"/students/profile/{plain}/academic"));
        foreach (var label in new[] { "Grade level", "Current class", "Section", "Stage", "Academic year", "Class roster number", "Homeroom teacher",
                     "Co-teacher", "Second language", "Enrollment status", "Admission application date" })
            Assert.Contains(label, academic);
        Assert.Contains("Not applicable", academic);                                           // a test class is outside the KG stage: no class team
        var guardian = PageMain(await client.GetStringAsync($"/students/profile/{plain}/guardian"));
        foreach (var label in new[] { "Primary contact number", "WhatsApp", "Dismissal method" })
            Assert.Contains(label, guardian);
        Assert.DoesNotContain("wa.me", guardian);                                              // no number: no chat button
        Assert.True(Regex.Matches(personal + academic + guardian, "Not recorded").Count >= 5);
        Assert.True(Regex.Matches(html, "Not recorded").Count >= 4);
        Assert.DoesNotContain("wa.me", html);
        // Nothing was invented for the existing student.
        var stored = await db.Students.AsNoTracking().SingleAsync(s => s.Id == plain);
        Assert.Equal((null, null, null, null), ((DateOnly?)stored.BirthDate, stored.AdmissionApplicationDate, stored.DismissalMethod, stored.ParentContactNumber));
    }

    [Fact]
    public async Task Profile_details_and_list_show_the_information_and_a_working_WhatsApp_link()
    {
        var classId = await fx.NewClassAsync();
        int withLink, noLink;
        string className, name = "Student " + DbFixture.Unique();
        await using (var db = fx.NewContext())
        {
            var s = DbFixture.Students(db);
            withLink = (await s.CreateAsync(name, classId, default, new StudentDetailsInput
            {
                BirthDate = new DateOnly(2015, 9, 1), AdmissionApplicationDate = new DateOnly(2020, 2, 14), DismissalMethod = DismissalMethod.Car,
                ParentContactNumber = "0122 888 4774",
            })).EntityId!.Value;
            noLink = (await s.CreateAsync("Student " + DbFixture.Unique(), classId, default, new StudentDetailsInput { DismissalMethod = DismissalMethod.Bus, ParentContactNumber = "02 2345 6789" })).EntityId!.Value;
            className = await db.Classes.Where(c => c.Id == classId).Select(c => c.Name).SingleAsync();
        }
        var client = fx.Factory.CreateClient();

        var raw = await client.GetStringAsync($"/students/profile/{withLink}");
        var html = PageMain(raw);
        Assert.Contains(name, html);
        Assert.Contains(className, html);
        Assert.Contains("1 Sep 2015", html);
        Assert.Contains("14 Feb 2020", html);
        Assert.Contains("Car", html);
        Assert.Contains("0122 888 4774", html);
        // The chat link: the right number, a new tab, nothing pre-filled or sent.
        var links = Regex.Matches(raw, "<a [^>]*href=\"(https://wa\\.me/[^\"]*)\"[^>]*>").Select(m => m.Value).ToList();
        Assert.NotEmpty(links);
        Assert.All(links, l => Assert.Contains("href=\"https://wa.me/201228884774\"", l));
        Assert.All(links, l => Assert.Contains("target=\"_blank\"", l));
        Assert.All(links, l => Assert.Contains("rel=\"noopener noreferrer\"", l));
        Assert.DoesNotContain("wa.me/201228884774?text", raw);

        // A number whose country is not certain: shown, but no (broken) link.
        var plain = await client.GetStringAsync($"/students/profile/{noLink}");
        Assert.Contains("02 2345 6789", plain);
        Assert.DoesNotContain("wa.me", plain);
        Assert.Contains("Bus", PageMain(plain));

        // Details modal and the student list.
        var details = PageMain(await client.GetStringAsync($"/students/details/{withLink}"));
        Assert.Contains("1 Sep 2015", details);
        Assert.Contains("https://wa.me/201228884774", details);
        var list = await client.GetStringAsync($"/students?classId={classId}");
        Assert.Contains("Dismissal · Parent", WebUtility.HtmlDecode(list));
        Assert.Contains($"href=\"/students/profile/{withLink}\" title=\"Open profile\"", list);
        Assert.Contains("href=\"https://wa.me/201228884774\"", list);
        Assert.Single(Regex.Matches(list, "wa\\.me/"));   // the second student's number has no link
        // Search and paging keep working.
        Assert.Contains(name, WebUtility.HtmlDecode(await client.GetStringAsync($"/students?search={Uri.EscapeDataString(name)}&pageSize=10&page=1")));
    }

    [Fact]
    public async Task Operational_records_have_their_own_student_pages_and_the_overview_keeps_only_student_information()
    {
        var classId = await fx.NewClassAsync();
        var targetId = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(classId);
        int recordId;
        string fromName, toName;
        await using (var db = fx.NewContext())
        {
            await DbFixture.Arrivals(db).RecordAsync(SchoolWeek.Today, [new(student, ArrivalStatus.Present, new TimeOnly(7, 35), ArrivalMethod.ParentDropOff, null, null, false, "Dropped at gate 2")]);
            recordId = (await db.StudentArrivals.SingleAsync(r => r.StudentId == student)).Id;
            Assert.True((await DbFixture.Students(db).TransferClassAsync(student, targetId, "Registrar")).Succeeded);
            fromName = await db.Classes.Where(c => c.Id == classId).Select(c => c.Name).SingleAsync();
            toName = await db.Classes.Where(c => c.Id == targetId).Select(c => c.Name).SingleAsync();
        }
        var client = fx.Factory.CreateClient();

        // Overview: the identity header, the student tabs and the information cards; no operational history.
        var overview = PageMain(await client.GetStringAsync($"/students/profile/{student}"));
        foreach (var link in new[] { $"href=\"/students/profile/{student}/attendance\"", $"href=\"/students/profile/{student}/transfers\"",
                     $"href=\"/students/profile/{student}/personal\"", $"href=\"/students/profile/{student}/academic\"", $"href=\"/students/profile/{student}/guardian\"",
                     $"href=\"/students/behaviour/incidents/student/{student}\"", $"href=\"/students/edit/{student}\"", $"href=\"/students/transfer/{student}\"" })
            Assert.Contains(link, overview);
        foreach (var tab in new[] { "Overview", "Personal Information", "Academic Information", "Parent / Guardian", "Attendance & Records", "Discipline & Incidents", "Class Transfer History" })
            Assert.Contains(tab, overview);
        // Quick statistics from the recorded data: one present day of one recorded day, one transfer, no incidents.
        foreach (var stat in new[] { "Attendance rate", "100%", "Present days", "Absent days", "Late arrivals", "Recorded incidents", "Class transfers", "Recorded transfers" })
            Assert.Contains(stat, overview);
        foreach (var moved in new[] { "Dropped at gate 2", "Arrival & attendance history", "Receiving staff", "Operational notes", "Corrections", "School days recorded", "Transferred By" })
            Assert.DoesNotContain(moved, overview);

        // Attendance & Records: the statistics, the history with its Correct action and the additional records.
        var attendance = PageMain(await client.GetStringAsync($"/students/profile/{student}/attendance"));
        foreach (var part in new[] { "Attendance summary", "School days recorded", "Present", "Absent", "Late", "On time", "Arrival & attendance history",
                     "Dropped at gate 2", $"/arrivals/{recordId}/correct", "Arrival methods", "Receiving staff", "Operational notes", "Corrections" })
            Assert.Contains(part, attendance);
        Assert.Contains("aria-current=\"page\">", attendance);
        // The period filter still works (a period without records shows the empty state).
        Assert.Contains("No arrival records in this period", PageMain(await client.GetStringAsync($"/students/profile/{student}/attendance?from=2000-01-01&to=2000-01-31")));
        // A link saved with the old profile filters opens the attendance page with them.
        var old = await fx.Factory.CreateClient(new() { AllowAutoRedirect = false }).GetAsync($"/students/profile/{student}?from=2020-01-01&order=oldest");
        Assert.Equal(HttpStatusCode.Redirect, old.StatusCode);
        Assert.Equal($"/students/profile/{student}/attendance?from=2020-01-01&order=oldest", old.Headers.Location!.OriginalString);

        // Class Transfer History: the recorded transfer, unchanged.
        var transfers = PageMain(await client.GetStringAsync($"/students/profile/{student}/transfers"));
        Assert.Contains(fromName, transfers);
        Assert.Contains(toName, transfers);
        Assert.Contains("Registrar", transfers);
        await using (var db = fx.NewContext())
            Assert.Equal(1, await db.StudentTransfers.CountAsync(t => t.StudentId == student));

        // Incident History keeps its page and gains the same student tabs.
        var incidents = PageMain(await client.GetStringAsync($"/students/behaviour/incidents/student/{student}"));
        Assert.Contains($"href=\"/students/profile/{student}/attendance\"", incidents);

        // Unknown students: 404 on every student page.
        foreach (var url in new[] { "/students/profile/0", "/students/profile/0/personal", "/students/profile/0/academic", "/students/profile/0/guardian",
                     "/students/profile/0/attendance", "/students/profile/0/transfers", "/students/behaviour/incidents/student/0" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    // ================================================================== profile photo

    /// <summary>A tiny but genuine PNG (1×1 pixel).</summary>
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private async Task<HttpResponseMessage> PostEditAsync(HttpClient client, int studentId, int classId, string name, (byte[] Bytes, string FileName)? photo = null, bool remove = false)
    {
        var form = await client.GetStringAsync($"/students/edit/{studentId}");
        using var content = new MultipartFormDataContent
        {
            { new StringContent(Token.Match(form).Groups[1].Value), "__RequestVerificationToken" },
            { new StringContent(studentId.ToString(CultureInfo.InvariantCulture)), "Id" },
            { new StringContent(name), "FullName" },
            { new StringContent(classId.ToString(CultureInfo.InvariantCulture)), "SchoolClassId" },
        };
        if (photo is { } p) content.Add(new ByteArrayContent(p.Bytes), "Photo", p.FileName);
        if (remove) content.Add(new StringContent("true"), "RemovePhoto");
        var request = new HttpRequestMessage(HttpMethod.Post, $"/students/edit/{studentId}") { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task A_profile_photo_is_uploaded_replaced_and_removed_through_Edit_and_bad_files_are_refused()
    {
        var classId = await fx.NewClassAsync();
        var (student, name) = await fx.NewStudentAsync(classId);
        var client = fx.Factory.CreateClient();

        // No photo: the initials placeholder, never an image; the photo URL is a 404.
        var before = await client.GetStringAsync($"/students/profile/{student}");
        Assert.Contains("No photo recorded for", before);
        Assert.DoesNotContain($"/students/photo/{student}", before);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/students/photo/{student}")).StatusCode);
        // The Edit form: a drag & drop zone over the one hidden file input it posts; no remove flag without a photo.
        var emptyForm = await client.GetStringAsync($"/students/edit/{student}");
        Assert.Contains("name=\"Photo\"", emptyForm);
        Assert.Contains("class=\"sp-photo__input\" type=\"file\" id=\"Photo\" name=\"Photo\"", emptyForm);
        Assert.Contains("Drag &amp; drop student photo here", emptyForm);
        Assert.Contains("JPG or PNG · Maximum size 5 MB", emptyForm);
        Assert.Contains($"data-max=\"{StudentPhotoRules.MaxBytes}\"", emptyForm);
        Assert.Contains("data-photo-initials", emptyForm);
        Assert.DoesNotContain("name=\"RemovePhoto\"", emptyForm);

        // Refused before anything is saved: wrong type, content that is not an image, too large.
        foreach (var bad in new (byte[], string)[] { (Png, "photo.gif"), ("not an image"u8.ToArray(), "photo.png"), (new byte[StudentPhotoRules.MaxBytes + 1], "big.jpg") })
        {
            var refused = await PostEditAsync(client, student, classId, name + " Changed", bad);
            Assert.Equal((HttpStatusCode)422, refused.StatusCode);
            await using var db = fx.NewContext();
            Assert.Equal(name, (await db.Students.AsNoTracking().SingleAsync(s => s.Id == student)).FullName);
        }
        Assert.False(File.Exists(Path.Combine(DbFixture.PhotoRoot, $"student-{student}.png")));

        // Upload: stored outside wwwroot, shown on every tab's header and served as an image.
        Assert.Equal(HttpStatusCode.OK, (await PostEditAsync(client, student, classId, name, (Png, "portrait.PNG"))).StatusCode);
        Assert.True(File.Exists(Path.Combine(DbFixture.PhotoRoot, $"student-{student}.png")));
        foreach (var tab in new[] { "", "/personal", "/academic", "/guardian", "/attendance", "/transfers" })
            Assert.Matches($"<img class=\"sp-portrait__img\" src=\"/students/photo/{student}\\?v=\\d+\"", await client.GetStringAsync($"/students/profile/{student}{tab}"));
        var served = await client.GetAsync($"/students/photo/{student}");
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);
        Assert.Equal(Png, await served.Content.ReadAsByteArrayAsync());
        Assert.Contains("Uploaded", PageMain(await client.GetStringAsync($"/students/profile/{student}/personal")));

        // With a photo, the form previews it as the current photo and carries the remove flag.
        var photoForm = await client.GetStringAsync($"/students/edit/{student}");
        Assert.Matches($"data-photo-preview src=\"/students/photo/{student}\\?v=\\d+\"", photoForm);
        Assert.Contains("data-current=\"true\"", photoForm);
        Assert.Contains("name=\"RemovePhoto\" value=\"true\"", photoForm);

        // Saving other details without a file keeps the photo; replacing with a JPG replaces it (one photo per student).
        Assert.Equal(HttpStatusCode.OK, (await PostEditAsync(client, student, classId, name)).StatusCode);
        Assert.NotNull(PhotoStore().Find(student));
        byte[] jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 0xFF, 0xD9];
        Assert.Equal(HttpStatusCode.OK, (await PostEditAsync(client, student, classId, name, (jpg, "new.jpeg"))).StatusCode);
        Assert.Equal("image/jpeg", PhotoStore().Find(student)!.ContentType);
        Assert.False(File.Exists(Path.Combine(DbFixture.PhotoRoot, $"student-{student}.png")));

        // Remove.
        Assert.Equal(HttpStatusCode.OK, (await PostEditAsync(client, student, classId, name, remove: true)).StatusCode);
        Assert.Null(PhotoStore().Find(student));
        Assert.Contains("No photo recorded for", await client.GetStringAsync($"/students/profile/{student}"));

        // Deleting the student removes the photo with the record.
        Assert.Equal(HttpStatusCode.OK, (await PostEditAsync(client, student, classId, name, (Png, "p.png"))).StatusCode);
        var list = await client.GetStringAsync($"/students?classId={classId}");
        var delete = new HttpRequestMessage(HttpMethod.Post, $"/students/delete/{student}")
        {
            Content = new FormUrlEncodedContent([new("__RequestVerificationToken", Token.Match(await client.GetStringAsync($"/students/edit/{student}")).Groups[1].Value)]),
        };
        delete.Headers.Add("X-Requested-With", "XMLHttpRequest");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(delete)).StatusCode);
        Assert.Null(PhotoStore().Find(student));
        _ = list;
    }

    private static DiskStudentPhotoStore PhotoStore() => new(DbFixture.PhotoRoot);

    [Fact]
    public async Task Changing_a_photo_follows_the_configured_student_records_access()
    {
        var classId = await fx.NewClassAsync();
        var (student, name) = await fx.NewStudentAsync(classId);
        var (allowed, _) = await fx.NewTeacherAsync("Registrar");
        var (other, _) = await fx.NewTeacherAsync("Teacher");
        await using var restricted = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StudentRecords:AuthorizedStaffIds:0"] = allowed.ToString(CultureInfo.InvariantCulture),
        })));
        var denied = fx.ClientAs(restricted, other, follow: false);
        var token = Token.Match(await restricted.CreateClient().GetStringAsync($"/students/edit/{student}")).Groups[1].Value;
        using var content = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" }, { new StringContent(name), "FullName" },
            { new StringContent(classId.ToString(CultureInfo.InvariantCulture)), "SchoolClassId" }, { new ByteArrayContent(Png), "Photo", "p.png" },
        };
        var post = await denied.PostAsync($"/students/edit/{student}", content);
        Assert.True(post.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest, post.StatusCode.ToString());
        Assert.Null(PhotoStore().Find(student));
        // The profile opens for them, without the photo / edit / transfer actions.
        var profile = await (await denied.GetAsync($"/students/profile/{student}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("sp-portrait__edit", profile);
        Assert.DoesNotContain($"/students/edit/{student}", profile);
        Assert.DoesNotContain("Complete profile", profile);
    }

    [Fact]
    public async Task Incident_records_on_the_profile_follow_the_Behavioural_Discipline_rule()
    {
        var classId = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(classId);
        using var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        StudentProfileService Service(bool signInOn, bool superAdmin) => new(sp.GetRequiredService<IStudentService>(), sp.GetRequiredService<IClassService>(),
            sp.GetRequiredService<IClassTeamService>(), PhotoStore(), sp.GetRequiredService<IIncidentService>(), sp.GetRequiredService<IStudentRecordsAccess>(),
            new AccountsMonitor(new() { RequireAuthentication = signInOn }), new SuperUser(superAdmin));

        Assert.Equal(0, (await Service(signInOn: false, superAdmin: false).HeaderAsync(student))!.IncidentCount);   // sign-in off: open to everyone
        Assert.Equal(0, (await Service(signInOn: true, superAdmin: true).HeaderAsync(student))!.IncidentCount);     // the Super Admin
        var staff = (await Service(signInOn: true, superAdmin: false).HeaderAsync(student))!;                      // a staff account: not shown
        Assert.Null(staff.IncidentCount);
        Assert.False(staff.CanSeeIncidents);
    }

    private sealed class AccountsMonitor(SchoolManagement.Web.Services.Accounts.AccountOptions value)
        : Microsoft.Extensions.Options.IOptionsMonitor<SchoolManagement.Web.Services.Accounts.AccountOptions>
    {
        public SchoolManagement.Web.Services.Accounts.AccountOptions CurrentValue => value;
        public SchoolManagement.Web.Services.Accounts.AccountOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<SchoolManagement.Web.Services.Accounts.AccountOptions, string?> listener) => null;
    }

    private sealed class SuperUser(bool superAdmin) : ICurrentUser
    {
        public string? Name => "Test runner";
        public int? StaffId => null;
        public bool IsVerified => false;
        public bool IsSuperAdmin => superAdmin;
    }

    [Theory]
    [InlineData("G5A", "Grade 5", "A", "Elementary · Upper Elementary")]
    [InlineData("KG1B", "KG1", "B", "KG Stages · KG1")]
    [InlineData("G10A", "Grade 10", "A", "High School")]
    [InlineData("PreK", "Pre-K", null, "KG Stages · Pre-K")]
    [InlineData("Lab", null, null, null)]
    public void Grade_section_and_stage_are_read_from_the_class_name(string className, string? grade, string? section, string? stage)
    {
        Assert.Equal(grade, StudentProfileRules.Grade(className));
        Assert.Equal(section, StudentProfileRules.Section(className));
        Assert.Equal(stage, StudentProfileRules.Stage(className));
    }

    [Fact]
    public async Task Add_and_edit_forms_save_the_details_and_edit_keeps_unchanged_values()
    {
        var classId = await fx.NewClassAsync();
        var client = fx.Factory.CreateClient();
        var form = await client.GetStringAsync("/students/create");
        foreach (var field in new[] { "name=\"BirthDate\"", "name=\"AdmissionApplicationDate\"", "name=\"DismissalMethod\"", "name=\"ParentContactNumber\"" })
            Assert.Contains(field, form);
        var name = "Student " + DbFixture.Unique();
        var post = await client.PostAsync("/students/create", new FormUrlEncodedContent([
            new("__RequestVerificationToken", Token.Match(form).Groups[1].Value), new("FullName", name), new("SchoolClassId", classId.ToString(CultureInfo.InvariantCulture)),
            new("BirthDate", "2017-04-20"), new("AdmissionApplicationDate", "2022-01-10"), new("DismissalMethod", "Bus"), new("ParentContactNumber", "+20 100 555 0101"),
        ]));
        Assert.True(post.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect, post.StatusCode.ToString());
        await using var db = fx.NewContext();
        var s = await db.Students.AsNoTracking().SingleAsync(x => x.FullName == name);
        Assert.Equal((new DateOnly(2017, 4, 20), new DateOnly(2022, 1, 10), DismissalMethod.Bus, "+20 100 555 0101"),
            (s.BirthDate!.Value, s.AdmissionApplicationDate!.Value, s.DismissalMethod!.Value, s.ParentContactNumber!));

        // The edit form is filled with every stored value.
        var edit = await client.GetStringAsync($"/students/edit/{s.Id}");
        Assert.Contains("value=\"2017-04-20\"", edit);
        Assert.Contains("value=\"2022-01-10\"", edit);
        Assert.Matches("<option value=\"Bus\" selected=\"selected\">", edit);
        Assert.Contains("value=\"&#x2B;20 100 555 0101\"", edit);

        // Posting the form back with only the dismissal method changed keeps the rest.
        var changed = await client.PostAsync($"/students/edit/{s.Id}", new FormUrlEncodedContent([
            new("__RequestVerificationToken", Token.Match(edit).Groups[1].Value), new("Id", s.Id.ToString(CultureInfo.InvariantCulture)), new("FullName", name),
            new("SchoolClassId", classId.ToString(CultureInfo.InvariantCulture)), new("BirthDate", "2017-04-20"), new("AdmissionApplicationDate", "2022-01-10"),
            new("DismissalMethod", "Car"), new("ParentContactNumber", "+20 100 555 0101"),
        ]));
        Assert.True(changed.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect, changed.StatusCode.ToString());
        var after = await db.Students.AsNoTracking().SingleAsync(x => x.Id == s.Id);
        Assert.Equal((s.BirthDate, s.AdmissionApplicationDate, DismissalMethod.Car, s.ParentContactNumber, s.SchoolClassId),
            (after.BirthDate, after.AdmissionApplicationDate, after.DismissalMethod!.Value, after.ParentContactNumber, after.SchoolClassId));

        // An invalid value is refused with the field's message, and nothing is saved.
        var bad = await client.PostAsync($"/students/edit/{s.Id}", new FormUrlEncodedContent([
            new("__RequestVerificationToken", Token.Match(edit).Groups[1].Value), new("Id", s.Id.ToString(CultureInfo.InvariantCulture)), new("FullName", name),
            new("SchoolClassId", classId.ToString(CultureInfo.InvariantCulture)), new("BirthDate", SchoolWeek.Iso(SchoolWeek.Today.AddDays(3))), new("ParentContactNumber", "abc"),
        ]));
        var badHtml = WebUtility.HtmlDecode(await bad.Content.ReadAsStringAsync());
        Assert.Contains("Enter a birth date between", badHtml);
        Assert.Equal(after.BirthDate, (await db.Students.AsNoTracking().SingleAsync(x => x.Id == s.Id)).BirthDate);
    }

    [Fact]
    public async Task Editing_students_follows_the_configured_access()
    {
        var classId = await fx.NewClassAsync();
        var (student, _) = await fx.NewStudentAsync(classId);
        var (allowed, _) = await fx.NewTeacherAsync("Registrar");
        var (other, _) = await fx.NewTeacherAsync("Teacher");

        // Not configured: the existing rule — anyone using the application may edit.
        Assert.Equal(HttpStatusCode.OK, (await fx.ClientAs(fx.Factory, other, follow: false).GetAsync($"/students/edit/{student}")).StatusCode);

        // Configured: only the listed staff (and the Super Admin) may add, edit, transfer or delete; everyone may still view.
        await using var restricted = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StudentRecords:AuthorizedStaffIds:0"] = allowed.ToString(CultureInfo.InvariantCulture),
        })));
        var denied = fx.ClientAs(restricted, other, follow: false);
        foreach (var url in new[] { $"/students/edit/{student}", "/students/create", $"/students/transfer/{student}", $"/classes/{classId}/students/create" })
            Assert.Equal(HttpStatusCode.Forbidden, (await denied.GetAsync(url)).StatusCode);
        var token = Token.Match(await restricted.CreateClient().GetStringAsync($"/students/edit/{student}")).Groups[1].Value;
        var post = await denied.PostAsync($"/students/edit/{student}", new FormUrlEncodedContent([new("__RequestVerificationToken", token), new("FullName", "Hacked"),
            new("SchoolClassId", classId.ToString(CultureInfo.InvariantCulture)), new("DismissalMethod", "Bus")]));
        Assert.True(post.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest, post.StatusCode.ToString());
        await using (var db = fx.NewContext())
            Assert.Null((await db.Students.AsNoTracking().SingleAsync(s => s.Id == student)).DismissalMethod);
        var profile = await denied.GetAsync($"/students/profile/{student}");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.DoesNotContain($"/students/edit/{student}", await profile.Content.ReadAsStringAsync());
        Assert.DoesNotContain("/students/create", await denied.GetStringAsync($"/students?classId={classId}"));

        Assert.Equal(HttpStatusCode.OK, (await fx.ClientAs(restricted, allowed, follow: false).GetAsync($"/students/edit/{student}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await restricted.CreateClient().GetAsync($"/students/edit/{student}")).StatusCode); // Super Admin
    }
}
