using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;
using SchoolManagement.Web.Services.Pdf;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1d on the isolated test database with synthetic records only: medication orders (never inferred:
/// incomplete, expired, suspended and ended orders refuse doses), the append-only administration record (five rights, one dose
/// per scheduled time, one submission, corrections that always open an error report, no stock), controlled-medicine doses off by
/// default (Phase 1f makes them a school setting, tested in HealthClinicOwnerControlTests), the allergy check (consent-gated, override permission and reason), standing orders (approver, validity, purpose 7
/// consent), medication error reports, injury reports (O20, one per visit, incident link by reference only), sick-leave
/// certificates (intake cannot read; acceptance only asks Attendance) and Attendance's own excuses (no auto-approval, no
/// attendance record changed, streaks end at an approved excuse).
/// </summary>
[Collection("db")]
public sealed class HealthClinicCareTests(DbFixture fx)
{
    // ------------------------------------------------------------------ doubles

    private sealed class Person(int? staffId = null, bool superAdmin = false, bool verified = true, string? name = null) : ICurrentUser
    {
        public string? Name => name ?? (superAdmin ? "Super Admin" : $"Staff {staffId}");
        public int? StaffId => staffId;
        public bool IsVerified => verified;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => verified ? "acct-" + (staffId?.ToString() ?? "admin") : null;
        public string? AccountUserName => verified ? (superAdmin ? "superadmin@example.test" : $"staff{staffId}@example.test") : null;
    }

    private sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class ClinicGrants(SchoolDbContext db, ICurrentUser user, params ClinicPermission[] held) : IModuleAccess
    {
        private readonly ModuleAccess _real = new(db, user);
        public int? StaffId => user.StaffId;
        public bool IsSuperAdmin => user.IsSuperAdmin;
        public Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) =>
            module == ErpModule.HealthClinic ? Task.FromResult(true) : _real.HasAsync(module, permission, ct);
        public Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default) =>
            module == ErpModule.HealthClinic
                ? Task.FromResult(held.Contains((ClinicPermission)permission) ? ModuleReach.Everyone : ModuleReach.None)
                : _real.ReachAsync(module, permission, ct);
        public Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) => module == ErpModule.HealthClinic ? Task.FromResult(true) : _real.AnyAsync(module, ct);
    }

    private sealed record Svc(IServiceScope Scope, SchoolDbContext Db, ClinicMedicationService Meds, ClinicInjuryService Injuries, ClinicSickLeaveService SickLeave,
        AttendanceExcuseService Excuses, InjuryIncidentLinks Links, ClinicSettingsService Settings) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Svc As(ICurrentUser user, ClinicPermission[] held, bool enabled = true)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var clinic = new ClinicAccess(new ClinicGrants(db, user, held), user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = true }),
            new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = enabled, SyntheticDataOnly = true }));
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var logger = new SensitiveAccessLogger(db, user, accessor);
        var recorder = new ClinicAccessRecorder(db, logger);
        var activity = new ModuleActivityLog(db, user);
        var serials = new SerialNumberService(db);
        var cipher = sp.GetRequiredService<ClinicFieldCipher>();
        var history = new ClinicHistory(db, cipher, user);
        var store = sp.GetRequiredService<IClinicFileStore>();
        var settings = new ClinicSettingsService(db, clinic, activity);
        var alerts = new AttendanceAlertService(db, user);
        return new Svc(scope, db,
            new ClinicMedicationService(db, clinic, recorder, activity, history, user, serials, store, sp.GetRequiredService<IStudentPhotoStore>()),
            new ClinicInjuryService(db, clinic, recorder, activity, history, user, serials, sp.GetRequiredService<IPdfExportService>(),
                new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = enabled, SyntheticDataOnly = true })),
            new ClinicSickLeaveService(db, clinic, recorder, activity, history, user, serials, store, settings),
            new AttendanceExcuseService(db, user, alerts), new InjuryIncidentLinks(db, clinic), settings);
    }

    private static readonly ClinicPermission[] Nurse =
    [
        ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationErrorsReport, ClinicPermission.InjuriesReport,
        ClinicPermission.SickLeaveReceive, ClinicPermission.SickLeaveReview, ClinicPermission.VisitsLog, ClinicPermission.VisitsView,
    ];

    private static readonly ClinicPermission[] Lead =
    [
        .. Nurse, ClinicPermission.MedicationsAuthorize, ClinicPermission.MedicationsOverride, ClinicPermission.StandingOrdersManage,
        ClinicPermission.MedicationErrorsReview, ClinicPermission.InjuriesReview, ClinicPermission.SetupManage,
    ];

    private Svc AsNurse() => As(new Person(920_001, name: "Synthetic Nurse"), Nurse);
    private Svc AsLead() => As(new Person(920_002, name: "Synthetic Lead"), Lead);
    private Svc AsSuperAdmin() => As(new Person(superAdmin: true), [ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage]);

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
    private static void Refused(ServiceResult r, string? contains = null)
    {
        Assert.False(r.Succeeded, "Expected the action to be refused.");
        if (contains is not null) Assert.Contains(r.Errors, e => e.Value.Contains(contains, StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ synthetic data

    private async Task<(int StudentId, int ClassId, int GuardianId)> StudentAsync()
    {
        await using var db = fx.NewContext();
        var cls = await fx.NewClassAsync();
        var student = (await fx.NewStudentAsync(cls)).Item1;
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique(), Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian
        {
            StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Mother, IsPrimary = true, HasEducationalGuardianship = true, CanPickUp = true,
        });
        await db.SaveChangesAsync();
        return (student, cls, guardian.Id);
    }

    private async Task ConsentAsync(int student, int guardian, ConsentPurpose purpose = ConsentPurpose.HealthDataProcessing, ConsentStatus status = ConsentStatus.Granted)
    {
        await using var db = fx.NewContext();
        await db.GuardianConsents.Where(c => c.StudentId == student && c.Purpose == purpose && c.SupersededAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.SupersededAt, DateTime.UtcNow));
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = purpose, Status = status, WordingVersion = "Synthetic v1", AnsweredOn = SchoolTime.Current.Today,
            Method = ConsentMethod.SignedPaper, RecordedBy = "Test",
            Scope = purpose == ConsentPurpose.HealthDataProcessing ? ConsentScopes.Validate([ConsentScopes.ClinicRecords]).Canonical : null,
        });
        await db.SaveChangesAsync();
    }

    private async Task AllergyAsync(int student, string allergyClass)
    {
        await using var db = fx.NewContext();
        var now = DateTime.UtcNow;
        db.HealthConditions.Add(new HealthCondition
        {
            StudentId = student, Category = HealthConditionCategory.Allergy, Name = "Synthetic allergy", AllergyClass = allergyClass, Severity = ConditionSeverity.Critical,
            Source = ConditionSource.Guardian, CreatedAt = now, UpdatedAt = now,
        });
        await db.SaveChangesAsync();
    }

    private static MedicationOrderForm Complete(int student, int guardian, bool prn = false) => new()
    {
        StudentId = student, DrugName = "Synthetic medicine", Strength = "5 mg", Form = "Tablet", Dose = "1 tablet", Route = "By mouth",
        IsPrn = prn, ScheduleTimes = prn ? null : "10:00; 13:00", PrnIndication = prn ? "Synthetic indication" : null, MinIntervalMinutes = prn ? 240 : null, MaxDosesPerDay = prn ? 2 : null,
        StartDate = SchoolTime.Current.Today.AddDays(-1), EndDate = SchoolTime.Current.Today.AddDays(10), PrescriberName = "Dr Synthetic",
        ConsentGuardianId = guardian, ConsentOn = SchoolTime.Current.Today, OriginalPackageVerified = true, LabelExpiry = SchoolTime.Current.Today.AddYears(1),
    };

    private static DoseForm Given(int orderId, string? time = "10:00") => new()
    {
        SubmissionKey = Guid.NewGuid(), AuthorizationId = orderId, ScheduledTime = time, Outcome = MedicationOutcome.Given,
        Rights = [MedicationRights.Student, MedicationRights.Drug, MedicationRights.Dose, MedicationRights.Route, MedicationRights.Time],
    };

    private async Task<string> VersionAsync<T>(int id) where T : class
    {
        await using var db = fx.NewContext();
        var entity = await db.Set<T>().FindAsync(id);
        return SaVersion.Encode((byte[])db.Entry(entity!).Property("RowVersion").CurrentValue!);
    }

    private async Task<int> ActiveOrderAsync(int student, int guardian, bool prn = false)
    {
        using var s = AsLead();
        var r = await s.Meds.CreateOrderAsync(Complete(student, guardian, prn));
        Ok(r);
        Ok(await s.Meds.ActivateAsync(r.EntityId!.Value, await VersionAsync<MedicationAuthorization>(r.EntityId!.Value), null));
        return r.EntityId!.Value;
    }

    // ================================================================== medication orders

    [Fact]
    public async Task An_order_is_never_inferred_incomplete_orders_cannot_be_authorized_and_unauthorized_orders_refuse_doses()
    {
        var (st, _, g) = await StudentAsync();
        using var s = AsLead();
        var incomplete = Complete(st, g);
        incomplete.PrescriberName = null;
        incomplete.ConsentGuardianId = null;
        incomplete.OriginalPackageVerified = false;
        var r = await s.Meds.CreateOrderAsync(incomplete);
        Ok(r);
        var id = r.EntityId!.Value;
        Assert.Equal(MedicationAuthorizationStatus.PendingAuthorization, (await s.Db.MedicationAuthorizations.AsNoTracking().SingleAsync(o => o.Id == id)).Status);

        // A pending order refuses every dose, whatever the form says.
        Refused(await s.Meds.RecordDoseAsync(Given(id)), "No dose can be recorded");
        var activate = await s.Meds.ActivateAsync(id, await VersionAsync<MedicationAuthorization>(id), null);
        Refused(activate, "prescriber");
        Assert.Contains(activate.Errors, e => e.Value.Contains("consent", StringComparison.Ordinal));
        Assert.Contains(activate.Errors, e => e.Value.Contains("package", StringComparison.Ordinal));

        // The database refuses an active order without its checks too.
        await using (var db = fx.NewContext())
        {
            await Assert.ThrowsAnyAsync<Exception>(() => db.MedicationAuthorizations.Where(o => o.Id == id)
                .ExecuteUpdateAsync(u => u.SetProperty(o => o.Status, MedicationAuthorizationStatus.Active)));
        }

        // Only the authorizing permission can activate; the nurse cannot.
        var (st2, _, g2) = await StudentAsync();
        using (var nurse = AsNurse())
        {
            var made = await nurse.Meds.CreateOrderAsync(Complete(st2, g2));
            Ok(made);
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Meds.ActivateAsync(made.EntityId!.Value, null, null));
        }
        // Validation: dates and schedule.
        var bad = Complete(st, g);
        bad.EndDate = bad.StartDate!.Value.AddDays(-1);
        bad.ScheduleTimes = "not a time";
        var badResult = await s.Meds.CreateOrderAsync(bad);
        Refused(badResult);
        Assert.Contains(badResult.Errors, e => e.Key == nameof(MedicationOrderForm.EndDate));
        Assert.Contains(badResult.Errors, e => e.Key == nameof(MedicationOrderForm.ScheduleTimes));
    }

    [Fact]
    public async Task Expired_suspended_and_ended_orders_and_expired_labels_refuse_doses()
    {
        var (st, _, g) = await StudentAsync();
        var id = await ActiveOrderAsync(st, g);
        using var s = AsLead();

        // Label expired after authorization: a given dose is refused (a refusal can still be recorded).
        await using (var db = fx.NewContext())
            await db.MedicationAuthorizations.Where(o => o.Id == id).ExecuteUpdateAsync(u => u.SetProperty(o => o.LabelExpiry, SchoolTime.Current.Today.AddDays(-1)));
        Refused(await s.Meds.RecordDoseAsync(Given(id)), "label expired");
        var refusedDose = Given(id, "13:00");
        refusedDose.Outcome = MedicationOutcome.Refused;
        refusedDose.Rights = [];
        Ok(await s.Meds.RecordDoseAsync(refusedDose));

        // Order ended by date.
        await using (var db = fx.NewContext())
            await db.MedicationAuthorizations.Where(o => o.Id == id).ExecuteUpdateAsync(u => u
                .SetProperty(o => o.LabelExpiry, SchoolTime.Current.Today.AddYears(1)).SetProperty(o => o.EndDate, SchoolTime.Current.Today.AddDays(-1)));
        Refused(await s.Meds.RecordDoseAsync(Given(id)), "ended");

        // Suspended and ended orders: reason required; doses refused.
        var (st2, _, g2) = await StudentAsync();
        var id2 = await ActiveOrderAsync(st2, g2);
        Refused(await s.Meds.SetStatusAsync(id2, MedicationAuthorizationStatus.Suspended, null, await VersionAsync<MedicationAuthorization>(id2)), "reason");
        Ok(await s.Meds.SetStatusAsync(id2, MedicationAuthorizationStatus.Suspended, "Synthetic pause", await VersionAsync<MedicationAuthorization>(id2)));
        Refused(await s.Meds.RecordDoseAsync(Given(id2)), "suspended");
        Refused(await s.Meds.SetStatusAsync(id2, MedicationAuthorizationStatus.Ended, "Done", "AAAAAAAAAAA="), "Someone else");
        Ok(await s.Meds.SetStatusAsync(id2, MedicationAuthorizationStatus.Ended, "Course finished", await VersionAsync<MedicationAuthorization>(id2)));
        Refused(await s.Meds.ActivateAsync(id2, await VersionAsync<MedicationAuthorization>(id2), null), "ended order");
    }

    [Fact]
    public async Task The_administration_record_needs_the_five_rights_and_holds_one_dose_per_time_and_per_submission()
    {
        var (st, _, g) = await StudentAsync();
        var id = await ActiveOrderAsync(st, g);
        using var s = AsNurse();

        var noRights = Given(id);
        noRights.Rights = [MedicationRights.Student, MedicationRights.Drug];
        Refused(await s.Meds.RecordDoseAsync(noRights), "right student");
        Refused(await s.Meds.RecordDoseAsync(Given(id, "11:11")), "scheduled times");
        var held = Given(id);
        held.Outcome = MedicationOutcome.Held;
        held.Rights = [];
        Refused(await s.Meds.RecordDoseAsync(held), "why");

        var dose = Given(id);
        Ok(await s.Meds.RecordDoseAsync(dose));
        Refused(await s.Meds.RecordDoseAsync(dose), "already recorded");                  // the same submission again
        Refused(await s.Meds.RecordDoseAsync(Given(id)), "already recorded");              // another submission, same scheduled dose

        // The database holds one first record per scheduled dose even if the check were skipped.
        await using (var db = fx.NewContext())
        {
            var first = await db.MedicationAdministrations.AsNoTracking().SingleAsync(a => a.AuthorizationId == id);
            Assert.Equal(MedicationRights.All, first.RightsConfirmed);
            Assert.Equal("1 tablet", first.DoseGiven);
            db.MedicationAdministrations.Add(new MedicationAdministration
            {
                SubmissionKey = Guid.NewGuid(), StudentId = st, AuthorizationId = id, ScheduledFor = first.ScheduledFor, GivenAt = DateTime.UtcNow,
                Outcome = MedicationOutcome.Refused, CreatedAt = DateTime.UtcNow,
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        await using (var db = fx.NewContext())
        {
            // A "given" row without all five rights is refused by the database.
            db.MedicationAdministrations.Add(new MedicationAdministration
            {
                SubmissionKey = Guid.NewGuid(), StudentId = st, AuthorizationId = id, GivenAt = DateTime.UtcNow, Outcome = MedicationOutcome.Given,
                RightsConfirmed = MedicationRights.Student, CreatedAt = DateTime.UtcNow,
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // Nothing about stock: no quantity, balance or expiry-tracking columns in the medication model.
        foreach (var type in new[] { typeof(MedicationAuthorization), typeof(StandingOrder), typeof(MedicationAdministration), typeof(MedicationErrorReport) })
            Assert.DoesNotContain(type.GetProperties(), p => p.Name.Contains("Quantity") || p.Name.Contains("Stock") || p.Name.Contains("Balance") || p.Name.Contains("Batch"));

        // No edit or delete exists on the service.
        Assert.DoesNotContain(typeof(IClinicMedicationService).GetMethods(), m => m.Name.Contains("Delete") || m.Name.Contains("UpdateDose") || m.Name.Contains("EditDose"));
    }

    [Fact]
    public async Task As_needed_doses_follow_the_written_interval_and_daily_maximum_with_a_reason_to_continue()
    {
        var (st, _, g) = await StudentAsync();
        var id = await ActiveOrderAsync(st, g, prn: true);
        using var s = AsNurse();
        Ok(await s.Meds.RecordDoseAsync(Given(id, null)));
        var second = Given(id, null);
        Refused(await s.Meds.RecordDoseAsync(second), "240 minutes");
        second.OverrideReason = "Synthetic reason given by the doctor on the phone";
        Ok(await s.Meds.RecordDoseAsync(second));
        var third = Given(id, null);
        third.OverrideReason = null;
        var r = await s.Meds.RecordDoseAsync(third);
        Refused(r, "maximum of 2");
        await using var db = fx.NewContext();
        var rows = await db.MedicationAdministrations.AsNoTracking().Where(a => a.AuthorizationId == id).OrderBy(a => a.Id).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal(MedicationOverride.Interval, rows[1].Overrides);
        Assert.NotNull(rows[1].OverrideBy);
    }

    [Fact]
    public async Task Controlled_medicine_doses_need_their_own_permission()
    {
        var (st, _, g) = await StudentAsync();
        using var s = AsLead();
        var form = Complete(st, g);
        form.IsControlled = true;
        var made = await s.Meds.CreateOrderAsync(form);
        Ok(made);
        var id = made.EntityId!.Value;
        Ok(await s.Meds.ActivateAsync(id, await VersionAsync<MedicationAuthorization>(id), null));
        Refused(await s.Meds.RecordDoseAsync(Given(id)), MedicationLabels.ControlledPermission);   // on by default, but only with permission 36
        await using var db = fx.NewContext();
        Assert.False(await db.MedicationAdministrations.AnyAsync(a => a.AuthorizationId == id));
    }

    [Fact]
    public async Task The_allergy_check_reads_only_with_consent_and_a_conflict_needs_the_override_permission_and_a_reason()
    {
        var (st, _, g) = await StudentAsync();
        await AllergyAsync(st, "Synthetic class");
        using var lead = AsLead();
        var form = Complete(st, g);
        form.AllergyClass = "Synthetic class";
        var made = await lead.Meds.CreateOrderAsync(form);
        Ok(made);
        var id = made.EntityId!.Value;

        // Without the clinic-records consent the check is unavailable (shown as such, never assumed clear).
        var page = await lead.Meds.OrderAsync(id);
        Assert.False(page!.AllergyCheckAvailable);
        Assert.False(page.AllergyConflict);

        await ConsentAsync(st, g);
        page = await lead.Meds.OrderAsync(id);
        Assert.True(page!.AllergyCheckAvailable);
        Assert.True(page.AllergyConflict);
        Refused(await lead.Meds.ActivateAsync(id, page.Version, null), "allergy");
        Ok(await lead.Meds.ActivateAsync(id, page.Version, "Synthetic: doctor confirmed tolerance"));

        // Giving: the nurse without the override permission is refused; the lead needs a reason.
        using (var nurse = AsNurse())
            Refused(await nurse.Meds.RecordDoseAsync(Given(id)), "Only someone allowed to override");
        var dose = Given(id);
        Refused(await lead.Meds.RecordDoseAsync(dose), "matches a recorded allergy");
        dose.OverrideReason = "Synthetic override reason";
        Ok(await lead.Meds.RecordDoseAsync(dose));
        await using var db = fx.NewContext();
        Assert.Equal(MedicationOverride.AllergyConflict, (await db.MedicationAdministrations.AsNoTracking().SingleAsync(a => a.AuthorizationId == id)).Overrides);
    }

    [Fact]
    public async Task A_correction_is_a_new_row_that_always_opens_a_medication_error_report()
    {
        var (st, _, g) = await StudentAsync();
        var id = await ActiveOrderAsync(st, g);
        using var s = AsNurse();
        Ok(await s.Meds.RecordDoseAsync(Given(id)));
        var original = await s.Db.MedicationAdministrations.AsNoTracking().SingleAsync(a => a.AuthorizationId == id);

        var correction = new DoseCorrectionForm { SubmissionKey = Guid.NewGuid(), Outcome = MedicationOutcome.Refused, CorrectionReason = "Recorded on the wrong student" };
        Refused(await s.Meds.CorrectDoseAsync(original.Id, correction), "kind of error");
        correction.ErrorType = MedicationErrorType.Documentation;
        var r = await s.Meds.CorrectDoseAsync(original.Id, correction);
        Ok(r);

        await using (var db = fx.NewContext())
        {
            var rows = await db.MedicationAdministrations.AsNoTracking().Where(a => a.AuthorizationId == id).OrderBy(a => a.Id).ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.Equal(MedicationOutcome.Given, rows[0].Outcome);                    // the original is untouched
            Assert.Equal(original.Id, rows[1].CorrectsId);
            var report = await db.MedicationErrorReports.AsNoTracking().SingleAsync(e => e.Id == r.EntityId);
            Assert.Equal(original.Id, report.AdministrationId);
            Assert.StartsWith("MAE-", report.Number);
            Assert.Equal(MedicationErrorStatus.Open, report.Status);
        }
        var again = new DoseCorrectionForm { SubmissionKey = Guid.NewGuid(), Outcome = MedicationOutcome.Given, CorrectionReason = "x", ErrorType = MedicationErrorType.Other };
        Refused(await s.Meds.CorrectDoseAsync(original.Id, again), "already corrected");
        var correctionRow = await s.Db.MedicationAdministrations.AsNoTracking().SingleAsync(a => a.CorrectsId == original.Id);
        Refused(await s.Meds.CorrectDoseAsync(correctionRow.Id, again), "cannot itself be corrected");
    }

    // ================================================================== standing orders

    [Fact]
    public async Task Standing_orders_need_the_approving_doctor_and_validity_and_doses_need_the_standing_medication_consent()
    {
        var (st, _, g) = await StudentAsync();
        using var lead = AsLead();
        var empty = await lead.Meds.CreateStandingOrderAsync(new StandingOrderForm { DrugName = "Synthetic", Form = "Tablet", Dose = "1", Route = "By mouth", Indication = "Synthetic" });
        Refused(empty);
        Assert.Contains(empty.Errors, e => e.Key == nameof(StandingOrderForm.ApprovedByName));
        Assert.Contains(empty.Errors, e => e.Key == nameof(StandingOrderForm.ApprovedOn));
        Assert.Contains(empty.Errors, e => e.Key == nameof(StandingOrderForm.ValidUntil));
        var today = SchoolTime.Current.Today;
        var future = await lead.Meds.CreateStandingOrderAsync(new StandingOrderForm
        {
            DrugName = "Synthetic", Form = "Tablet", Dose = "1", Route = "By mouth", Indication = "Synthetic", ApprovedByName = "Dr Synthetic",
            ApprovedOn = today.AddDays(1), ValidFrom = today, ValidUntil = today.AddDays(30),
        });
        Refused(future, "future");
        var made = await lead.Meds.CreateStandingOrderAsync(new StandingOrderForm
        {
            DrugName = "Synthetic standing", Form = "Tablet", Dose = "1 tablet", Route = "By mouth", Indication = "Synthetic indication", ApprovedByName = "Dr Synthetic",
            ApprovedOn = today, ValidFrom = today, ValidUntil = today.AddDays(30), MaxPerDay = 1,
        });
        Ok(made);
        var so = made.EntityId!.Value;

        using (var nurse = AsNurse())
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Meds.CreateStandingOrderAsync(new StandingOrderForm()));

        DoseForm Standing() => new()
        {
            SubmissionKey = Guid.NewGuid(), StandingOrderId = so, StudentId = st, Outcome = MedicationOutcome.Given,
            Rights = [MedicationRights.Student, MedicationRights.Drug, MedicationRights.Dose, MedicationRights.Route, MedicationRights.Time],
        };
        Refused(await lead.Meds.RecordDoseAsync(Standing()), "No consent recorded");
        await ConsentAsync(st, g, ConsentPurpose.HealthDataProcessing);            // the health-data consent is not the standing-medication consent
        Refused(await lead.Meds.RecordDoseAsync(Standing()), "No consent recorded");
        await ConsentAsync(st, g, ConsentPurpose.StandingMedication, ConsentStatus.Declined);
        Refused(await lead.Meds.RecordDoseAsync(Standing()), "not granted");
        await ConsentAsync(st, g, ConsentPurpose.StandingMedication);
        Ok(await lead.Meds.RecordDoseAsync(Standing()));
        Refused(await lead.Meds.RecordDoseAsync(Standing()), "maximum of 1");

        Refused(await lead.Meds.RevokeStandingOrderAsync(so, null, await VersionAsync<StandingOrder>(so)), "reason");
        Ok(await lead.Meds.RevokeStandingOrderAsync(so, "Synthetic: superseded", await VersionAsync<StandingOrder>(so)));
        var afterRevoke = Standing();
        afterRevoke.OverrideReason = "x";
        Refused(await lead.Meds.RecordDoseAsync(afterRevoke), "revoked");
    }

    // ================================================================== medication error reports

    [Fact]
    public async Task Medication_error_reports_are_numbered_reviewed_by_the_review_permission_and_hold_no_fault_field()
    {
        var (st, _, _) = await StudentAsync();
        using var nurse = AsNurse();
        var missing = await nurse.Meds.CreateErrorAsync(new MedicationErrorForm { StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-10) });
        Refused(missing);
        Assert.Contains(missing.Errors, e => e.Key == nameof(MedicationErrorForm.Description));
        Assert.Contains(missing.Errors, e => e.Key == nameof(MedicationErrorForm.ErrorType));
        var r = await nurse.Meds.CreateErrorAsync(new MedicationErrorForm
        {
            StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-10), ErrorType = MedicationErrorType.WrongTime, Description = "Synthetic: dose given 40 minutes late",
        });
        Ok(r);
        var id = r.EntityId!.Value;
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Meds.ReviewErrorAsync(id, new MedicationErrorReviewForm()));

        using var lead = AsLead();
        var page = await lead.Meds.ErrorAsync(id);
        Assert.Equal("Synthetic: dose given 40 minutes late", page!.Description);
        Refused(await lead.Meds.ReviewErrorAsync(id, new MedicationErrorReviewForm { Version = page.Version, Status = MedicationErrorStatus.Reviewed }), "Write the review");
        Ok(await lead.Meds.ReviewErrorAsync(id, new MedicationErrorReviewForm
        {
            Version = page.Version, Status = MedicationErrorStatus.Closed, ReviewNote = "Synthetic learning", DoctorInformed = true,
        }));
        await using var db = fx.NewContext();
        var stored = await db.MedicationErrorReports.AsNoTracking().SingleAsync(e => e.Id == id);
        Assert.Equal(MedicationErrorStatus.Closed, stored.Status);
        Assert.NotNull(stored.DoctorInformedAt);
        Assert.DoesNotContain("Synthetic", stored.Description);                          // encrypted at rest
        Assert.DoesNotContain(typeof(MedicationErrorReport).GetProperties(), p => p.Name.Contains("Fault") || p.Name.Contains("Blame") || p.Name.Contains("Discipl"));
    }

    // ================================================================== injuries

    [Fact]
    public async Task Injury_reports_keep_clinical_detail_behind_consent_and_hold_one_report_per_visit()
    {
        var (st, cls, g) = await StudentAsync();
        using var s = AsLead();
        var form = new InjuryForm { StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-20), LocationKind = InjuryLocationKind.Yard, InjuryType = InjuryType.Bruise };
        Refused(await s.Injuries.SaveAsync(null, form), "Clinical details cannot be recorded");                // clinical field without consent
        form.InjuryType = null;
        form.WitnessNames = "Synthetic Witness\nSynthetic Witness";
        var r = await s.Injuries.SaveAsync(null, form);
        Ok(r);
        var id = r.EntityId!.Value;
        var page = await s.Injuries.GetAsync(id);
        Assert.False(page!.ClinicalShown);
        Assert.StartsWith("INJ-", page.Report.Number);
        Assert.Single(page.Witnesses);

        await ConsentAsync(st, g);
        var edit = (await s.Injuries.FormAsync(0, null, id))!.Form;
        edit.InjuryType = InjuryType.Bruise;
        edit.Severity = InjurySeverity.Minor;
        edit.FirstAid = "Synthetic cold pack";
        Ok(await s.Injuries.SaveAsync(id, edit));
        page = await s.Injuries.GetAsync(id);
        Assert.True(page!.ClinicalShown);
        Assert.Equal("Synthetic cold pack", page.FirstAid);
        await using (var db = fx.NewContext())
            Assert.DoesNotContain("cold pack", (await db.InjuryReports.AsNoTracking().SingleAsync(x => x.Id == id)).FirstAid);

        Ok(await s.Injuries.SubmitAsync(id, page.Version));
        Refused(await s.Injuries.SaveAsync(id, edit), "submitted");
        Ok(await s.Injuries.ReviewAsync(id, "Synthetic review", close: true, await VersionAsync<InjuryReport>(id)));

        // One report per clinic visit.
        int visit;
        await using (var db = fx.NewContext())
        {
            var v = new ClinicVisit
            {
                Number = "CV-T-" + DbFixture.Unique()[..6], StudentId = st, Source = ClinicVisitSource.WalkIn, Status = ClinicVisitStatus.Closed, Location = ClinicVisitLocation.Assessment,
                ArrivedAt = DateTime.UtcNow.AddMinutes(-30), LeftAt = DateTime.UtcNow, Disposition = ClinicDisposition.ReturnedToClass, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            };
            db.ClinicVisits.Add(v);
            await db.SaveChangesAsync();
            visit = v.Id;
        }
        var first = new InjuryForm { StudentId = st, ClinicVisitId = visit, OccurredAt = SchoolTime.Current.Now.AddMinutes(-30), LocationKind = InjuryLocationKind.Classroom };
        Ok(await s.Injuries.SaveAsync(null, first));
        Refused(await s.Injuries.SaveAsync(null, first), "already has an injury report");
        _ = cls;
    }

    [Fact]
    public async Task The_incident_link_reuses_a_submitted_incident_that_lists_the_student_and_copies_nothing()
    {
        var (st, stClass, _) = await StudentAsync();
        var (other, otherClass, _) = await StudentAsync();
        var tag = DbFixture.Unique()[..6].ToUpperInvariant();
        int draftId, otherId, goodId;
        await using (var db = fx.NewContext())
        {
            Incident New(string suffix, bool draft) => new() { ReferenceId = $"T{tag}{suffix}", Category = "Test", ReportingDepartment = "Test", IncidentDate = SchoolTime.Current.Today, IsDraft = draft };
            var draft = New("D", true);
            var otherIncident = New("O", false);
            var good = New("G", false);
            db.Incidents.AddRange(draft, otherIncident, good);
            await db.SaveChangesAsync();
            db.IncidentStudents.AddRange(new IncidentStudent { IncidentId = draft.Id, StudentId = st, SchoolClassId = stClass, Role = IncidentRole.AffectedStudent }, new IncidentStudent { IncidentId = otherIncident.Id, StudentId = other, SchoolClassId = otherClass, Role = IncidentRole.AffectedStudent },
                new IncidentStudent { IncidentId = good.Id, StudentId = st, SchoolClassId = stClass, Role = IncidentRole.AffectedStudent });
            await db.SaveChangesAsync();
            (draftId, otherId, goodId) = (draft.Id, otherIncident.Id, good.Id);
        }
        int incidentsBefore;
        await using (var db = fx.NewContext()) incidentsBefore = await db.Incidents.CountAsync();

        using var s = AsNurse();
        var r = await s.Injuries.SaveAsync(null, new InjuryForm { StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-5), LocationKind = InjuryLocationKind.Pitch });
        Ok(r);
        var id = r.EntityId!.Value;
        foreach (var reference in new[] { $"T{tag}D", $"T{tag}O", "INC-0000-0000" })
        {
            var refused = await s.Injuries.LinkIncidentAsync(id, reference, await VersionAsync<InjuryReport>(id));
            Refused(refused, ClinicInjuryService.LinkRefused);                            // one answer for all three
        }
        Ok(await s.Injuries.LinkIncidentAsync(id, $"t{tag}g", await VersionAsync<InjuryReport>(id)));
        Refused(await s.Injuries.LinkIncidentAsync(id, $"T{tag}G", await VersionAsync<InjuryReport>(id)), "already linked");

        await using (var db = fx.NewContext())
        {
            Assert.Equal(goodId, (await db.InjuryReports.AsNoTracking().SingleAsync(x => x.Id == id)).IncidentId);
            Assert.Equal(incidentsBefore, await db.Incidents.CountAsync());                // no incident created
        }
        var number = (await s.Injuries.GetAsync(id))!.Report.Number;
        Assert.Equal([number], await s.Links.ForIncidentAsync(goodId));
        using (var off = As(new Person(920_001), Nurse, enabled: false))
            Assert.Empty(await off.Links.ForIncidentAsync(goodId));
        Assert.Empty(await s.Links.ForIncidentAsync(draftId));
        _ = otherId;
    }

    // ================================================================== sick leave and attendance excuses

    [Fact]
    public async Task Sick_leave_intake_cannot_read_certificates_and_acceptance_creates_one_attendance_excuse_approved_by_default()
    {
        var (st, _, _) = await StudentAsync();
        var intake = As(new Person(920_010, name: "Synthetic Desk"), [ClinicPermission.SickLeaveReceive]);
        var today = SchoolTime.Current.Today;
        var form = new SickLeaveIntakeForm
        {
            StudentId = st, FromDate = today.AddDays(-3), ToDate = today.AddDays(-1), IssuerType = CertificateIssuerType.GovernmentHospital,
            IssuerName = "Synthetic Hospital", CertificateNumber = "SYN-" + DbFixture.Unique()[..6], Channel = CertificateChannel.StudentAffairsDesk,
        };
        var r = await intake.SickLeave.ReceiveAsync(form);
        Ok(r);
        var id = r.EntityId!.Value;
        Refused(await intake.SickLeave.ReceiveAsync(form), "already recorded");          // same certificate twice
        var list = await intake.SickLeave.ListAsync();
        Assert.True(list.IntakeOnly);
        var row = Assert.Single(list.Rows, x => x.Id == id);
        Assert.Null(row.FromDate);                                                         // no content for intake
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => intake.SickLeave.GetAsync(id));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => intake.SickLeave.FileAsync(id));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => intake.SickLeave.DecideAsync(id, true, null, null));
        intake.Dispose();

        int arrivalsBefore;
        await using (var db = fx.NewContext()) arrivalsBefore = await db.StudentArrivals.CountAsync(a => a.StudentId == st);
        using var nurse = AsNurse();
        var page = await nurse.SickLeave.GetAsync(id);
        Refused(await nurse.SickLeave.DecideAsync(id, false, null, page!.Version), "reason");
        Ok(await nurse.SickLeave.DecideAsync(id, true, null, page.Version));
        Refused(await nurse.SickLeave.DecideAsync(id, true, null, await VersionAsync<SickLeaveCertificate>(id)), "already decided");

        await using (var db = fx.NewContext())
        {
            var excuse = await db.AttendanceExcuses.AsNoTracking().SingleAsync(e => e.SupportingReferenceType == AttendanceExcuse.SickLeaveReference && e.SupportingReferenceId == id);
            Assert.Equal(AttendanceExcuseStatus.Approved, excuse.Status);                   // O6 default: approved on acceptance (Settings → Workflows)
            Assert.Equal((form.FromDate, form.ToDate), (excuse.FromDate, excuse.ToDate));
            Assert.StartsWith("SLC-", excuse.SupportingReferenceNumber);
            Assert.Equal(arrivalsBefore, await db.StudentArrivals.CountAsync(a => a.StudentId == st)); // no attendance record touched

            // One live excuse per certificate, enforced by the database.
            db.AttendanceExcuses.Add(new AttendanceExcuse
            {
                StudentId = st, FromDate = excuse.FromDate, ToDate = excuse.ToDate, ReasonCategory = AttendanceExcuseReason.MedicalCertificate,
                SupportingReferenceType = AttendanceExcuse.SickLeaveReference, SupportingReferenceId = id, SupportingReferenceNumber = excuse.SupportingReferenceNumber,
                CreatedAt = DateTime.UtcNow,
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task An_approved_excuse_ends_an_absence_streak_without_changing_attendance_and_only_the_Super_Admin_decides()
    {
        // Three consecutive school-day absences (Sun–Tue, as in the attendance tests) raise an alert.
        var (st, cls, _) = await StudentAsync();
        var days = new[] { new DateOnly(2025, 3, 9), new DateOnly(2025, 3, 10), new DateOnly(2025, 3, 11) };
        foreach (var d in days)
        {
            await using var db = fx.NewContext();
            var results = await DbFixture.SchoolAttendance(db).RecordAsync(d, [new ArrivalEntry(st, ArrivalStatus.Absent, null, null, null, null, false, null)]);
            Assert.All(results, x => Assert.True(x.Saved, x.Error));
        }
        await using (var db = fx.NewContext())
            Assert.Equal(AttendanceAlertStatus.Open, (await db.AttendanceAlerts.AsNoTracking().SingleAsync(a => a.StudentId == st)).Status);

        int excuseId;
        await using (var db = fx.NewContext())
        {
            var e = new AttendanceExcuse
            {
                StudentId = st, FromDate = days[1], ToDate = days[1], ReasonCategory = AttendanceExcuseReason.MedicalCertificate,
                SupportingReferenceType = AttendanceExcuse.SickLeaveReference, SupportingReferenceId = 900_000 + Random.Shared.Next(1, 99_999),
                SupportingReferenceNumber = "SLC-TEST-1", CreatedAt = DateTime.UtcNow,
            };
            db.AttendanceExcuses.Add(e);
            await db.SaveChangesAsync();
            excuseId = e.Id;
        }

        // Clinic staff (even with every clinic permission) cannot approve: Attendance owns the decision (O6: Super Admin for now).
        using (var nurse = AsLead())
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Excuses.DecideAsync(excuseId, true, null, null));
        using (var unverified = As(new Person(superAdmin: true, verified: false), []))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => unverified.Excuses.ListAsync(null));

        using var admin = AsSuperAdmin();
        Ok(await admin.Excuses.DecideAsync(excuseId, true, null, await VersionAsync<AttendanceExcuse>(excuseId)));
        await using (var db = fx.NewContext())
        {
            var alert = await db.AttendanceAlerts.AsNoTracking().Include(a => a.Events).SingleAsync(a => a.StudentId == st);
            Assert.Equal(AttendanceAlertStatus.Cleared, alert.Status);
            Assert.Contains(alert.Events, ev => ev.Kind == AttendanceAlertEventKind.Cleared && ev.Text.Contains("SLC-TEST-1"));
            Assert.Equal(3, await db.StudentArrivals.CountAsync(a => a.StudentId == st && a.Status == ArrivalStatus.Absent)); // records unchanged
        }

        // Revoking brings the alert back.
        Refused(await admin.Excuses.RevokeAsync(excuseId, null, await VersionAsync<AttendanceExcuse>(excuseId)), "reason");
        Ok(await admin.Excuses.RevokeAsync(excuseId, "Synthetic: certificate withdrawn", await VersionAsync<AttendanceExcuse>(excuseId)));
        await using (var db = fx.NewContext())
            Assert.Equal(AttendanceAlertStatus.Open, (await db.AttendanceAlerts.AsNoTracking().SingleAsync(a => a.StudentId == st)).Status);
        _ = cls;
    }

    [Fact]
    public async Task With_the_clinic_switched_off_the_alert_service_ignores_excuses_and_behaves_as_before_phase_1d()
    {
        var (st, _, _) = await StudentAsync();
        var days = new[] { new DateOnly(2025, 3, 16), new DateOnly(2025, 3, 17), new DateOnly(2025, 3, 18) };
        foreach (var d in days)
        {
            await using var db = fx.NewContext();
            Assert.All(await DbFixture.SchoolAttendance(db).RecordAsync(d, [new ArrivalEntry(st, ArrivalStatus.Absent, null, null, null, null, false, null)]), x => Assert.True(x.Saved, x.Error));
        }
        await using (var db = fx.NewContext())
        {
            db.AttendanceExcuses.Add(new AttendanceExcuse
            {
                StudentId = st, FromDate = days[1], ToDate = days[1], ReasonCategory = AttendanceExcuseReason.MedicalCertificate, Status = AttendanceExcuseStatus.Approved,
                SupportingReferenceType = AttendanceExcuse.SickLeaveReference, SupportingReferenceId = 800_000 + Random.Shared.Next(1, 99_999),
                SupportingReferenceNumber = "SLC-OFF-1", DecidedAt = DateTime.UtcNow, DecidedBy = "Test", CreatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        var user = new Person(superAdmin: true);
        await using (var db = fx.NewContext())
            await new AttendanceAlertService(db, user, new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = false })).SyncStudentDayAsync(st, days[1]);
        await using (var db = fx.NewContext())
            Assert.Equal(AttendanceAlertStatus.Open, (await db.AttendanceAlerts.AsNoTracking().SingleAsync(a => a.StudentId == st)).Status);   // excuse not read
        await using (var db = fx.NewContext())
            await new AttendanceAlertService(db, user, new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true })).SyncStudentDayAsync(st, days[1]);
        await using (var db = fx.NewContext())
            Assert.Equal(AttendanceAlertStatus.Cleared, (await db.AttendanceAlerts.AsNoTracking().SingleAsync(a => a.StudentId == st)).Status); // module on: honoured
    }

    // ================================================================== permissions and migration

    [Fact]
    public async Task Phase_1d_needs_explicit_clinic_permissions_for_staff_and_the_Super_Admin_role_holds_them_all()
    {
        static async Task NotDenied(Func<Task> act) => Assert.IsNotType<ModuleAccessDeniedException>(await Record.ExceptionAsync(act));
        var (st, _, g) = await StudentAsync();
        var id = await ActiveOrderAsync(st, g);
        using var admin = AsSuperAdmin();
        await NotDenied(() => admin.Meds.PageAsync());
        await NotDenied(() => admin.Meds.OrderAsync(id));
        await NotDenied(() => admin.Meds.ErrorsAsync());
        await NotDenied(() => admin.Injuries.ListAsync());
        await NotDenied(() => admin.SickLeave.ListAsync());
        using var unverified = As(new Person(920_001, verified: false), Lead);
        await Assert.ThrowsAnyAsync<Exception>(() => unverified.Meds.PageAsync());
        using var off = As(new Person(920_001), Lead, enabled: false);
        await Assert.ThrowsAsync<ClinicDisabledException>(() => off.Meds.PageAsync());
        using var staff = As(new Person(920_099), []);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Meds.PageAsync());
    }

    [Fact]
    public void The_phase_1d_rollback_refuses_to_drop_clinic_care_records()
    {
        var migration = new SchoolManagement.Web.Data.Migrations.HealthClinicPhase1dCare();
        var guard = Assert.IsType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>(migration.DownOperations[0]);
        Assert.Contains("THROW 50004", guard.Sql);
        foreach (var table in new[] { "MedicationAuthorizations", "StandingOrders", "MedicationAdministrations", "MedicationErrorReports", "InjuryReports", "InjuryWitnesses", "SickLeaveCertificates", "AttendanceExcuses" })
            Assert.Contains($"[{table}]", guard.Sql);
        Assert.All(migration.UpOperations, op => Assert.True(op is Microsoft.EntityFrameworkCore.Migrations.Operations.CreateTableOperation or Microsoft.EntityFrameworkCore.Migrations.Operations.CreateIndexOperation,
            $"Phase 1d only creates its own tables and indexes ({op.GetType().Name})."));
    }

    // ------------------------------------------------------------------ injury report PDF (HC-69, §7 G.7)

    private static string PdfText(byte[] pdf)
    {
        using var doc = UglyToad.PdfPig.PdfDocument.Open(pdf);
        return System.Text.RegularExpressions.Regex.Replace(string.Concat(doc.GetPages().Select(p => p.Text)), "\\s+", "");
    }

    [Fact]
    public async Task An_injury_report_prints_for_signing_only_once_submitted_with_the_clinical_part_behind_consent_and_every_print_logged()
    {
        var (st, _, g) = await StudentAsync();
        using var s = AsLead();
        var form = new InjuryForm { StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-15), LocationKind = InjuryLocationKind.Yard, Activity = "Synthetic break" };
        var r = await s.Injuries.SaveAsync(null, form);
        Ok(r);
        var id = r.EntityId!.Value;
        Assert.Null(await s.Injuries.PdfAsync(id));                                                  // a draft can still change: no print
        Assert.Null(await s.Injuries.PdfAsync(999_999_999));
        await ConsentAsync(st, g);
        var edit = (await s.Injuries.FormAsync(0, null, id))!.Form;
        edit.FirstAid = "Synthetic cold pack " + DbFixture.Unique()[..4];
        Ok(await s.Injuries.SaveAsync(id, edit));
        Ok(await s.Injuries.SubmitAsync(id, (await s.Injuries.GetAsync(id))!.Version));

        var pdf = await s.Injuries.PdfAsync(id);
        Assert.NotNull(pdf);
        Assert.DoesNotContain("/", pdf!.FileName);
        var text = PdfText(pdf.Content);
        var number = (await s.Injuries.GetAsync(id))!.Report.Number;
        Assert.Contains(number, text);
        Assert.Contains(edit.FirstAid.Replace(" ", ""), text);
        Assert.Contains("CONFIDENTIAL", text);                                                       // the diagonal watermark
        Assert.Contains("Healthrecord:handleundertheschool", text);                                 // the footer (blueprint §6.7); the
        Assert.Contains("health-recordspolicy", text);                                              // apostrophe extracts as ’
        Assert.Contains("Signatures", text);
        Assert.Contains(HealthClinicOptions.DevelopmentBanner.Replace(" ", ""), text);

        // Consent withdrawn: the operational part still prints, the clinical part does not.
        await using (var db = fx.NewContext())
            await db.GuardianConsents.Where(c => c.StudentId == st && c.Purpose == ConsentPurpose.HealthDataProcessing)
                .ExecuteUpdateAsync(u => u.SetProperty(c => c.RevokedAt, DateTime.UtcNow).SetProperty(c => c.RevokedBy, "Test"));
        var withheld = PdfText((await s.Injuries.PdfAsync(id))!.Content);
        Assert.DoesNotContain(edit.FirstAid.Replace(" ", ""), withheld);
        Assert.Contains("Clinicaldetailswithheld", withheld);
        Assert.Contains("Syntheticbreak", withheld);

        await using (var db = fx.NewContext())
        {
            var prints = await db.SensitiveAccessLogs.AsNoTracking()
                .Where(l => l.Module == ErpModule.HealthClinic && l.RecordType == ClinicInjuryService.RecordType && l.RecordId == id && l.Action == SensitiveAccessAction.Print).ToListAsync();
            Assert.Equal(2, prints.Count);
            Assert.Single(prints, p => p.Section.Contains("withheld"));
            Assert.NotNull((await db.InjuryReports.AsNoTracking().SingleAsync(x => x.Id == id)).LastPrintedAt);
        }

        // The Super Admin holds every clinic permission (role) and its print is logged like anyone's; staff without an injury
        // permission: refused, nothing more logged.
        using (var admin = AsSuperAdmin())
            Assert.NotNull(await admin.Injuries.PdfAsync(id));
        using (var other = As(new Person(920_077), [ClinicPermission.VisitsView]))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => other.Injuries.PdfAsync(id));
        await using (var db = fx.NewContext())
            Assert.Equal(3, await db.SensitiveAccessLogs.CountAsync(l => l.RecordType == ClinicInjuryService.RecordType && l.RecordId == id && l.Action == SensitiveAccessAction.Print));
    }
}
