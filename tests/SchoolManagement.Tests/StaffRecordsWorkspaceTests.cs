using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.StaffRecords;
using Xunit;

namespace SchoolManagement.Tests;

/// <summary>
/// Staff → Staff Records (/staff/records, Super Admin only): the Current / New Employees sections, the review queue, the note
/// editor (versions, never overwritten), the qualification editor (field history, no duplicates, Verified needs evidence),
/// and the reading rules the reconciliation relies on.
/// </summary>
[Collection("db")]
public class StaffRecordsWorkspaceTests(DbFixture fx)
{
    private static readonly Regex Token = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string formUrl, string action, params (string Key, string Value)[] fields)
    {
        var token = Token.Match(await client.GetStringAsync(formUrl)).Groups[1].Value;
        var request = new HttpRequestMessage(HttpMethod.Post, action)
        {
            Content = new FormUrlEncodedContent([new("__RequestVerificationToken", token), .. fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))]),
        };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(request);
    }

    private static StaffSourceValue Cell(string workbook, string column, StaffSourceField field, string value) => new()
    {
        Workbook = workbook, Worksheet = "Sheet1", RowNumber = 20, Column = column, Value = value, SourceName = "Test", Field = field,
    };

    // ================================================================== access

    [Fact]
    public async Task Staff_records_are_refused_to_staff_members()
    {
        var (viewer, _) = await fx.NewTeacherAsync();
        var (other, _) = await fx.NewTeacherAsync();
        var client = fx.ClientAs(fx.Factory, viewer, follow: false);
        foreach (var url in new[]
                 {
                     "/staff/records", "/staff/records?section=new", "/staff/records?section=review", $"/staff/records/{other}",
                     $"/staff/records/{other}/notes", $"/staff/records/{other}/qualification", $"/staff/records/{other}/qualification/new",
                     $"/staff/records/{other}/edit", $"/staff/records/{other}/history", $"/staff/records/{viewer}",
                 })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);

        // A POST is refused too (the anti-forgery check comes first without a token; with one the access check refuses it).
        var post = await client.PostAsync($"/staff/records/{other}/notes", new FormUrlEncodedContent([new("text", "x")]));
        Assert.True(post.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest);
        await using var db = fx.NewContext();
        Assert.False(await db.StaffNotes.AnyAsync(n => n.StaffMemberId == other));

        // The Staff hub does not offer the link to a staff member.
        var hub = await client.GetAsync("/staff");
        if (hub.StatusCode == HttpStatusCode.OK) Assert.DoesNotContain("/staff/records", await hub.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Every_page_opens_for_the_super_admin()
    {
        var (teacher, name) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        foreach (var url in new[] { "/staff/records", "/staff/records?section=new", "/staff/records?section=review" })
        {
            var r = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var html = await r.Content.ReadAsStringAsync();
            Assert.Contains("Staff Records", html);
            Assert.DoesNotContain(".xlsx", html);                        // never a file name in the main view
        }
        Assert.Contains(name, await client.GetStringAsync("/staff/records"));
        foreach (var url in new[] { "", "/notes", "/qualification", "/qualification/new", "/edit", "/history", "/history?field=ContractStartDate" })
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/staff/records/{teacher}{url}")).StatusCode);
        Assert.Contains("/staff/records", await client.GetStringAsync("/staff"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/staff/records/999999")).StatusCode);
    }

    // ================================================================== notes

    [Fact]
    public async Task Saving_a_note_keeps_every_previous_version()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        var form = $"/staff/records/{teacher}/notes";

        var first = await PostAsync(client, form, form, ("text", "First version"), ("currentId", ""), ("reason", "Paperwork received"));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        int firstId;
        await using (var db = fx.NewContext())
            firstId = (await db.StaffNotes.SingleAsync(n => n.StaffMemberId == teacher)).Id;

        // An editor opened before that save (no current note) is refused: it would overwrite the newer version unseen.
        var stale = await PostAsync(client, form, form, ("text", "Stale"), ("currentId", ""));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, stale.StatusCode);

        var second = await PostAsync(client, form, form, ("text", "Second version"), ("currentId", firstId.ToString()));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        int secondId;
        await using (var db = fx.NewContext())
            secondId = (await db.StaffNotes.SingleAsync(n => n.StaffMemberId == teacher && n.RemovedAt == null)).Id;
        var unchanged = await PostAsync(client, form, form, ("text", "Second version"), ("currentId", secondId.ToString()));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unchanged.StatusCode);

        await using (var db = fx.NewContext())
        {
            var notes = await db.StaffNotes.Where(n => n.StaffMemberId == teacher).OrderBy(n => n.Id).ToListAsync();
            Assert.Equal(2, notes.Count);
            Assert.Equal("First version", notes[0].Text);                // the old version is kept as written
            Assert.NotNull(notes[0].RemovedAt);
            Assert.Equal(notes[1].Id, notes[0].ReplacedById);
            Assert.Null(notes[1].RemovedAt);
            Assert.Equal(StaffNoteCategory.RecordNote, notes[1].Category);
            var log = await db.StaffChangeLogs.Where(c => c.StaffMemberId == teacher && c.Field == "Notes").OrderBy(c => c.Id).ToListAsync();
            Assert.Equal(2, log.Count);
            Assert.Null(log[0].OldValue);
            Assert.Equal("Paperwork received", log[0].Reason);
            Assert.Equal("First version", log[1].OldValue);
            Assert.Equal("Second version", log[1].NewValue);
            Assert.All(log, l => Assert.Equal("Note", l.Entity));
        }
        var editor = await client.GetStringAsync(form);
        Assert.Contains("Second version", editor);
        Assert.Contains("First version", editor);                         // listed under the previous versions
    }

    // ================================================================== qualifications

    [Fact]
    public async Task Qualification_edits_are_logged_per_field_and_never_duplicated()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        var form = $"/staff/records/{teacher}/qualification/new";
        var action = $"/staff/records/{teacher}/qualification";

        var created = await PostAsync(client, form, action, ("Input.Title", "Bachelor of Arts and Education"), ("Input.Specialization", "English Language"),
            ("Input.GraduationYear", "2012"), ("Input.ArabicText", "ليسانس اداب وتربية"), ("Input.Status", "Unverified"));
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        int id;
        await using (var db = fx.NewContext())
            id = (await db.StaffQualifications.SingleAsync(q => q.StaffMemberId == teacher)).Id;

        // The same qualification again is refused: correcting means editing the existing record.
        var duplicate = await PostAsync(client, form, action, ("Input.Title", "bachelor of arts and education"), ("Input.Status", "Unverified"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);

        var edit = $"{action}?qid={id}";
        var updated = await PostAsync(client, edit, action, ("Input.Id", id.ToString()), ("Input.Title", "Bachelor of Arts and Education"),
            ("Input.Specialization", "English Language and Literature"), ("Input.GraduationYear", "2012"), ("Input.ArabicText", "ليسانس آداب وتربية"),
            ("Input.Status", "NeedsReview"), ("Input.Reason", "Checked the wording"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        await using (var db = fx.NewContext())
        {
            Assert.Equal(1, await db.StaffQualifications.CountAsync(q => q.StaffMemberId == teacher));
            var q = await db.StaffQualifications.SingleAsync(x => x.Id == id);
            Assert.Equal(QualificationStatus.NeedsReview, q.VerificationStatus);
            Assert.Equal("ليسانس آداب وتربية", q.ArabicText);
            var log = await db.StaffChangeLogs.Where(c => c.StaffMemberId == teacher && c.Entity == "Qualification" && c.EntityId == id).ToListAsync();
            var spec = Assert.Single(log, c => c.Field == SchoolDbContext.QualificationField.Specialization);
            Assert.Equal("English Language", spec.OldValue);
            Assert.Equal("English Language and Literature", spec.NewValue);
            Assert.Equal("Checked the wording", spec.Reason);
            var arabic = Assert.Single(log, c => c.Field == SchoolDbContext.QualificationField.ArabicText);
            Assert.Equal("ليسانس اداب وتربية", arabic.OldValue);
            Assert.Contains(log, c => c.Field == SchoolDbContext.QualificationField.Status);
        }
        var editor = await client.GetStringAsync(edit);
        Assert.Contains("English Language and Literature", editor);
        Assert.Contains("Change history", editor);
    }

    [Fact]
    public async Task Verified_needs_a_document_or_a_reference()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        var form = $"/staff/records/{teacher}/qualification/new";
        var action = $"/staff/records/{teacher}/qualification";

        var refused = await PostAsync(client, form, action, ("Input.Title", "Bachelor of Commerce"), ("Input.Status", "Verified"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Contains("A translation alone is not evidence", await refused.Content.ReadAsStringAsync());
        await using (var db = fx.NewContext())
            Assert.False(await db.StaffQualifications.AnyAsync(q => q.StaffMemberId == teacher));

        var ok = await PostAsync(client, form, action, ("Input.Title", "Bachelor of Commerce"), ("Input.Status", "Verified"),
            ("Input.DocumentReference", "Original certificate seen 8 Dec 2026"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        await using (var db = fx.NewContext())
        {
            var q = await db.StaffQualifications.SingleAsync(x => x.StaffMemberId == teacher);
            Assert.Equal(QualificationStatus.Verified, q.VerificationStatus);
            Assert.NotNull(q.VerifiedAt);
            Assert.NotNull(q.VerifiedBy);
        }
    }

    // ================================================================== record details

    [Fact]
    public async Task Record_details_are_validated_and_logged_with_the_reason()
    {
        var (teacher, _) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient();
        var form = $"/staff/records/{teacher}/edit";
        var phone = "010" + Random.Shared.Next(10_000_000, 99_999_999);

        var bad = await PostAsync(client, form, form, ("Input.Phone", "abc"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);

        var ok = await PostAsync(client, form, form, ("Input.Phone", phone), ("Input.StartDate", "2026-09-01"), ("Input.Contract", "Done"), ("Input.Reason", "Confirmed with HR"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        await using var db = fx.NewContext();
        var s = await db.StaffMembers.SingleAsync(x => x.Id == teacher);
        Assert.Equal(new DateOnly(2026, 9, 1), s.ContractStartDate);
        Assert.Equal("Done", s.ContractStatus);
        var log = await db.StaffChangeLogs.Where(c => c.StaffMemberId == teacher && c.Field == nameof(StaffMember.ContractStartDate)).SingleAsync();
        Assert.Equal("2026-09-01", log.NewValue);
        Assert.Equal("Confirmed with HR", log.Reason);
        Assert.Equal("Staff", log.Entity);

        // Someone else's number is refused.
        var (other, _) = await fx.NewTeacherAsync();
        var taken = await PostAsync(client, $"/staff/records/{other}/edit", $"/staff/records/{other}/edit", ("Input.Phone", phone));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, taken.StatusCode);
    }

    // ================================================================== reading rules

    [Fact]
    public void Typed_dates_are_read_as_day_month_year()
    {
        Assert.Equal([new DateOnly(2026, 8, 25)], StaffRecordsService.DateReadings("25|8|2026"));
        Assert.Equal([new DateOnly(2026, 11, 9)], StaffRecordsService.DateReadings("9|11|2026"));   // dd/MM: 9 November 2026
    }

    [Fact]
    public void The_reconciliation_never_marks_a_qualification_verified()
    {
        var agree = QualificationEvidence.For([
            Cell(StaffSourceImporter.StaffListFile, "D", StaffSourceField.Qualification, "دبلوم تجارة"),
            Cell(StaffSourceImporter.HiringReportFile, "F", StaffSourceField.Qualification, "High School"),
        ]).Plan();
        Assert.Equal("Secondary Technical Diploma in Commerce", agree.Title);
        Assert.Equal(QualificationStatus.Unverified, agree.Status);
        Assert.Null(agree.Conflict);

        var conflict = QualificationEvidence.For([
            Cell(StaffSourceImporter.StaffListFile, "D", StaffSourceField.Qualification, "ليسانس حقوق"),
            Cell(StaffSourceImporter.HiringReportFile, "F", StaffSourceField.Qualification, "Bachelor of Art In English"),
        ]).Plan();
        Assert.Equal(QualificationStatus.NeedsReview, conflict.Status);
        Assert.NotNull(conflict.Conflict);

        // The older copy of the hiring report is never a second witness.
        var older = QualificationEvidence.For([Cell(StaffSourceImporter.OlderReportFile, "F", StaffSourceField.Qualification, "Bachelor of Law")]);
        Assert.Empty(older.English);
    }

    [Fact]
    public void Known_arabic_notes_are_translated_and_unknown_ones_are_left_alone()
    {
        Assert.Equal("Not done yet.", StaffRecordsReconciler.TranslateNote("لم يتم بعد"));
        Assert.Null(StaffRecordsReconciler.TranslateNote("ملاحظة غير معروفة"));
        Assert.Equal("Done", StaffRecordsReconciler.ContractText("تم"));
    }
}
