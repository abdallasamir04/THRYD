using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Student Affairs (School Administration) on the test database only: nobody has access until the Super Admin gives it, a
/// stage grant reaches only that stage, enrolment creates exactly one student and reuses an existing guardian, serial
/// numbers never repeat, a completed withdrawal changes the status through the status history, and an approved early
/// dismissal changes nothing until the gate records the release (with an identity check for a non-guardian).
/// </summary>
[Collection("db")]
public sealed partial class StudentAffairsTests(DbFixture fx)
{
    // ------------------------------------------------------------------ helpers

    private sealed class User(int? staffId, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
    }

    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, IStudentAffairsAccess Access, ModuleGrantService Grants, AdmissionService Admissions,
        StudentRecordService Records, GuardianService Guardians, WithdrawalService Withdrawals, DismissalService Dismissals, SerialNumberService Serials) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Host As(ICurrentUser user)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var access = new StudentAffairsAccess(new ModuleAccess(db, user), db);
        var serials = new SerialNumberService(db);
        var activity = new ModuleActivityLog(db, user);
        var sensitive = new SensitiveAccessLogger(db, user, sp.GetRequiredService<IHttpContextAccessor>());
        var status = new StudentStatusService(db, user, sp.GetRequiredService<IAccountAudit>(), sp.GetRequiredService<IHttpContextAccessor>());
        return new Host(scope, db, access, new ModuleGrantService(db, user),
            new AdmissionService(db, access, serials, activity, DbFixture.Students(db), user, DbFixture.Settings(db)),
            new StudentRecordService(db, access, activity, sensitive, user),
            new GuardianService(db, access, activity, sensitive, user),
            new WithdrawalService(db, access, serials, activity, status, user),
            new DismissalService(db, access, serials, activity, sensitive, user),
            serials);
    }

    private Host Admin() => As(new User(null, superAdmin: true));
    private Host Staff(int id) => As(new User(id));

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private static string Letters() => new(DbFixture.Unique().Where(char.IsLetter).Take(3).Select(char.ToUpperInvariant).ToArray());

    /// <summary>A new active class with a real grade name (e.g. "G8QZK"), so stages and grades apply to it.</summary>
    private async Task<(int Id, string Name)> ClassAsync(int grade)
    {
        await using var db = fx.NewContext();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var name = $"G{grade}{Letters()}";
            var r = await DbFixture.Classes(db).CreateAsync(name, 40, true);
            if (r.Succeeded) return (r.EntityId!.Value, name);
        }
        throw new InvalidOperationException("Could not create a test class.");
    }

    private async Task<int> YearAsync()
    {
        await using var db = fx.NewContext();
        if (await db.AcademicYears.OrderBy(y => y.Id).Select(y => (int?)y.Id).FirstOrDefaultAsync() is { } id) return id;
        var year = new AcademicYear { Name = "2026-2027" };
        db.AcademicYears.Add(year);
        await db.SaveChangesAsync();
        return year.Id;
    }

    private async Task GrantAsync(int staffId, ModuleGrantScope scope, string? stage, params StudentAffairsPermission[] permissions)
    {
        using var admin = Admin();
        Ok(await admin.Grants.GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
        {
            GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = scope, Stage = stage, Permissions = permissions.Select(p => (int)p).ToList(),
        }));
    }

    // ------------------------------------------------------------------ permissions

    [Fact]
    public async Task Nobody_has_student_affairs_access_by_default_and_only_the_super_admin_gives_it()
    {
        var (staff, _) = await fx.NewTeacherAsync();
        using (var h = Staff(staff))
        {
            Assert.False(await h.Access.AnyAsync());
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Records.ListAsync(new RecordQuery()));
            var refused = await h.Grants.GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
                { GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staff, Permissions = [(int)StudentAffairsPermission.RecordsView] });
            Assert.False(refused.Succeeded);
        }

        // Role templates are definitions only: no grant row exists until the Super Admin gives one.
        await using (var db = fx.NewContext())
            Assert.False(await db.ModuleAccessGrants.AnyAsync(g => g.StaffMemberId == staff));

        await GrantAsync(staff, ModuleGrantScope.WholeSchool, null, StudentAffairsPermission.RecordsView);
        using (var h = Staff(staff))
        {
            Assert.True(await h.Access.AnyAsync());
            Assert.True(await h.Access.HasAsync(StudentAffairsPermission.RecordsView));
            Assert.False(await h.Access.HasAsync(StudentAffairsPermission.RecordsManage));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Records.EditFormAsync(1));
        }
    }

    [Fact]
    public async Task A_stage_grant_reaches_only_the_students_of_that_stage()
    {
        var (staff, _) = await fx.NewTeacherAsync();
        var middle = await ClassAsync(8);
        var elementary = await ClassAsync(2);
        var (inMiddle, _) = await fx.NewStudentAsync(middle.Id);
        var (inElementary, _) = await fx.NewStudentAsync(elementary.Id);
        await GrantAsync(staff, ModuleGrantScope.Stage, "middle", StudentAffairsPermission.RecordsView);

        using var h = Staff(staff);
        Assert.NotNull(await h.Records.GetAsync(inMiddle));
        Assert.Null(await h.Records.GetAsync(inElementary));
        var list = await h.Records.ListAsync(new RecordQuery { ClassId = elementary.Id });
        Assert.Empty(list.Rows.Items);
        Assert.DoesNotContain(list.Classes, c => c.Id == elementary.Id);
    }

    // ------------------------------------------------------------------ admissions

    private static AdmissionForm Application(int yearId, string grade, string phone) => new()
    {
        AsApplication = true, AcademicYearId = yearId, TargetGrade = grade, ApplicantName = "Applicant " + DbFixture.Unique(),
        Guardian1Name = "Guardian " + DbFixture.Unique(), Guardian1Relationship = GuardianRelationship.Mother, Guardian1Phone = phone,
    };

    private static async Task ApproveAsync(Host h, int id)
    {
        Ok(await h.Admissions.MoveAsync(id, AdmissionStatus.UnderReview, null, null, null));
        Ok(await h.Admissions.MoveAsync(id, AdmissionStatus.Approved, null, null, null));
    }

    [Fact]
    public async Task A_grade_that_is_not_activated_takes_no_new_application_and_an_application_already_for_it_keeps_it()
    {
        var year = await YearAsync();
        var phone = "010" + Random.Shared.Next(10_000_000, 99_999_999);
        using var h = Admin();
        // Grade 11 is locked: not offered, and a posted one is refused with the reason (Grade 10 is offered as before).
        var refused = await h.Admissions.SaveAsync(Application(year, "G11", phone));
        Assert.False(refused.Succeeded);
        Assert.Equal("Grade 11 is not activated, so it takes no applications yet. Open Grade 11 under Classes → High School and activate it first.",
            refused.Errors.Single(e => e.Key == nameof(AdmissionForm.TargetGrade)).Value);
        var blank = Application(year, "G10", phone);
        await h.Admissions.FillOptionsAsync(blank);
        Assert.DoesNotContain(blank.Grades, g => g.Code is "G11" or "G12");
        Assert.Contains(blank.Grades, g => g.Code == "G10");

        await fx.SetGradeAsync("G11", true);
        try
        {
            var saved = await h.Admissions.SaveAsync(Application(year, "G11", phone));
            Ok(saved);
            var open = Application(year, "G10", phone);
            await h.Admissions.FillOptionsAsync(open);
            Assert.Contains(open.Grades, g => g.Code == "G11");
            Assert.DoesNotContain(open.Grades, g => g.Code == "G12");

            // Locked again later: the application made while it was open keeps its grade when edited, and only it sees it.
            await fx.SetGradeAsync("G11", false);
            var edit = Application(year, "G11", phone);
            edit.Id = saved.EntityId;
            Ok(await h.Admissions.SaveAsync(edit));
            await h.Admissions.FillOptionsAsync(edit);
            Assert.Contains(edit.Grades, g => g.Code == "G11");
            // …but it cannot be moved to the other locked grade.
            var move = Application(year, "G12", phone);
            move.Id = saved.EntityId;
            Assert.False((await h.Admissions.SaveAsync(move)).Succeeded);
        }
        finally { await fx.SetGradeAsync("G11", false); }
    }

    [Fact]
    public async Task Enrolment_creates_exactly_one_student_and_links_an_existing_guardian_instead_of_a_copy()
    {
        var year = await YearAsync();
        var cls = await ClassAsync(10);
        var phone = "010" + Random.Shared.Next(10_000_000, 99_999_999);
        using var h = Admin();

        var first = await h.Admissions.SaveAsync(Application(year, "G10", phone));
        Ok(first);
        // Enrolling before approval is refused.
        Assert.False((await h.Admissions.EnrollAsync(first.EntityId!.Value, new AdmissionEnrollForm { ClassId = cls.Id })).Succeeded);
        await ApproveAsync(h, first.EntityId!.Value);

        var before = await h.Db.Students.CountAsync(s => s.SchoolClassId == cls.Id);
        var enrolled = await h.Admissions.EnrollAsync(first.EntityId!.Value, new AdmissionEnrollForm { ClassId = cls.Id, Guardian1LinkId = 0 });
        Ok(enrolled);
        var studentId = enrolled.EntityId!.Value;
        Assert.Equal(before + 1, await h.Db.Students.CountAsync(s => s.SchoolClassId == cls.Id));
        var student = await h.Db.Students.AsNoTracking().SingleAsync(s => s.Id == studentId);
        Assert.Equal(phone, student.ParentContactNumber);                               // the existing field is kept and filled
        Assert.True(await h.Db.StudentRegistrations.AnyAsync(r => r.StudentId == studentId));
        var link = await h.Db.StudentGuardians.AsNoTracking().Include(l => l.Guardian).SingleAsync(l => l.StudentId == studentId);
        Assert.True(link.IsPrimary);
        Assert.Equal(SaText.Digits(phone), link.Guardian.NormalizedPhone);

        // A second enrolment of the same application is refused: still one student.
        Assert.False((await h.Admissions.EnrollAsync(first.EntityId!.Value, new AdmissionEnrollForm { ClassId = cls.Id })).Succeeded);
        Assert.Equal(before + 1, await h.Db.Students.CountAsync(s => s.SchoolClassId == cls.Id));

        // A sibling's application with the same guardian links the existing guardian (no duplicate guardian).
        var sibling = await h.Admissions.SaveAsync(Application(year, "G10", phone));
        Ok(sibling);
        await ApproveAsync(h, sibling.EntityId!.Value);
        var detail = await h.Admissions.GetAsync(sibling.EntityId!.Value);
        Assert.Contains(detail!.Guardian1Matches, m => m.GuardianId == link.GuardianId);
        Assert.Contains(detail.Siblings, s => s.StudentId == studentId);
        var guardians = await h.Db.Guardians.CountAsync();
        var second = await h.Admissions.EnrollAsync(sibling.EntityId!.Value, new AdmissionEnrollForm { ClassId = cls.Id, Guardian1LinkId = link.GuardianId });
        Ok(second);
        Assert.Equal(guardians, await h.Db.Guardians.CountAsync());
        Assert.Equal(2, await h.Db.StudentGuardians.CountAsync(l => l.GuardianId == link.GuardianId && l.EndedAt == null));
    }

    [Fact]
    public async Task Serial_numbers_are_sequential_and_never_repeat()
    {
        using var h = Admin();
        var series = "T" + Letters();
        var numbers = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            await using var tx = await h.Db.Database.BeginTransactionAsync();
            numbers.Add(await h.Serials.NextAsync(series, 2026));
            await tx.CommitAsync();
        }
        Assert.Equal([$"{series}-2026-0001", $"{series}-2026-0002", $"{series}-2026-0003"], numbers);
        await using (var tx = await h.Db.Database.BeginTransactionAsync())
            Assert.Equal($"{series}-2027-0001", await h.Serials.NextAsync(series, 2027));      // a new year starts again
    }

    // ------------------------------------------------------------------ withdrawals

    /// <summary>
    /// Since P1 (2026-12-13) a withdrawal must come from the educational guardian or carry an authorised override. These
    /// tests are about clearance and status, so the (super admin) test user records the override; the authority rule itself
    /// is tested in StudentAffairsComplianceTests.
    /// </summary>
    private const string NoGuardianInTest = "Test student has no guardian link; authority is not what this test checks.";

    [Fact]
    public async Task A_completed_withdrawal_changes_the_status_through_the_status_history()
    {
        var cls = await ClassAsync(10);
        var (studentId, _) = await fx.NewStudentAsync(cls.Id);
        using var h = Admin();
        var today = SchoolTime.Current.Today;
        var created = await h.Withdrawals.CreateAsync(new WithdrawalForm
            { StudentId = studentId, Type = WithdrawalType.Withdrawal, Reason = "Family moving abroad", EffectiveDate = today, AuthorityOverrideReason = NoGuardianInTest });
        Ok(created);
        var id = created.EntityId!.Value;

        var w = await h.Db.StudentWithdrawals.AsNoTracking().Include(x => x.Clearances).SingleAsync(x => x.Id == id);
        Assert.Equal(await h.Db.ClearanceDepartments.CountAsync(d => d.IsActive), w.Clearances.Count);
        // A second withdrawal for the same student is refused while one is open.
        Assert.False((await h.Withdrawals.CreateAsync(new WithdrawalForm { StudentId = studentId, Reason = "Again", EffectiveDate = today })).Succeeded);
        // Completing before approval is refused; the student is still active.
        Assert.False((await h.Withdrawals.CompleteAsync(id)).Succeeded);
        Assert.Equal(StudentStatus.Active, await h.Db.Students.Where(s => s.Id == studentId).Select(s => s.Status).SingleAsync());

        Ok(await h.Withdrawals.DecideAsync(id, true, null));
        Ok(await h.Withdrawals.CompleteAsync(id));
        await using var check = fx.NewContext();
        Assert.Equal(StudentStatus.Left, await check.Students.Where(s => s.Id == studentId).Select(s => s.Status).SingleAsync());
        Assert.True(await check.StudentStatusChanges.AnyAsync(c => c.StudentId == studentId && c.Status == StudentStatus.Left));
        Assert.Equal(WithdrawalStatus.Completed, await check.StudentWithdrawals.Where(x => x.Id == id).Select(x => x.Status).SingleAsync());
    }

    [Fact]
    public async Task A_blocking_department_must_clear_or_be_overridden_with_a_reason()
    {
        var cls = await ClassAsync(10);
        var (studentId, _) = await fx.NewStudentAsync(cls.Id);
        using var h = Admin();
        var dept = new ClearanceDepartment { Name = "Blocking " + DbFixture.Unique(), BlocksApproval = true, IsActive = true, SortOrder = 999 };
        h.Db.ClearanceDepartments.Add(dept);
        await h.Db.SaveChangesAsync();
        try
        {
            var created = await h.Withdrawals.CreateAsync(new WithdrawalForm { StudentId = studentId, Reason = "Moving", EffectiveDate = SchoolTime.Current.Today.AddDays(7), AuthorityOverrideReason = NoGuardianInTest });
            Ok(created);
            var id = created.EntityId!.Value;
            Assert.False((await h.Withdrawals.DecideAsync(id, true, null)).Succeeded);                 // pending blocking department
            Ok(await h.Withdrawals.DecideAsync(id, true, "Fees settled at the finance office"));        // override with a reason
            var row = await h.Db.WithdrawalClearances.AsNoTracking().SingleAsync(c => c.WithdrawalId == id && c.DepartmentId == dept.Id);
            Assert.Equal(ClearanceStatus.Overridden, row.Status);
            // Approved but the last day is in the future: completion waits.
            Assert.False((await h.Withdrawals.CompleteAsync(id)).Succeeded);
            Ok(await h.Withdrawals.CancelAsync(id, "Family stays"));
        }
        finally
        {
            await h.Db.ClearanceDepartments.Where(d => d.Id == dept.Id).ExecuteUpdateAsync(u => u.SetProperty(d => d.IsActive, false));
        }
    }

    // ------------------------------------------------------------------ pickup and early dismissal

    [Fact]
    public async Task An_approved_early_dismissal_changes_nothing_until_the_release_is_recorded_with_an_identity_check()
    {
        var cls = await ClassAsync(9);
        var (studentId, _) = await fx.NewStudentAsync(cls.Id);
        using var h = Admin();
        var today = SchoolTime.Current.Today;
        var created = await h.Dismissals.CreateAsync(new DismissalForm
        {
            StudentId = studentId, Kind = DismissalKind.EarlyDismissal, Date = today, Reason = "Doctor's appointment", Channel = RequestChannel.Phone,
            PickupName = "Uncle Karim", PickupRelation = "Uncle",
        });
        Ok(created);
        var id = created.EntityId!.Value;
        Ok(await h.Dismissals.DecideAsync(id, true, null));

        var d = await h.Db.DismissalRequests.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(DismissalStatus.Approved, d.Status);
        Assert.Null(d.ReleasedAt);
        // Nothing was written to attendance by the request or its approval.
        Assert.False(await h.Db.StudentArrivals.AnyAsync(a => a.StudentId == studentId));

        // A person who is not a registered guardian is released only after an identity check.
        Assert.False((await h.Dismissals.ReleaseAsync(new ReleaseForm { Id = id, ReleasedToName = "Uncle Karim", ReleasedToRelation = "Uncle" })).Succeeded);
        Ok(await h.Dismissals.ReleaseAsync(new ReleaseForm
            { Id = id, ReleasedToName = "Uncle Karim", ReleasedToRelation = "Uncle", IdentityVerified = true, VerificationMethod = "National ID card" }));
        await using var check = fx.NewContext();
        var released = await check.DismissalRequests.SingleAsync(x => x.Id == id);
        Assert.Equal(DismissalStatus.Released, released.Status);
        Assert.NotNull(released.ReleasedAt);
        Assert.True(released.IdentityVerified);
        Assert.False(await check.StudentArrivals.AnyAsync(a => a.StudentId == studentId));
    }

    [Fact]
    public async Task A_restricted_guardian_cannot_be_named_for_pickup_or_receive_the_student()
    {
        var cls = await ClassAsync(9);
        var (studentId, _) = await fx.NewStudentAsync(cls.Id);
        using var h = Admin();
        var phone = "011" + Random.Shared.Next(10_000_000, 99_999_999);
        var link = await h.Guardians.SaveLinkAsync(new GuardianLinkForm
        {
            StudentId = studentId, NewFullName = "Restricted " + DbFixture.Unique(), NewPhone = phone, Relationship = GuardianRelationship.Father,
            CanPickUp = false, PickupRestricted = true, PickupRestrictionNote = "Court order on file",
        });
        Ok(link);
        var guardianId = await h.Db.StudentGuardians.Where(l => l.Id == link.EntityId).Select(l => l.GuardianId).SingleAsync();

        var refused = await h.Dismissals.CreateAsync(new DismissalForm
            { StudentId = studentId, Date = SchoolTime.Current.Today, Reason = "Leaving early", PickupGuardianId = guardianId });
        Assert.False(refused.Succeeded);

        var created = await h.Dismissals.CreateAsync(new DismissalForm
            { StudentId = studentId, Date = SchoolTime.Current.Today, Reason = "Leaving early", PickupName = "Aunt Mona", PickupRelation = "Aunt" });
        Ok(created);
        Ok(await h.Dismissals.DecideAsync(created.EntityId!.Value, true, null));
        Assert.False((await h.Dismissals.ReleaseAsync(new ReleaseForm { Id = created.EntityId!.Value, ReleasedToGuardianId = guardianId })).Succeeded);
    }

    // ------------------------------------------------------------------ pages

    [Theory]
    [InlineData("/student-affairs")]
    [InlineData("/student-affairs/admissions")]
    [InlineData("/student-affairs/admissions?tab=all")]
    [InlineData("/student-affairs/admissions/new")]
    [InlineData("/student-affairs/records")]
    [InlineData("/student-affairs/records?show=incomplete")]
    [InlineData("/student-affairs/guardians")]
    [InlineData("/student-affairs/dismissals")]
    [InlineData("/student-affairs/dismissals/new")]
    [InlineData("/student-affairs/withdrawals")]
    [InlineData("/student-affairs/documents")]
    [InlineData("/student-affairs/certificates")]
    [InlineData("/student-affairs/attendance")]
    [InlineData("/student-affairs/reports")]
    [InlineData("/student-affairs/settings")]
    [InlineData("/student-affairs/permissions")]
    public async Task Student_affairs_pages_render_for_the_super_admin(string url)
    {
        var response = await fx.Factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_sidebar_lists_the_school_administration_modules_in_order()
    {
        var html = await fx.Factory.CreateClient().GetStringAsync("/");
        var sidebar = html[..html.IndexOf("</aside>", StringComparison.Ordinal)];
        string[] ordered = ["Health &amp; Clinic", "Student Affairs", "School Policies", "Inventory &amp; Assets", "Finance"];
        var at = ordered.Select(l => sidebar.IndexOf($"<span>{l}</span>", StringComparison.Ordinal)).ToList();
        Assert.True(at.All(i => i > 0) && at.SequenceEqual(at.Order()), string.Join(",", at));
        Assert.Contains("href=\"/student-affairs\"", sidebar);
        Assert.DoesNotContain("School QA", sidebar);
    }

    [Fact]
    public async Task A_student_record_page_and_documents_page_render_and_hide_identity_numbers()
    {
        var cls = await ClassAsync(7);
        var (studentId, _) = await fx.NewStudentAsync(cls.Id);
        await using (var db = fx.NewContext())
        {
            db.StudentRegistrations.Add(new StudentRegistration { StudentId = studentId, NationalId = "30101011234567", Nationality = "Egyptian" });
            await db.SaveChangesAsync();
        }
        var client = fx.Factory.CreateClient();
        var record = await client.GetStringAsync($"/student-affairs/records/{studentId}");
        Assert.DoesNotContain("30101011234567", record);
        Assert.Contains("Egyptian", record);
        Assert.Contains("Not recorded", record);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/student-affairs/documents/student/{studentId}")).StatusCode);
    }

    [Fact]
    public async Task An_invalid_application_answers_422_with_the_form()
    {
        var client = fx.Factory.CreateClient();
        var html = await client.GetStringAsync("/student-affairs/admissions/new");
        var token = TokenPattern().Match(html);
        Assert.True(token.Success);
        var request = new HttpRequestMessage(HttpMethod.Post, "/student-affairs/admissions/save")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token.Groups[1].Value, ["AsApplication"] = "true" }),
        };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("Enter the child", await response.Content.ReadAsStringAsync());
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}
