using System.Net;
using System.Text;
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
/// Student Affairs completion (2026-12-13), on the test database only: the calculations (percent, age, reference dates,
/// rates, money rounding), the finance placeholder, guardian matching, completeness levels without double counting, the
/// legal evidence lifecycle and its scope, duplicate review (reject, blockers, transactional merge with a pointer to the
/// record kept), ending a link with a reason, stale versions, document follow-up, and the new pages.
/// </summary>
[Collection("db")]
public sealed class StudentAffairsGuardianshipTests(DbFixture fx)
{
    // ------------------------------------------------------------------ helpers

    private sealed class User(int? staffId, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
    }

    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, ModuleGrantService Grants, GuardianService Guardians, LegalEvidenceService Evidence,
        GuardianDuplicateService Duplicates, StudentDocumentService Documents, StudentAffairsIndicatorService Indicators, StudentService Students) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Host As(ICurrentUser user)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var access = new StudentAffairsAccess(new ModuleAccess(db, user), db);
        var activity = new ModuleActivityLog(db, user);
        var sensitive = new SensitiveAccessLogger(db, user, sp.GetRequiredService<IHttpContextAccessor>());
        var files = sp.GetRequiredService<StudentDocumentFiles>();
        var duplicates = new GuardianDuplicateService(db, access, activity, user);
        var evidence = new LegalEvidenceService(db, access, activity, sensitive, files, user);
        return new Host(scope, db, new ModuleGrantService(db, user), new GuardianService(db, access, activity, sensitive, user, duplicates, evidence), evidence,
            duplicates, new StudentDocumentService(db, access, activity, files, user),
            new StudentAffairsIndicatorService(db, access, new NotConfiguredFinanceStatusSource()), DbFixture.Students(db));
    }

    private Host Admin() => As(new User(null, superAdmin: true));
    private Host Staff(int id) => As(new User(id));

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private async Task<int> ClassAsync(int grade)
    {
        await using var db = fx.NewContext();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var letters = new string(DbFixture.Unique().Where(char.IsLetter).Take(3).Select(char.ToUpperInvariant).ToArray());
            var r = await DbFixture.Classes(db).CreateAsync($"G{grade}{letters}", 40, true);
            if (r.Succeeded) return r.EntityId!.Value;
        }
        throw new InvalidOperationException("Could not create a test class.");
    }

    private static string Phone() => "012" + Random.Shared.Next(10_000_000, 99_999_999);

    /// <summary>A synthetic guardian linked to a new student (both made for this test).</summary>
    private async Task<(int StudentId, int GuardianId, int LinkId)> GuardianWithStudentAsync(string name, string? nationalId = null, bool primary = true, string? phone = null)
    {
        var (studentId, _) = await fx.NewStudentAsync(await ClassAsync(8));
        using var h = Admin();
        var link = await h.Guardians.SaveLinkAsync(new GuardianLinkForm
        {
            StudentId = studentId, NewFullName = name, NewPhone = Phone(), Relationship = GuardianRelationship.Mother, IsPrimary = primary,
        });
        Ok(link);
        var guardianId = await h.Db.StudentGuardians.Where(l => l.Id == link.EntityId).Select(l => l.GuardianId).SingleAsync();
        if (nationalId is not null || phone is not null)
        {
            // Set directly: the link form refuses a second guardian with a known phone (it offers the existing one instead).
            var g = await h.Db.Guardians.SingleAsync(x => x.Id == guardianId);
            if (nationalId is not null) g.NationalId = nationalId;
            if (phone is not null) { g.Phone = phone; g.NormalizedPhone = SaText.Digits(phone); }
            await h.Db.SaveChangesAsync();
        }
        return (studentId, guardianId, link.EntityId!.Value);
    }

    private static string NationalId() => "2" + Random.Shared.NextInt64(1_000_000_000_000, 9_999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static FormFile Pdf(string name = "order.pdf")
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n% synthetic test file\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF\n");
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", name) { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
    }

    // ------------------------------------------------------------------ calculations (no database)

    [Theory]
    [InlineData(1, 3, 33.3)]
    [InlineData(2, 3, 66.7)]
    [InlineData(1, 8, 12.5)]     // exact
    [InlineData(1, 16, 6.3)]     // 6.25 → 6.3: half away from zero
    [InlineData(0, 5, 0.0)]
    [InlineData(5, 5, 100.0)]
    public void Percent_is_rounded_to_one_decimal_half_away_from_zero(int part, int whole, double expected) =>
        Assert.Equal((decimal)expected, SaCalc.Percent(part, whole));

    [Fact]
    public void Percent_of_nothing_is_not_available_rather_than_zero()
    {
        Assert.Null(SaCalc.Percent(0, 0));
        Assert.Null(SaCalc.Percent(3, 0));
        Assert.Null(SaCalc.Percent(-1, 4));
    }

    [Fact]
    public void Age_is_completed_years_and_months_on_the_reference_date()
    {
        Assert.Equal((6, 0), SaCalc.AgeOn(new DateOnly(2020, 10, 1), new DateOnly(2026, 10, 1)));
        Assert.Equal((5, 11), SaCalc.AgeOn(new DateOnly(2020, 10, 2), new DateOnly(2026, 10, 1)));
        Assert.Equal((0, 0), SaCalc.AgeOn(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 1)));
        // 29 February: the birthday is 28 February in a non-leap year.
        Assert.Equal((5, 11), SaCalc.AgeOn(new DateOnly(2020, 2, 29), new DateOnly(2026, 2, 27)));
        Assert.Equal((6, 0), SaCalc.AgeOn(new DateOnly(2020, 2, 29), new DateOnly(2026, 2, 28)));
        Assert.Null(SaCalc.AgeOn(new DateOnly(2027, 1, 1), new DateOnly(2026, 10, 1)));
    }

    [Fact]
    public void A_reference_date_comes_only_from_a_valid_configured_month_day()
    {
        Assert.Equal(new DateOnly(2026, 10, 1), SaCalc.ReferenceDate("10-01", 2026));
        Assert.Null(SaCalc.ReferenceDate(null, 2026));
        Assert.Null(SaCalc.ReferenceDate("", 2026));
        Assert.Null(SaCalc.ReferenceDate("13-01", 2026));
        Assert.Null(SaCalc.ReferenceDate("02-29", 2026));
        Assert.Equal(new DateOnly(2028, 2, 29), SaCalc.ReferenceDate("02-29", 2028));
        // In an academic year: the first occurrence on or after the year's first day.
        Assert.Equal(new DateOnly(2026, 10, 1), SaCalc.ReferenceDateFrom("10-01", new DateOnly(2026, 9, 6)));
        Assert.Equal(new DateOnly(2027, 1, 31), SaCalc.ReferenceDateFrom("01-31", new DateOnly(2026, 9, 6)));
        Assert.Null(SaCalc.ReferenceDateFrom("10-01", null));
    }

    [Fact]
    public void Rates_use_the_documented_denominators()
    {
        Assert.Equal(25.0m, SaCalc.ApplicationConversion(5, 20));
        Assert.Null(SaCalc.ApplicationConversion(0, 0));
        Assert.Equal(40.0m, SaCalc.InquiryConversion(4, 10));
        // Withdrawals: completed ÷ (active now + completed), i.e. the students enrolled at some point in the period.
        Assert.Equal(2.0m, SaCalc.WithdrawalRate(2, 98));
        Assert.Null(SaCalc.WithdrawalRate(0, 0));
        Assert.Equal(-3, SaCalc.DaysUntil(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 13)));
        Assert.Null(SaCalc.DaysUntil(null, new DateOnly(2026, 12, 13)));
    }

    [Fact]
    public void Money_is_two_decimals_rounded_half_away_from_zero()
    {
        Assert.Equal(10.13m, MoneyRules.Round(10.125m));
        Assert.Equal(-10.13m, MoneyRules.Round(-10.125m));
        Assert.Equal(0.01m, MoneyRules.Round(0.005m));
        Assert.Equal(2.67m, MoneyRules.Round(8m / 3m));
        Assert.Equal(2, MoneyRules.Decimals);
    }

    [Fact]
    public async Task Finance_is_a_read_only_placeholder_until_a_finance_module_exists()
    {
        var status = await new NotConfiguredFinanceStatusSource().StatusAsync(1);
        Assert.Equal(FinanceStatusKind.NotConfigured, status.Kind);
        Assert.Null(status.Balance);
        // The interface offers no method that writes.
        Assert.All(typeof(IStudentFinanceStatusSource).GetMethods(), m => Assert.Equal("StatusAsync", m.Name));
    }

    // ------------------------------------------------------------------ matching and document states (no database)

    [Fact]
    public void Matching_explains_its_reasons_and_flags_conflicts_without_merging()
    {
        var a = new GuardianMatchInput(1, "Mona Adel Hassan", null, "0100 123 4567", null, null, "29001011234567", null, null, new HashSet<int> { 10 });
        var b = new GuardianMatchInput(2, "Mona A. Hassan", null, "+20 100 123 4567", null, null, "29001011234567", null, null, new HashSet<int> { 11 });
        var match = GuardianMatching.Compare(a, b);
        Assert.NotNull(match);
        Assert.Contains(match!.Reasons, r => r.Code == "same-national-id");
        Assert.True(match.Score >= GuardianMatching.Threshold);

        var c = b with { FullName = a.FullName, Phone = a.Phone, NationalId = "29101011234568" };
        var conflict = GuardianMatching.Compare(a, c);
        Assert.NotNull(conflict);
        Assert.Contains(conflict!.Conflicts, x => x.Code == "different-national-id");

        var unrelated = new GuardianMatchInput(3, "Karim Fathy", null, "0111 999 0000", null, null, null, null, null, new HashSet<int> { 12 });
        Assert.Null(GuardianMatching.Compare(a, unrelated));
    }

    [Fact]
    public void Document_states_follow_the_status_expiry_follow_up_and_level()
    {
        var today = new DateOnly(2026, 12, 13);
        Assert.Equal(ItemState.Verified, StudentCompleteness.DocumentState(StudentDocumentStatus.Verified, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.Expired, StudentCompleteness.DocumentState(StudentDocumentStatus.Verified, today.AddDays(-1), null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.AwaitingVerification, StudentCompleteness.DocumentState(StudentDocumentStatus.Submitted, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.Rejected, StudentCompleteness.DocumentState(StudentDocumentStatus.Rejected, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.NotApplicable, StudentCompleteness.DocumentState(StudentDocumentStatus.Waived, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.Pending, StudentCompleteness.DocumentState(null, null, DocumentMissingState.Pending, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.NotProvided, StudentCompleteness.DocumentState(null, null, DocumentMissingState.NotProvided, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.MissingDocument, StudentCompleteness.DocumentState(null, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.NotRecorded, StudentCompleteness.DocumentState(null, null, null, CompletenessLevel.Optional, today));
        Assert.False(StudentCompleteness.DocumentSatisfied(ItemState.Expired));
        Assert.True(StudentCompleteness.DocumentSatisfied(ItemState.AwaitingVerification));
    }

    [Fact]
    public void Evidence_expiry_is_computed_not_stored()
    {
        var today = new DateOnly(2026, 12, 13);
        Assert.Equal(EvidenceState.Expired, LegalEvidenceService.StateOf(LegalEvidenceStatus.Reviewed, today.AddDays(-1), today));
        Assert.Equal(EvidenceState.Reviewed, LegalEvidenceService.StateOf(LegalEvidenceStatus.Reviewed, today, today));
        Assert.Equal(EvidenceState.Reviewed, LegalEvidenceService.StateOf(LegalEvidenceStatus.Reviewed, null, today));
        // A withdrawn or rejected copy keeps its own state even past its expiry.
        Assert.Equal(EvidenceState.Withdrawn, LegalEvidenceService.StateOf(LegalEvidenceStatus.Withdrawn, today.AddDays(-30), today));
        Assert.Equal(EvidenceState.Rejected, LegalEvidenceService.StateOf(LegalEvidenceStatus.Rejected, today.AddDays(-30), today));
    }

    // ------------------------------------------------------------------ completeness

    [Fact]
    public async Task A_student_without_a_guardian_counts_that_gap_once()
    {
        var (studentId, _) = await fx.NewStudentAsync(await ClassAsync(7));
        await using var db = fx.NewContext();
        var c = (await StudentCompleteness.ComputeAsync(db, [studentId], default))[studentId];
        var guardianItems = c.Items.Where(i => i.Area == "Guardians").ToList();
        Assert.Single(guardianItems, i => i.Counts && !i.Satisfied);
        Assert.Equal("guardian", guardianItems.Single(i => i.Counts && !i.Satisfied).Key);
        Assert.All(guardianItems.Where(i => i.Key != "guardian"), i => Assert.False(i.Counts));
        Assert.False(c.MandatoryComplete);
        Assert.Equal(0, c.RecommendedTotal - c.Items.Count(i => i.Counts && i.Level == CompletenessLevel.Recommended && i.Area != "Guardians"));
        // Each missing item links to the screen that fixes it.
        Assert.All(c.Items.Where(i => i.Counts && !i.Satisfied && i.Level == CompletenessLevel.Mandatory), i => Assert.False(string.IsNullOrEmpty(i.FixHref)));
    }

    [Fact]
    public async Task Guardian_details_are_recommended_items_once_a_guardian_exists()
    {
        var (studentId, _, _) = await GuardianWithStudentAsync("Hoda Completeness " + DbFixture.Unique(), primary: false);
        await using var db = fx.NewContext();
        var c = (await StudentCompleteness.ComputeAsync(db, [studentId], default))[studentId];
        Assert.True(c.Items.Single(i => i.Key == "guardian").Satisfied);
        var primary = c.Items.Single(i => i.Key == "primary-guardian");
        Assert.True(primary.Counts);
        Assert.False(primary.Satisfied);
        Assert.Equal(CompletenessLevel.Recommended, primary.Level);
        Assert.False(c.Items.Single(i => i.Key == "educational-guardian").Satisfied);
        Assert.True(c.Items.Single(i => i.Key == "emergency-contact").Satisfied); // the link form's default
    }

    [Fact]
    public async Task Completeness_levels_are_configurable_and_a_level_change_moves_the_item()
    {
        var (studentId, _) = await fx.NewStudentAsync(await ClassAsync(7));
        var key = StudentCompleteness.SettingKey("gender");
        await using var db = fx.NewContext();
        try
        {
            db.Settings.Add(new AppSetting { Key = key, Value = nameof(CompletenessLevel.Optional) });
            await db.SaveChangesAsync();
            var c = (await StudentCompleteness.ComputeAsync(db, [studentId], default))[studentId];
            Assert.Equal(CompletenessLevel.Optional, c.Items.Single(i => i.Key == "gender").Level);
        }
        finally
        {
            await db.Settings.Where(s => s.Key == key).ExecuteDeleteAsync();
        }
        var again = (await StudentCompleteness.ComputeAsync(db, [studentId], default))[studentId];
        Assert.Equal(CompletenessLevel.Mandatory, again.Items.Single(i => i.Key == "gender").Level);
    }

    // ------------------------------------------------------------------ guardian links

    [Fact]
    public async Task Ending_a_guardian_link_needs_a_reason_and_keeps_it()
    {
        var (_, _, linkId) = await GuardianWithStudentAsync("Ended Link " + DbFixture.Unique());
        using var h = Admin();
        Assert.False((await h.Guardians.EndLinkAsync(linkId, null)).Succeeded);
        Assert.False((await h.Guardians.EndLinkAsync(linkId, "   ")).Succeeded);
        Ok(await h.Guardians.EndLinkAsync(linkId, "Custody moved to the father (family letter)."));
        await using var db = fx.NewContext();
        var link = await db.StudentGuardians.SingleAsync(l => l.Id == linkId);
        Assert.NotNull(link.EndedAt);
        Assert.Equal("Custody moved to the father (family letter).", link.EndedReason);
    }

    [Fact]
    public async Task Legal_and_educational_guardianship_are_recorded_separately_from_custody()
    {
        var (studentId, guardianId, linkId) = await GuardianWithStudentAsync("Legal Flags " + DbFixture.Unique());
        using var h = Admin();
        var form = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        form.IsLegalGuardian = "yes";
        form.HasEducationalGuardianship = true;
        // Since P1 (2026-12-13) an educational guardianship needs its basis: evidence, or a school decision with a note.
        form.EducationalBasis = "decision";
        form.EducationalNote = "Recorded by the registrar: no dispute or court order on file.";
        form.EducationalGuardianshipReviewOn = new DateOnly(2027, 6, 30);
        form.HasLegalCustody = false;
        Ok(await h.Guardians.SaveLinkAsync(form));
        await using var db = fx.NewContext();
        var link = await db.StudentGuardians.SingleAsync(l => l.Id == linkId);
        Assert.True(link.IsLegalGuardian);
        Assert.True(link.HasEducationalGuardianship);
        Assert.False(link.HasLegalCustody);
        Assert.Equal(new DateOnly(2027, 6, 30), link.EducationalGuardianshipReviewOn);

        // An end date applies only to a restriction; "Not recorded" stays null (never assumed "no").
        var bad = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        bad.PickupRestrictionValidUntil = new DateOnly(2027, 1, 1);
        Assert.False((await h.Guardians.SaveLinkAsync(bad)).Succeeded);
        var unknown = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        unknown.IsLegalGuardian = "";
        Ok(await h.Guardians.SaveLinkAsync(unknown));
        await using var db2 = fx.NewContext();
        Assert.Null((await db2.StudentGuardians.SingleAsync(l => l.Id == linkId)).IsLegalGuardian);
        Assert.True(guardianId > 0);
    }

    [Fact]
    public async Task A_stale_version_is_refused_instead_of_overwriting_a_newer_change()
    {
        var (_, guardianId, _) = await GuardianWithStudentAsync("Stale Version " + DbFixture.Unique());
        using var first = Admin();
        var form = (await first.Guardians.EditFormAsync(guardianId))!;
        var oldVersion = form.Version;

        using (var other = Admin())
        {
            var newer = (await other.Guardians.EditFormAsync(guardianId))!;
            newer.Occupation = "Engineer";
            Ok(await other.Guardians.SaveAsync(newer));
        }

        form.Version = oldVersion;
        form.Occupation = "Teacher";
        var stale = await first.Guardians.SaveAsync(form);
        Assert.False(stale.Succeeded);
        await using var db = fx.NewContext();
        Assert.Equal("Engineer", (await db.Guardians.SingleAsync(g => g.Id == guardianId)).Occupation);
    }

    // ------------------------------------------------------------------ legal evidence

    [Fact]
    public async Task Evidence_moves_through_review_and_a_reviewed_copy_reopens_when_edited()
    {
        var (studentId, guardianId, _) = await GuardianWithStudentAsync("Evidence Holder " + DbFixture.Unique());
        using var h = Admin();
        var form = (await h.Evidence.FormAsync(guardianId, null))!;
        form.Kind = LegalEvidenceKind.Custody;
        form.CourtName = "Family Court (synthetic)";
        form.StudentIds = [studentId];
        var saved = await h.Evidence.SaveAsync(form);
        Ok(saved);
        var id = saved.EntityId!.Value;

        async Task<GuardianLegalEvidence> Load() { await using var db = fx.NewContext(); return await db.LegalEvidence.SingleAsync(e => e.Id == id); }
        string Version(GuardianLegalEvidence e) => SaVersion.Encode(e.RowVersion);

        var e1 = await Load();
        Assert.Equal(LegalEvidenceStatus.Uploaded, e1.Status);
        Assert.False(e1.HasCopy);
        // Without a copy it cannot be reviewed.
        Assert.False((await h.Evidence.ReviewAsync(id, true, null, Version(e1))).Succeeded);

        var edit = (await h.Evidence.FormAsync(guardianId, id))!;
        edit.File = Pdf();
        edit.StudentIds = [studentId];
        Ok(await h.Evidence.SaveAsync(edit));
        var e2 = await Load();
        Assert.True(e2.HasCopy);
        Assert.Equal(64, e2.Sha256!.Length);

        Ok(await h.Evidence.SendForReviewAsync(id, Version(e2)));
        var e3 = await Load();
        Assert.Equal(LegalEvidenceStatus.PendingReview, e3.Status);
        Assert.False((await h.Evidence.ReviewAsync(id, false, null, Version(e3))).Succeeded); // rejection needs a note
        Ok(await h.Evidence.ReviewAsync(id, true, "Compared with the original.", Version(e3)));
        var e4 = await Load();
        Assert.Equal(LegalEvidenceStatus.Reviewed, e4.Status);
        Assert.NotNull(e4.ReviewedAt);
        Assert.NotNull(e4.ReviewedBy);

        var change = (await h.Evidence.FormAsync(guardianId, id))!;
        Assert.True(change.WasReviewed);
        change.CaseNumber = "123/2026";
        change.StudentIds = [studentId];
        Ok(await h.Evidence.SaveAsync(change));
        var e5 = await Load();
        Assert.Equal(LegalEvidenceStatus.Uploaded, e5.Status);
        Assert.Null(e5.ReviewedAt);

        Assert.False((await h.Evidence.WithdrawAsync(id, null, Version(e5))).Succeeded);
        Ok(await h.Evidence.WithdrawAsync(id, "Replaced by a newer order.", Version(e5)));
        Assert.Equal(LegalEvidenceStatus.Withdrawn, (await Load()).Status);
    }

    [Fact]
    public async Task Evidence_covers_only_students_currently_linked_to_the_guardian()
    {
        var (_, guardianId, _) = await GuardianWithStudentAsync("Evidence Scope " + DbFixture.Unique());
        var (otherStudent, _) = await fx.NewStudentAsync(await ClassAsync(8));
        using var h = Admin();
        var form = (await h.Evidence.FormAsync(guardianId, null))!;
        form.StudentIds = [otherStudent];
        Assert.False((await h.Evidence.SaveAsync(form)).Succeeded);
        form.StudentIds = [];
        Assert.False((await h.Evidence.SaveAsync(form)).Succeeded);
    }

    [Fact]
    public async Task Evidence_review_and_guardian_merge_need_their_own_permissions()
    {
        var (staff, _) = await fx.NewTeacherAsync();
        using (var admin = Admin())
            Ok(await admin.Grants.GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staff, Scope = ModuleGrantScope.WholeSchool,
                Permissions = [(int)StudentAffairsPermission.GuardiansView, (int)StudentAffairsPermission.EvidenceView],
            }));
        using var h = Staff(staff);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Evidence.ReviewAsync(1, true, null, null));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Duplicates.MergeAsync(new MergeForm { ProposalId = 1 }));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Duplicates.RejectAsync(1, "x", null));
        // Templates: the head of Student Affairs may review and merge; the registrar may not merge.
        var head = StudentAffairsCatalog.Catalog.Templates.Single(t => t.Key == "student-affairs-head").Permissions;
        var registrar = StudentAffairsCatalog.Catalog.Templates.Single(t => t.Key == "registrar").Permissions;
        Assert.Contains((int)StudentAffairsPermission.GuardiansMerge, head);
        Assert.DoesNotContain((int)StudentAffairsPermission.GuardiansMerge, registrar);
        Assert.DoesNotContain((int)StudentAffairsPermission.EvidenceReview, registrar);
    }

    // ------------------------------------------------------------------ duplicates

    /// <summary>Two records of one synthetic person (same national ID, similar name), each linked to a different student.</summary>
    private async Task<(int ProposalId, int A, int B, int StudentA, int StudentB)> DuplicatePairAsync(bool differentIds = false)
    {
        var nid = NationalId();
        var suffix = DbFixture.Unique();
        var (studentA, a, _) = await GuardianWithStudentAsync($"Samira Duplicate {suffix}", nid);
        var (studentB, b, _) = await GuardianWithStudentAsync($"Samira Duplicat {suffix}", differentIds ? NationalId() : nid);
        using var h = Admin();
        await h.Duplicates.OpenForAsync(b);
        var id = await h.Db.GuardianDuplicateProposals.Where(p => (p.GuardianAId == Math.Min(a, b) && p.GuardianBId == Math.Max(a, b)) && p.Status == DuplicateProposalStatus.Pending)
            .Select(p => p.Id).SingleAsync();
        return (id, a, b, studentA, studentB);
    }

    private static async Task<MergeForm> MergeFormAsync(Host h, int proposalId, int survivor)
    {
        var d = (await h.Duplicates.GetAsync(proposalId))!;
        return new MergeForm { ProposalId = proposalId, SurvivorId = survivor, ProposalVersion = d.ProposalVersion, AVersion = d.AVersion, BVersion = d.BVersion };
    }

    [Fact]
    public async Task A_possible_duplicate_is_proposed_with_reasons_and_is_never_merged_automatically()
    {
        var (proposalId, a, b, _, _) = await DuplicatePairAsync();
        using var h = Admin();
        var d = (await h.Duplicates.GetAsync(proposalId))!;
        Assert.Contains(d.Reasons, r => r.Code == "same-national-id");
        Assert.Empty(d.Blockers);
        await using var db = fx.NewContext();
        Assert.Null((await db.Guardians.SingleAsync(g => g.Id == a)).ArchivedAt);
        Assert.Null((await db.Guardians.SingleAsync(g => g.Id == b)).ArchivedAt);

        // Rejecting needs a note; the pair is then not proposed again.
        Assert.False((await h.Duplicates.RejectAsync(proposalId, null, d.ProposalVersion)).Succeeded);
        Ok(await h.Duplicates.RejectAsync(proposalId, "Two sisters with the same name pattern (checked by phone).", d.ProposalVersion));
        Assert.Equal(0, await h.Duplicates.OpenForAsync(a));
        await using var check = fx.NewContext();
        Assert.Equal(DuplicateProposalStatus.Rejected, (await check.GuardianDuplicateProposals.SingleAsync(p => p.Id == proposalId)).Status);
    }

    [Fact]
    public async Task Records_with_different_national_ids_cannot_be_merged()
    {
        // Same name and phone (a proposal), but two different national ID numbers: a person reviews it, nobody can merge it.
        var name = $"Phone Twin {DbFixture.Unique()}";
        var phone = Phone();
        var (_, a, _) = await GuardianWithStudentAsync(name, NationalId(), phone: phone);
        var (_, b, _) = await GuardianWithStudentAsync(name, NationalId(), phone: phone);
        using var h = Admin();
        await h.Duplicates.OpenForAsync(b);
        var proposal = await h.Db.GuardianDuplicateProposals.AsNoTracking()
            .SingleAsync(p => p.GuardianAId == Math.Min(a, b) && p.GuardianBId == Math.Max(a, b) && p.Status == DuplicateProposalStatus.Pending);
        var d = (await h.Duplicates.GetAsync(proposal.Id))!;
        Assert.Contains(d.Conflicts, c => c.Code == "different-national-id");
        Assert.NotEmpty(d.Blockers);
        Assert.False((await h.Duplicates.MergeAsync(await MergeFormAsync(h, proposal.Id, a))).Succeeded);
        await using var db = fx.NewContext();
        Assert.Null((await db.Guardians.SingleAsync(g => g.Id == b)).ArchivedAt);
    }

    [Fact]
    public async Task A_failed_merge_rolls_back_every_step()
    {
        var (proposalId, a, b, _, studentB) = await DuplicatePairAsync();
        using var h = Admin();
        var form = await MergeFormAsync(h, proposalId, a);
        h.Duplicates.AfterMergeStep = step => step == "links" ? throw new InvalidOperationException("simulated failure") : Task.CompletedTask;
        await Assert.ThrowsAnyAsync<Exception>(() => h.Duplicates.MergeAsync(form));

        await using var db = fx.NewContext();
        Assert.Null((await db.Guardians.SingleAsync(g => g.Id == b)).ArchivedAt);
        Assert.Null((await db.Guardians.SingleAsync(g => g.Id == b)).MergedIntoGuardianId);
        Assert.True(await db.StudentGuardians.AnyAsync(l => l.GuardianId == b && l.StudentId == studentB));
        Assert.Equal(DuplicateProposalStatus.Pending, (await db.GuardianDuplicateProposals.SingleAsync(p => p.Id == proposalId)).Status);
    }

    [Fact]
    public async Task An_approved_merge_moves_every_reference_and_leaves_a_pointer_to_the_record_kept()
    {
        var (proposalId, a, b, studentA, studentB) = await DuplicatePairAsync();
        using var h = Admin();
        var form = await MergeFormAsync(h, proposalId, a);
        form.Choices["Occupation"] = "B";
        Ok(await h.Duplicates.MergeAsync(form));

        await using var db = fx.NewContext();
        var absorbed = await db.Guardians.SingleAsync(g => g.Id == b);
        Assert.NotNull(absorbed.ArchivedAt);
        Assert.Equal(a, absorbed.MergedIntoGuardianId);
        Assert.NotNull(absorbed.MergedAt);
        Assert.False(await db.StudentGuardians.AnyAsync(l => l.GuardianId == b));
        Assert.True(await db.StudentGuardians.AnyAsync(l => l.GuardianId == a && l.StudentId == studentA));
        Assert.True(await db.StudentGuardians.AnyAsync(l => l.GuardianId == a && l.StudentId == studentB));
        var p = await db.GuardianDuplicateProposals.SingleAsync(x => x.Id == proposalId);
        Assert.Equal(DuplicateProposalStatus.Merged, p.Status);
        Assert.Equal(a, p.SurvivorGuardianId);
        Assert.False(string.IsNullOrEmpty(p.MergeSummaryJson));
        Assert.True(await db.ModuleActivities.AnyAsync(x => x.RecordId == b || x.RecordId == a));

        // The archived record can no longer be edited.
        using var again = Admin();
        var edit = (await again.Guardians.EditFormAsync(b))!;
        edit.Occupation = "Changed";
        Assert.False((await again.Guardians.SaveAsync(edit)).Succeeded);
    }

    // ------------------------------------------------------------------ documents and students

    [Fact]
    public async Task A_document_follow_up_marks_the_document_pending_without_inventing_a_document()
    {
        var (studentId, _) = await fx.NewStudentAsync(await ClassAsync(7));
        using var h = Admin();
        // A recommended type made for this test (the seeded types are left optional until the school marks them).
        var type = new StudentDocumentType { Name = "Follow-up test " + DbFixture.Unique(), IsRecommended = true, IsActive = true, SortOrder = 900 };
        h.Db.StudentDocumentTypes.Add(type);
        await h.Db.SaveChangesAsync();
        var typeId = type.Id;
        var form = (await h.Documents.FollowUpFormAsync(studentId, typeId))!;
        form.State = DocumentMissingState.Pending;
        form.DueOn = new DateOnly(2026, 12, 20);
        form.MissingReason = "Family will bring it after the holiday.";
        Ok(await h.Documents.SaveFollowUpAsync(form));

        await using var db = fx.NewContext();
        Assert.False(await db.StudentDocuments.AnyAsync(d => d.StudentId == studentId));
        var c = (await StudentCompleteness.ComputeAsync(db, [studentId], default))[studentId];
        Assert.Contains(c.Items, i => i.Area == StudentCompleteness.DocumentArea && i.State == ItemState.Pending && i.Level == CompletenessLevel.Recommended);
        type.IsActive = false; // leave the shared test database's document list as it was for other tests
        await h.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task A_student_with_a_student_affairs_file_is_not_deleted()
    {
        var (studentId, _, _) = await GuardianWithStudentAsync("Keeps File " + DbFixture.Unique());
        using var h = Admin();
        var r = await h.Students.DeleteAsync(studentId);
        Assert.False(r.Succeeded);
        await using var db = fx.NewContext();
        Assert.True(await db.Students.AnyAsync(s => s.Id == studentId));
    }

    // ------------------------------------------------------------------ indicators and pages

    [Fact]
    public async Task Indicators_carry_formula_source_and_null_rule_and_never_guess_unconfigured_values()
    {
        using var h = Admin();
        var page = await h.Indicators.PageAsync();
        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, i =>
        {
            Assert.False(string.IsNullOrWhiteSpace(i.Formula));
            Assert.False(string.IsNullOrWhiteSpace(i.Source));
            Assert.False(string.IsNullOrWhiteSpace(i.NullRule));
            if (i.Value is null) Assert.False(string.IsNullOrWhiteSpace(i.Unavailable));
        });
        var keys = page.Items.Select(i => i.Key).ToHashSet();
        foreach (var k in new[] { "incomplete-records", "missing-documents", "documents-pending", "no-primary", "no-educational", "admissions-pending",
                     "withdrawals-pending", "evidence-pending", "evidence-expired", "follow-ups-open" })
            Assert.Contains(k, keys);
        // Since P1 (2026-12-13) the age reference date defaults to 1 October, the ministry's date (research §3.1), instead of
        // "awaiting policy configuration": the indicator names the date in use and says whether Settings changed it.
        if (!await h.Db.Settings.AnyAsync(s => s.Key == StudentAffairsIndicatorService.AgeReferenceSetting))
            Assert.StartsWith("1 October each year", page.Items.Single(i => i.Key == "age-reference").Unavailable);
        Assert.Equal(FinanceStatusKind.NotConfigured, page.Finance.Kind);
    }

    [Theory]
    [InlineData("/student-affairs/data-quality")]
    [InlineData("/student-affairs/evidence")]
    [InlineData("/student-affairs/evidence?show=all")]
    [InlineData("/student-affairs/guardians/duplicates")]
    [InlineData("/student-affairs/guardians/duplicates?status=Merged")]
    [InlineData("/student-affairs/records?show=noprimary")]
    [InlineData("/student-affairs/records?show=missingdocs")]
    [InlineData("/student-affairs/records?show=followup")]
    public async Task The_new_pages_render(string url)
    {
        var response = await fx.Factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("@Ui.", html);
        Assert.DoesNotContain("Lab", html.Replace("Label", "").Replace("label", "").Replace("Laboratory", ""));
    }

    [Fact]
    public async Task Record_evidence_duplicate_and_settings_pages_show_the_new_sections()
    {
        var (proposalId, a, _, studentA, _) = await DuplicatePairAsync();
        int evidenceId;
        using (var h = Admin())
        {
            var form = (await h.Evidence.FormAsync(a, null))!;
            form.StudentIds = [studentA];
            var saved = await h.Evidence.SaveAsync(form);
            Ok(saved);
            evidenceId = saved.EntityId!.Value;
        }
        var client = fx.Factory.CreateClient();

        var record = await client.GetStringAsync($"/student-affairs/records/{studentA}");
        Assert.Contains("Record completeness", record);
        Assert.Contains("Not configured", record);           // finance placeholder
        Assert.Contains("Legal evidence", record);
        Assert.Contains($"/student-affairs/guardians/link/", record);

        var detail = await client.GetStringAsync($"/student-affairs/evidence/{evidenceId}");
        Assert.Contains("Missing document", detail);         // no copy yet
        Assert.Contains("does not decide legal sufficiency", detail);

        var duplicate = await client.GetStringAsync($"/student-affairs/guardians/duplicates/{proposalId}");
        Assert.Contains("Are these the same person?", duplicate);
        Assert.Contains("name=\"SurvivorId\"", duplicate);

        var settings = await client.GetStringAsync("/student-affairs/settings");
        Assert.Contains("id=\"data-quality\"", settings);

        var docs = await client.GetStringAsync($"/student-affairs/documents/student/{studentA}");
        Assert.Contains("/student-affairs/documents/follow-up/", docs);

        var overview = await client.GetStringAsync("/student-affairs");
        Assert.Contains("Records and follow-up", overview);
    }
}
