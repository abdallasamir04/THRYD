using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Data.Migrations;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1b on the isolated test database with synthetic records only: health profiles and conditions
/// (created on first record, encrypted clinical fields, history, consent gating, the notice never naming the condition),
/// clinic consents (purposes 6–7, 8 refused, scopes, validity, supersession, revocation), staff notices (approval, consent at
/// time of use, reach, the five places, O10 logging with server-issued interactions, fail closed, no unrelated save),
/// health document classification and protection, the write-only admission upload (permission 56) and the enrolment
/// transfer, the clinic's document opening (permission 55), and the migration's protected rollback.
/// </summary>
[Collection("db")]
public sealed class HealthClinicRecordsTests(DbFixture fx)
{
    // One interaction store for the test run (the application registers it as a singleton).
    private static readonly HealthNoticeInteractions Interactions = new();

    // ------------------------------------------------------------------ doubles

    private sealed class Person(int? staffId = null, bool superAdmin = false, bool verified = true, string? accountId = null, string? name = null) : ICurrentUser
    {
        public string? Name => name ?? (superAdmin ? "Super Admin" : $"Staff {staffId}");
        public int? StaffId => staffId;
        public bool IsVerified => verified;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => verified ? accountId ?? "acct-" + (staffId?.ToString() ?? "admin") : null;
        public string? AccountUserName => verified ? (superAdmin ? "superadmin@example.test" : $"staff{staffId}@example.test") : null;
    }

    private sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    /// <summary>Test-only clinic reach: whole school for the listed clinic permissions; other modules use the real grants.</summary>
    private sealed class ClinicGrants(SchoolDbContext db, ICurrentUser user, params ClinicPermission[] held) : IModuleAccess
    {
        private readonly ModuleAccess _real = new(db, user);
        public int? StaffId => user.StaffId;
        public bool IsSuperAdmin => user.IsSuperAdmin;
        public Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) =>
            module == ErpModule.HealthClinic ? Task.FromResult(true) : _real.HasAsync(module, permission, ct);   // the clinic must not use this shortcut
        public Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default) =>
            module == ErpModule.HealthClinic
                ? Task.FromResult(held.Contains((ClinicPermission)permission) ? ModuleReach.Everyone : ModuleReach.None)
                : _real.ReachAsync(module, permission, ct);
        public Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) => module == ErpModule.HealthClinic ? Task.FromResult(true) : _real.AnyAsync(module, ct);
    }

    private sealed class NoStaffRule : IStaffAccessEvaluator
    {
        public Task<bool> AllowsAsync(StaffAccessRule rule, CancellationToken ct = default) => Task.FromResult(false);
        public Task<StaffAccessSummary> SummaryAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed record Svc(IServiceScope Scope, SchoolDbContext Db, ICurrentUser User, ClinicAccess Clinic, DefaultHttpContext Http, HealthProfileService Profiles,
        ClinicConsentService Consents, HealthNoticeService Notices, DocumentClassificationService Classification, AdmissionHealthUploadService Uploads,
        ClinicDocumentService Documents, StudentDocumentService SaDocuments, AdmissionService Admissions) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Svc As(ICurrentUser user, ClinicPermission[] held, bool enabled = true, bool signIn = true)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var clinic = new ClinicAccess(new ClinicGrants(db, user, held), user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = signIn }),
            new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = enabled, SyntheticDataOnly = true }));
        var http = new DefaultHttpContext();
        var accessor = new HttpContextAccessor { HttpContext = http };
        var logger = new SensitiveAccessLogger(db, user, accessor);
        var recorder = new ClinicAccessRecorder(db, logger);
        var activity = new ModuleActivityLog(db, user);
        var sa = new StudentAffairsAccess(new ModuleAccess(db, user), db);
        var store = sp.GetRequiredService<IClinicFileStore>();
        var files = sp.GetRequiredService<StudentDocumentFiles>();
        return new Svc(scope, db, user, clinic, http,
            new HealthProfileService(db, clinic, recorder, activity, sp.GetRequiredService<ClinicFieldCipher>(), user),
            new ClinicConsentService(db, clinic, recorder, activity, store, user),
            new HealthNoticeService(db, clinic, user, logger, Interactions, accessor, new NoStaffRule(), sa, sp.GetRequiredService<IClassTeamService>()),
            new DocumentClassificationService(db, clinic, activity),
            new AdmissionHealthUploadService(db, clinic, sa, activity, store, user),
            new ClinicDocumentService(db, clinic, recorder, store, files),
            new StudentDocumentService(db, sa, activity, files, user),
            new AdmissionService(db, sa, new SerialNumberService(db), activity, DbFixture.Students(db), user, DbFixture.Settings(db)));
    }

    private static readonly ClinicPermission[] Doctor =
    [
        ClinicPermission.ProfilesView, ClinicPermission.ProfilesManage, ClinicPermission.StaffNoticesManage, ClinicPermission.ConsentsRecord,
        ClinicPermission.HealthDocumentsOpen, ClinicPermission.SetupManage,
    ];

    private Svc AsDoctor(int staffId = 900_001) => As(new Person(staffId, name: "Synthetic Doctor"), Doctor);
    private Svc AsSuperAdmin(string account = "acct-admin") =>
        As(new Person(superAdmin: true, accountId: account), [ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage]);

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
    private static void Refused(ServiceResult r, string? contains = null)
    {
        Assert.False(r.Succeeded, "Expected the action to be refused.");
        if (contains is not null) Assert.Contains(r.Errors, e => e.Value.Contains(contains, StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ synthetic data

    /// <summary>The current academic year (created for the test database when it has none).</summary>
    private async Task<int> YearAsync()
    {
        await using var db = fx.NewContext();
        using (var scope = fx.Factory.Services.CreateScope())
            if (await scope.ServiceProvider.GetRequiredService<IClassTeamService>().CurrentYearAsync() is { } current) return current.Id;
        var year = new AcademicYear { Name = "Synthetic " + DbFixture.Unique()[..6] };   // with no quarters, the newest year is current
        db.AcademicYears.Add(year);
        await db.SaveChangesAsync();
        return year.Id;
    }

    private async Task<(int StudentId, int ClassId, int GuardianId)> StudentAsync(int? classId = null)
    {
        await using var db = fx.NewContext();
        var cls = classId ?? await fx.NewClassAsync();
        var student = (await fx.NewStudentAsync(cls)).Item1;
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique(), Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian { StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Mother, IsPrimary = true, HasEducationalGuardianship = true });
        await db.SaveChangesAsync();
        return (student, cls, guardian.Id);
    }

    private async Task<int> ConsentAsync(int student, int guardian, ConsentPurpose purpose, string? scope, DateOnly? from = null, DateOnly? until = null,
        ConsentStatus status = ConsentStatus.Granted)
    {
        await using var db = fx.NewContext();
        await db.GuardianConsents.Where(c => c.StudentId == student && c.Purpose == purpose && c.SupersededAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.SupersededAt, DateTime.UtcNow));
        var c = new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = purpose, Status = status, WordingVersion = "Synthetic v1", AnsweredOn = SchoolTime.Current.Today,
            Method = ConsentMethod.SignedPaper, Scope = scope, ValidFrom = from, ValidUntil = until, RecordedBy = "Test",
        };
        db.GuardianConsents.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    private static string Scope(params string[] codes) => ConsentScopes.Validate(codes).Canonical!;

    /// <summary>An approved, shared condition written directly (synthetic); the service paths are tested separately.</summary>
    private async Task<int> SharedConditionAsync(int student, string name = "Synthetic peanut allergy", string notice = "Severe food allergy: see clinic")
    {
        await using var db = fx.NewContext();
        var now = DateTime.UtcNow;
        var c = new HealthCondition
        {
            StudentId = student, Category = HealthConditionCategory.Allergy, Name = name, Severity = ConditionSeverity.Critical, Source = ConditionSource.Guardian,
            StaffNotice = notice, StaffAction = "Call the clinic at once", ShareWithStaff = true, ShareApprovedAt = now, ShareApprovedBy = "Synthetic Doctor",
            RequiresEpinephrine = true, CreatedAt = now, UpdatedAt = now,
        };
        db.HealthConditions.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    private static IFormFile Pdf(string name = "synthetic.pdf")
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n% synthetic test file\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF\n");
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", name) { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
    }

    private async Task<int> TypeAsync(bool? isHealth, bool requiredForAdmission = false)
    {
        await using var db = fx.NewContext();
        var t = new StudentDocumentType { Name = "Health type " + DbFixture.Unique(), IsActive = true, SortOrder = 950, IsHealthDocument = isHealth, RequiredForAdmission = requiredForAdmission };
        db.StudentDocumentTypes.Add(t);
        await db.SaveChangesAsync();
        return t.Id;
    }

    private async Task<List<SensitiveAccessLog>> LogsAsync(int student)
    {
        await using var db = fx.NewContext();
        return await db.SensitiveAccessLogs.AsNoTracking().Where(l => l.SubjectStudentId == student).OrderBy(l => l.Id).ToListAsync();
    }

    // ================================================================== A. profiles and conditions

    [Fact]
    public async Task A_profile_exists_only_once_recorded_and_clinical_notes_are_encrypted_consent_gated_and_kept_in_history()
    {
        var (student, _, guardian) = await StudentAsync();
        using var h = AsDoctor();

        var page = (await h.Profiles.RecordAsync(student))!;
        Assert.Null(page.Profile);                                                          // "Not recorded" until the clinic records it
        Assert.True(page.ClinicalWithheld);
        Assert.False(await h.Db.StudentHealthProfiles.AnyAsync(p => p.StudentId == student));   // viewing creates nothing

        // Without a consent covering clinic records, clinical notes are refused; the non-clinical part can be recorded.
        var form = (await h.Profiles.ProfileFormAsync(student))!;
        Assert.False(form.Exists);
        form.RegularMedicationsNote = "Synthetic inhaler before sport";
        Refused(await h.Profiles.SaveProfileAsync(form), HealthProfileService.NoClinicRecordsConsent);
        Assert.False(await h.Db.StudentHealthProfiles.AnyAsync(p => p.StudentId == student));
        form.RegularMedicationsNote = null;
        form.BloodGroup = BloodGroup.A;
        form.Rh = RhFactor.Positive;
        form.DietaryNotes = "Synthetic: vegetarian";
        Ok(await h.Profiles.SaveProfileAsync(form));

        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords));
        h.Db.ChangeTracker.Clear();
        form = (await h.Profiles.ProfileFormAsync(student))!;
        Assert.True(form.Exists);
        form.RegularMedicationsNote = "Synthetic inhaler before sport";
        form.HistoryNote = "Synthetic history line";
        Ok(await h.Profiles.SaveProfileAsync(form));

        var raw = await h.Db.StudentHealthProfiles.AsNoTracking().SingleAsync(p => p.StudentId == student);
        Assert.StartsWith("v", raw.RegularMedicationsNote);
        Assert.DoesNotContain("inhaler", raw.RegularMedicationsNote!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("history", raw.HistoryNote!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Synthetic: vegetarian", raw.DietaryNotes);                            // not clinical: plain

        page = (await h.Profiles.RecordAsync(student))!;
        Assert.Equal("Synthetic inhaler before sport", page.Profile!.RegularMedicationsNote);
        Assert.Contains(page.History, x => x.Field == nameof(StudentHealthProfile.RegularMedicationsNote) && x.After == "Synthetic inhaler before sport");
        var changes = await h.Db.HealthRecordChanges.AsNoTracking().Where(c => c.StudentId == student).ToListAsync();
        Assert.NotEmpty(changes);
        Assert.All(changes.Where(c => c.AfterValue is not null), c => Assert.DoesNotContain("inhaler", c.AfterValue!, StringComparison.OrdinalIgnoreCase));

        // Encrypted values are bound to their row: a ciphertext copied to another student's profile does not open.
        var (other, _, _) = await StudentAsync();
        await ConsentAsync(other, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords));
        h.Db.StudentHealthProfiles.Add(new StudentHealthProfile { StudentId = other, RegularMedicationsNote = raw.RegularMedicationsNote, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        await h.Db.SaveChangesAsync();
        h.Db.ChangeTracker.Clear();
        await Assert.ThrowsAnyAsync<Exception>(() => h.Profiles.RecordAsync(other));

        // Every opening is logged; the log carries no clinical content.
        var logs = await LogsAsync(student);
        Assert.Contains(logs, l => l.Module == ErpModule.HealthClinic && l.Section == "Health record" && l.Action == SensitiveAccessAction.View);
        Assert.Contains(logs, l => l.Section == "Health record (clinical part withheld)");
        Assert.DoesNotContain(logs, l => l.Section.Contains("inhaler", StringComparison.OrdinalIgnoreCase));

        // When the consent is revoked the clinical part is withheld again, at once.
        await using (var db = fx.NewContext())
            await db.GuardianConsents.Where(c => c.StudentId == student && c.SupersededAt == null && c.Purpose == ConsentPurpose.HealthDataProcessing)
                .ExecuteUpdateAsync(u => u.SetProperty(c => c.RevokedOn, SchoolTime.Current.Today).SetProperty(c => c.RevocationReason, "Synthetic revocation"));
        page = (await h.Profiles.RecordAsync(student))!;
        Assert.True(page.ClinicalWithheld);
        Assert.Null(page.Profile!.RegularMedicationsNote);
        Assert.Empty(page.History);
    }

    [Fact]
    public async Task Conditions_need_a_clinic_records_consent_and_the_staff_notice_never_names_the_condition()
    {
        var (student, _, guardian) = await StudentAsync();
        using var h = AsDoctor();
        var form = new HealthConditionForm
        {
            StudentId = student, Category = HealthConditionCategory.Allergy, Name = "Synthetic sesame allergy", AllergenType = AllergenType.Food, Severity = ConditionSeverity.High,
            Source = ConditionSource.Guardian, ClinicalDetail = "Synthetic detail: hives after exposure", StaffNotice = "Food allergy: no snacks sharing",
            StaffAction = "Call the clinic", ShareWithStaff = true,
        };
        Refused(await h.Profiles.SaveConditionAsync(form), HealthProfileService.NoClinicRecordsConsent);
        Assert.False(await h.Db.HealthConditions.AnyAsync(c => c.StudentId == student));

        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords));
        Refused(await h.Profiles.SaveConditionAsync(new HealthConditionForm { StudentId = student }));                       // required fields
        Refused(await h.Profiles.SaveConditionAsync(new HealthConditionForm
        {
            StudentId = student, Category = HealthConditionCategory.Chronic, Name = "Synthetic asthma", Severity = ConditionSeverity.Low, Source = ConditionSource.Other,
            AllergenType = AllergenType.Food,
        }), "allergies only");
        var naming = new HealthConditionForm
        {
            StudentId = student, Category = form.Category, Name = form.Name, Severity = form.Severity, Source = form.Source,
            StaffNotice = "Has synthetic sesame allergy", ShareWithStaff = true,
        };
        Refused(await h.Profiles.SaveConditionAsync(naming), "must not name the condition");
        Refused(await h.Profiles.SaveConditionAsync(new HealthConditionForm
        {
            StudentId = student, Category = form.Category, Name = form.Name, Severity = form.Severity, Source = form.Source, ShareWithStaff = true,
        }), "short notice");
        Refused(await h.Profiles.SaveConditionAsync(new HealthConditionForm
        {
            StudentId = student, Category = form.Category, Name = "Synthetic future", Severity = form.Severity, Source = form.Source, DiagnosedOn = SchoolTime.Current.Today.AddDays(3),
        }), "future");

        Ok(await h.Profiles.SaveConditionAsync(form));
        var saved = await h.Db.HealthConditions.AsNoTracking().SingleAsync(c => c.StudentId == student);
        Assert.StartsWith("v", saved.ClinicalDetail);
        Assert.DoesNotContain("hives", saved.ClinicalDetail!, StringComparison.OrdinalIgnoreCase);
        Assert.Null(saved.ShareApprovedAt);                                                // proposing is not approving
        Assert.True(await h.Db.HealthRecordChanges.AnyAsync(c => c.RecordType == HealthProfileService.ConditionRecordType && c.RecordId == saved.Id && c.Kind == HealthRecordChangeKind.Created));

        var page = (await h.Profiles.RecordAsync(student))!;
        var view = Assert.Single(page.Conditions);
        Assert.Equal("Synthetic detail: hives after exposure", view.ClinicalDetail);
        Assert.Equal(NoticeShareState.AwaitingApproval, view.Share);                      // proposed; approval (and a consent) still needed

        // Ending keeps the record (with its reason) and needs a reason.
        Refused(await h.Profiles.EndConditionAsync(view.Id, null, view.Version));
        Refused(await h.Profiles.EndConditionAsync(view.Id, "Synthetic: resolved", "AAAAAAAAAAA="));          // stale version
        Ok(await h.Profiles.EndConditionAsync(view.Id, "Synthetic: resolved", view.Version));
        var ended = await h.Db.HealthConditions.AsNoTracking().SingleAsync(c => c.Id == view.Id);
        Assert.False(ended.Active);
        Assert.NotNull(ended.EndedAt);
        Assert.Equal("Synthetic: resolved", ended.EndedReason);

        // The activity log never carries the condition's name or detail.
        var activity = await h.Db.ModuleActivities.AsNoTracking().Where(a => a.Module == ErpModule.HealthClinic && a.RecordId == view.Id).ToListAsync();
        Assert.All(activity, a => Assert.DoesNotContain("sesame", (a.Summary ?? "") + a.Action, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Clinic_records_need_their_own_permissions_and_a_verified_sign_in_and_the_super_admin_holds_them_all()
    {
        static async Task NotDenied(Func<Task> act) => Assert.IsNotType<ModuleAccessDeniedException>(await Record.ExceptionAsync(act));
        var (student, _, _) = await StudentAsync();
        using (var admin = AsSuperAdmin())
        {
            Assert.NotNull(await admin.Profiles.RecordAsync(student));
            await NotDenied(() => admin.Profiles.StudentsAsync(new ClinicStudentQuery()));
            await NotDenied(() => admin.Consents.StudentAsync(student));
            await NotDenied(() => admin.Documents.StudentAsync(student));
        }
        using (var viewer = As(new Person(900_010), [ClinicPermission.ProfilesView]))
        {
            Assert.NotNull(await viewer.Profiles.RecordAsync(student));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Profiles.ProfileFormAsync(student));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Profiles.SaveProfileAsync(new HealthProfileForm { StudentId = student, DietaryNotes = "x" }));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Profiles.ApproveShareAsync(1, null));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Consents.RecordAsync(new ClinicConsentForm { StudentId = student }));
        }
        using (var unverified = As(new Person(900_011, verified: false), Doctor))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => unverified.Profiles.RecordAsync(student));
        using (var signInOff = As(new Person(900_012), Doctor, signIn: false))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => signInOff.Profiles.RecordAsync(student));
        using (var off = As(new Person(900_013), Doctor, enabled: false))
            await Assert.ThrowsAsync<ClinicDisabledException>(() => off.Profiles.RecordAsync(student));
        Assert.False(await new TestDb(fx).AnyProfileAsync(student));
    }

    private sealed class TestDb(DbFixture fx)
    {
        public async Task<bool> AnyProfileAsync(int student)
        {
            await using var db = fx.NewContext();
            return await db.StudentHealthProfiles.AnyAsync(p => p.StudentId == student);
        }
    }

    [Fact]
    public async Task The_students_list_shows_condition_names_only_with_a_clinic_records_consent_and_is_logged()
    {
        var (withConsent, cls, guardian) = await StudentAsync();
        var (without, _, guardian2) = await StudentAsync(cls);
        await ConsentAsync(withConsent, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords));
        await SharedConditionAsync(withConsent, "Synthetic visible condition");
        await SharedConditionAsync(without, "Synthetic hidden condition");
        using var h = AsDoctor();
        var before = await h.Db.SensitiveAccessLogs.CountAsync(l => l.Section == "Clinic students list");
        var page = await h.Profiles.StudentsAsync(new ClinicStudentQuery { ClassId = cls });
        var a = page.Rows.Items.Single(r => r.Id == withConsent);
        var b = page.Rows.Items.Single(r => r.Id == without);
        Assert.Contains("Synthetic visible condition", a.ConditionNames);
        Assert.Empty(b.ConditionNames);
        Assert.False(b.ClinicRecordsConsent);
        Assert.Equal(before + 1, await h.Db.SensitiveAccessLogs.CountAsync(l => l.Section == "Clinic students list"));
        var noConsent = await h.Profiles.StudentsAsync(new ClinicStudentQuery { ClassId = cls, Filter = "noconsent" });
        Assert.Contains(noConsent.Rows.Items, r => r.Id == without);
        Assert.DoesNotContain(noConsent.Rows.Items, r => r.Id == withConsent);
        var bogus = await h.Profiles.StudentsAsync(new ClinicStudentQuery { ClassId = cls, Filter = "<script>" });
        Assert.Null(bogus.Query.Filter);
    }

    // ================================================================== B. consents

    [Fact]
    public async Task The_clinic_records_purposes_six_and_seven_only_with_valid_scopes_dates_supersession_and_revocation()
    {
        var (student, _, guardian) = await StudentAsync();
        using var h = AsDoctor();
        ClinicConsentForm Form(ConsentPurpose purpose, params string[] scopes) => new()
        {
            StudentId = student, GuardianId = guardian, Purpose = purpose, Status = ConsentStatus.Granted, WordingVersion = "Synthetic clinic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, Scopes = scopes.ToList(),
        };
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.Vaccination)), "reserved");                  // purpose 8
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.EmergencyMedical)));                         // 4 belongs to Student Affairs
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.Photography)));
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.HealthDataProcessing, "clinicrecords")));     // unknown (case)
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.HealthDataProcessing, ConsentScopes.ClinicRecords, ConsentScopes.ClinicRecords)));   // duplicate
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.HealthDataProcessing, "")));                  // empty
        Refused(await h.Consents.RecordAsync(Form(ConsentPurpose.StandingMedication, ConsentScopes.ClinicRecords)));   // no scopes on 7
        var dates = Form(ConsentPurpose.HealthDataProcessing, ConsentScopes.ClinicRecords);
        dates.ValidFrom = SchoolTime.Current.Today;
        dates.ValidUntil = SchoolTime.Current.Today.AddDays(-1);
        Refused(await h.Consents.RecordAsync(dates));
        var noWording = Form(ConsentPurpose.HealthDataProcessing);
        noWording.WordingVersion = null;
        Refused(await h.Consents.RecordAsync(noWording));
        Assert.False(await h.Db.GuardianConsents.AnyAsync(c => c.StudentId == student));

        // Scopes are stored in canonical order; the signed copy goes to encrypted clinic storage.
        var first = Form(ConsentPurpose.HealthDataProcessing, ConsentScopes.StaffSafetyNotices, ConsentScopes.ClinicRecords);
        first.File = Pdf("signed.pdf");
        var r1 = await h.Consents.RecordAsync(first);
        Ok(r1);
        var c1 = await h.Db.GuardianConsents.AsNoTracking().SingleAsync(c => c.Id == r1.EntityId);
        Assert.Equal("ClinicRecords;StaffSafetyNotices", c1.Scope);
        Assert.Null(c1.StoredName);                                                         // not in the Student Affairs store
        var copy = await h.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.OwnerType == ClinicFileOwnerType.HealthConsent && f.OwnerId == c1.Id);
        Assert.Equal(student, copy.StudentId);
        Assert.Matches("^[0-9a-f]{32}$", copy.StoredName);
        Assert.True((await HealthConsentGate.ClinicRecordsAsync(h.Db, student, default)).IsValid);
        Assert.True((await HealthConsentGate.StaffNoticesAsync(h.Db, student, default)).IsValid);

        // A new answer supersedes the old one (kept); the new scope is not widened automatically.
        Ok(await h.Consents.RecordAsync(Form(ConsentPurpose.HealthDataProcessing, ConsentScopes.ClinicRecords)));
        h.Db.ChangeTracker.Clear();
        Assert.NotNull((await h.Db.GuardianConsents.AsNoTracking().SingleAsync(c => c.Id == c1.Id)).SupersededAt);
        Assert.True((await HealthConsentGate.ClinicRecordsAsync(h.Db, student, default)).IsValid);
        Assert.Equal(HealthConsentState.ScopeMissing, (await HealthConsentGate.StaffNoticesAsync(h.Db, student, default)).State);

        Ok(await h.Consents.RecordAsync(Form(ConsentPurpose.StandingMedication)));
        var page = (await h.Consents.StudentAsync(student))!;
        Assert.Equal([ConsentPurpose.HealthDataProcessing, ConsentPurpose.StandingMedication], page.Lines.Select(l => l.Purpose).Where(p => p != ConsentPurpose.Vaccination).ToArray());
        Assert.Equal(ConsentState.Missing, page.Emergency.State);
        var logs = await LogsAsync(student);
        Assert.Contains(logs, l => l.Section == "Health consents");
        Assert.Contains(logs, l => l.Section == "Emergency medical consent (Student Affairs)");

        // Revocation: reason required, then the gate fails at once.
        var current = page.Lines.Single(l => l.Purpose == ConsentPurpose.HealthDataProcessing).Current!;
        Refused(await h.Consents.RevokeAsync(current.Id, SchoolTime.Current.Today, null));
        Ok(await h.Consents.RevokeAsync(current.Id, SchoolTime.Current.Today, "Synthetic: guardian withdrew"));
        Assert.Equal(HealthConsentState.Revoked, (await HealthConsentGate.ClinicRecordsAsync(h.Db, student, default)).State);
        // Student Affairs consents cannot be revoked through the clinic.
        var photo = await ConsentAsync(student, guardian, ConsentPurpose.Photography, null);
        Refused(await h.Consents.RevokeAsync(photo, SchoolTime.Current.Today, "Synthetic attempt"));
    }

    [Fact]
    public async Task The_consent_gate_checks_status_dates_revocation_supersession_and_exact_scope_codes()
    {
        var (student, _, guardian) = await StudentAsync();
        await using var db = fx.NewContext();
        var today = SchoolTime.Current.Today;
        async Task<HealthConsentState> State(string code) => (await HealthConsentGate.CheckAsync(db, student, ConsentPurpose.HealthDataProcessing, code, default)).State;

        Assert.Equal(HealthConsentState.Missing, await State(ConsentScopes.ClinicRecords));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords), status: ConsentStatus.Declined);
        Assert.Equal(HealthConsentState.NotGranted, await State(ConsentScopes.ClinicRecords));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords), from: today.AddDays(1));
        Assert.Equal(HealthConsentState.NotYetValid, await State(ConsentScopes.ClinicRecords));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords), from: today.AddYears(-1), until: today.AddDays(-1));
        Assert.Equal(HealthConsentState.Expired, await State(ConsentScopes.ClinicRecords));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, null);                    // no scope: grants nothing
        Assert.Equal(HealthConsentState.ScopeMissing, await State(ConsentScopes.ClinicRecords));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.EmergencyCard), from: today, until: today);
        Assert.Equal(HealthConsentState.ScopeMissing, await State(ConsentScopes.ClinicRecords));
        Assert.Equal(HealthConsentState.Valid, await State(ConsentScopes.EmergencyCard));                     // valid on its last day
        Assert.Equal(HealthConsentState.Missing, (await HealthConsentGate.CheckAsync(db, student, ConsentPurpose.StandingMedication, null, default)).State);
        Assert.False(ConsentScopes.Covers("ClinicRecordsX", ConsentScopes.ClinicRecords));
        Assert.False(ConsentScopes.Covers("EmergencyCard;ClinicRecordsX", ConsentScopes.ClinicRecords));
        Assert.False(ConsentScopes.Covers(null, ConsentScopes.ClinicRecords));
    }

    // ================================================================== C. staff notices

    [Fact]
    public async Task Approval_needs_the_notices_permission_and_a_staff_notice_consent_and_any_change_asks_for_approval_again()
    {
        var (student, _, guardian) = await StudentAsync();
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords));
        int id;
        string version;
        using (var nurse = As(new Person(900_020), [ClinicPermission.ProfilesView, ClinicPermission.ProfilesManage]))
        {
            Ok(await nurse.Profiles.SaveConditionAsync(new HealthConditionForm
            {
                StudentId = student, Category = HealthConditionCategory.Allergy, Name = "Synthetic bee sting allergy", Severity = ConditionSeverity.Critical,
                Source = ConditionSource.DoctorLetter, StaffNotice = "Severe allergy: see clinic", StaffAction = "Call the clinic", ShareWithStaff = true,
                RequiresEpinephrine = true, EpinephrineLocation = "Clinic cabinet",
            }));
            var view = Assert.Single((await nurse.Profiles.RecordAsync(student))!.Conditions);
            Assert.Equal(NoticeShareState.AwaitingApproval, view.Share);
            Assert.False((await nurse.Profiles.RecordAsync(student))!.CanApproveNotices);
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Profiles.ApproveShareAsync(view.Id, view.Version));
            id = view.Id;
            version = view.Version;
        }
        using var doctor = AsDoctor();
        Refused(await doctor.Profiles.ApproveShareAsync(id, version), "Not shared");                       // no consent covering staff notices
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.ClinicRecords, ConsentScopes.StaffSafetyNotices));
        Ok(await doctor.Profiles.ApproveShareAsync(id, version));
        var approved = await doctor.Db.HealthConditions.AsNoTracking().SingleAsync(c => c.Id == id);
        Assert.NotNull(approved.ShareApprovedAt);
        Assert.Equal("Synthetic Doctor", approved.ShareApprovedBy);
        Assert.Equal(900_001, approved.ShareApprovedByStaffId);

        // Editing the notice clears the approval.
        doctor.Db.ChangeTracker.Clear();
        var form = (await doctor.Profiles.ConditionFormAsync(student, id))!;
        Assert.True(form.WasApproved);
        form.StaffNotice = "Severe allergy: keep away from flowers";
        Ok(await doctor.Profiles.SaveConditionAsync(form));
        Assert.Null((await doctor.Db.HealthConditions.AsNoTracking().SingleAsync(c => c.Id == id)).ShareApprovedAt);

        // Withdrawal needs a reason.
        doctor.Db.ChangeTracker.Clear();
        var v = Assert.Single((await doctor.Profiles.RecordAsync(student))!.Conditions);
        Ok(await doctor.Profiles.ApproveShareAsync(id, v.Version));
        doctor.Db.ChangeTracker.Clear();
        v = Assert.Single((await doctor.Profiles.RecordAsync(student))!.Conditions);
        Refused(await doctor.Profiles.WithdrawShareAsync(id, null, v.Version));
        Ok(await doctor.Profiles.WithdrawShareAsync(id, "Synthetic: guardian asked", v.Version));
        Assert.Null((await doctor.Db.HealthConditions.AsNoTracking().SingleAsync(c => c.Id == id)).ShareApprovedAt);
    }

    [Fact]
    public async Task Notices_reach_only_staff_in_reach_with_approval_and_a_valid_consent_checked_at_every_read()
    {
        var (student, cls, guardian) = await StudentAsync();
        var condition = await SharedConditionAsync(student);
        var (teacher, _) = await fx.NewTeacherAsync();
        var (stranger, _) = await fx.NewTeacherAsync();
        using var admin = AsSuperAdmin("acct-notice-admin-" + DbFixture.Unique());

        // Approved but no consent covering staff notices: nothing.
        Assert.False((await admin.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.StaffSafetyNotices));
        Assert.True((await admin.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));    // verified Super Admin: whole school

        // Homeroom teacher of the current year: in reach. Another teacher: not.
        await using (var db = fx.NewContext())
        {
            var year = await YearAsync();
            db.ClassTeachingAssignments.Add(new ClassTeachingAssignment
            {
                SchoolClassId = cls, StaffMemberId = teacher, AcademicYearId = year, Role = ClassTeachingRole.HomeroomTeacher, IsActive = true, AssignedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        using (var t = As(new Person(teacher), []))
        {
            Assert.True((await t.Notices.ForStudentsAsync([student], HealthNoticeLocation.LessonRegister)).Has(student));
            var reveal = (await t.Notices.RevealAsync(student, HealthNoticeLocation.LessonRegister))!;
            var text = Assert.Single(reveal.Notices);
            Assert.Equal("Severe food allergy: see clinic", text.Notice);
            Assert.Equal("Call the clinic at once", text.Action);
            Assert.True(text.RequiresEpinephrine);
            Assert.DoesNotContain("peanut", System.Text.Json.JsonSerializer.Serialize(reveal), StringComparison.OrdinalIgnoreCase);   // never the condition
        }
        using (var s = As(new Person(stranger), []))
        {
            Assert.False((await s.Notices.ForStudentsAsync([student], HealthNoticeLocation.LessonRegister)).Has(student));
            Assert.Null(await s.Notices.RevealAsync(student, HealthNoticeLocation.LessonRegister));
            Assert.Null(await s.Notices.PrintClassAsync(cls));
        }
        using (var unverified = As(new Person(teacher, verified: false), []))
            Assert.False((await unverified.Notices.ForStudentsAsync([student], HealthNoticeLocation.LessonRegister)).Any);
        using (var off = As(new Person(teacher), [], enabled: false))
            Assert.False((await off.Notices.ForStudentsAsync([student], HealthNoticeLocation.LessonRegister)).Any);

        // Consent revoked: gone at the next read (nothing cached).
        await using (var db = fx.NewContext())
            await db.GuardianConsents.Where(c => c.StudentId == student && c.SupersededAt == null).ExecuteUpdateAsync(u => u.SetProperty(c => c.RevokedOn, SchoolTime.Current.Today));
        Assert.False((await admin.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));
        Assert.Null(await admin.Notices.RevealAsync(student, HealthNoticeLocation.ClassRoster));

        // A consent valid again, but the condition ended: gone.
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.StaffSafetyNotices));
        Assert.True((await admin.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));
        await using (var db = fx.NewContext())
            await db.HealthConditions.Where(c => c.Id == condition).ExecuteUpdateAsync(u => u.SetProperty(c => c.Active, false).SetProperty(c => c.EndedAt, DateTime.UtcNow));
        Assert.False((await admin.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));
    }

    [Fact]
    public async Task Every_place_logs_newly_visible_icons_once_per_server_issued_interaction_and_rejects_forged_ids()
    {
        var (student, cls, guardian) = await StudentAsync();
        var condition = await SharedConditionAsync(student);
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.StaffSafetyNotices));
        var account = "acct-o10-" + DbFixture.Unique();
        using var h = AsSuperAdmin(account);
        int Count(List<SensitiveAccessLog> logs, string section) => logs.Count(l => l.Section == section && l.RecordType == HealthNoticeLabels.RecordType && l.RecordId == condition);

        foreach (var place in new[] { HealthNoticeLocation.LessonRegister, HealthNoticeLocation.DailyAttendance, HealthNoticeLocation.ClassRoster,
                     HealthNoticeLocation.FloorClassView, HealthNoticeLocation.ProfileHeader })
        {
            var section = HealthNoticeLabels.IconSection(place);
            h.Http.Request.Headers.Remove(HealthNoticeLabels.InteractionHeader);
            var first = await h.Notices.ForStudentsAsync([student], place);
            Assert.True(first.Has(student));
            Assert.Matches("^[0-9a-f]{32}$", first.InteractionId);
            Assert.Equal(1, Count(await LogsAsync(student), section));

            // The same view refreshing with its own id: not logged again.
            h.Http.Request.Headers[HealthNoticeLabels.InteractionHeader] = first.InteractionId;
            var refresh = await h.Notices.ForStudentsAsync([student], place);
            Assert.Equal(first.InteractionId, refresh.InteractionId);
            Assert.Equal(1, Count(await LogsAsync(student), section));

            // A new page load (no id), a forged id, or an id issued for another place: a new interaction, logged again.
            foreach (var forged in new[] { null, "00000000000000000000000000000000", "not-an-id", Interactions.Start(account, place == HealthNoticeLocation.ClassRoster ? HealthNoticeLocation.ProfileHeader : HealthNoticeLocation.ClassRoster) })
            {
                if (forged is null) h.Http.Request.Headers.Remove(HealthNoticeLabels.InteractionHeader);
                else h.Http.Request.Headers[HealthNoticeLabels.InteractionHeader] = forged;
                var again = await h.Notices.ForStudentsAsync([student], place);
                Assert.NotEqual(forged, again.InteractionId);
            }
            Assert.Equal(5, Count(await LogsAsync(student), section));
        }
        // Another account cannot reuse this account's interaction.
        h.Http.Request.Headers.Remove(HealthNoticeLabels.InteractionHeader);
        var mine = await h.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster);
        using (var other = AsSuperAdmin("acct-o10-other-" + DbFixture.Unique()))
        {
            other.Http.Request.Headers[HealthNoticeLabels.InteractionHeader] = mine.InteractionId;
            Assert.NotEqual(mine.InteractionId, (await other.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).InteractionId);
        }

        // Reveal and print are logged as their own sections; the log holds ids only, never the notice or the condition.
        Assert.NotNull(await h.Notices.RevealAsync(student, HealthNoticeLocation.ProfileHeader));
        var print = (await h.Notices.PrintClassAsync(cls))!;
        Assert.Contains(print.Students, s => s.StudentId == student);
        Assert.NotNull(await h.Notices.PrintStudentAsync(student, HealthNoticeLocation.ProfileHeader));
        var logs = await LogsAsync(student);
        Assert.Equal(1, Count(logs, HealthNoticeLabels.TextSection(HealthNoticeLocation.ProfileHeader)));
        Assert.Contains(logs, l => l.Section == HealthNoticeLabels.PrintSection(HealthNoticeLocation.PrintedList) && l.Action == SensitiveAccessAction.Print);
        Assert.Contains(logs, l => l.Section == HealthNoticeLabels.PrintSection(HealthNoticeLocation.ProfileHeader) && l.Action == SensitiveAccessAction.Print);
        Assert.All(logs, l => Assert.DoesNotContain("allergy", l.Section, StringComparison.OrdinalIgnoreCase));
        Assert.All(logs, l => Assert.DoesNotContain("peanut", l.Section + l.RecordType, StringComparison.OrdinalIgnoreCase));
        Assert.Null(await h.Notices.RevealAsync(student, HealthNoticeLocation.PrintedList));                  // not a screen place
        Assert.Null(await h.Notices.RevealAsync(student, (HealthNoticeLocation)99));
    }

    [Fact]
    public async Task When_logging_fails_notices_are_not_shown_and_no_unrelated_pending_change_is_saved()
    {
        var (student, _, guardian) = await StudentAsync();
        await SharedConditionAsync(student);
        await ConsentAsync(student, guardian, ConsentPurpose.HealthDataProcessing, Scope(ConsentScopes.StaffSafetyNotices));
        using var h = AsSuperAdmin("acct-failclosed-" + DbFixture.Unique());
        var before = (await LogsAsync(student)).Count;

        // An unrelated pending change in the same context (O1): the logger refuses, nothing is saved, nothing is shown.
        var marker = "Synthetic unsaved " + DbFixture.Unique();
        h.Db.Guardians.Add(new Guardian { FullName = marker, Phone = "0120000000", NormalizedPhone = "0120000000" });
        var batch = await h.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster);
        Assert.True(batch.Unavailable);
        Assert.False(batch.Has(student));
        await Assert.ThrowsAsync<PendingChangesException>(() => h.Notices.RevealAsync(student, HealthNoticeLocation.ClassRoster));
        await Assert.ThrowsAsync<PendingChangesException>(() => h.Notices.PrintStudentAsync(student, HealthNoticeLocation.ClassRoster));
        await using (var db = fx.NewContext())
            Assert.False(await db.Guardians.AnyAsync(g => g.FullName == marker));
        Assert.Equal(before, (await LogsAsync(student)).Count);

        // A database failure while logging: also unavailable.
        h.Db.ChangeTracker.Clear();
        await using (var db = fx.NewContext())
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE [SensitiveAccessLogs] WITH NOCHECK ADD CONSTRAINT [CK_Test_FailLog] CHECK ([Section] <> N'Staff notice icon · Class roster')");
            try
            {
                var failed = await h.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster);
                Assert.True(failed.Unavailable);
                Assert.False(failed.Has(student));
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [CK_Test_FailLog]");
            }
        }
        h.Db.ChangeTracker.Clear();
        Assert.True((await h.Notices.ForStudentsAsync([student], HealthNoticeLocation.ClassRoster)).Has(student));
    }

    // ================================================================== D. health documents

    [Fact]
    public async Task Unassessed_and_health_types_refuse_student_affairs_uploads_and_never_open_there()
    {
        var unassessed = await TypeAsync(null);
        var health = await TypeAsync(true);
        var plain = await TypeAsync(false);
        var (student, _, _) = await StudentAsync();
        using var h = AsSuperAdmin();
        DocumentUploadForm Upload(int type, bool paper = false) => new() { StudentId = student, TypeId = type, File = paper ? null : Pdf(), PaperOnly = paper };

        Refused(await h.SaDocuments.UploadAsync(Upload(unassessed)), HealthDocumentLabels.NotClassified);
        Refused(await h.SaDocuments.UploadAsync(Upload(health)), HealthDocumentLabels.HealthTypeStoredByClinic);
        Ok(await h.SaDocuments.UploadAsync(Upload(health, paper: true)));                         // a paper copy holds no content
        var r = await h.SaDocuments.UploadAsync(Upload(plain));
        Ok(r);
        var plainDoc = await h.Db.StudentDocuments.AsNoTracking().Where(d => d.StudentId == student && d.TypeId == plain).Select(d => d.Id).SingleAsync();
        var opened = await h.SaDocuments.OpenAsync(plainDoc);
        Assert.NotNull(opened);
        await opened!.Content.DisposeAsync();

        // Classifying the type as health later protects the existing file at once; it is not moved or changed.
        var storedBefore = await h.Db.StudentDocuments.AsNoTracking().Where(d => d.Id == plainDoc).Select(d => d.StoredName).SingleAsync();
        await using (var db = fx.NewContext())
            await db.StudentDocumentTypes.Where(t => t.Id == plain).ExecuteUpdateAsync(u => u.SetProperty(t => t.IsHealthDocument, true));
        h.Db.ChangeTracker.Clear();
        Assert.Null(await h.SaDocuments.OpenAsync(plainDoc));
        var line = (await h.SaDocuments.StudentAsync(student))!.Lines.Single(l => l.TypeId == plain);
        Assert.True(line.ContentProtected);
        Assert.True(line.HasFile);
        Assert.Equal("synthetic.pdf", line.FileName);                                          // metadata stays visible
        Assert.NotNull(line.SizeBytes);
        Assert.Equal(storedBefore, await h.Db.StudentDocuments.AsNoTracking().Where(d => d.Id == plainDoc).Select(d => d.StoredName).SingleAsync());
        Assert.True((await h.SaDocuments.StudentAsync(student))!.Lines.Single(l => l.TypeId == unassessed).ContentProtected);

        // The clinic opens it with permission 55, logged as a download first.
        using (var doctor = AsDoctor())
        {
            var file = await doctor.Documents.OpenStudentAffairsFileAsync(plainDoc);
            Assert.NotNull(file);
            using var ms = new MemoryStream();
            await file!.Content.CopyToAsync(ms);
            Assert.StartsWith("%PDF", Encoding.ASCII.GetString(ms.ToArray(), 0, 4));
            await file.Content.DisposeAsync();
            Assert.Contains(await LogsAsync(student), l => l.Section == ClinicDocumentService.StudentAffairsSection && l.Action == SensitiveAccessAction.Download && l.RecordId == plainDoc);
            var page = (await doctor.Documents.StudentAsync(student))!;
            Assert.Contains(page.StudentAffairsFiles, f => f.DocumentId == plainDoc);
        }
        // A not-health file never opens through the clinic route.
        var other = await TypeAsync(false);
        Ok(await h.SaDocuments.UploadAsync(Upload(other)));
        var otherDoc = await h.Db.StudentDocuments.AsNoTracking().Where(d => d.StudentId == student && d.TypeId == other).Select(d => d.Id).SingleAsync();
        using (var doctor = AsDoctor())
            Assert.Null(await doctor.Documents.OpenStudentAffairsFileAsync(otherDoc));
        using (var viewer = As(new Person(900_030), [ClinicPermission.ProfilesView]))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Documents.OpenStudentAffairsFileAsync(plainDoc));
    }

    [Fact]
    public async Task Classification_needs_setup_permission_a_reason_and_a_second_confirmation_to_open_files()
    {
        var type = await TypeAsync(null);
        using (var viewer = As(new Person(900_040), [ClinicPermission.ProfilesView]))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Classification = "health" }));
        using var h = AsDoctor();
        var form = (await h.Classification.FormAsync(type))!;
        Assert.Equal("none", form.Expected);
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "none", Classification = "health", Reason = "short" }), "reason");
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "none", Classification = "unknown", Reason = "Synthetic: doctor reviewed the form" }));
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "health", Classification = "health", Reason = "Synthetic: doctor reviewed the form" }), "Someone else");
        Ok(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "none", Classification = "health", Reason = "Synthetic: doctor reviewed the form" }));
        Assert.True(await h.Db.ModuleActivities.AnyAsync(a => a.Module == ErpModule.HealthClinic && a.RecordType == DocumentClassificationService.RecordType && a.RecordId == type
            && a.Summary!.Contains("Synthetic: doctor reviewed the form")));

        // Health → Not health: the affected count must match and be confirmed.
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "health", Classification = "not-health", Reason = "Synthetic: not medical after all", AffectedFiles = 0 }), "Confirm");
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "health", Classification = "not-health", Reason = "Synthetic: not medical after all", AffectedFiles = 3, ConfirmOpen = true }), "changed");
        Ok(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "health", Classification = "not-health", Reason = "Synthetic: not medical after all", AffectedFiles = 0, ConfirmOpen = true }));
        Assert.False((await h.Db.StudentDocumentTypes.AsNoTracking().SingleAsync(t => t.Id == type)).IsHealthDocument);
        // There is no way back to "Not assessed".
        Refused(await h.Classification.ClassifyAsync(new ClassificationForm { TypeId = type, Expected = "not-health", Classification = null, Reason = "Synthetic: back to unassessed" }));
        var page = await h.Classification.PageAsync();
        Assert.Contains(page.Types, t => t.Id == type);
        Assert.Contains(page.History, x => x.Summary.Contains("Synthetic: not medical after all"));
    }

    // ================================================================== D. admission upload (56) and transfer

    private async Task<(int AppId, int Year)> ApplicationAsync(Svc h, string grade = "G10")
    {
        var year = await YearAsync();
        var phone = "010" + Random.Shared.Next(10_000_000, 99_999_999);
        var r = await h.Admissions.SaveAsync(new AdmissionForm
        {
            AsApplication = true, AcademicYearId = year, TargetGrade = grade, ApplicantName = "Applicant " + DbFixture.Unique(),
            Guardian1Name = "Guardian " + DbFixture.Unique(), Guardian1Relationship = GuardianRelationship.Mother, Guardian1Phone = phone,
        });
        Ok(r);
        return (r.EntityId!.Value, year);
    }

    [Fact]
    public async Task The_admission_upload_checks_in_order_and_permission_56_is_write_only_and_in_no_template()
    {
        Assert.DoesNotContain(ClinicCatalog.Catalog.Templates, t => t.Permissions.Contains((int)ClinicPermission.HealthDocumentsAdmissionUpload));
        var health = await TypeAsync(true);
        var unassessed = await TypeAsync(null);
        var plain = await TypeAsync(false);
        int app;
        using (var admin = AsSuperAdmin())
            (app, _) = await ApplicationAsync(admin);

        // 1. verified sign-in, module on.
        using (var u = As(new Person(900_050, verified: false), [ClinicPermission.HealthDocumentsAdmissionUpload]))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => u.Uploads.UploadAsync(app, health, Pdf(), null));
        using (var off = As(new Person(900_050), [ClinicPermission.HealthDocumentsAdmissionUpload], enabled: false))
            await Assert.ThrowsAsync<ClinicDisabledException>(() => off.Uploads.UploadAsync(app, health, Pdf(), null));
        // 2. permission 56 (the Super Admin holds it through the role; staff need it given).
        using (var none = As(new Person(900_051), [ClinicPermission.HealthDocumentsOpen]))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => none.Uploads.UploadAsync(app, health, Pdf(), null));
        // 3. admission access (56 alone is not enough).
        var (clerk, _) = await fx.NewTeacherAsync();
        using (var c = As(new Person(clerk), [ClinicPermission.HealthDocumentsAdmissionUpload]))
        {
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => c.Uploads.UploadAsync(app, health, Pdf(), null));
            Assert.False(await c.Clinic.AnyAsync());                                         // 56 opens no clinic page or sidebar link
        }
        await using (var db = fx.NewContext())
            Ok(await new ModuleGrantService(db, new Person(superAdmin: true)).GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = clerk, Scope = ModuleGrantScope.WholeSchool,
                Permissions = [(int)StudentAffairsPermission.AdmissionsView, (int)StudentAffairsPermission.AdmissionsManage],
            }));
        using var h = As(new Person(clerk), [ClinicPermission.HealthDocumentsAdmissionUpload]);
        Refused(await h.Uploads.UploadAsync(999_999_9, health, Pdf(), null), "no longer exists");
        Refused(await h.Uploads.UploadAsync(app, unassessed, Pdf(), null), HealthDocumentLabels.NotClassified);
        Refused(await h.Uploads.UploadAsync(app, plain, Pdf(), null), "not a health document");
        Refused(await h.Uploads.UploadAsync(app, health, null, null), "Choose the file");
        var exe = Encoding.ASCII.GetBytes("MZ synthetic not a pdf");
        Refused(await h.Uploads.UploadAsync(app, health, new FormFile(new MemoryStream(exe), 0, exe.Length, "File", "x.pdf") { Headers = new HeaderDictionary(), ContentType = "application/pdf" }, null));
        Refused(await h.Uploads.UploadAsync(app, health, new FormFile(new MemoryStream(exe), 0, exe.Length, "File", "x.exe") { Headers = new HeaderDictionary() }, null));
        Assert.False(await h.Db.ClinicFiles.AnyAsync(f => f.ApplicationId == app));

        var ok = await h.Uploads.UploadAsync(app, health, Pdf("admission-health.pdf"), "Synthetic note");
        Ok(ok);
        var file = await h.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.ApplicationId == app);
        Assert.Null(file.StudentId);
        Assert.Equal(ClinicFileOwnerType.HealthDocument, file.OwnerType);
        Assert.Equal(health, file.DocumentTypeId);
        Assert.Equal(clerk, file.UploadedByStaffId);
        var saDoc = await h.Db.StudentDocuments.AsNoTracking().SingleAsync(d => d.Id == ok.EntityId);
        Assert.Null(saDoc.StoredName);                                                        // nothing in the Student Affairs store
        Assert.Equal(file.StudentDocumentId, saDoc.Id);
        Assert.DoesNotContain(await h.Db.ModuleActivities.AsNoTracking().Where(a => a.RecordType == AdmissionHealthUploadService.RecordType && a.RecordId == file.Id).ToListAsync(),
            a => (a.Summary ?? "").Contains("admission-health.pdf"));                         // audit without the file name
        // 56 cannot open or list anything.
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Documents.OpenClinicFileAsync(file.Id));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Documents.ApplicationFilesAsync());
        // Student Affairs sees metadata only.
        h.Db.ChangeTracker.Clear();
        var line = (await h.Admissions.GetAsync(app))!.Documents.Single(d => d.TypeId == health);
        Assert.True(line.KeptByClinic);
        Assert.True(line.ContentProtected);
        Assert.False(line.HasFile);
        using (var sa = AsSuperAdmin())
            Assert.Null(await sa.SaDocuments.OpenAsync(saDoc.Id));                             // even with Student Affairs document access

        // A closed application refuses uploads.
        await using (var db = fx.NewContext())
            await db.AdmissionApplications.Where(a => a.Id == app).ExecuteUpdateAsync(u => u.SetProperty(a => a.Status, AdmissionStatus.Withdrawn));
        Refused(await h.Uploads.UploadAsync(app, health, Pdf(), null), "closed");
    }

    [Fact]
    public async Task Enrolment_moves_clinic_files_in_its_transaction_keeping_identity_bytes_and_hash_and_a_failure_leaves_them_with_the_application()
    {
        var health = await TypeAsync(true);
        using var h = AsDoctor();
        using var admin = AsSuperAdmin();
        var (app, _) = await ApplicationAsync(admin);
        // The uploader: permission 56 (in no template) plus admission access from Student Affairs grants.
        var (clerk, _) = await fx.NewTeacherAsync();
        await using (var db = fx.NewContext())
            Ok(await new ModuleGrantService(db, new Person(superAdmin: true)).GrantAsync(StudentAffairsCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = clerk, Scope = ModuleGrantScope.WholeSchool,
                Permissions = [(int)StudentAffairsPermission.AdmissionsView, (int)StudentAffairsPermission.AdmissionsManage],
            }));
        using (var c = As(new Person(clerk), [ClinicPermission.HealthDocumentsAdmissionUpload]))
            Ok(await c.Uploads.UploadAsync(app, health, Pdf("enrol.pdf"), null));
        var before = await h.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.ApplicationId == app);
        var bytesBefore = await ReadAsync(h, before.Id);

        // Outside a transaction the transfer refuses; inside a rolled-back one nothing changes.
        var transfer = new ClinicFileTransfer(admin.Db, new ModuleActivityLog(admin.Db, admin.User), admin.User);
        var (studentId, _, _) = await StudentAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => transfer.MoveFromApplicationAsync(app, studentId, "X"));
        await using (var tx = await admin.Db.Database.BeginTransactionAsync())
        {
            Assert.Equal(1, await transfer.MoveFromApplicationAsync(app, studentId, "X"));
            await admin.Db.SaveChangesAsync();
            await tx.RollbackAsync();
        }
        admin.Db.ChangeTracker.Clear();
        var still = await admin.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.Id == before.Id);
        Assert.Equal(app, still.ApplicationId);
        Assert.Null(still.StudentId);
        Assert.Null(still.TransferredAt);

        // A refused enrolment (not approved yet) leaves it with the application.
        var cls = await G10TestClassAsync();
        Assert.False((await admin.Admissions.EnrollAsync(app, new AdmissionEnrollForm { ClassId = cls, Guardian1LinkId = 0 })).Succeeded);
        Assert.Equal(app, (await admin.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.Id == before.Id)).ApplicationId);

        Ok(await admin.Admissions.MoveAsync(app, AdmissionStatus.UnderReview, null, null, null));
        Ok(await admin.Admissions.MoveAsync(app, AdmissionStatus.Approved, null, null, null));
        admin.Db.ChangeTracker.Clear();
        var enrolled = await admin.Admissions.EnrollAsync(app, new AdmissionEnrollForm { ClassId = cls, Guardian1LinkId = 0 });
        Ok(enrolled);
        var after = await admin.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.Id == before.Id);
        Assert.Equal(enrolled.EntityId, after.StudentId);
        Assert.Null(after.ApplicationId);
        Assert.Equal(app, after.TransferredFromApplicationId);
        Assert.NotNull(after.TransferredAt);
        Assert.NotNull(after.TransferredBy);
        Assert.Equal(before.StoredName, after.StoredName);
        Assert.Equal(before.Sha256, after.Sha256);
        Assert.Equal(before.KeyVersion, after.KeyVersion);
        Assert.Equal(before.UploadedBy, after.UploadedBy);
        Assert.Equal(bytesBefore, await ReadAsync(h, after.Id));                               // same bytes, no re-encryption needed
        Assert.True(await admin.Db.ModuleActivities.AnyAsync(a => a.RecordType == AdmissionHealthUploadService.RecordType && a.RecordId == before.Id && a.Action == "Moved to student"));
        // A retry moves nothing more.
        await using (var tx = await admin.Db.Database.BeginTransactionAsync())
        {
            Assert.Equal(0, await transfer.MoveFromApplicationAsync(app, enrolled.EntityId!.Value, "X"));
            await tx.RollbackAsync();
        }
        // The clinic now lists it on the student's record.
        Assert.Contains((await h.Documents.StudentAsync(enrolled.EntityId!.Value))!.ClinicFiles, f => f.Id == before.Id && f.TransferredFromApplicationId == app);
    }

    private async Task<int> G10TestClassAsync()
    {
        await using var db = fx.NewContext();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            // A G10 class with a unique three-letter section (Grade 12 is not activated in the test database, so it takes no classes).
            var r = await DbFixture.Classes(db).CreateAsync("G10" + new string(DbFixture.Unique().Where(char.IsLetter).Take(3).Select(char.ToUpperInvariant).ToArray()), 40, true);
            if (r.Succeeded) return r.EntityId!.Value;
        }
        throw new InvalidOperationException("Could not create a test class.");
    }

    private static async Task<byte[]> ReadAsync(Svc h, int fileId)
    {
        var f = (await h.Documents.OpenClinicFileAsync(fileId))!;
        using var ms = new MemoryStream();
        await f.Content.CopyToAsync(ms);
        await f.Content.DisposeAsync();
        return ms.ToArray();
    }

    [Fact]
    public async Task Clinic_files_open_only_with_permission_55_and_every_download_is_logged_first()
    {
        var (student, _, guardian) = await StudentAsync();
        using var h = AsDoctor();
        var r = await h.Consents.RecordAsync(new ClinicConsentForm
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.StandingMedication, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v2",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, File = Pdf("copy.pdf"),
        });
        Ok(r);
        var file = await h.Db.ClinicFiles.AsNoTracking().SingleAsync(f => f.OwnerType == ClinicFileOwnerType.HealthConsent && f.OwnerId == r.EntityId);
        var bytes = await ReadAsync(h, file.Id);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Contains(await LogsAsync(student), l => l.RecordType == ClinicDocumentService.ClinicFileRecordType && l.RecordId == file.Id && l.Action == SensitiveAccessAction.Download);
        Assert.Null(await h.Documents.OpenClinicFileAsync(int.MaxValue));
        // The stored bytes on disk are not the plain file.
        var root = DbFixture.ClinicFileRoot;
        var onDisk = Directory.EnumerateFiles(root, file.StoredName + "*", SearchOption.AllDirectories).Single();
        Assert.DoesNotContain("%PDF", Encoding.ASCII.GetString(await File.ReadAllBytesAsync(onDisk)));
        using var viewer = As(new Person(900_070), [ClinicPermission.ProfilesView, ClinicPermission.ConsentsRecord]);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Documents.OpenClinicFileAsync(file.Id));
    }

    // ================================================================== migration

    [Fact]
    public async Task The_phase_1b_migration_only_adds_and_its_rollback_is_refused_while_phase_1b_data_exists()
    {
        var up = new HealthClinicPhase1bRecords().UpOperations;
        Assert.DoesNotContain(up, o => o is DropTableOperation or DropColumnOperation or SqlOperation or UpdateDataOperation or InsertDataOperation);
        Assert.Contains(up, o => o is AddColumnOperation { Table: "StudentDocumentTypes", Name: "IsHealthDocument", IsNullable: true, DefaultValue: null });
        var down = new HealthClinicPhase1bRecords().DownOperations;
        var guard = Assert.IsType<SqlOperation>(down[0]);
        Assert.Contains("THROW 50002", guard.Sql);

        await using var db = fx.NewContext();
        // The test run classified the seeded types, so the guard refuses (and nothing after it in the batch runs).
        Assert.True(await db.StudentDocumentTypes.AnyAsync(t => t.IsHealthDocument != null));
        var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(guard.Sql));
        Assert.Equal(50002, ex.Number);
    }
}
