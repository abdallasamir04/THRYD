using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.StaffRecords;
using Xunit;

namespace SchoolManagement.Tests;

/// <summary>
/// The unified staff profile (/staff/{id}/… and /management/members/{id}/…), its restricted HR records (date of birth,
/// qualifications, HR notes, change history, source values) and the staff workbook import.
/// </summary>
[Collection("db")]
public class StaffProfileRecordsTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
    private static readonly string[] Tabs = ["", "/personal", "/employment", "/qualifications", "/organization", "/documents", "/tasks", "/duties", "/notes", "/source"];
    private static readonly string[] NavTabs = ["/personal", "/employment", "/qualifications", "/organization", "/documents", "/tasks", "/duties", "/notes"];

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string formUrl, string action, params (string Key, string Value)[] fields)
    {
        var token = Token.Match(await client.GetStringAsync(formUrl)).Groups[1].Value;
        return await client.PostAsync(action, new FormUrlEncodedContent([new("__RequestVerificationToken", token), .. fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))]));
    }

    private static string Phone() => "010" + Random.Shared.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);

    // ================================================================== reading rules

    [Theory]
    [InlineData("25/12/1988", null, 1988, 12, 25, false)]   // text is day first; day > 12: certain
    [InlineData("5/3/1990", null, 1990, 3, 5, false)]       // typed text is dd/MM/yyyy: 5 March 1990
    [InlineData("7/7/1990", null, 1990, 7, 7, false)]       // equal: the same date either way
    [InlineData(null, "1999-03-23", 1999, 3, 23, false)]    // an Excel date with day > 12
    [InlineData(null, "1990-01-09", 1990, 1, 9, true)]      // an Excel date that could be swapped
    public void Dates_are_read_without_guessing(string? text, string? excel, int y, int m, int d, bool ambiguous)
    {
        DateTime? date = excel is null ? null : DateTime.ParseExact(excel, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var (read, isAmbiguous, _) = StaffSourceImporter.ReadDate(date, text);
        Assert.Equal(new DateOnly(y, m, d), read);
        Assert.Equal(ambiguous, isAmbiguous);
    }

    [Theory]
    [InlineData("1012345678", "01012345678")]       // Excel dropped the leading 0
    [InlineData("201228133625", "01228133625")]     // +20 country code
    [InlineData("010 1234-5678", "01012345678")]
    [InlineData("010091170531", "010091170531")]    // 12 digits not starting with 20: kept as written
    public void Phones_are_compared_by_their_digits(string value, string key) => Assert.Equal(key, StaffSourceImporter.PhoneKey(value));

    [Fact]
    public void Both_readings_of_an_ambiguous_date_are_offered()
    {
        Assert.Equal([new DateOnly(1990, 1, 9), new DateOnly(1990, 9, 1)], StaffRecordsService.DateReadings("Excel date 1990-01-09"));
        Assert.Equal([new DateOnly(1988, 12, 25)], StaffRecordsService.DateReadings("25/12/1988"));
    }

    // ================================================================== pages and access

    [Fact]
    public async Task Every_tab_opens_for_teachers_and_management_members()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        int manager;
        await using (var db = fx.NewContext())
            manager = (await DbFixture.Management(db).CreateAsync(new ManagementMemberInput { FullName = "Profile Manager " + DbFixture.Unique() })).EntityId!.Value;

        var client = fx.Factory.CreateClient();
        foreach (var tab in Tabs)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/staff/{teacher}{tab}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/staff/{manager}{tab}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/management/members/{manager}{tab}")).StatusCode);
        }
        var overview = WebUtility.HtmlDecode(await client.GetStringAsync($"/staff/{teacher}"));
        Assert.Contains("Personal &amp; Contact", await client.GetStringAsync($"/staff/{teacher}"));
        // Nine tabs, no Source Information tab: source values stay on their own (Super Admin) page and the review page.
        var navStart = overview.IndexOf("class=\"stp-tabs\"", StringComparison.Ordinal);
        var nav = overview[navStart..overview.IndexOf("</nav>", navStart, StringComparison.Ordinal)];
        Assert.Contains("--stp-tab-count:9", nav);
        foreach (var tab in NavTabs) Assert.Contains($"href=\"/staff/{teacher}{tab}\"", nav);
        Assert.DoesNotContain("/source", nav);
        Assert.DoesNotContain("Source Information", nav);
        Assert.Contains("No contract dates recorded", overview);           // status from recorded data only
        Assert.Contains("Not recorded", overview);                         // missing data said, not invented
        Assert.Contains("Staff workbook review", await client.GetStringAsync("/staff/source-review"));

        // A teacher's profile is not served under the Management Team address.
        var noRedirect = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var wrong = await noRedirect.GetAsync($"/management/members/{teacher}/tasks");
        Assert.Equal(HttpStatusCode.Redirect, wrong.StatusCode);
        Assert.Equal($"/staff/{teacher}/tasks", wrong.Headers.Location!.OriginalString);
        // Older task links on the member address open the Tasks tab with the same filter.
        var old = await noRedirect.GetAsync($"/management/members/{manager}?status=overdue");
        Assert.Equal($"/management/members/{manager}/tasks?status=overdue", old.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Organizational_structure_staff_see_no_restricted_hr_data()
    {
        var (viewer, _) = await fx.NewTeacherAsync("Org Viewer");
        var (teacher, _) = await fx.NewTeacherAsync();
        int manager;
        await using (var db = fx.NewContext())
        {
            manager = (await DbFixture.Management(db).CreateAsync(new ManagementMemberInput { FullName = "Restricted Manager " + DbFixture.Unique() })).EntityId!.Value;
            var m = await db.StaffMembers.SingleAsync(s => s.Id == manager);
            m.DateOfBirth = new DateOnly(1980, 11, 23);
            db.StaffNotes.Add(new StaffNote { StaffMemberId = manager, Text = "Confidential note " + DbFixture.Unique(), CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        var factory = fx.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OrgStructure:AuthorizedStaffIds:0"] = viewer.ToString(CultureInfo.InvariantCulture),
        })));
        var client = fx.ClientAs(factory, viewer, follow: false);

        var overview = await client.GetAsync($"/management/members/{manager}");
        Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
        var html = await overview.Content.ReadAsStringAsync();
        Assert.DoesNotContain("23 Nov 1980", html);
        Assert.DoesNotContain("/personal\"", html);                        // restricted tabs are not offered
        Assert.DoesNotContain("/notes\"", html);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/management/members/{manager}/organization")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/management/members/{manager}/tasks")).StatusCode);
        foreach (var tab in new[] { "/personal", "/employment", "/qualifications", "/documents", "/duties", "/notes", "/source", "/personal/edit" })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/management/members/{manager}{tab}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/staff/{manager}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/staff/{teacher}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/management/members/{teacher}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/staff/source-review")).StatusCode);

        // (Without the grant, the sign-in access filter refuses the Management Team pages; that filter only runs with sign-in on.)
    }

    // ================================================================== second phone number

    [Fact]
    public async Task The_second_phone_is_added_edited_and_cleared_from_edit_profile_without_touching_the_first()
    {
        var (teacher, name) = await fx.NewTeacherAsync();
        int manager;
        await using (var db = fx.NewContext())
            manager = (await DbFixture.Management(db).CreateAsync(new ManagementMemberInput { FullName = "Second Phone Manager " + DbFixture.Unique() })).EntityId!.Value;
        var first = Phone();
        var client = fx.Factory.CreateClient();

        async Task<(string? First, string? Second)> Phones(int id)
        {
            await using var db = fx.NewContext();
            var s = await db.StaffMembers.AsNoTracking().SingleAsync(x => x.Id == id);
            return (s.ContactNumber, s.SecondaryContactNumber);
        }
        Task<HttpResponseMessage> EditTeacher(string? second) => PostAsync(client, $"/teachers/edit/{teacher}", $"/teachers/edit/{teacher}",
            ("Id", teacher.ToString(CultureInfo.InvariantCulture)), ("FullName", name), ("JobTitle", "Test Teacher"), ("ContactNumber", first), ("SecondaryContactNumber", second ?? ""));

        Assert.Contains("Second phone number", await client.GetStringAsync($"/teachers/edit/{teacher}"));   // the Super Admin sees the field

        // Add: kept as written (leading zero, +20), the primary phone untouched.
        await EditTeacher("+20 100 123 4567");
        Assert.Equal((first, "+20 100 123 4567"), await Phones(teacher));
        Assert.Contains("+20 100 123 4567", WebUtility.HtmlDecode(await client.GetStringAsync($"/staff/{teacher}/personal")));
        Assert.Contains("Second phone", await client.GetStringAsync($"/staff/{teacher}"));
        // Edit.
        await EditTeacher("01112223334");
        Assert.Equal((first, "01112223334"), await Phones(teacher));
        // Invalid, or the same number as the first phone: refused, nothing saved.
        await EditTeacher("call me");
        await EditTeacher(first);
        await EditTeacher("+2" + first);
        Assert.Equal((first, "01112223334"), await Phones(teacher));
        // Clear.
        await EditTeacher(null);
        Assert.Equal((first, null), await Phones(teacher));

        await using (var db = fx.NewContext())
        {
            var log = await db.StaffChangeLogs.Where(l => l.StaffMemberId == teacher && l.Field == nameof(StaffMember.SecondaryContactNumber))
                .OrderBy(l => l.Id).Select(l => new { l.OldValue, l.NewValue }).ToListAsync();
            Assert.Equal([(null, "+20 100 123 4567"), ("+20 100 123 4567", "01112223334"), ("01112223334", null)],
                log.Select(l => (l.OldValue, l.NewValue)).ToList());
        }

        // The Management Team form offers the same field.
        var form = await client.GetStringAsync($"/management/members/{manager}/edit");
        Assert.Contains("SecondaryContactNumber", form);
        var managerName = (await fx.NewContext().StaffMembers.AsNoTracking().SingleAsync(s => s.Id == manager)).FullName;
        var position = Regex.Match(form, "<option value=\"([^\"]*)\"[^>]*selected").Groups[1].Value;
        await PostAsync(client, $"/management/members/{manager}/edit", $"/management/members/{manager}/edit",
            ("Id", manager.ToString(CultureInfo.InvariantCulture)), ("FullName", managerName), ("PositionChoice", position), ("ContactNumber", first), ("SecondaryContactNumber", "0100 999 8877"));
        Assert.Equal((first, "0100 999 8877"), await Phones(manager));
    }

    [Fact]
    public void A_second_phone_is_checked_like_the_first()
    {
        Assert.Null(StaffRecordsService.CheckSecondaryPhone("  ", "01012345678", out var empty));
        Assert.Equal("", empty);
        Assert.Null(StaffRecordsService.CheckSecondaryPhone("+20 111 222 3333", "01012345678", out var kept));
        Assert.Equal("+20 111 222 3333", kept);
        Assert.NotNull(StaffRecordsService.CheckSecondaryPhone("abc", "01012345678", out _));
        Assert.NotNull(StaffRecordsService.CheckSecondaryPhone("201012345678", "01012345678", out _));   // the first phone with +20
    }

    // ================================================================== qualification readings and correction

    [Theory]
    [InlineData("ليسانس حقوق", "Bachelor of Laws (LL.B.)", null, null)]
    [InlineData("بكالوريوس  علوم علم حيوان جيد جدا جامعة الازهر", "Bachelor of Science", "Zoology", "Al-Azhar University")]
    [InlineData("دبلوم تجارة", "Secondary Technical Diploma in Commerce", null, null)]   // a 3-year secondary technical diploma (Nuffic), not a degree
    [InlineData("Bachelor of Commers", "Bachelor of Commerce", null, null)]
    [InlineData("تمريض", "Nursing", null, null)]                       // no level written: none added
    public void Qualifications_are_read_into_english_without_inventing(string text, string title, string? spec, string? university)
    {
        var r = QualificationReadings.Read(text)!;
        Assert.Equal((title, spec, university), (r.Title, r.Specialization, r.Institution));
    }

    [Theory]
    [InlineData("بكالوريوس نظم")]
    [InlineData("معهد تجارى")]
    [InlineData("ليسانس اداب دبلوم تربوي")]
    [InlineData("Something never checked")]
    public void Unclear_qualifications_are_not_translated(string text)
    {
        Assert.Null(QualificationReadings.Read(text));
        Assert.NotNull(QualificationReadings.Doubt(text));
    }

    [Fact]
    public async Task The_qualification_correction_recovers_translates_and_flags_without_duplicates()
    {
        var (recover, _) = await fx.NewTeacherAsync();     // column D only: recovered
        var (reword, _) = await fx.NewTeacherAsync();      // Arabic record: English title, Arabic kept
        var (differ, _) = await fx.NewTeacherAsync();      // column D differs from the record: flagged
        var (unclear, _) = await fx.NewTeacherAsync();     // unclear column D: flagged, kept as written
        var row = Random.Shared.Next(100_000, 900_000);
        StaffSourceValue D(int id, string value, int r) => new()
        {
            StaffMemberId = id, Workbook = StaffSourceImporter.StaffListFile, Worksheet = "Sheet1", RowNumber = r, Column = "D", Value = value,
            SourceName = "Test", Field = StaffSourceField.Unlabelled, Status = StaffSourceStatus.Informational, ImportBatch = "test", ImportedAt = DateTime.UtcNow,
        };
        await using (var db = fx.NewContext())
        {
            db.StaffSourceValues.AddRange(D(recover, "ليسانس حقوق - جامعة عين شمس مقبول", row), D(differ, "دبلوم تجارة", row + 1), D(unclear, "معهد تجارى", row + 2));
            db.StaffQualifications.Add(new StaffQualification { StaffMemberId = reword, Title = "بكالوريوس تربية", OriginalText = "بكالوريوس تربية", Source = "test", SortOrder = 1, CreatedBy = "Excel import" });
            db.StaffQualifications.Add(new StaffQualification { StaffMemberId = differ, Title = "High School", OriginalText = "High School", Source = "test", SortOrder = 1, CreatedBy = "Excel import" });
            await db.SaveChangesAsync();
        }
        var preview = Path.Combine(Path.GetTempPath(), $"thryd-qual-{DbFixture.Unique()}.xlsx");
        try
        {
            await using (var db = fx.NewContext())
                await new StaffQualificationCorrector(db).RunAsync(preview, apply: false);
            await using (var db = fx.NewContext())
                Assert.False(await db.StaffQualifications.AnyAsync(q => q.StaffMemberId == recover));   // preview writes nothing
            Assert.True(File.Exists(preview));

            for (var run = 0; run < 2; run++)
                await using (var db = fx.NewContext())
                    await new StaffQualificationCorrector(db).RunAsync(preview, apply: true);

            int rewordQualification;
            await using (var db = fx.NewContext())
            {
                var q = await db.StaffQualifications.SingleAsync(x => x.StaffMemberId == recover);       // one record, not two
                Assert.Equal(("Bachelor of Laws (LL.B.)", "Ain Shams University", "Pass", "ليسانس حقوق - جامعة عين شمس مقبول"), (q.Title, q.Institution!, q.Grade!, q.OriginalText!));
                Assert.Contains("row " + row, q.Source);
                var e = await db.StaffQualifications.SingleAsync(x => x.StaffMemberId == reword);
                Assert.Equal(("Bachelor of Education", "بكالوريوس تربية"), (e.Title, e.OriginalText!));
                rewordQualification = e.Id;
                Assert.Equal("Secondary school certificate", (await db.StaffQualifications.SingleAsync(x => x.StaffMemberId == differ)).Title);   // wording standardized; the differing column D is not adopted
                Assert.False(await db.StaffQualifications.AnyAsync(x => x.StaffMemberId == unclear));
                var values = await db.StaffSourceValues.Where(v => v.RowNumber >= row && v.RowNumber <= row + 2 && v.Column == "D" && v.Workbook == StaffSourceImporter.StaffListFile).ToDictionaryAsync(v => v.StaffMemberId!.Value);
                Assert.Equal(StaffSourceStatus.Imported, values[recover].Status);
                Assert.Equal(StaffSourceStatus.NeedsVerification, values[differ].Status);
                Assert.Equal((StaffSourceStatus.NeedsVerification, "معهد تجارى"), (values[unclear].Status, values[unclear].Value));   // the value itself is never changed
                Assert.Contains(await db.StaffChangeLogs.Where(l => l.StaffMemberId == recover).ToListAsync(), l => l.ChangedBy == StaffQualificationCorrector.By);
            }
            var client = fx.Factory.CreateClient();
            var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/staff/{reword}/qualifications"));
            Assert.Contains("Bachelor of Education", page);
            // The list shows the English title; the original wording stays visible in the qualification's own dialog (the title
            // links to it: "Show the original wording").
            Assert.Contains($"/staff/{reword}/qualifications/{rewordQualification}/edit", page);
            var dialog = WebUtility.HtmlDecode(await client.GetStringAsync($"/staff/{reword}/qualifications/{rewordQualification}/edit"));
            Assert.Contains("Original wording", dialog);
            Assert.Contains("بكالوريوس تربية", dialog);
            Assert.Contains("awaits review", WebUtility.HtmlDecode(await client.GetStringAsync($"/staff/{unclear}/qualifications")));
        }
        finally
        {
            File.Delete(preview);
        }
    }

    // ================================================================== edits and history

    [Fact]
    public async Task Personal_details_qualifications_and_notes_are_saved_with_their_history()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        var url = $"/staff/{teacher}";

        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/personal/edit", $"{url}/personal/edit",
            ("DateOfBirth", "1985-04-20"), ("SecondaryPhone", "010 5555 1234"))).StatusCode);
        Assert.Contains("20 Apr 1985", await client.GetStringAsync($"{url}/personal"));

        // Several qualifications, one in Arabic exactly as written.
        const string arabic = "بكالوريوس تجارة";
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/qualifications/add", $"{url}/qualifications/save",
            ("Input.Title", "Bachelor of Education"), ("Input.Institution", "Ain Shams University"), ("Input.GraduationYear", "2008"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/qualifications/add", $"{url}/qualifications/save",
            ("Input.Title", arabic), ("Input.GraduationYear", "2012"))).StatusCode);
        // A year outside the allowed range is refused (the form comes back with the message; nothing is saved).
        Assert.Contains("Enter a year between 1940", await (await PostAsync(client, $"{url}/qualifications/add", $"{url}/qualifications/save",
            ("Input.Title", "Diploma"), ("Input.GraduationYear", "1800"))).Content.ReadAsStringAsync());
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"{url}/qualifications"));
        Assert.Contains("Bachelor of Education", page);
        Assert.Contains(arabic, page);

        int removeId;
        await using (var db = fx.NewContext())
        {
            var quals = await db.StaffQualifications.Where(q => q.StaffMemberId == teacher).ToListAsync();
            Assert.Equal(2, quals.Count);
            removeId = quals.Single(q => q.Title == "Bachelor of Education").Id;
        }
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/qualifications", $"{url}/qualifications/{removeId}/delete")).StatusCode);

        // Notes: added, then removed — kept as removed.
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/notes", $"{url}/notes/add", ("category", "HiringPaperwork"), ("text", "Birth certificate still missing"))).StatusCode);

        await using (var db = fx.NewContext())
        {
            var s = await db.StaffMembers.SingleAsync(x => x.Id == teacher);
            Assert.Equal(new DateOnly(1985, 4, 20), s.DateOfBirth);
            Assert.Equal("010 5555 1234", s.SecondaryContactNumber);
            var log = await db.StaffChangeLogs.Where(c => c.StaffMemberId == teacher).ToListAsync();
            Assert.Contains(log, c => c.Field == nameof(StaffMember.DateOfBirth) && c.OldValue == null && c.NewValue == "1985-04-20" && c.ChangedBy != null);
            Assert.Contains(log, c => c.Field == nameof(StaffMember.SecondaryContactNumber) && c.NewValue == "010 5555 1234");
            Assert.Contains(log, c => c.Field == "Qualification" && c.OldValue == null && c.NewValue!.Contains(arabic));
            Assert.Contains(log, c => c.Field == "Qualification" && c.OldValue != null && c.OldValue.StartsWith("Bachelor of Education") && c.NewValue == null);
            var note = await db.StaffNotes.SingleAsync(n => n.StaffMemberId == teacher);
            Assert.Equal(StaffNoteCategory.HiringPaperwork, note.Category);
            Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/notes", $"{url}/notes/{note.Id}/remove")).StatusCode);
        }
        await using (var db = fx.NewContext())
            Assert.NotNull((await db.StaffNotes.SingleAsync(n => n.StaffMemberId == teacher)).RemovedAt);   // kept, marked removed
        var history = WebUtility.HtmlDecode(await client.GetStringAsync($"{url}/notes"));
        Assert.Contains("Date of birth", history);
        Assert.Contains("1 removed note", history);
    }

    [Fact]
    public async Task Source_values_wait_for_a_decision_and_are_applied_only_when_decided()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var phone = Phone();
        var other = Phone();
        int conflictId, dateId, otherDateId;
        await using (var db = fx.NewContext())
        {
            var s = await db.StaffMembers.SingleAsync(x => x.Id == teacher);
            s.ContactNumber = phone;
            var book = "Test workbook " + DbFixture.Unique() + ".xlsx";
            StaffSourceValue V(int row, string column, StaffSourceField field, StaffSourceStatus status, string value) => new()
            {
                StaffMemberId = teacher, Workbook = book, Worksheet = "Sheet1", RowNumber = row, Column = column, Value = value, SourceName = s.FullName,
                Field = field, Status = status, ImportBatch = "test", ImportedAt = DateTime.UtcNow, Header = column == "E" ? null : "Birth Day",
            };
            var conflict = V(5, "E", StaffSourceField.Phone, StaffSourceStatus.Conflict, other[1..]);
            var date = V(5, "D", StaffSourceField.DateOfBirth, StaffSourceStatus.NeedsVerification, "Excel date 1990-03-05");
            var date2 = V(6, "D", StaffSourceField.DateOfBirth, StaffSourceStatus.NeedsVerification, "Excel date 1990-05-03");
            db.StaffSourceValues.AddRange(conflict, date, date2);
            await db.SaveChangesAsync();
            (conflictId, dateId, otherDateId) = (conflict.Id, date.Id, date2.Id);
        }
        var client = fx.Factory.CreateClient();
        var url = $"/staff/{teacher}";
        var source = WebUtility.HtmlDecode(await client.GetStringAsync($"{url}/source"));
        Assert.Contains("Column E (no header)", source);                  // an unlabelled column is shown by position only
        Assert.Contains("Could be 5 March 1990 or 3 May 1990", source);
        Assert.Contains("Excel date 1990-03-05", WebUtility.HtmlDecode(await client.GetStringAsync("/staff/source-review")));

        // Keep THRYD: the source value is marked reviewed; nothing in THRYD changes.
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/source/{conflictId}/resolve", $"{url}/source/{conflictId}/resolve", ("choice", "keep"))).StatusCode);
        // Choosing one reading of an ambiguous date applies it, and decides the person's other open date values too.
        var form = WebUtility.HtmlDecode(await client.GetStringAsync($"{url}/source/{dateId}/resolve"));
        Assert.Contains("Date of birth is 5 March 1990", form);
        Assert.Contains("Date of birth is 3 May 1990", form);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, $"{url}/source/{dateId}/resolve", $"{url}/source/{dateId}/resolve",
            ("choice", "date:1990-05-03"), ("note", "Confirmed with HR"))).StatusCode);
        // A choice that was not offered is refused.
        Assert.Contains("Choose what to do with this value.", await (await PostAsync(client, $"{url}/source/{conflictId}/resolve", $"{url}/source/{conflictId}/resolve",
            ("choice", "date:2001-01-01"))).Content.ReadAsStringAsync());

        await using (var db = fx.NewContext())
        {
            var s = await db.StaffMembers.SingleAsync(x => x.Id == teacher);
            Assert.Equal(phone, s.ContactNumber);
            Assert.Equal(new DateOnly(1990, 5, 3), s.DateOfBirth);
            var values = await db.StaffSourceValues.Where(v => v.StaffMemberId == teacher).ToDictionaryAsync(v => v.Id);
            Assert.NotNull(values[conflictId].ReviewedAt);
            Assert.Contains("Confirmed with HR", values[dateId].Resolution);
            Assert.NotNull(values[otherDateId].ReviewedAt);
            Assert.All(values.Values, v => Assert.False(v.IsOpen));
            Assert.Contains(await db.StaffChangeLogs.Where(c => c.StaffMemberId == teacher).ToListAsync(),
                c => c.Field == nameof(StaffMember.DateOfBirth) && c.NewValue == "1990-05-03" && c.Source!.Contains("Source review"));
        }
    }

    // ================================================================== the workbook import

    [Fact]
    public async Task The_workbook_import_previews_first_and_applies_only_safe_values()
    {
        var (a, aName) = await fx.NewTeacherAsync();      // no phone: gets the agreed phone; ambiguous birth date kept
        var (b, bName) = await fx.NewTeacherAsync();      // has a phone: the different source phone is a conflict
        var (c, cName) = await fx.NewTeacherAsync();      // certain birth date: imported
        var bPhone = Phone();
        var aPhone = Phone();
        await using (var db = fx.NewContext())
        {
            await db.StaffMembers.Where(s => s.Id == a).ExecuteUpdateAsync(s => s.SetProperty(x => x.ContactNumber, (string?)null).SetProperty(x => x.NormalizedContact, ""));
            await db.StaffMembers.Where(s => s.Id == b).ExecuteUpdateAsync(s => s.SetProperty(x => x.ContactNumber, bPhone).SetProperty(x => x.NormalizedContact, bPhone));
            await db.StaffMembers.Where(s => s.Id == c).ExecuteUpdateAsync(s => s.SetProperty(x => x.DateOfBirth, (DateOnly?)null));
            // The workbook cells are unique per workbook / sheet / row / column: start from a clean slate in the test database.
            await db.StaffSourceValues.Where(v => v.Workbook == StaffSourceImporter.StaffListFile || v.Workbook == StaffSourceImporter.HiringReportFile
                || v.Workbook == StaffSourceImporter.OlderReportFile).ExecuteDeleteAsync();
        }
        const string arabicQualification = "بكالوريوس تجارة";
        const string arabicNote = "ناقص شهادة الميلاد";
        var stranger = "Not On Staff " + DbFixture.Unique();
        var folder = Directory.CreateTempSubdirectory("thryd-staff-import-").FullName;
        var preview = Path.Combine(folder, "preview.xlsx");
        try
        {
            using (var wb = new XLWorkbook())
            {
                var s1 = wb.AddWorksheet("Sheet1");
                s1.Cell(10, 1).Value = "M"; s1.Cell(10, 2).Value = "Employee Name"; s1.Cell(10, 3).Value = "Position";
                s1.Cell(11, 2).Value = aName; s1.Cell(11, 3).Value = "Test Teacher"; s1.Cell(11, 4).Value = "دبلوم"; s1.Cell(11, 5).Value = double.Parse(aPhone[1..], CultureInfo.InvariantCulture); s1.Cell(11, 6).Value = "5|3|2026";
                s1.Cell(12, 2).Value = bName; s1.Cell(12, 5).Value = double.Parse(Phone()[1..], CultureInfo.InvariantCulture);
                s1.Cell(13, 2).Value = stranger; s1.Cell(13, 5).Value = double.Parse(Phone()[1..], CultureInfo.InvariantCulture);
                wb.AddWorksheet("Sheet2");
                var s3 = wb.AddWorksheet("Sheet3");
                s3.Cell(1, 1).Value = "M"; s3.Cell(1, 2).Value = "Employee Name"; s3.Cell(1, 3).Value = "Position";
                wb.SaveAs(Path.Combine(folder, StaffSourceImporter.StaffListFile));
            }
            void Report(string file, bool older)
            {
                using var wb = new XLWorkbook();
                var ws = wb.AddWorksheet("Sheet1");
                string[] headers = ["M", "Employee Name", "Jop", "Birth Day", "Start Day", "Educational qualification", "Year of Graduation", "Phone  number"];
                for (var i = 0; i < headers.Length; i++) ws.Cell(10, i + 1).Value = headers[i];
                ws.Cell(older ? 10 : 11, 9).Value = "Contract"; ws.Cell(10, 10).Value = "Notes";
                if (!older)
                {
                    ws.Cell(12, 2).Value = aName; ws.Cell(12, 4).Value = new DateTime(1990, 3, 5); ws.Cell(12, 5).Value = "1/9/2026";
                    ws.Cell(12, 6).Value = arabicQualification; ws.Cell(12, 7).Value = 2012; ws.Cell(12, 8).Value = aPhone; ws.Cell(12, 9).Value = "Done"; ws.Cell(12, 10).Value = arabicNote;
                }
                ws.Cell(13, 2).Value = cName; ws.Cell(13, 4).Value = "25/12/1988";
                wb.SaveAs(Path.Combine(folder, file));
            }
            Report(StaffSourceImporter.HiringReportFile, older: false);
            Report(StaffSourceImporter.OlderReportFile, older: true);
            var originals = Directory.GetFiles(folder, "*.xlsx").ToDictionary(f => f, File.ReadAllBytes);

            // 1. Preview: a report, nothing written.
            await using (var db = fx.NewContext())
            {
                var report = await new StaffSourceImporter(db).RunAsync(folder, preview, apply: false);
                Assert.Empty(report.Errors);
                Assert.True(File.Exists(preview));
            }
            await using (var db = fx.NewContext())
            {
                Assert.False(await db.StaffSourceValues.AnyAsync(v => v.StaffMemberId == a || v.StaffMemberId == b || v.StaffMemberId == c));
                Assert.Null((await db.StaffMembers.SingleAsync(s => s.Id == a)).ContactNumber);
            }
            using (var p = new XLWorkbook(preview))
            {
                var rows = p.Worksheet("Preview").RowsUsed().Skip(1).Select(r => (Employee: r.Cell(1).GetString(), Field: r.Cell(3).GetString(), Decision: r.Cell(12).GetString())).ToList();
                Assert.Contains(rows, r => r.Employee == aName && r.Field == "(no header)" && r.Decision == "Imported");   // column E: the phone
                Assert.Contains(rows, r => r.Employee == aName && r.Field == "Birth Day" && r.Decision == "Needs verification");
                Assert.Contains(rows, r => r.Employee == stranger && r.Decision.StartsWith("Unmatched"));
            }

            // 2. Apply (twice: nothing is duplicated).
            for (var run = 0; run < 2; run++)
                await using (var db = fx.NewContext())
                    Assert.Empty((await new StaffSourceImporter(db).RunAsync(folder, preview, apply: true)).Errors);

            await using (var db = fx.NewContext())
            {
                var staff = await db.StaffMembers.Where(s => s.Id == a || s.Id == b || s.Id == c).ToDictionaryAsync(s => s.Id);
                Assert.Equal(aPhone, staff[a].ContactNumber);                        // empty + every source agrees
                Assert.Null(staff[a].DateOfBirth);                                     // 5 March or 3 May: not guessed
                Assert.Null(staff[a].ContractStartDate);                               // a start day is never applied
                Assert.Equal(bPhone, staff[b].ContactNumber);                          // never overwritten
                Assert.Equal(new DateOnly(1988, 12, 25), staff[c].DateOfBirth);        // certain: imported

                var qual = await db.StaffQualifications.SingleAsync(q => q.StaffMemberId == a);
                Assert.Equal(("Bachelor of Commerce", arabicQualification, 2012), (qual.Title, qual.OriginalText!, qual.GraduationYear!.Value));   // English shown, Arabic kept
                Assert.Contains("row 12", qual.Source);
                var note = await db.StaffNotes.SingleAsync(n => n.StaffMemberId == a);
                Assert.Equal((arabicNote, StaffNoteCategory.HiringPaperwork), (note.Text, note.Category));

                var values = await db.StaffSourceValues.Where(v => v.StaffMemberId == a || v.StaffMemberId == b || v.StaffMemberId == c || v.SourceName == stranger).ToListAsync();
                Assert.Equal(values.Count, values.Select(v => (v.Workbook, v.Worksheet, v.RowNumber, v.Column)).Distinct().Count());
                Assert.Contains(values, v => v.StaffMemberId == b && v.Field == StaffSourceField.Phone && v.Status == StaffSourceStatus.Conflict);
                Assert.Contains(values, v => v.StaffMemberId == a && v.Column == "D" && v.Header == null && v.Value == "دبلوم" && v.Status == StaffSourceStatus.Informational);
                Assert.Contains(values, v => v.StaffMemberId == a && v.Column == "F" && v.Header == null && v.Value == "5|3|2026");
                Assert.Contains(values, v => v.StaffMemberId == a && v.Field == StaffSourceField.Contract && v.Value == "Done" && v.Status == StaffSourceStatus.Informational);
                Assert.Contains(values, v => v.StaffMemberId == c && v.Workbook == StaffSourceImporter.OlderReportFile && v.Status == StaffSourceStatus.Duplicate);
                Assert.Contains(values, v => v.StaffMemberId == null && v.SourceName == stranger && v.Status == StaffSourceStatus.Unmatched);
                Assert.False(await db.StaffMembers.AnyAsync(s => s.FullName == stranger));   // no record created for an unmatched row

                var log = await db.StaffChangeLogs.Where(l => l.StaffMemberId == a).ToListAsync();
                Assert.Contains(log, l => l.Field == nameof(StaffMember.ContactNumber) && l.ChangedBy == "Excel import" && l.Source!.Contains("row 11"));
            }
            // The source workbooks are only read.
            foreach (var (file, bytes) in originals) Assert.Equal(bytes, File.ReadAllBytes(file));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
