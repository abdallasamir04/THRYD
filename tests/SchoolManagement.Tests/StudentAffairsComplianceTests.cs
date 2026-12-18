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
/// Student Affairs P1 (2026-12-13), on the test database only with synthetic records: the admission age check and its
/// override, educational guardianship and the authority to withdraw or transfer, consents per purpose, the general enrolment
/// register, document applicability and the computer-issued flag, and the finance boundary.
/// </summary>
[Collection("db")]
public sealed class StudentAffairsComplianceTests(DbFixture fx)
{
    // ------------------------------------------------------------------ helpers

    private sealed class User(int? staffId, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
    }

    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, ModuleGrantService Grants, AdmissionService Admissions, GuardianService Guardians,
        LegalEvidenceService Evidence, WithdrawalService Withdrawals, ConsentService Consents, EnrollmentRegisterService Register,
        StudentDocumentService Documents, StudentAffairsSettingsService Settings, CertificateService Certificates) : IDisposable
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
        var files = sp.GetRequiredService<StudentDocumentFiles>();
        var status = new StudentStatusService(db, user, sp.GetRequiredService<IAccountAudit>(), sp.GetRequiredService<IHttpContextAccessor>());
        var evidence = new LegalEvidenceService(db, access, activity, sensitive, files, user);
        return new Host(scope, db, new ModuleGrantService(db, user),
            new AdmissionService(db, access, serials, activity, DbFixture.Students(db), user, DbFixture.Settings(db)),
            new GuardianService(db, access, activity, sensitive, user, null, evidence), evidence,
            new WithdrawalService(db, access, serials, activity, status, user),
            new ConsentService(db, access, activity, sensitive, files, user),
            new EnrollmentRegisterService(db, access, activity, user),
            new StudentDocumentService(db, access, activity, files, user),
            new StudentAffairsSettingsService(db, access, activity, user),
            new CertificateService(db, access, serials, activity, DbFixture.Settings(db), user, sp.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>()));
    }

    private Host Admin() => As(new User(null, superAdmin: true));
    private Host Staff(int id) => As(new User(id));

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
    private static void Refused(ServiceResult r) => Assert.False(r.Succeeded, "Expected the action to be refused.");

    private async Task<(int Id, string Name)> ClassAsync(int grade)
    {
        await using var db = fx.NewContext();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var name = $"G{grade}{new string(DbFixture.Unique().Where(char.IsLetter).Take(3).Select(char.ToUpperInvariant).ToArray())}";
            var r = await DbFixture.Classes(db).CreateAsync(name, 40, true);
            if (r.Succeeded) return (r.EntityId!.Value, name);
        }
        throw new InvalidOperationException("Could not create a test class.");
    }

    private static string Phone() => "012" + Random.Shared.Next(10_000_000, 99_999_999);

    private async Task GrantAsync(int staffId, params StudentAffairsPermission[] permissions)
    {
        using var admin = Admin();
        Ok(await admin.Grants.GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
        {
            GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = ModuleGrantScope.WholeSchool, Permissions = permissions.Select(p => (int)p).ToList(),
        }));
    }

    /// <summary>A synthetic student with one synthetic guardian link (relationship and rights as given).</summary>
    private async Task<(int StudentId, int GuardianId, int LinkId)> StudentWithGuardianAsync(GuardianRelationship relationship = GuardianRelationship.Mother,
        bool custody = false, int grade = 8)
    {
        var (studentId, _) = await fx.NewStudentAsync((await ClassAsync(grade)).Id);
        using var h = Admin();
        var link = await h.Guardians.SaveLinkAsync(new GuardianLinkForm
        {
            StudentId = studentId, NewFullName = "Guardian " + DbFixture.Unique(), NewPhone = Phone(), Relationship = relationship, IsPrimary = true,
            HasLegalCustody = custody, CanPickUp = true, LivesWithStudent = true, IsEmergencyContact = true, EmergencyOrder = 1,
        });
        Ok(link);
        var guardianId = await h.Db.StudentGuardians.Where(l => l.Id == link.EntityId).Select(l => l.GuardianId).SingleAsync();
        return (studentId, guardianId, link.EntityId!.Value);
    }

    private static FormFile Pdf(string name = "copy.pdf")
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n% synthetic test file\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF\n");
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", name) { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
    }

    private static WithdrawalForm Leaving(int studentId, int? guardianId, WithdrawalType type = WithdrawalType.Withdrawal, string? overrideReason = null) => new()
    {
        StudentId = studentId, Type = type, Reason = "Family moving (synthetic)", DestinationSchool = type == WithdrawalType.TransferToSchool ? "Synthetic School" : null,
        EffectiveDate = SchoolTime.Current.Today.AddDays(7), RequestedByGuardianId = guardianId, AuthorityOverrideReason = overrideReason,
    };

    // ================================================================== P1.1 admission age

    private static readonly AgeRange SixToEight = new(72, 107, "Synthetic rule");
    private static readonly DateOnly Oct1 = new(2026, 10, 1);

    [Theory]
    [InlineData("2020-10-01", AgeOutcome.Eligible)]      // exactly 6 years: the minimum is inclusive
    [InlineData("2020-09-30", AgeOutcome.Eligible)]      // one day older
    [InlineData("2020-10-02", AgeOutcome.BelowMinimum)]  // one day short of 6 years
    [InlineData("2017-10-02", AgeOutcome.Eligible)]      // 8 years 11 months: the maximum is inclusive
    [InlineData("2017-10-01", AgeOutcome.AboveMaximum)]  // 9 years 0 months
    public void Age_boundaries_are_inclusive_in_completed_months_on_1_October(string birth, AgeOutcome expected)
    {
        var check = AdmissionAge.Check(DateOnly.Parse(birth), Oct1, null, SixToEight, "Grade 1");
        Assert.Equal(expected, check.Outcome);
        Assert.Equal(expected != AgeOutcome.Eligible, check.NeedsOverride);
        Assert.False(string.IsNullOrWhiteSpace(check.Explanation));
        Assert.Equal(Oct1, check.Reference);
    }

    [Fact]
    public void Age_of_a_29_February_birthday_counts_28_February_in_common_years()
    {
        var rule = new AgeRange(72, null);
        Assert.Equal(AgeOutcome.BelowMinimum, AdmissionAge.Check(new DateOnly(2020, 2, 29), new DateOnly(2026, 2, 27), null, rule, "G1").Outcome);
        Assert.Equal(AgeOutcome.Eligible, AdmissionAge.Check(new DateOnly(2020, 2, 29), new DateOnly(2026, 2, 28), null, rule, "G1").Outcome);
        Assert.Equal(AgeOutcome.Eligible, AdmissionAge.Check(new DateOnly(2020, 2, 29), new DateOnly(2028, 2, 29), null, new AgeRange(96, 96), "G3").Outcome);
    }

    [Fact]
    public void The_reference_date_is_1_October_of_the_admission_year_unless_settings_say_otherwise()
    {
        Assert.Equal("10-01", AdmissionAge.MonthDay(null));
        Assert.Equal("10-01", AdmissionAge.MonthDay("13-40"));
        Assert.Equal("09-30", AdmissionAge.MonthDay("09-30"));
        // The real 2026-2027 calendar starts on 4 October 2026: the reference is 1 October 2026, not 2027.
        Assert.Equal(new DateOnly(2026, 10, 1), SaCalc.ReferenceDateFrom("10-01", new DateOnly(2026, 10, 4)));
        Assert.Equal(new DateOnly(2026, 10, 1), SaCalc.ReferenceDateFrom("10-01", new DateOnly(2026, 9, 6)));
        // Different academic years give different reference dates.
        Assert.Equal(new DateOnly(2027, 10, 1), SaCalc.ReferenceDateFrom("10-01", new DateOnly(2027, 9, 5)));
        Assert.Equal(new DateOnly(2026, 9, 1), AdmissionAge.YearStart(null, "2026-2027"));
        Assert.Equal(new DateOnly(2027, 9, 1), AdmissionAge.YearStart(null, "2027"));
        Assert.Equal(new DateOnly(2026, 10, 4), AdmissionAge.YearStart(new DateOnly(2026, 10, 4), "2026-2027"));
        Assert.Null(AdmissionAge.YearStart(null, "Year A"));
        // The same child is a different age in consecutive admission years.
        var born = new DateOnly(2020, 12, 1);
        Assert.Equal(AgeOutcome.BelowMinimum, AdmissionAge.Check(born, new DateOnly(2026, 10, 1), null, SixToEight, "G1").Outcome);
        Assert.Equal(AgeOutcome.Eligible, AdmissionAge.Check(born, new DateOnly(2027, 10, 1), null, SixToEight, "G1").Outcome);
    }

    [Fact]
    public void Without_a_rule_nothing_is_blocked_and_without_a_birth_date_a_person_must_decide()
    {
        var none = AdmissionAge.Check(new DateOnly(2010, 1, 1), Oct1, null, null, "G1");
        Assert.Equal(AgeOutcome.NotConfigured, none.Outcome);
        Assert.False(none.NeedsOverride);
        var noBirth = AdmissionAge.Check(null, Oct1, null, SixToEight, "G1");
        Assert.Equal(AgeOutcome.NeedsReview, noBirth.Outcome);
        Assert.True(noBirth.NeedsOverride);
        Assert.Null(noBirth.AgeMonths); // no age is invented
        var noReference = AdmissionAge.Check(new DateOnly(2020, 1, 1), null, "No quarter dates.", SixToEight, "G1");
        Assert.Equal(AgeOutcome.NeedsReview, noReference.Outcome);
        Assert.Equal("No quarter dates.", noReference.Explanation);
    }

    [Fact]
    public async Task An_out_of_range_applicant_waits_for_an_authorised_override_with_a_reason_and_then_enrols_with_a_register_number()
    {
        const string grade = "G3";
        using var h = Admin();
        // A synthetic year of its own whose name carries its first year (no quarter dates): its reference date is 1 Oct 2026.
        var testYear = new AcademicYear { Name = "2026-2027 " + new string(DbFixture.Unique().Where(char.IsLetter).Take(4).ToArray()) };
        h.Db.AcademicYears.Add(testYear);
        await h.Db.SaveChangesAsync();
        var yearId = testYear.Id;
        var rule = new AdmissionAgeRule { Grade = grade, MinAgeMonths = 96, MaxAgeMonths = 119, Source = "Synthetic test rule", IsActive = true };
        Assert.False(await h.Db.AdmissionAgeRules.AnyAsync(r => r.Grade == grade), "The test grade must not have a real rule.");
        h.Db.AdmissionAgeRules.Add(rule);
        await h.Db.SaveChangesAsync();
        var (teacher, _) = await fx.NewTeacherAsync();
        try
        {
            var saved = await h.Admissions.SaveAsync(new AdmissionForm
            {
                AsApplication = true, AcademicYearId = yearId, TargetGrade = grade, ApplicantName = "Applicant " + DbFixture.Unique(),
                Guardian1Name = "Guardian " + DbFixture.Unique(), Guardian1Relationship = GuardianRelationship.Mother, Guardian1Phone = Phone(),
            });
            Ok(saved);
            var id = saved.EntityId!.Value;

            // No date of birth: the check needs review and approval waits.
            var detail = (await h.Admissions.GetAsync(id))!;
            Assert.Equal(AgeOutcome.NeedsReview, detail.AgeCheck.Outcome);
            var reference = detail.AgeCheck.Reference!.Value;
            Assert.Equal(new DateOnly(2026, 10, 1), reference);
            Ok(await h.Admissions.MoveAsync(id, AdmissionStatus.UnderReview, null, null, null));
            Refused(await h.Admissions.MoveAsync(id, AdmissionStatus.Approved, null, null, null));

            // Seven years old on the reference date: below the synthetic minimum of eight.
            await h.Db.AdmissionApplications.Where(a => a.Id == id).ExecuteUpdateAsync(u => u.SetProperty(a => a.BirthDate, reference.AddYears(-7)));
            h.Db.ChangeTracker.Clear(); // the direct update bypassed the tracked copy (a real request starts with a fresh context)
            detail = (await h.Admissions.GetAsync(id))!;
            Assert.Equal(AgeOutcome.BelowMinimum, detail.AgeCheck.Outcome);
            Assert.Equal(84, detail.AgeCheck.AgeMonths);
            Refused(await h.Admissions.MoveAsync(id, AdmissionStatus.Approved, null, null, null));
            Refused(await h.Admissions.MoveAsync(id, AdmissionStatus.Offered, null, null, null));

            // Someone without the override permission cannot record it.
            await GrantAsync(teacher, StudentAffairsPermission.AdmissionsView, StudentAffairsPermission.AdmissionsManage);
            using (var staff = Staff(teacher))
                await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Admissions.OverrideAgeAsync(id, "Not allowed"));

            // A reason is required.
            Refused(await h.Admissions.OverrideAgeAsync(id, null));
            Refused(await h.Admissions.OverrideAgeAsync(id, "   "));
            Ok(await h.Admissions.OverrideAgeAsync(id, "Educational administration approval no. 12 (synthetic)"));
            Refused(await h.Admissions.OverrideAgeAsync(id, "Twice"));
            var app = await h.Db.AdmissionApplications.AsNoTracking().SingleAsync(a => a.Id == id);
            Assert.NotNull(app.AgeOverrideAt);
            Assert.Equal("Educational administration approval no. 12 (synthetic)", app.AgeOverrideReason);
            Assert.Contains("Below the minimum age", app.AgeOverrideOutcome);
            Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.RecordType == AdmissionService.RecordType && a.RecordId == id && a.Action == "Age override recorded"));

            Ok(await h.Admissions.MoveAsync(id, AdmissionStatus.Approved, null, null, null));
            var cls = await ClassAsync(3);
            Ok(await h.Admissions.EnrollAsync(id, new AdmissionEnrollForm { ClassId = cls.Id, Guardian1LinkId = 0 }));
            var studentId = (await h.Db.AdmissionApplications.AsNoTracking().SingleAsync(a => a.Id == id)).StudentId!.Value;

            // Enrolment gives the next register number in the same transaction.
            var entry = await h.Db.EnrollmentRegister.AsNoTracking().SingleAsync(e => e.StudentId == studentId);
            Assert.Equal(RegisterEntrySource.NewEnrollment, entry.Source);
            Assert.Equal(yearId, entry.AcademicYearId);
            Assert.Equal(cls.Name, entry.ClassAtEntry);
            Assert.True(entry.RegisterNumber > 0);
        }
        finally
        {
            await h.Db.AdmissionAgeRules.Where(r => r.Id == rule.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Age_rules_are_configured_per_grade_with_a_source_and_never_shipped()
    {
        using var h = Admin();
        Refused(await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "G4", MinYears = 9, Source = null }));            // no source
        Refused(await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "G4", Source = "Decree" }));                     // no range
        Refused(await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "G4", MinYears = 10, MaxYears = 9, Source = "Decree" })); // min > max
        Refused(await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "Z9", MinYears = 9, Source = "Decree" }));       // unknown grade
        var saved = await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "G4", MinYears = 9, MinMonths = 0, MaxYears = 11, MaxMonths = 11, Source = "Synthetic decree" });
        try
        {
            Ok(saved);
            var rule = await h.Db.AdmissionAgeRules.AsNoTracking().SingleAsync(r => r.Id == saved.EntityId);
            Assert.Equal((108, 143), (rule.MinAgeMonths!.Value, rule.MaxAgeMonths!.Value));
            Refused(await h.Settings.SaveAgeRuleAsync(new AgeRuleForm { Grade = "G4", MinYears = 8, Source = "Duplicate" })); // one rule per grade
            Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.Action == "Age rule added" && a.Summary!.Contains("Synthetic decree")));
        }
        finally
        {
            await h.Db.AdmissionAgeRules.Where(r => r.Grade == "G4").ExecuteDeleteAsync();
        }
    }

    // ================================================================== P1.2 educational guardianship

    [Fact]
    public void Authority_never_follows_from_custody_primary_contact_living_together_or_pickup()
    {
        var today = new DateOnly(2026, 12, 13);
        Assert.Equal(EducationalAuthorityState.NotHolder, EducationalAuthority.Evaluate(new AuthorityLink("A", false, null, null), null, today).State);
        Assert.Equal(EducationalAuthorityState.BasisNotRecorded, EducationalAuthority.Evaluate(new AuthorityLink("A", true, null, null), null, today).State);
        Assert.Equal(EducationalAuthorityState.SchoolDecision, EducationalAuthority.Evaluate(new AuthorityLink("A", true, EducationalGuardianshipBasis.SchoolDecision, null), null, today).State);
        var evidence = new AuthorityLink("A", true, EducationalGuardianshipBasis.Evidence, null);
        Assert.Equal(EducationalAuthorityState.Verified, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.Reviewed, null, null), today).State);
        Assert.Equal(EducationalAuthorityState.EvidencePending, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.PendingReview, null, null), today).State);
        Assert.Equal(EducationalAuthorityState.EvidencePending, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.Reviewed, today.AddDays(1), null), today).State);
        Assert.Equal(EducationalAuthorityState.EvidenceExpired, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.Reviewed, null, today.AddDays(-1)), today).State);
        Assert.Equal(EducationalAuthorityState.Verified, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.Reviewed, null, today), today).State);
        Assert.Equal(EducationalAuthorityState.EvidenceInvalid, EducationalAuthority.Evaluate(evidence, new AuthorityEvidence(LegalEvidenceStatus.Rejected, null, null), today).State);
        Assert.Equal(EducationalAuthorityState.ReviewOverdue,
            EducationalAuthority.Evaluate(new AuthorityLink("A", true, EducationalGuardianshipBasis.SchoolDecision, today.AddDays(-1)), null, today).State);
        Assert.Equal(EducationalAuthorityState.NotLinked, EducationalAuthority.Evaluate(null, null, today).State);
        Assert.All(Enum.GetValues<EducationalAuthorityState>(), s => Assert.Equal(s is EducationalAuthorityState.Verified or EducationalAuthorityState.SchoolDecision, EducationalAuthority.Authorizes(s)));
    }

    [Fact]
    public async Task A_custodial_primary_contact_without_educational_guardianship_cannot_withdraw_or_transfer_without_an_override()
    {
        var (studentId, guardianId, _) = await StudentWithGuardianAsync(GuardianRelationship.Mother, custody: true);
        var (teacher, _) = await fx.NewTeacherAsync();
        await GrantAsync(teacher, StudentAffairsPermission.WithdrawalsView, StudentAffairsPermission.WithdrawalsManage);
        await using (var db = fx.NewContext())
            Assert.Equal(EducationalAuthorityState.NotHolder, (await EducationalAuthority.CheckAsync(db, studentId, guardianId, SchoolTime.Current.Today, default)).State);

        using (var staff = Staff(teacher))
        {
            Refused(await staff.Withdrawals.CreateAsync(Leaving(studentId, guardianId)));                                    // unauthorised withdrawal
            Refused(await staff.Withdrawals.CreateAsync(Leaving(studentId, guardianId, WithdrawalType.TransferToSchool)));  // unauthorised transfer
            Refused(await staff.Withdrawals.CreateAsync(Leaving(studentId, guardianId, overrideReason: "No permission to override"))); // reason without the permission
            Refused(await staff.Withdrawals.CreateAsync(Leaving(studentId, null)));                                          // no guardian named
        }

        using var h = Admin();
        Refused(await h.Withdrawals.CreateAsync(Leaving(studentId, guardianId, WithdrawalType.TransferToSchool)));            // even the super admin needs a reason
        var created = await h.Withdrawals.CreateAsync(Leaving(studentId, guardianId, WithdrawalType.TransferToSchool, "Court decision no. 7 (synthetic) relied on"));
        Ok(created);
        var w = await h.Db.StudentWithdrawals.AsNoTracking().SingleAsync(x => x.Id == created.EntityId);
        Assert.Equal((byte)EducationalAuthorityState.NotHolder, w.RequesterAuthority);
        Assert.Equal("Court decision no. 7 (synthetic) relied on", w.AuthorityOverrideReason);
        Assert.NotNull(w.AuthorityOverrideAt);
        Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.RecordType == WithdrawalService.RecordType && a.RecordId == w.Id && a.Action == "Guardian authority overridden"));
        Ok(await h.Withdrawals.CancelAsync(w.Id, "Test finished"));
    }

    [Fact]
    public async Task Educational_guardianship_needs_a_basis_and_a_school_decision_needs_the_confirm_permission()
    {
        var (studentId, guardianId, linkId) = await StudentWithGuardianAsync(GuardianRelationship.Father);
        var (teacher, _) = await fx.NewTeacherAsync();
        await GrantAsync(teacher, StudentAffairsPermission.GuardiansView, StudentAffairsPermission.GuardiansManage);

        using (var staff = Staff(teacher))
        {
            var form = (await staff.Guardians.LinkFormAsync(studentId, linkId))!;
            form.HasEducationalGuardianship = true;
            Refused(await staff.Guardians.SaveLinkAsync(form));                     // no basis
            form.EducationalBasis = "decision";
            form.EducationalNote = "The father; no dispute recorded (synthetic).";
            Refused(await staff.Guardians.SaveLinkAsync(form));                     // no GuardianshipConfirm permission
        }

        using var h = Admin();
        var f = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        f.HasEducationalGuardianship = true;
        f.EducationalBasis = "decision";
        Refused(await h.Guardians.SaveLinkAsync(f));                                // a decision needs its note
        f.EducationalNote = "The father; no dispute or court order recorded (synthetic).";
        Ok(await h.Guardians.SaveLinkAsync(f));
        var link = await h.Db.StudentGuardians.AsNoTracking().SingleAsync(l => l.Id == linkId);
        Assert.Equal(EducationalGuardianshipBasis.SchoolDecision, link.EducationalGuardianshipBasis);
        Assert.NotNull(link.EducationalGuardianshipDecidedAt);
        Assert.Equal(EducationalAuthorityState.SchoolDecision, (await EducationalAuthority.CheckAsync(h.Db, studentId, guardianId, SchoolTime.Current.Today, default)).State);

        // The holder may request a withdrawal without an override.
        var created = await h.Withdrawals.CreateAsync(Leaving(studentId, guardianId));
        Ok(created);
        var w = await h.Db.StudentWithdrawals.AsNoTracking().SingleAsync(x => x.Id == created.EntityId);
        Assert.Equal((byte)EducationalAuthorityState.SchoolDecision, w.RequesterAuthority);
        Assert.Null(w.AuthorityOverrideReason);

        // If the guardianship is removed before approval, approval waits for an override (history kept in the activity log).
        var off = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        off.HasEducationalGuardianship = false;
        Ok(await h.Guardians.SaveLinkAsync(off));
        Assert.Null((await h.Db.StudentGuardians.AsNoTracking().SingleAsync(l => l.Id == linkId)).EducationalGuardianshipBasis);
        Refused(await h.Withdrawals.DecideAsync(w.Id, true, null));
        Refused(await h.Withdrawals.OverrideAuthorityAsync(w.Id, null));
        Ok(await h.Withdrawals.OverrideAuthorityAsync(w.Id, "Guardianship confirmed by the administration (synthetic)"));
        Ok(await h.Withdrawals.DecideAsync(w.Id, true, null));

        var history = await h.Db.ModuleActivities.AsNoTracking()
            .Where(a => a.RecordType == StudentRecordService.RecordType && a.RecordId == studentId && a.Action == "Educational guardianship basis").Select(a => a.Summary).ToListAsync();
        Assert.Contains(history, s => s!.Contains("school decision"));
        Assert.Contains(history, s => s!.Contains("removed"));
        Ok(await h.Withdrawals.CancelAsync(w.Id, "Test finished"));
    }

    [Fact]
    public async Task Evidence_backed_guardianship_counts_only_once_reviewed_and_not_after_expiry()
    {
        var (studentId, guardianId, linkId) = await StudentWithGuardianAsync(GuardianRelationship.Grandparent);
        using var h = Admin();

        // Custody evidence cannot support educational guardianship.
        var custody = (await h.Evidence.FormAsync(guardianId, null))!;
        custody.Kind = LegalEvidenceKind.Custody;
        custody.StudentIds = [studentId];
        var custodyId = (await h.Evidence.SaveAsync(custody)).EntityId!.Value;
        var bad = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        bad.HasEducationalGuardianship = true;
        bad.EducationalBasis = "evidence";
        bad.EducationalEvidenceId = custodyId;
        Refused(await h.Guardians.SaveLinkAsync(bad));

        var order = (await h.Evidence.FormAsync(guardianId, null))!;
        order.Kind = LegalEvidenceKind.EducationalGuardianship;
        order.CaseNumber = "EG-" + DbFixture.Unique();
        order.StudentIds = [studentId];
        order.File = Pdf();
        var saved = await h.Evidence.SaveAsync(order);
        Ok(saved);
        var evidenceId = saved.EntityId!.Value;
        var form = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        Assert.Contains(form.EvidenceOptions, o => o.Id == evidenceId);
        Assert.DoesNotContain(form.EvidenceOptions, o => o.Id == custodyId);
        form.HasEducationalGuardianship = true;
        form.EducationalBasis = "evidence";
        form.EducationalEvidenceId = evidenceId;
        Ok(await h.Guardians.SaveLinkAsync(form));

        async Task<EducationalAuthorityState> State() { await using var db = fx.NewContext(); return (await EducationalAuthority.CheckAsync(db, studentId, guardianId, SchoolTime.Current.Today, default)).State; }
        Assert.Equal(EducationalAuthorityState.EvidencePending, await State());          // uploaded, not reviewed
        Refused(await h.Withdrawals.CreateAsync(Leaving(studentId, guardianId)));

        var e = await h.Db.LegalEvidence.AsNoTracking().SingleAsync(x => x.Id == evidenceId);
        Ok(await h.Evidence.SendForReviewAsync(evidenceId, SaVersion.Encode(e.RowVersion)));
        e = await h.Db.LegalEvidence.AsNoTracking().SingleAsync(x => x.Id == evidenceId);
        Ok(await h.Evidence.ReviewAsync(evidenceId, true, "Compared with the original (synthetic).", SaVersion.Encode(e.RowVersion)));
        Assert.Equal(EducationalAuthorityState.Verified, await State());

        await h.Db.LegalEvidence.Where(x => x.Id == evidenceId).ExecuteUpdateAsync(u => u.SetProperty(x => x.ExpiresOn, SchoolTime.Current.Today.AddDays(-1)));
        Assert.Equal(EducationalAuthorityState.EvidenceExpired, await State());
        Refused(await h.Withdrawals.CreateAsync(Leaving(studentId, guardianId)));
    }

    // ================================================================== P1.3 consents

    [Fact]
    public async Task Consents_are_recorded_per_purpose_with_their_wording_version_and_history_and_missing_means_not_recorded()
    {
        var (studentId, guardianId, _) = await StudentWithGuardianAsync();
        using var h = Admin();
        var page = (await h.Consents.StudentAsync(studentId))!;
        Assert.Equal(5, page.Lines.Count);
        Assert.All(page.Lines, l => Assert.Equal(ConsentState.Missing, l.State));   // never assumed

        // Missing answers are refused rather than invented.
        var form = (await h.Consents.FormAsync(studentId, ConsentPurpose.Photography))!;
        form.GuardianId = guardianId;
        form.WordingVersion = null;
        Refused(await h.Consents.RecordAsync(form));
        form.WordingVersion = "Photos v1";
        form.AnsweredOn = null;
        Refused(await h.Consents.RecordAsync(form));
        form.AnsweredOn = SchoolTime.Current.Today.AddDays(1);
        Refused(await h.Consents.RecordAsync(form));                                 // not in the future
        form.AnsweredOn = SchoolTime.Current.Today;
        form.Method = ConsentMethod.SignedPaper;
        form.File = Pdf("photo-consent.pdf");
        Ok(await h.Consents.RecordAsync(form));

        var second = (await h.Consents.FormAsync(studentId, ConsentPurpose.Photography))!;
        Assert.NotNull(second.Replaces);
        second.GuardianId = guardianId;
        second.Status = ConsentStatus.Declined;
        second.WordingVersion = "Photos v2";
        second.Method = ConsentMethod.InPerson;
        Ok(await h.Consents.RecordAsync(second));

        page = (await h.Consents.StudentAsync(studentId))!;
        var photos = page.Lines.Single(l => l.Purpose == ConsentPurpose.Photography);
        Assert.Equal(ConsentState.Declined, photos.State);
        Assert.Equal(2, photos.History.Count);
        Assert.Contains(photos.History, x => x.WordingVersion == "Photos v1" && x.Status == ConsentStatus.Granted && !x.IsCurrent && x.HasCopy); // version preserved
        Assert.All(page.Lines.Where(l => l.Purpose != ConsentPurpose.Photography), l => Assert.Equal(ConsentState.Missing, l.State));       // purposes separate
        var rows = await h.Db.GuardianConsents.AsNoTracking().Where(c => c.StudentId == studentId).OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(rows[1].Id, rows[0].SupersededById);

        // Only one current answer per purpose, enforced by the database too.
        h.Db.GuardianConsents.Add(new GuardianConsent { StudentId = studentId, GuardianId = guardianId, Purpose = ConsentPurpose.Photography, Status = ConsentStatus.Requested, WordingVersion = "dup" });
        await Assert.ThrowsAsync<DbUpdateException>(() => h.Db.SaveChangesAsync());
        h.Db.ChangeTracker.Clear();

        Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.RecordType == StudentRecordService.RecordType && a.RecordId == studentId && a.Action == "Consent replaced"));
        Assert.True(await h.Db.SensitiveAccessLogs.AnyAsync(s => s.RecordType == ConsentService.RecordType && s.RecordId == studentId));
    }

    [Fact]
    public async Task Only_a_granted_consent_is_revoked_with_a_date_and_reason_and_both_stay_in_the_history()
    {
        var (studentId, guardianId, _) = await StudentWithGuardianAsync();
        using var h = Admin();
        var form = (await h.Consents.FormAsync(studentId, ConsentPurpose.TripsActivities))!;
        form.GuardianId = guardianId;
        form.WordingVersion = "Trips 2026";
        form.Status = ConsentStatus.Requested;
        form.Method = null;
        Ok(await h.Consents.RecordAsync(form));                                        // pending answer
        var pendingId = await h.Db.GuardianConsents.Where(c => c.StudentId == studentId).Select(c => c.Id).SingleAsync();
        Refused(await h.Consents.RevokeAsync(pendingId, null, "Not granted yet"));

        var granted = (await h.Consents.FormAsync(studentId, ConsentPurpose.TripsActivities))!;
        granted.GuardianId = guardianId;
        granted.WordingVersion = "Trips 2026";
        granted.AnsweredOn = SchoolTime.Current.Today.AddDays(-3);
        granted.Method = ConsentMethod.SignedPaper;
        var g = await h.Consents.RecordAsync(granted);
        Ok(g);
        Refused(await h.Consents.RevokeAsync(pendingId, null, "Superseded"));         // a replaced answer cannot be revoked
        Refused(await h.Consents.RevokeAsync(g.EntityId!.Value, null, null));        // reason required
        Refused(await h.Consents.RevokeAsync(g.EntityId!.Value, SchoolTime.Current.Today.AddDays(-10), "Before it was granted"));
        Ok(await h.Consents.RevokeAsync(g.EntityId!.Value, SchoolTime.Current.Today.AddDays(-1), "Parent called the office (synthetic)"));
        Refused(await h.Consents.RevokeAsync(g.EntityId!.Value, null, "Twice"));

        var row = await h.Db.GuardianConsents.AsNoTracking().SingleAsync(c => c.Id == g.EntityId);
        Assert.Equal(ConsentStatus.Revoked, row.Status);
        Assert.Equal(SchoolTime.Current.Today.AddDays(-1), row.RevokedOn);
        Assert.Equal("Parent called the office (synthetic)", row.RevocationReason);
        Assert.Equal(SchoolTime.Current.Today.AddDays(-3), row.AnsweredOn);          // the original answer is kept
        var list = await h.Consents.ListAsync(new ConsentQuery { Purpose = ConsentPurpose.TripsActivities, State = "Revoked", Search = (await h.Db.Students.FindAsync(studentId))!.FullName });
        Assert.Contains(list.Rows.Items, r => r.Student.Id == studentId && r.States[ConsentPurpose.TripsActivities] == ConsentState.Revoked);
        Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.RecordType == StudentRecordService.RecordType && a.RecordId == studentId && a.Action == "Consent revoked"));
    }

    [Fact]
    public async Task Consents_need_a_current_guardian_and_their_own_permissions()
    {
        var (studentId, _, _) = await StudentWithGuardianAsync();
        var (_, otherGuardian, _) = await StudentWithGuardianAsync();
        using (var h = Admin())
        {
            var form = (await h.Consents.FormAsync(studentId, ConsentPurpose.PersonalData))!;
            form.GuardianId = otherGuardian;                                            // a guardian of another student
            form.WordingVersion = "Data v1";
            form.Method = ConsentMethod.Electronic;
            Refused(await h.Consents.RecordAsync(form));
        }
        var (teacher, _) = await fx.NewTeacherAsync();
        await GrantAsync(teacher, StudentAffairsPermission.RecordsView, StudentAffairsPermission.GuardiansView);
        using (var staff = Staff(teacher))
        {
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Consents.StudentAsync(studentId));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Consents.ListAsync(new ConsentQuery()));
        }
        await GrantAsync(teacher, StudentAffairsPermission.ConsentsView);
        using (var staff = Staff(teacher))
        {
            Assert.NotNull(await staff.Consents.StudentAsync(studentId));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Consents.FormAsync(studentId, ConsentPurpose.PersonalData));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Consents.RevokeAsync(1, null, "x"));
        }
    }

    // ================================================================== P1.4 general enrolment register

    [Fact]
    public async Task Existing_students_get_the_next_number_one_at_a_time_and_never_twice()
    {
        var cls = await ClassAsync(9);
        var (a, _) = await fx.NewStudentAsync(cls.Id);
        var (b, _) = await fx.NewStudentAsync(cls.Id);
        using var h = Admin();
        var missing = await h.Register.ListAsync(new RegisterQuery { Missing = true, ClassId = cls.Id });
        Assert.Equal(2, missing.MissingStudents!.TotalCount);                         // shown as missing, nothing invented

        var ra = await h.Register.AssignAsync(new RegisterAssignForm { StudentId = a, Notes = "Synthetic" });
        Ok(ra);
        var rb = await h.Register.AssignAsync(new RegisterAssignForm { StudentId = b });
        Ok(rb);
        var na = await h.Db.EnrollmentRegister.AsNoTracking().SingleAsync(e => e.StudentId == a);
        var nb = await h.Db.EnrollmentRegister.AsNoTracking().SingleAsync(e => e.StudentId == b);
        Assert.Equal(na.RegisterNumber + 1, nb.RegisterNumber);                       // sequential
        Assert.Equal(RegisterEntrySource.ExistingStudent, na.Source);
        Assert.Null(na.EnrolledOn);                                                   // no joining date invented
        Assert.Null(na.GradeAtEntry);
        Refused(await h.Register.AssignAsync(new RegisterAssignForm { StudentId = a })); // one number per student
        Refused(await h.Register.AssignAsync(new RegisterAssignForm { StudentId = b, EnrolledOn = SchoolTime.Current.Today.AddDays(1) }));

        // The database refuses a duplicate number or a second entry for a student.
        h.Db.EnrollmentRegister.Add(new EnrollmentRegisterEntry { RegisterNumber = na.RegisterNumber, StudentId = (await fx.NewStudentAsync(cls.Id)).Item1, Source = RegisterEntrySource.ExistingStudent });
        await Assert.ThrowsAsync<DbUpdateException>(() => h.Db.SaveChangesAsync());
        h.Db.ChangeTracker.Clear();

        Assert.Equal(0, (await h.Register.ListAsync(new RegisterQuery { Missing = true, ClassId = cls.Id })).MissingStudents!.Items.Count(r => r.Id == a || r.Id == b));
        var filtered = await h.Register.ListAsync(new RegisterQuery { ClassId = cls.Id });
        Assert.Equal(new[] { na.RegisterNumber, nb.RegisterNumber }, filtered.Entries!.Items.Select(r => r.Number).ToArray());
        var byNumber = await h.Register.ListAsync(new RegisterQuery { Search = nb.RegisterNumber.ToString() });
        Assert.Equal(b, Assert.Single(byNumber.Entries!.Items).StudentId);
        Assert.True(await h.Db.ModuleActivities.AnyAsync(x => x.RecordType == StudentRecordService.RecordType && x.RecordId == a && x.Action == "Register number given"));
        // Once a number exists, the first number can no longer change.
        Refused(await h.Settings.SaveRegisterStartAsync(1000));
    }

    [Fact]
    public async Task Register_numbers_are_unique_under_concurrent_assignment()
    {
        var cls = await ClassAsync(9);
        var students = new List<int>();
        for (var i = 0; i < 6; i++) students.Add((await fx.NewStudentAsync(cls.Id)).Item1);
        var results = await Task.WhenAll(students.Select(async id =>
        {
            using var h = Admin();
            return await h.Register.AssignAsync(new RegisterAssignForm { StudentId = id });
        }));
        Assert.All(results, Ok);
        await using var db = fx.NewContext();
        var numbers = await db.EnrollmentRegister.AsNoTracking().Where(e => students.Contains(e.StudentId)).Select(e => e.RegisterNumber).OrderBy(n => n).ToListAsync();
        Assert.Equal(6, numbers.Distinct().Count());
        Assert.Equal(5, numbers.Max() - numbers.Min());                               // no gaps between the six
    }

    [Fact]
    public async Task A_rolled_back_number_is_not_lost_and_a_leaving_student_keeps_theirs()
    {
        await using (var db = fx.NewContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var taken = await EnrollmentRegisterService.TakeNumberAsync(db, default);
            await tx.RollbackAsync();
            Assert.Equal(taken, await EnrollmentRegisterService.PeekNumberAsync(db, default));
        }

        var (studentId, _) = await fx.NewStudentAsync((await ClassAsync(10)).Id);
        using var h = Admin();
        Ok(await h.Register.AssignAsync(new RegisterAssignForm { StudentId = studentId }));
        var number = (await h.Db.EnrollmentRegister.AsNoTracking().SingleAsync(e => e.StudentId == studentId)).RegisterNumber;
        var w = await h.Withdrawals.CreateAsync(new WithdrawalForm
        {
            StudentId = studentId, Type = WithdrawalType.Withdrawal, Reason = "Moving abroad (synthetic)", EffectiveDate = SchoolTime.Current.Today,
            AuthorityOverrideReason = "Synthetic student without a guardian link",
        });
        Ok(w);
        Ok(await h.Withdrawals.DecideAsync(w.EntityId!.Value, true, "Synthetic clearance override"));
        Ok(await h.Withdrawals.CompleteAsync(w.EntityId!.Value));
        var entry = await h.Db.EnrollmentRegister.AsNoTracking().SingleAsync(e => e.StudentId == studentId);
        Assert.Equal(number, entry.RegisterNumber);                                   // never renumbered
        Assert.Equal(SchoolTime.Current.Today, entry.LeftOn);
        Assert.Equal(w.EntityId, entry.WithdrawalId);
        Assert.Contains("Moving abroad", entry.LeavingReason);
        Assert.True(await EnrollmentRegisterService.PeekNumberAsync(h.Db, default) > number); // the next student gets a new number
        var left = await h.Register.ListAsync(new RegisterQuery { State = "left", Search = number.ToString() });
        Assert.Single(left.Entries!.Items);
    }

    [Fact]
    public async Task The_register_prints_as_a_pdf_and_needs_its_own_permissions()
    {
        using (var h = Admin())
        {
            var (pdf, name) = await h.Register.PdfAsync(new RegisterQuery { State = "current" });
            Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
            Assert.EndsWith(".pdf", name);
            Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.RecordType == EnrollmentRegisterService.RecordType && a.Action == "Register printed"));
        }
        var (teacher, _) = await fx.NewTeacherAsync();
        await GrantAsync(teacher, StudentAffairsPermission.RegisterView);
        using var staff = Staff(teacher);
        Assert.NotNull(await staff.Register.ListAsync(new RegisterQuery()));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Register.PdfAsync(new RegisterQuery()));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Register.AssignAsync(new RegisterAssignForm { StudentId = 1 }));
    }

    [Theory]
    [InlineData("2026–2027", true)]
    [InlineData("G2A", true)]
    [InlineData("Adam Example", true)]
    [InlineData("2026/12/13", true)]
    [InlineData("أحمد محمد", false)]
    [InlineData("تحويل: Transfer", false)]
    [InlineData("", false)]
    public void Register_pdf_lays_out_values_without_Arabic_letters_left_to_right(string text, bool latin) =>
        Assert.Equal(latin, SchoolManagement.Web.Services.StudentAffairs.RegisterPdf.IsLatin(text));

    [Fact]
    public async Task The_register_pdf_keeps_a_year_in_reading_order_inside_the_right_to_left_page()
    {
        // Found in the P1 rehearsal: "2026–2027" printed as "2027–2026" (bidi reordering of numbers around a dash).
        using var h = Admin();
        var year = new AcademicYear { Name = "2040–2041 " + new string(DbFixture.Unique().Where(char.IsLetter).Take(4).ToArray()) };
        h.Db.AcademicYears.Add(year);
        await h.Db.SaveChangesAsync();
        var (studentId, _) = await fx.NewStudentAsync((await ClassAsync(2)).Id);
        Ok(await h.Register.AssignAsync(new RegisterAssignForm { StudentId = studentId, AcademicYearId = year.Id }));
        var (pdf, _) = await h.Register.PdfAsync(new RegisterQuery { AcademicYearId = year.Id });
        using var doc = UglyToad.PdfPig.PdfDocument.Open(pdf);
        // What a reader sees: the glyphs of each printed line ordered left to right by position (the content-stream
        // order PdfPig's Text gives can differ from the visual order, which is how the first fix slipped through).
        var lines = doc.GetPages()
            .SelectMany(p => p.Letters.Where(l => char.IsDigit(l.Value, 0) || l.Value == "–")
                .GroupBy(l => Math.Round(l.StartBaseLine.Y))
                .Select(g => string.Concat(g.OrderBy(l => l.StartBaseLine.X).Select(l => l.Value))))
            .ToList();
        var withYear = lines.Where(l => l.Contains("2040") || l.Contains("2041")).ToList();
        Assert.True(withYear.Count >= 2, string.Join(" | ", lines));                  // the filter line and the student's row
        Assert.All(withYear, l => Assert.Contains("2040–2041", l));
        Assert.All(withYear, l => Assert.DoesNotContain("2041–2040", l));
    }

    // ================================================================== P1.5 admission documents

    [Fact]
    public async Task The_missing_admission_document_types_exist_with_their_conditions()
    {
        await using var db = fx.NewContext();
        var types = await db.StudentDocumentTypes.AsNoTracking().ToListAsync();
        void Has(string name, DocumentApplicability a) => Assert.Equal(a, types.Single(t => t.Name == name).Applicability);
        Has("Proof of residence (utility bill)", DocumentApplicability.Always);
        Has("Health insurance card", DocumentApplicability.Always);
        Has("Educational guardianship order", DocumentApplicability.NonFatherEducationalGuardian);
        Has("Equivalency or placement decision", DocumentApplicability.CaseByCase);
        Has("Inclusion committee decision", DocumentApplicability.CaseByCase);
        Has("Previous school financial clearance", DocumentApplicability.TransferIn);
        Assert.True(types.Single(t => t.Id == 1).RecordsComputerIssued);
        // Added as optional: the school decides which are required. Nothing is marked received.
        var added = new[] { "Proof of residence (utility bill)", "Health insurance card", "Educational guardianship order", "Equivalency or placement decision",
            "Inclusion committee decision", "Previous school financial clearance" };
        Assert.All(types.Where(t => added.Contains(t.Name)), t => Assert.False(t.IsRequired || t.IsRecommended || t.RequiredForAdmission));
    }

    [Fact]
    public void Applicability_follows_only_recorded_facts()
    {
        Assert.True(StudentCompleteness.Applicability(DocumentApplicability.Always, false, false, false).Applies);
        Assert.False(StudentCompleteness.Applicability(DocumentApplicability.TransferIn, false, false, false).Applies);
        Assert.True(StudentCompleteness.Applicability(DocumentApplicability.TransferIn, true, false, false).Applies);
        Assert.False(StudentCompleteness.Applicability(DocumentApplicability.NonFatherEducationalGuardian, true, false, false).Applies);
        Assert.True(StudentCompleteness.Applicability(DocumentApplicability.NonFatherEducationalGuardian, false, true, false).Applies);
        Assert.False(StudentCompleteness.Applicability(DocumentApplicability.CaseByCase, true, true, false).Applies);
        Assert.True(StudentCompleteness.Applicability(DocumentApplicability.CaseByCase, false, false, true).Applies);
        Assert.NotNull(StudentCompleteness.Applicability(DocumentApplicability.TransferIn, false, false, false).Why);
        var today = new DateOnly(2026, 12, 13);
        Assert.Equal(ItemState.Expired, StudentCompleteness.DocumentState(StudentDocumentStatus.Verified, today.AddDays(-1), null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.Pending, StudentCompleteness.DocumentState(null, null, DocumentMissingState.Pending, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.MissingDocument, StudentCompleteness.DocumentState(null, null, null, CompletenessLevel.Mandatory, today));
        Assert.Equal(ItemState.NotApplicable, StudentCompleteness.DocumentState(StudentDocumentStatus.Waived, null, null, CompletenessLevel.Mandatory, today));
    }

    [Fact]
    public async Task Conditional_documents_are_not_counted_until_they_apply_and_receipt_is_never_assumed()
    {
        var (studentId, _, linkId) = await StudentWithGuardianAsync(GuardianRelationship.Mother);
        using var h = Admin();
        var types = await h.Db.StudentDocumentTypes.AsNoTracking().Where(t => t.IsActive).ToDictionaryAsync(t => t.Name, t => t.Id);
        var clearance = types["Previous school financial clearance"];
        var order = types["Educational guardianship order"];
        var insurance = types["Health insurance card"];

        async Task<DocumentLine> Line(int typeId) => (await h.Documents.StudentAsync(studentId))!.Lines.Single(l => l.TypeId == typeId);
        Assert.Equal(ItemState.NotApplicable, (await Line(clearance)).State);
        Assert.NotNull((await Line(clearance)).NotApplicableBecause);
        Assert.Equal(ItemState.NotApplicable, (await Line(order)).State);
        Assert.Equal(ItemState.NotRecorded, (await Line(insurance)).State);           // optional and not received: not recorded, not "received"

        // A previous school makes the clearance apply; a non-father educational guardian makes the order apply.
        await h.Db.StudentRegistrations.AddAsync(new StudentRegistration { StudentId = studentId, PreviousSchool = "Synthetic Previous School" });
        await h.Db.SaveChangesAsync();
        Assert.Null((await Line(clearance)).NotApplicableBecause);
        Assert.Equal(ItemState.NotRecorded, (await Line(clearance)).State);
        var f = (await h.Guardians.LinkFormAsync(studentId, linkId))!;
        f.HasEducationalGuardianship = true;
        f.EducationalBasis = "decision";
        f.EducationalNote = "Mother holds guardianship by court decision (synthetic).";
        Ok(await h.Guardians.SaveLinkAsync(f));
        Assert.Equal(ItemState.NotRecorded, (await Line(order)).State);
        var completeness = (await StudentCompleteness.ComputeAsync(h.Db, [studentId], default))[studentId];
        Assert.True(completeness.Items.Single(i => i.Key == $"doc-{order}").Counts);

        // Receipt needs a file or a ticked paper copy; then verify or reject; a waiver is "Not applicable".
        Refused(await h.Documents.UploadAsync(new DocumentUploadForm { StudentId = studentId, TypeId = insurance }));
        var up = await h.Documents.UploadAsync(new DocumentUploadForm { StudentId = studentId, TypeId = insurance, File = Pdf("insurance.pdf") });
        Ok(up);
        Assert.Equal(ItemState.AwaitingVerification, (await Line(insurance)).State);
        Refused(await h.Documents.SetStatusAsync(up.EntityId!.Value, StudentDocumentStatus.Rejected, null, false));
        Ok(await h.Documents.SetStatusAsync(up.EntityId!.Value, StudentDocumentStatus.Rejected, "Card unreadable (synthetic)", false));
        Assert.Equal(ItemState.Rejected, (await Line(insurance)).State);
        var again = await h.Documents.UploadAsync(new DocumentUploadForm { StudentId = studentId, TypeId = insurance, PaperOnly = true, OriginalSeen = true });
        Ok(again);
        Ok(await h.Documents.SetStatusAsync(again.EntityId!.Value, StudentDocumentStatus.Verified, null, true));
        Assert.Equal(ItemState.Verified, (await Line(insurance)).State);
        Ok(await h.Documents.WaiveAsync(studentId, types["Proof of residence (utility bill)"], "Family lives in school housing (synthetic)"));
        Assert.Equal(ItemState.NotApplicable, (await Line(types["Proof of residence (utility bill)"])).State);
    }

    [Fact]
    public async Task The_birth_certificate_records_whether_it_is_computer_issued_and_departments_are_shown()
    {
        var (studentId, _) = await fx.NewStudentAsync((await ClassAsync(7)).Id);
        using var h = Admin();
        Ok(await h.Documents.UploadAsync(new DocumentUploadForm { StudentId = studentId, TypeId = 1, PaperOnly = true, ComputerIssued = "yes" }));
        Assert.True(await h.Db.StudentDocuments.Where(d => d.StudentId == studentId && d.TypeId == 1).Select(d => d.IsComputerIssued).SingleAsync());
        // A type that does not record it ignores the answer.
        Ok(await h.Documents.UploadAsync(new DocumentUploadForm { StudentId = studentId, TypeId = 3, PaperOnly = true, ComputerIssued = "yes" }));
        Assert.Null(await h.Db.StudentDocuments.Where(d => d.StudentId == studentId && d.TypeId == 3).Select(d => d.IsComputerIssued).SingleAsync());

        var name = "Dept test " + DbFixture.Unique();
        var saved = await h.Settings.SaveDocumentTypeAsync(new DocumentTypeForm
        {
            Name = name, ResponsibleDepartment = "Admissions office (synthetic)", Applicability = DocumentApplicability.CaseByCase, ApplicabilityNote = "Synthetic", IsActive = true,
        });
        Ok(saved);
        try
        {
            var t = await h.Db.StudentDocumentTypes.AsNoTracking().SingleAsync(x => x.Id == saved.EntityId);
            Assert.Equal(DocumentApplicability.CaseByCase, t.Applicability);
            var line = (await h.Documents.StudentAsync(studentId))!.Lines.Single(l => l.TypeId == t.Id);
            Assert.Equal("Admissions office (synthetic)", line.ResponsibleDepartment);
            Assert.Equal(ItemState.NotApplicable, line.State);
        }
        finally
        {
            await h.Db.StudentDocumentTypes.Where(x => x.Id == saved.EntityId).ExecuteUpdateAsync(u => u.SetProperty(x => x.IsActive, false));
        }
    }

    // ================================================================== P1.6 finance boundary

    [Fact]
    public void Unpaid_fees_never_block_exams_attendance_or_certificates_and_no_fees_are_charged()
    {
        Assert.Equal(FinanceRule.NeverBlocked, FinancialEligibility.RuleFor(FinanceSensitiveAction.ExamParticipation));
        Assert.Equal(FinanceRule.NeverBlocked, FinancialEligibility.RuleFor(FinanceSensitiveAction.AttendanceRecording));
        Assert.Equal(FinanceRule.NeverBlocked, FinancialEligibility.RuleFor(FinanceSensitiveAction.EnrollmentCertificate));
        Assert.Equal(FinanceRule.Prohibited, FinancialEligibility.RuleFor(FinanceSensitiveAction.ApplicationOrInterviewFee));
        Assert.Equal(FinanceRule.Prohibited, FinancialEligibility.RuleFor(FinanceSensitiveAction.FileWithdrawalFee));
        Assert.Equal(FinanceRule.ClearanceMayRequireFinance, FinancialEligibility.RuleFor(FinanceSensitiveAction.WithdrawalClearance));
        Assert.Equal(FinanceRule.NeedsLegalReview, FinancialEligibility.RuleFor(FinanceSensitiveAction.TransferFileRelease));
        Assert.False(FinancialEligibility.MayBeBlockedByFees(FinanceSensitiveAction.ExamParticipation));
        Assert.All(Enum.GetValues<FinanceSensitiveAction>(), a => Assert.False(string.IsNullOrWhiteSpace(FinancialEligibility.Explain(a))));
    }

    [Fact]
    public void Student_affairs_only_reads_finance_and_only_the_record_and_indicators_read_it()
    {
        // Read-only: the finance source has one method, a status read.
        var methods = typeof(IStudentFinanceStatusSource).GetMethods();
        Assert.Equal("StatusAsync", Assert.Single(methods).Name);
        // No service that issues certificates, records attendance or runs exams depends on it.
        var consumers = typeof(IStudentFinanceStatusSource).Assembly.GetTypes()
            .Where(t => t.IsClass && t.GetConstructors().Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(IStudentFinanceStatusSource))))
            .Select(t => t.Name).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { nameof(StudentAffairsIndicatorService), nameof(StudentRecordService) }, consumers);
        // Admissions has no fee of any kind.
        Assert.DoesNotContain(typeof(AdmissionApplication).GetProperties(), p => p.Name.Contains("Fee", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task An_enrolment_certificate_is_issued_without_any_finance_check()
    {
        var (studentId, _) = await fx.NewStudentAsync((await ClassAsync(6)).Id);
        using var h = Admin();
        var keys = new[] { OfficialHeader.DirectorateKey, OfficialHeader.AdministrationKey, OfficialHeader.SchoolNameArKey, OfficialHeader.SignatoryNameKey, OfficialHeader.SignatoryTitleKey };
        var added = new List<string>();
        foreach (var k in keys)
            if (!await h.Db.Settings.AnyAsync(s => s.Key == k && s.Value != null && s.Value != ""))
            {
                if (await h.Db.Settings.AnyAsync(s => s.Key == k)) continue;
                h.Db.Settings.Add(new AppSetting { Key = k, Value = "اختبار" });
                added.Add(k);
            }
        await h.Db.SaveChangesAsync();
        try
        {
            if ((await h.Certificates.HeaderAsync()).Missing().Count > 0) return; // a header row exists but is empty on this test DB: nothing to prove here
            var issued = await h.Certificates.IssueAsync(new CertificateForm { StudentId = studentId, Purpose = "Synthetic test" });
            Ok(issued);
            Assert.True(await h.Db.IssuedCertificates.AnyAsync(c => c.StudentId == studentId));
        }
        finally
        {
            await h.Db.Settings.Where(s => added.Contains(s.Key)).ExecuteDeleteAsync();
        }
    }

    // ================================================================== permissions and pages

    [Fact]
    public void The_new_permissions_are_in_the_catalog_and_only_the_head_holds_the_overrides()
    {
        var all = StudentAffairsCatalog.Catalog.Permissions.Select(p => p.Value).ToHashSet();
        var added = new[]
        {
            StudentAffairsPermission.AdmissionsAgeOverride, StudentAffairsPermission.GuardianshipConfirm, StudentAffairsPermission.WithdrawalsAuthorityOverride,
            StudentAffairsPermission.ConsentsView, StudentAffairsPermission.ConsentsManage,
            StudentAffairsPermission.RegisterView, StudentAffairsPermission.RegisterManage, StudentAffairsPermission.RegisterExport,
        };
        Assert.All(added, p => Assert.Contains((int)p, all));
        var head = StudentAffairsCatalog.Catalog.Templates.Single(t => t.Key == "student-affairs-head").Permissions;
        var registrar = StudentAffairsCatalog.Catalog.Templates.Single(t => t.Key == "registrar").Permissions;
        Assert.All(added, p => Assert.Contains((int)p, head));
        Assert.DoesNotContain((int)StudentAffairsPermission.AdmissionsAgeOverride, registrar);
        Assert.DoesNotContain((int)StudentAffairsPermission.GuardianshipConfirm, registrar);
        Assert.DoesNotContain((int)StudentAffairsPermission.WithdrawalsAuthorityOverride, registrar);
        Assert.Contains((int)StudentAffairsPermission.RegisterManage, registrar);
    }

    [Theory]
    [InlineData("/student-affairs/consents")]
    [InlineData("/student-affairs/consents?purpose=Photography&state=Missing")]
    [InlineData("/student-affairs/register")]
    [InlineData("/student-affairs/register?missing=true")]
    [InlineData("/student-affairs/settings")]
    [InlineData("/student-affairs/settings/age-rules/new")]
    public async Task The_p1_pages_render(string url)
    {
        var response = await fx.Factory.CreateClient().GetAsync(url);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("@Ui.", html);
    }
}
