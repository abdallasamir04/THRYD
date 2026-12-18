using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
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
/// Health &amp; Clinic owner control on the isolated test database with synthetic records only: the permission ownership model (the
/// verified Super Admin holds every clinic permission, present and future, from the role alone; every other account holds exactly
/// what the Super Admin gave it on Permissions, audited), the Workflows settings (feature switches, O6 excuse approval, the controlled-medicine procedure, catalogue
/// only), the medicine catalogue, the O9 incident link (format help, picker, reviewer unlink), lesson alerts during a clinic visit
/// (blueprint §7 E.3) and the emergency-card photo section. Every test puts the school-wide settings back as it found them.
/// </summary>
[Collection("db")]
public sealed class HealthClinicOwnerControlTests(DbFixture fx)
{
    // ------------------------------------------------------------------ doubles

    private sealed class Person(int? staffId = null, bool superAdmin = false, string? accountId = null, string? name = null) : ICurrentUser
    {
        public string? Name => name ?? (superAdmin ? "Super Admin" : $"Staff {staffId}");
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => accountId ?? "acct-" + (staffId?.ToString() ?? "admin");
        public string? AccountUserName => superAdmin ? "owner@example.test" : $"staff{staffId}@example.test";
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

    private sealed record Svc(IServiceScope Scope, SchoolDbContext Db, ClinicAccess Clinic, ClinicMedicationService Meds, ClinicInjuryService Injuries,
        ClinicSickLeaveService SickLeave, ClinicWorkflowSettingsService Workflows, ClinicMedicineCatalog Catalogue, ClinicOwnerAccessService Owner,
        ClinicPermissionsWorkspaceService Permissions) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Svc As(ICurrentUser user, ClinicPermission[] held, bool realData = false, bool realGrants = false)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        // Real-data approval is simulated with the synthetic flag kept on, so records stay open in the test database.
        var options = new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true, RealDataApproved = realData });
        var workflow = new ClinicWorkflowStore(db);
        // realGrants: the person's real Health & Clinic grants (ModuleAccessGrants), as in the app; otherwise the listed permissions.
        IModuleAccess modules = realGrants ? new ModuleAccess(db, user) : new ClinicGrants(db, user, held);
        var clinic = new ClinicAccess(modules, user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = true }), options, workflow);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var recorder = new ClinicAccessRecorder(db, new SensitiveAccessLogger(db, user, accessor));
        var activity = new ModuleActivityLog(db, user);
        var serials = new SerialNumberService(db);
        var history = new ClinicHistory(db, sp.GetRequiredService<ClinicFieldCipher>(), user);
        var store = sp.GetRequiredService<IClinicFileStore>();
        var settings = new ClinicSettingsService(db, clinic, activity);
        return new Svc(scope, db, clinic,
            new ClinicMedicationService(db, clinic, recorder, activity, history, user, serials, store, sp.GetRequiredService<IStudentPhotoStore>(), workflow),
            new ClinicInjuryService(db, clinic, recorder, activity, history, user, serials, sp.GetRequiredService<IPdfExportService>(), options),
            new ClinicSickLeaveService(db, clinic, recorder, activity, history, user, serials, store, settings, workflow, new AttendanceAlertService(db, user)),
            new ClinicWorkflowSettingsService(db, clinic, workflow, activity),
            new ClinicMedicineCatalog(db, clinic, workflow, user, activity),
            new ClinicOwnerAccessService(db, clinic),
            new ClinicPermissionsWorkspaceService(db, clinic, user));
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

    private Svc AsNurse() => As(new Person(921_001, name: "Synthetic Nurse"), Nurse);
    private Svc AsLead(params ClinicPermission[] extra) => As(new Person(921_002, name: "Synthetic Lead"), [.. Lead, .. extra]);
    private Svc AsOwner(string? accountId = null, bool realData = false) => As(new Person(superAdmin: true, accountId: accountId), [], realData);
    private Svc AsStaff(int staffId) => As(new Person(staffId, name: "Synthetic staff"), [], realGrants: true);

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
    private static void Refused(ServiceResult r, string? contains = null)
    {
        Assert.False(r.Succeeded, "Expected the action to be refused.");
        if (contains is not null) Assert.Contains(r.Errors, e => e.Value.Contains(contains, StringComparison.Ordinal));
    }

    /// <summary>Everything on, as a Workflows form that changes nothing from the defaults.</summary>
    private static ClinicWorkflowForm Defaults() => new()
    {
        FeaturesOn = [.. Enum.GetValues<ClinicFeature>()], AlertsOn = [.. Enum.GetValues<ClinicAlert>()], VisitClearsLessonAlerts = true,
    };

    private async Task SaveWorkflowAsync(Action<ClinicWorkflowForm> change)
    {
        var form = Defaults();
        change(form);
        using var owner = AsOwner();
        Ok(await owner.Workflows.SaveAsync(form));
    }

    /// <summary>Puts the school-wide workflow settings back to the defaults (no rows).</summary>
    private async Task ResetWorkflowAsync()
    {
        await using var db = fx.NewContext();
        await db.Settings.Where(s => ClinicWorkflowStore.Keys.Contains(s.Key)).ExecuteDeleteAsync();
    }

    private async Task<string> VersionAsync<T>(int id) where T : class
    {
        await using var db = fx.NewContext();
        var entity = await db.Set<T>().FindAsync(id);
        return SaVersion.Encode((byte[])db.Entry(entity!).Property("RowVersion").CurrentValue!);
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

    private static MedicationOrderForm Complete(int student, int guardian) => new()
    {
        StudentId = student, DrugName = "Synthetic medicine", Strength = "5 mg", Form = "Tablet", Dose = "1 tablet", Route = "By mouth",
        ScheduleTimes = "10:00; 13:00", StartDate = SchoolTime.Current.Today.AddDays(-1), EndDate = SchoolTime.Current.Today.AddDays(10), PrescriberName = "Dr Synthetic",
        ConsentGuardianId = guardian, ConsentOn = SchoolTime.Current.Today, OriginalPackageVerified = true, LabelExpiry = SchoolTime.Current.Today.AddYears(1),
    };

    private static DoseForm Given(int orderId, string? time = "10:00") => new()
    {
        SubmissionKey = Guid.NewGuid(), AuthorizationId = orderId, ScheduledTime = time, Outcome = MedicationOutcome.Given,
        Rights = [MedicationRights.Student, MedicationRights.Drug, MedicationRights.Dose, MedicationRights.Route, MedicationRights.Time],
    };

    // ================================================================== permission ownership (owner decision, 16 Dec 2026)

    [Fact]
    public async Task The_verified_Super_Admin_holds_every_clinic_permission_present_and_future_from_the_role_alone()
    {
        foreach (var realData in new[] { false, true })
        {
            using var owner = AsOwner(realData: realData);
            foreach (var p in Enum.GetValues<ClinicPermission>())
                Assert.True(await owner.Clinic.HasAsync(p), $"{p} (real data {realData})");   // every value: one added later is held too
            Assert.False(await owner.Clinic.HasAsync((ClinicPermission)250));              // only defined permissions exist
        }
        // No self-grant row is involved: the account has none.
        await using var db = fx.NewContext();
        Assert.False(await db.ClinicAccountGrants.AnyAsync(g => g.AccountId == "acct-admin" && g.RevokedAt == null));
    }

    [Fact]
    public async Task An_ordinary_account_holds_only_what_the_Super_Admin_gave_it_and_every_change_is_audited()
    {
        var (staffId, _) = await fx.NewTeacherAsync("Synthetic clinic helper");
        try
        {
            // No grant, no access: nothing reaches an employee automatically.
            using (var staff = AsStaff(staffId))
                foreach (var p in Enum.GetValues<ClinicPermission>()) Assert.False(await staff.Clinic.HasAsync(p), p.ToString());

            // Only the Super Admin opens or saves the Permissions page.
            using (var nurse = AsNurse())
            {
                await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Permissions.PageAsync(null, ClinicAccountFilter.All, staffId, null));
                await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm()));
            }

            string stamp;
            using (var owner = AsOwner())
            {
                var page = await owner.Permissions.PageAsync("Synthetic clinic helper", ClinicAccountFilter.All, staffId, null);
                Assert.Contains(page.Accounts, a => a.StaffId == staffId);
                Assert.NotNull(page.Selected);
                Assert.Empty(page.Selected!.Held);
                Assert.Equal("", page.Selected.Stamp);
                Refused(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Stamp = "" }), "Nothing changed");
                Refused(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Permissions = [999], Stamp = "" }), "Unknown permission");

                var given = await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm
                {
                    Permissions = [(int)ClinicPermission.VisitsView, (int)ClinicPermission.VisitsLog], Stamp = "", TemplateKey = "nurse",
                });
                Ok(given);
                Assert.Equal(2, given.EntityId);
                // A second save from the same (now stale) page is refused rather than overwriting.
                Refused(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Permissions = [(int)ClinicPermission.VisitsView], Stamp = "" }),
                    "changed in another window");
                var after = await owner.Permissions.PageAsync(null, ClinicAccountFilter.WithAccess, staffId, null);
                Assert.Contains(after.Accounts, a => a.StaffId == staffId && a.Direct == 2);
                Assert.True(after.Selected!.Has((int)ClinicPermission.VisitsLog));
                stamp = after.Selected.Stamp;
            }

            using (var staff = AsStaff(staffId))
            {
                Assert.True(await staff.Clinic.HasAsync(ClinicPermission.VisitsView));
                Assert.True(await staff.Clinic.HasAsync(ClinicPermission.VisitsLog));
                Assert.False(await staff.Clinic.HasAsync(ClinicPermission.InjuriesReview));      // exactly what was given
                Assert.False(await staff.Clinic.HasAsync(ClinicPermission.AccessLogView));
                await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => staff.Permissions.PageAsync(null, ClinicAccountFilter.All, null, null));
            }

            using (var owner = AsOwner())
            {
                Ok(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Permissions = [(int)ClinicPermission.VisitsView], Stamp = stamp }));
                stamp = (await owner.Permissions.PageAsync(null, ClinicAccountFilter.All, staffId, null)).Selected!.Stamp;
            }
            using (var staff = AsStaff(staffId))
            {
                Assert.True(await staff.Clinic.HasAsync(ClinicPermission.VisitsView));
                Assert.False(await staff.Clinic.HasAsync(ClinicPermission.VisitsLog));              // taken away at once
            }

            using (var owner = AsOwner())
                Ok(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Permissions = [], Stamp = stamp }));   // remove all
            using (var staff = AsStaff(staffId))
                Assert.False(await staff.Clinic.HasAsync(ClinicPermission.VisitsView));

            await using var db = fx.NewContext();
            var rows = await db.ModuleAccessGrants.AsNoTracking().Where(g => g.Module == ErpModule.HealthClinic && g.StaffMemberId == staffId).ToListAsync();
            Assert.Equal(2, rows.Count);                                                           // never deleted: revoked, with who and when
            Assert.All(rows, r => { Assert.NotNull(r.RevokedAt); Assert.Equal("Super Admin", r.RevokedBy); Assert.Equal("Super Admin", r.GrantedBy); });
            var log = await db.ModuleActivities.AsNoTracking()
                .Where(a => a.RecordType == ClinicPermissionsWorkspaceService.RecordType && a.RecordId == staffId).OrderBy(a => a.Id).ToListAsync();
            Assert.Equal(3, log.Count);
            Assert.Contains("given ", log[0].Summary);
            Assert.Contains("View visits", log[0].Summary);
            Assert.Contains("Record visits", log[0].Summary);
            Assert.Contains("taken away Record visits", log[1].Summary);
            Assert.DoesNotContain("given", log[1].Summary);
            Assert.Equal("All clinic access removed", log[2].Action);
            using (var owner = AsOwner())
            {
                var history = (await owner.Permissions.PageAsync(null, ClinicAccountFilter.All, staffId, null)).Selected!.History;
                Assert.Equal(4, history.Count);                                                     // 2 given, 2 taken away
            }
        }
        finally
        {
            await using var db = fx.NewContext();
            await db.ModuleAccessGrants.Where(g => g.StaffMemberId == staffId).ExecuteDeleteAsync();
            await db.ModuleActivities.Where(a => a.RecordType == ClinicPermissionsWorkspaceService.RecordType && a.RecordId == staffId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task A_staff_member_whose_account_is_a_Super_Admin_needs_no_grant_and_the_page_says_so()
    {
        var (staffId, _) = await fx.NewTeacherAsync("Synthetic owner on staff");
        string accountId;
        using (var scope = fx.Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync(ICurrentUser.SuperAdminRole)) await roles.CreateAsync(new IdentityRole(ICurrentUser.SuperAdminRole));
            var email = $"owner-{DbFixture.Unique()[..8]}@example.test";
            var account = new AppUser { UserName = email, Email = email, DisplayName = "Synthetic owner", StaffMemberId = staffId };
            Assert.True((await users.CreateAsync(account, "Synthetic-Owner-Pass-2026!")).Succeeded);
            Assert.True((await users.AddToRoleAsync(account, ICurrentUser.SuperAdminRole)).Succeeded);
            accountId = account.Id;
        }
        try
        {
            using var owner = AsOwner();
            var page = await owner.Permissions.PageAsync(null, ClinicAccountFilter.All, staffId, null);
            Assert.True(page.Selected!.Account.IsSuperAdmin);
            Assert.Equal(ClinicCatalog.Catalog.Permissions.Count, page.Selected.Held.Count);           // every permission, shown as automatic
            Assert.All(page.Selected.Held.Values, h => Assert.Contains("Super Admin role", h.Via));
            Refused(await owner.Permissions.SaveAsync(staffId, new ClinicAccountPermissionsForm { Permissions = [(int)ClinicPermission.VisitsView], Stamp = "" }),
                ClinicPermissionsWorkspaceService.SuperAdminMessage);
            await using var db = fx.NewContext();
            Assert.False(await db.ModuleAccessGrants.AnyAsync(g => g.StaffMemberId == staffId));
        }
        finally
        {
            await using var db = fx.NewContext();
            await db.UserRoles.Where(r => r.UserId == accountId).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Id == accountId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public void Every_clinic_permission_appears_in_exactly_one_group_on_the_Permissions_page()
    {
        var placed = ClinicPermissionGroups.All.SelectMany(g => g.Permissions).Select(p => p.Value).ToList();
        Assert.Equal(placed.Count, placed.Distinct().Count());
        Assert.Equal(ClinicCatalog.Catalog.Permissions.Select(p => p.Value).OrderBy(v => v), placed.OrderBy(v => v));
        Assert.Equal(Enum.GetValues<ClinicPermission>().Select(p => (int)p).OrderBy(v => v), placed.OrderBy(v => v));
        Assert.DoesNotContain(ClinicPermissionGroups.All, g => g.Key == "other");                     // nothing left unplaced
        Assert.Equal(ClinicPermissionGroups.All.Count, ClinicPermissionGroups.All.Select(g => g.Key).Distinct().Count());
    }

    // ================================================================== workflow settings

    [Fact]
    public async Task Workflow_settings_need_setup_permission_validate_and_a_switched_off_feature_closes_for_everyone()
    {
        try
        {
            using (var nurse = AsNurse())
                await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Workflows.SaveAsync(Defaults()));
            using (var owner = AsOwner())
            {
                var bad = Defaults();
                bad.BoardRefreshSeconds = 5;
                Refused(await owner.Workflows.SaveAsync(bad), "seconds");
                var page = await owner.Workflows.PageAsync();
                Assert.Equal(ClinicWorkflow.DefaultBoardRefreshSeconds, page.Form.BoardRefreshSeconds);
                Assert.True(page.Form.VisitClearsLessonAlerts);
            }

            await SaveWorkflowAsync(f => { f.FeaturesOn.Remove(ClinicFeature.Injuries); f.BoardRefreshSeconds = 60; });
            using (var owner = AsOwner())
            {
                var w = await new ClinicWorkflowStore(owner.Db).GetAsync();
                Assert.Contains(ClinicFeature.Injuries, w.FeaturesOff);
                Assert.Equal(60, w.BoardRefreshSeconds);
            }
            using (var lead = AsLead())
            {
                Assert.False(await lead.Clinic.HasAsync(ClinicPermission.InjuriesReport));
                Assert.False(await lead.Clinic.HasAsync(ClinicPermission.InjuriesReview));
                Assert.True(await lead.Clinic.HasAsync(ClinicPermission.MedicationsAdminister));      // other features untouched
                var refused = await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => lead.Clinic.EnsureAsync(ClinicPermission.InjuriesReport));
                Assert.Equal(ClinicWorkflowLabels.FeatureOff(ClinicFeature.Injuries), refused.Message);
            }
            await using (var db = fx.NewContext())
                Assert.Contains("FeaturesOff", (await db.ModuleActivities.AsNoTracking().Where(a => a.RecordType == ClinicWorkflowSettingsService.RecordType)
                    .OrderByDescending(a => a.Id).FirstAsync()).Summary);
        }
        finally { await ResetWorkflowAsync(); }
    }

    [Fact]
    public async Task By_default_an_accepted_certificate_approves_its_excuse_and_with_Super_Admin_review_it_waits()
    {
        var (st, _, _) = await StudentAsync();
        var today = SchoolTime.Current.Today;
        async Task<int> ReceiveAsync(int daysBack)
        {
            using var intake = AsNurse();
            var r = await intake.SickLeave.ReceiveAsync(new SickLeaveIntakeForm
            {
                StudentId = st, FromDate = today.AddDays(-daysBack - 1), ToDate = today.AddDays(-daysBack), IssuerType = CertificateIssuerType.GovernmentHospital,
                IssuerName = "Synthetic Hospital", CertificateNumber = "SYN-" + DbFixture.Unique()[..8], Channel = CertificateChannel.StudentAffairsDesk,
            });
            Ok(r);
            return r.EntityId!.Value;
        }
        async Task<AttendanceExcuse> AcceptAsync(int id)
        {
            using var nurse = AsNurse();
            Ok(await nurse.SickLeave.DecideAsync(id, true, null, await VersionAsync<SickLeaveCertificate>(id)));
            await using var db = fx.NewContext();
            return await db.AttendanceExcuses.AsNoTracking().SingleAsync(e => e.SupportingReferenceType == AttendanceExcuse.SickLeaveReference && e.SupportingReferenceId == id);
        }
        try
        {
            var approved = await AcceptAsync(await ReceiveAsync(20));                                  // the default: no second step
            Assert.Equal(AttendanceExcuseStatus.Approved, approved.Status);
            Assert.NotNull(approved.DecidedAt);
            Assert.False(string.IsNullOrEmpty(approved.DecidedBy));
            Assert.Contains("school setting", approved.DecisionNote);

            await SaveWorkflowAsync(f => f.ExcuseMode = ExcuseApprovalMode.SuperAdminReview);           // the school chooses a second step
            Assert.Equal(AttendanceExcuseStatus.Pending, (await AcceptAsync(await ReceiveAsync(10))).Status);
        }
        finally { await ResetWorkflowAsync(); }
    }

    // ================================================================== controlled medicines

    [Fact]
    public async Task A_controlled_dose_needs_the_permission_the_store_check_and_when_chosen_a_different_staff_witness_and_can_be_switched_off()
    {
        var (st, _, g) = await StudentAsync();
        var (witness, witnessName) = await fx.NewTeacherAsync();
        int id;
        using (var lead = AsLead())
        {
            var form = Complete(st, g);
            form.IsControlled = true;
            var made = await lead.Meds.CreateOrderAsync(form);
            Ok(made);
            id = made.EntityId!.Value;
            Ok(await lead.Meds.ActivateAsync(id, await VersionAsync<MedicationAuthorization>(id), null));
            Refused(await lead.Meds.RecordDoseAsync(Given(id)), MedicationLabels.ControlledPermission);   // on by default; 36 is separate
        }
        try
        {
            await SaveWorkflowAsync(f => f.ControlledEnabled = false);                                  // the school can switch it off
            using (var lead = AsLead(ClinicPermission.MedicationsControlledAdminister))
            {
                Refused(await lead.Meds.RecordDoseAsync(Given(id)), MedicationLabels.ControlledUnavailable);
                Assert.Equal(MedicationLabels.ControlledUnavailable, (await lead.Meds.OrderAsync(id))!.ControlledBlock);
            }
            await SaveWorkflowAsync(f => { f.ControlledEnabled = true; f.ControlledWitness = ControlledWitnessMode.StaffWitness; });
            using (var lead = AsLead())
                Refused(await lead.Meds.RecordDoseAsync(Given(id)), MedicationLabels.ControlledPermission);  // permission 36 is separate

            var giver = new Person(921_003, name: "Synthetic Doctor");
            using (var doctor = As(giver, [.. Lead, ClinicPermission.MedicationsControlledAdminister]))
            {
                var page = await doctor.Meds.OrderAsync(id);
                Assert.Null(page!.ControlledBlock);
                Assert.True(page.WitnessRequired);
                var dose = Given(id);
                var missing = await doctor.Meds.RecordDoseAsync(dose);
                Refused(missing, "locked controlled-medicine store");
                Refused(missing, "witnessed the dose");
                dose.ControlledStoreChecked = true;
                dose.WitnessStaffId = giver.StaffId;
                Refused(await doctor.Meds.RecordDoseAsync(dose), "someone other than");
                dose.WitnessStaffId = witness;
                Ok(await doctor.Meds.RecordDoseAsync(dose));
            }
            await using (var db = fx.NewContext())
            {
                var row = await db.MedicationAdministrations.AsNoTracking().SingleAsync(a => a.AuthorizationId == id);
                Assert.True(row.ControlledStoreChecked);
                Assert.Equal(witness, row.WitnessStaffId);
                Assert.Equal(witnessName, row.WitnessName);
            }
            using (var doctor = As(giver, [.. Lead, ClinicPermission.MedicationsControlledAdminister]))
            {
                var mar = (await doctor.Meds.OrderAsync(id))!.Mar.Single();
                Assert.Equal(witnessName, mar.Witness);
                Assert.True(mar.ControlledStoreChecked);
            }
            // The database refuses a witness who is the giver, whatever the caller.
            await using (var db = fx.NewContext())
            {
                var count = await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE MedicationAdministrations SET ByStaffId = {witness} WHERE AuthorizationId = {id} AND 1 = 0");
                Assert.Equal(0, count);
                await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE MedicationAdministrations SET ByStaffId = {witness} WHERE AuthorizationId = {id}"));
            }
        }
        finally { await ResetWorkflowAsync(); }
    }

    // ================================================================== the medicine catalogue

    [Fact]
    public async Task Catalogue_entries_fill_orders_and_with_catalogue_only_a_free_text_order_is_refused()
    {
        var (st, _, g) = await StudentAsync();
        var name = "Synthetic Paracetamol " + DbFixture.Unique()[..6];
        int medicineId, orderId;
        using (var nurse = AsNurse())
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Catalogue.SaveAsync(new ClinicMedicineForm { Name = name, Form = "Tablet" }));
        using (var lead = AsLead())
        {
            Refused(await lead.Catalogue.SaveAsync(new ClinicMedicineForm { Name = name }), "form");
            Ok(await lead.Catalogue.SaveAsync(new ClinicMedicineForm { Name = name, Strength = "500 mg", Form = "Tablet", Route = "By mouth", AllergyClass = "Paracetamol" }));
            Refused(await lead.Catalogue.SaveAsync(new ClinicMedicineForm { Name = name, Strength = "500 mg", Form = "Tablet" }), "already on the list");
            medicineId = (await lead.Catalogue.ActiveAsync()).Single(m => m.Name == name).Id;

            var form = Complete(st, g);
            (form.DrugName, form.Strength, form.Form, form.MedicineId) = (null, null, null, medicineId);
            var made = await lead.Meds.CreateOrderAsync(form);
            Ok(made);
            orderId = made.EntityId!.Value;
        }
        await using (var db = fx.NewContext())
        {
            var order = await db.MedicationAuthorizations.AsNoTracking().SingleAsync(o => o.Id == orderId);
            Assert.Equal((medicineId, name, "500 mg", "Tablet"), (order.MedicineId!.Value, order.DrugName, order.Strength, order.Form));
        }
        try
        {
            await SaveWorkflowAsync(f => f.CatalogueOnly = true);
            using var lead = AsLead();
            Refused(await lead.Meds.CreateOrderAsync(Complete(st, g)), "approved list");
            // An entry in use keeps its name, strength and form.
            Refused(await lead.Catalogue.SaveAsync(new ClinicMedicineForm { Id = medicineId, Name = name + " changed", Strength = "500 mg", Form = "Tablet" }), "cannot change");
            Ok(await lead.Catalogue.SaveAsync(new ClinicMedicineForm { Id = medicineId, Name = name, Strength = "500 mg", Form = "Tablet", Note = "Synthetic note" }));
        }
        finally
        {
            await ResetWorkflowAsync();
            using var lead = AsLead();
            Ok(await lead.Catalogue.SetActiveAsync(medicineId, false));
        }
    }

    // ================================================================== O9: the incident link

    [Fact]
    public async Task The_incident_link_explains_the_format_offers_the_students_submitted_incidents_and_a_reviewer_can_remove_it()
    {
        var (st, cls, _) = await StudentAsync();
        var reference = $"T{DbFixture.Unique()[..6].ToUpperInvariant()}-L";
        await using (var db = fx.NewContext())
        {
            var incident = new Incident { ReferenceId = reference, Category = "Test", ReportingDepartment = "Test", IncidentDate = SchoolTime.Current.Today, IsDraft = false };
            db.Incidents.Add(incident);
            await db.SaveChangesAsync();
            db.IncidentStudents.Add(new IncidentStudent { IncidentId = incident.Id, StudentId = st, SchoolClassId = cls, Role = IncidentRole.AffectedStudent });
            await db.SaveChangesAsync();
        }
        int id;
        using (var nurse = AsNurse())
        {
            var r = await nurse.Injuries.SaveAsync(null, new InjuryForm { StudentId = st, OccurredAt = SchoolTime.Current.Now.AddMinutes(-5), LocationKind = InjuryLocationKind.Pitch });
            Ok(r);
            id = r.EntityId!.Value;
            var page = await nurse.Injuries.GetAsync(id);
            Assert.Contains(page!.IncidentChoices, c => c.Reference == reference);                    // the picker offers it
            Assert.False(page.CanUnlink);
            Refused(await nurse.Injuries.LinkIncidentAsync(id, "INC/2026#1", page.Version), ClinicInjuryService.ReferenceFormat);
            Refused(await nurse.Injuries.LinkIncidentAsync(id, "", page.Version), "Choose an incident");
            Ok(await nurse.Injuries.LinkIncidentAsync(id, reference.ToLowerInvariant(), page.Version));   // case-insensitive
            Refused(await nurse.Injuries.LinkIncidentAsync(id, reference, await VersionAsync<InjuryReport>(id)), "A reviewer can remove");
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => nurse.Injuries.UnlinkIncidentAsync(id, "Synthetic", null));
        }
        using (var lead = AsLead())
        {
            var page = await lead.Injuries.GetAsync(id);
            Assert.Equal(reference, page!.IncidentReference);
            Assert.True(page.CanUnlink);
            Assert.Empty(page.IncidentChoices);
            Refused(await lead.Injuries.UnlinkIncidentAsync(id, null, page.Version), "reason");
            Ok(await lead.Injuries.UnlinkIncidentAsync(id, "Synthetic: wrong incident", page.Version));
            Assert.Null((await lead.Injuries.GetAsync(id))!.IncidentReference);
        }
        await using (var db = fx.NewContext())
            Assert.True(await db.HealthRecordChanges.AnyAsync(h => h.RecordId == id && h.Field == "Incident"));
    }

    // ================================================================== lesson alerts during a clinic visit (E.3)

    [Fact]
    public async Task A_lesson_absence_during_a_clinic_visit_raises_no_alert_and_the_alert_returns_when_the_visit_is_voided_or_the_rule_is_off()
    {
        var day = new DateOnly(2025, 6, 2);                                                          // a Monday, as in the attendance tests
        var cls = await fx.NewClassAsync();
        var st = (await fx.NewStudentAsync(cls)).Id;
        var (teacher, _) = await fx.NewTeacherAsync();
        int lesson, visitId, slotId;
        await using (var db = fx.NewContext())
        {
            await db.Students.Where(s => s.Id == st).ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedAt, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            var slot = new TimeSlot { Number = 1, Name = "Period 1", StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(9, 45), IsActive = true, SchoolClassId = cls, ReplacesTimeSlotId = 1 };
            db.TimeSlots.Add(slot);
            await db.SaveChangesAsync();
            var row = new TimetableAssignment
            {
                SchoolClassId = cls, Day = DayOfWeek.Monday, TimeSlotId = slot.Id, DepartmentId = await db.Departments.Select(d => d.Id).FirstAsync(), Subject = "Science",
                TeacherId = teacher, StartsOn = SchoolWeek.StartOf(day), CreatedBy = "Test",
            };
            db.TimetableAssignments.Add(row);
            var visit = new ClinicVisit
            {
                Number = "TV-" + DbFixture.Unique()[..10], StudentId = st, SchoolClassId = cls, Source = ClinicVisitSource.WalkIn, Status = ClinicVisitStatus.Closed,
                Disposition = ClinicDisposition.ReturnedToClass, ArrivedAt = SchoolTime.Current.ToUtc(day, new TimeOnly(8, 50)), LeftAt = SchoolTime.Current.ToUtc(day, new TimeOnly(9, 20)),
            };
            db.ClinicVisits.Add(visit);
            await db.SaveChangesAsync();
            (lesson, visitId, slotId) = (row.Id, visit.Id, slot.Id);
            var results = await DbFixture.SchoolAttendance(db).RecordAsync(day, [new ArrivalEntry(st, ArrivalStatus.Present, new TimeOnly(7, 30), ArrivalMethod.SchoolBus, null, null, false, null)]);
            Assert.All(results, r => Assert.True(r.Saved, r.Error));
        }
        async Task<AttendanceAlert?> AlertAsync()
        {
            await using var db = fx.NewContext();
            return await db.AttendanceAlerts.AsNoTracking().Include(a => a.Events)
                .SingleOrDefaultAsync(a => a.StudentId == st && a.Type == AttendanceAlertType.AbsentFromSession && a.TimetableAssignmentId == lesson);
        }
        async Task SyncAsync(bool clinicOn = true)
        {
            await using var db = fx.NewContext();
            await new AttendanceAlertService(db, new Person(921_009), new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = clinicOn })).SyncLessonDayAsync([st], day);
        }
        try
        {
            await using (var db = fx.NewContext())
                Assert.True((await DbFixture.Sessions(db).SaveAsync(lesson, day, [new SessionEntry(st, SessionAttendanceStatus.Absent, null)], null)).Succeeded);
            Assert.Null(await AlertAsync());                                                          // at the clinic 08:50–09:20
            await using (var db = fx.NewContext())                                                    // the teacher's mark is unchanged
                Assert.Equal(SessionAttendanceStatus.Absent, (await db.SessionAttendance.AsNoTracking().SingleAsync(r => r.StudentId == st && r.TimetableAssignmentId == lesson)).Status);

            await SyncAsync(clinicOn: false);                                                         // module off: as before Phase 1f
            Assert.Equal(AttendanceAlertStatus.Open, (await AlertAsync())!.Status);
            await SyncAsync();
            var cleared = (await AlertAsync())!;
            Assert.Equal(AttendanceAlertStatus.Cleared, cleared.Status);
            Assert.Contains(cleared.Events, e => e.Text.Contains("at the school clinic", StringComparison.Ordinal));

            await SaveWorkflowAsync(f => f.VisitClearsLessonAlerts = false);                         // the school switches the rule off
            await SyncAsync();
            Assert.Equal(AttendanceAlertStatus.Open, (await AlertAsync())!.Status);
            await ResetWorkflowAsync();
            await SyncAsync();
            Assert.Equal(AttendanceAlertStatus.Cleared, (await AlertAsync())!.Status);

            await using (var db = fx.NewContext())                                                    // a voided visit no longer counts
                await db.ClinicVisits.Where(v => v.Id == visitId).ExecuteUpdateAsync(u => u.SetProperty(v => v.Status, ClinicVisitStatus.Voided)
                    .SetProperty(v => v.VoidedAt, DateTime.UtcNow).SetProperty(v => v.VoidReason, "Synthetic: wrong student"));
            await SyncAsync();
            Assert.Equal(AttendanceAlertStatus.Open, (await AlertAsync())!.Status);
        }
        finally
        {
            await ResetWorkflowAsync();
            // The timed class period would overlap school-wide period edits in other tests: archive it.
            await using var db = fx.NewContext();
            await db.TimeSlots.Where(t => t.Id == slotId).ExecuteUpdateAsync(u => u.SetProperty(t => t.IsActive, false).SetProperty(t => t.ArchivedAt, DateTime.UtcNow));
        }
    }

    // ================================================================== "Absent (excused – medical)" (F.4)

    [Fact]
    public async Task Approved_excuse_days_are_labelled_only_while_the_clinic_is_on_and_pending_ones_never()
    {
        var (st, _, _) = await StudentAsync();
        var from = new DateOnly(2025, 6, 8);
        await using (var db = fx.NewContext())
        {
            db.AttendanceExcuses.AddRange(
                new AttendanceExcuse { StudentId = st, FromDate = from, ToDate = from.AddDays(2), ReasonCategory = AttendanceExcuseReason.MedicalCertificate, Status = AttendanceExcuseStatus.Approved,
                    SupportingReferenceType = "Test", SupportingReferenceId = Random.Shared.Next(1, int.MaxValue), SupportingReferenceNumber = "T-1", DecidedAt = DateTime.UtcNow, DecidedBy = "Test", CreatedAt = DateTime.UtcNow },
                new AttendanceExcuse { StudentId = st, FromDate = from.AddDays(10), ToDate = from.AddDays(10), ReasonCategory = AttendanceExcuseReason.MedicalCertificate,
                    Status = AttendanceExcuseStatus.Pending, SupportingReferenceType = "Test", SupportingReferenceId = Random.Shared.Next(1, int.MaxValue), SupportingReferenceNumber = "T-2",
                    CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
            var on = await new AttendanceExcuseDays(db, new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true })).ExcusedDaysAsync(st);
            Assert.Equal([from, from.AddDays(1), from.AddDays(2)], on.OrderBy(d => d));
            Assert.Empty(await new AttendanceExcuseDays(db, new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = false })).ExcusedDaysAsync(st));
        }
    }

    // ================================================================== the emergency-card photo section

    [Fact]
    public async Task A_picture_section_renders_in_a_pdf()
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        using var scope = fx.Factory.Services.CreateScope();
        var pdf = scope.ServiceProvider.GetRequiredService<IPdfExportService>();
        var bytes = await pdf.RenderAsync(new PdfReport
        {
            Title = "Synthetic card", FileNameParts = ["Synthetic"],
            Sections = [new PdfImage { Title = "Photo", Content = png, Width = 84, Caption = "Synthetic" }, new PdfNotice { Text = "Synthetic" }],
        });
        Assert.True(bytes.Length > 500);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }
}
