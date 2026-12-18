using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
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
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1c on the isolated test database with synthetic records only: clinic settings (one configured
/// Nurse-room area, never chosen automatically), check-in (one open visit per student, the minimal operational record without a
/// clinic-records consent, O20), the consent-gated and encrypted clinical part and vital signs (plausibility only, no
/// interpretation), the board (names and times only), the Floor Management link (on the way, return confirmed once at the
/// server's time, closing never returns a movement), send home through a Student Affairs early-dismissal request collected by a
/// guardian (O8: request ≠ departure; released, rejected and cancelled requests), locking and correction, voiding, presence
/// outside the clinic, permissions and the migration's protected rollback.
/// </summary>
[Collection("db")]
public sealed class HealthClinicVisitsTests(DbFixture fx)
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

    private sealed record Svc(IServiceScope Scope, SchoolDbContext Db, ClinicAccess Clinic, ClinicVisitService Visits, ClinicSettingsService Settings,
        ClinicPresenceService Presence, DismissalService Dismissals) : IDisposable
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
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var logger = new SensitiveAccessLogger(db, user, accessor);
        var recorder = new ClinicAccessRecorder(db, logger);
        var activity = new ModuleActivityLog(db, user);
        var serials = new SerialNumberService(db);
        var sa = new StudentAffairsAccess(new ModuleAccess(db, user), db);
        var dismissals = new DismissalService(db, sa, serials, activity, logger, user);
        var movements = new StudentMovementService(db, user, new FloorAuditAccessService(db, user), sp.GetRequiredService<ISchoolTimeService>());
        var settings = new ClinicSettingsService(db, clinic, activity);
        return new Svc(scope, db, clinic,
            new ClinicVisitService(db, clinic, recorder, activity, sp.GetRequiredService<ClinicFieldCipher>(), user, serials, settings, dismissals, movements),
            settings, new ClinicPresenceService(db, clinic, settings), dismissals);
    }

    private static readonly ClinicPermission[] Nurse =
    [
        ClinicPermission.OverviewView, ClinicPermission.BoardView, ClinicPermission.VisitsView, ClinicPermission.VisitsLog, ClinicPermission.SetupManage,
    ];

    private Svc AsNurse(int staffId = 910_001) => As(new Person(staffId, name: "Synthetic Nurse"), Nurse);
    private Svc AsLead(int staffId = 910_002) => As(new Person(staffId, name: "Synthetic Lead"), [.. Nurse, ClinicPermission.VisitsCorrect]);
    private Svc AsSuperAdmin() => As(new Person(superAdmin: true), [ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage]);
    /// <summary>Student Affairs side (approval, release, rejection, cancellation): a Super Admin through the real Student Affairs access.</summary>
    private Svc AsStudentAffairs() => As(new Person(superAdmin: true), []);

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
    private static void Refused(ServiceResult r, string? contains = null)
    {
        Assert.False(r.Succeeded, "Expected the action to be refused.");
        if (contains is not null) Assert.Contains(r.Errors, e => e.Value.Contains(contains, StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ synthetic data

    private async Task<(int StudentId, int ClassId, int GuardianId)> StudentAsync(bool canPickUp = true, bool restricted = false)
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
            StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Mother, IsPrimary = true, HasEducationalGuardianship = true,
            CanPickUp = canPickUp, PickupRestricted = restricted, PickupRestrictionNote = restricted ? "Synthetic court order" : null,
        });
        await db.SaveChangesAsync();
        return (student, cls, guardian.Id);
    }

    private async Task ClinicConsentAsync(int student, int guardian, ConsentStatus status = ConsentStatus.Granted, DateOnly? until = null)
    {
        await using var db = fx.NewContext();
        await db.GuardianConsents.Where(c => c.StudentId == student && c.Purpose == ConsentPurpose.HealthDataProcessing && c.SupersededAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.SupersededAt, DateTime.UtcNow));
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = status, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, Scope = ConsentScopes.Validate([ConsentScopes.ClinicRecords]).Canonical,
            ValidUntil = until, RecordedBy = "Test",
        });
        await db.SaveChangesAsync();
    }

    private static int? _clinicArea;

    /// <summary>A synthetic Nurse-room area (created once) configured as the clinic area through the settings service.</summary>
    private async Task<int> ClinicAreaAsync()
    {
        if (_clinicArea is null)
        {
            await using var db = fx.NewContext();
            var floor = new SchoolFloor { Name = "Synthetic floor " + DbFixture.Unique()[..5], NormalizedName = "SYN" + DbFixture.Unique(), SortOrder = 900 };
            db.Floors.Add(floor);
            await db.SaveChangesAsync();
            var area = new FloorArea { FloorId = floor.Id, Kind = FloorAreaKind.Facility, FacilityType = FacilityType.NurseRoom, Name = "Synthetic clinic room", NormalizedName = "SYNTHETIC CLINIC " + DbFixture.Unique() };
            db.FloorAreas.Add(area);
            await db.SaveChangesAsync();
            _clinicArea = area.Id;
        }
        using var s = AsNurse();
        Ok(await s.Settings.SaveAsync(new ClinicSettingsForm { ClinicAreaId = _clinicArea }));
        return _clinicArea.Value;
    }

    private async Task<int> MovementToClinicAsync(int student, int cls, int area, int minutesAgo = 5)
    {
        await using var db = fx.NewContext();
        var now = DateTime.UtcNow;
        var m = new StudentMovement
        {
            StudentId = student, Date = SchoolTime.Current.Today, FromClassId = cls, ToAreaId = area, ToName = "Synthetic clinic room", ExitAt = now.AddMinutes(-minutesAgo),
            RecordedBy = "Test", CreatedAt = now, UpdatedAt = now,
        };
        db.StudentMovements.Add(m);
        await db.SaveChangesAsync();
        return m.Id;
    }

    private async Task<string> VersionAsync(int visit)
    {
        await using var db = fx.NewContext();
        return SaVersion.Encode(await db.ClinicVisits.Where(v => v.Id == visit).Select(v => v.RowVersion).FirstAsync());
    }

    private async Task<ClinicVisit> VisitAsync(int visit)
    {
        await using var db = fx.NewContext();
        return await db.ClinicVisits.AsNoTracking().FirstAsync(v => v.Id == visit);
    }

    private async Task<int> CheckInAsync(int student, CheckInForm? form = null)
    {
        using var s = AsNurse();
        form ??= new CheckInForm();
        form.StudentId = student;
        var r = await s.Visits.CheckInAsync(form);
        Ok(r);
        return r.EntityId!.Value;
    }

    private async Task ContactAsync(int visit, int guardian, GuardianContactOutcome outcome = GuardianContactOutcome.Reached)
    {
        using var s = AsNurse();
        Ok(await s.Visits.RecordGuardianContactAsync(visit, new GuardianContactForm
        {
            Version = await VersionAsync(visit), GuardianId = guardian, Channel = GuardianContactChannel.Phone, Outcome = outcome,
        }));
    }

    // ------------------------------------------------------------------ settings

    [Fact]
    public async Task Clinic_area_must_be_an_active_nurse_room_and_is_never_chosen_automatically()
    {
        await using (var db = fx.NewContext())
        {
            var floor = new SchoolFloor { Name = "Synthetic floor " + DbFixture.Unique()[..5], NormalizedName = "SYN" + DbFixture.Unique(), SortOrder = 901 };
            db.Floors.Add(floor);
            await db.SaveChangesAsync();
            var library = new FloorArea { FloorId = floor.Id, Kind = FloorAreaKind.Facility, FacilityType = FacilityType.Library, Name = "Synthetic library", NormalizedName = "SYNLIB " + DbFixture.Unique() };
            db.FloorAreas.Add(library);
            await db.SaveChangesAsync();
            using var s = AsNurse();
            Refused(await s.Settings.SaveAsync(new ClinicSettingsForm { ClinicAreaId = library.Id }), "Nurse room");
        }
        var area = await ClinicAreaAsync();
        using (var s = AsNurse())
        {
            var view = await s.Settings.GetAsync();
            Assert.Equal(area, view.ClinicAreaId);
            Assert.True(view.ClinicAreaValid);
            Assert.Empty(view.AcceptedIssuers);                         // nothing configured by default
            Assert.Null(view.SickLeaveDeadlineDays);
        }
        // An area that stops being an active Nurse room makes the setting invalid (fail safe), without picking another.
        await using (var db = fx.NewContext())
            await db.FloorAreas.Where(a => a.Id == area).ExecuteUpdateAsync(u => u.SetProperty(a => a.IsActive, false));
        try
        {
            using var s = AsNurse();
            var view = await s.Settings.GetAsync();
            Assert.Equal(area, view.ClinicAreaId);
            Assert.False(view.ClinicAreaValid);
            var board = await s.Visits.BoardAsync();
            Assert.False(board.Settings.ClinicAreaValid);
            Assert.Empty(board.OnTheWay);
        }
        finally
        {
            await using var db = fx.NewContext();
            await db.FloorAreas.Where(a => a.Id == area).ExecuteUpdateAsync(u => u.SetProperty(a => a.IsActive, true));
        }
        // Settings need SetupManage; the Super Admin's own clinic permissions include it (blueprint), a nurse without it is refused.
        using var plain = As(new Person(910_009), [ClinicPermission.BoardView]);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => plain.Settings.SaveAsync(new ClinicSettingsForm()));
    }

    // ------------------------------------------------------------------ consent, O20 and encryption

    [Fact]
    public async Task Without_consent_a_visit_is_a_minimal_operational_record_and_clinical_details_and_vitals_are_refused()
    {
        var (student, _, guardian) = await StudentAsync();
        using (var s = AsNurse())
            Refused(await s.Visits.CheckInAsync(new CheckInForm { StudentId = student, ComplaintText = "Synthetic headache" }), "no valid health data consent");
        var visit = await CheckInAsync(student);
        var v = await VisitAsync(visit);
        Assert.True(v.RecordedWithoutConsent);
        Assert.Null(v.ComplaintText);
        using (var s = AsNurse())
        {
            Refused(await s.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), Assessment = "Synthetic" }), "no valid health data consent");
            Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { Pulse = 80 }), "no valid health data consent");
            var page = (await s.Visits.GetAsync(visit))!;
            Assert.False(page.ClinicalShown);
            Assert.Empty(page.Vitals);
            // Operational facts still work: status, guardian contact.
            Ok(await s.Visits.MoveAsync(visit, ClinicVisitStatus.Observation, ClinicVisitLocation.Bed, await VersionAsync(visit)));
        }
        await ContactAsync(visit, guardian, GuardianContactOutcome.NoAnswer);
        // A refused consent is not a consent (no inferred or vital-interest path).
        await ClinicConsentAsync(student, guardian, ConsentStatus.Declined);
        using (var s = AsNurse())
            Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { Pulse = 80 }), "no valid health data consent");
        // The database refuses clinical columns on an operational-only record, whatever the code does.
        await using (var db = fx.NewContext())
        {
            var ex = await Assert.ThrowsAsync<SqlException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ClinicVisits SET Assessment = N'x' WHERE Id = {visit}"));
            Assert.Contains("CK_ClinicVisits_OperationalOnly", ex.Message);
        }
    }

    [Fact]
    public async Task With_consent_clinical_details_are_encrypted_logged_and_withheld_again_when_consent_lapses()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        const string secret = "Synthetic assessment text 7731";
        var visit = await CheckInAsync(student, new CheckInForm { ComplaintText = "Synthetic stomach ache" });
        using (var s = AsNurse())
        {
            Ok(await s.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), ComplaintText = "Synthetic stomach ache", Assessment = secret }));
            Ok(await s.Visits.AddVitalsAsync(visit, new VitalsForm { TemperatureC = 37.4m, Pulse = 88 }));
            var page = (await s.Visits.GetAsync(visit))!;
            Assert.True(page.ClinicalShown);
            Assert.Equal(secret, page.Assessment);
            Assert.Single(page.Vitals);
        }
        await using (var db = fx.NewContext())
        {
            var raw = await db.ClinicVisits.AsNoTracking().Where(v => v.Id == visit).Select(v => new { v.Assessment, v.ComplaintText }).FirstAsync();
            Assert.DoesNotContain(secret, raw.Assessment);                                   // encrypted at rest
            Assert.DoesNotContain("stomach", raw.ComplaintText);
            var events = await db.ClinicVisitEvents.AsNoTracking().Where(e => e.VisitId == visit).ToListAsync();
            Assert.Contains(events, e => e.Kind == ClinicVisitEventKind.ClinicalUpdated && e.Field == nameof(ClinicVisit.Assessment) && e.AfterValue != null && !e.AfterValue.Contains(secret));
            Assert.DoesNotContain(events, e => e.Summary.Contains(secret, StringComparison.Ordinal) || e.Summary.Contains("stomach", StringComparison.Ordinal));
            Assert.True(await db.SensitiveAccessLogs.CountAsync(l => l.RecordType == ClinicVisitService.RecordType && l.RecordId == visit) >= 4);
            var activity = await db.ModuleActivities.AsNoTracking().Where(a => a.RecordType == ClinicVisitService.RecordType && a.RecordId == visit).ToListAsync();
            Assert.DoesNotContain(activity, a => (a.Summary ?? "").Contains("stomach", StringComparison.Ordinal) || (a.Summary ?? "").Contains(secret, StringComparison.Ordinal));
        }
        // The consent lapses: the clinical part is withheld at the next view and cannot be changed.
        await ClinicConsentAsync(student, guardian, ConsentStatus.Granted, until: SchoolTime.Current.Today.AddDays(-1));
        using (var s = AsNurse())
        {
            var page = (await s.Visits.GetAsync(visit))!;
            Assert.False(page.ClinicalShown);
            Assert.Null(page.Assessment);
            Assert.Empty(page.Vitals);
            Refused(await s.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), Assessment = "x" }), "no valid health data consent");
        }
    }

    [Fact]
    public async Task Vital_signs_refuse_impossible_values_only_and_strike_out_needs_a_reason()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student);
        using var s = AsNurse();
        Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm()), "at least one");
        Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { TemperatureC = 60m }), "typing error");
        Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { SpO2 = 101 }), "typing error");
        Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { TemperatureC = 37.25m }), "one decimal");
        // Values a school might find worrying are still recorded as measured (no interpretation, no invented thresholds).
        Ok(await s.Visits.AddVitalsAsync(visit, new VitalsForm { TemperatureC = 40.1m, Pulse = 170, SpO2 = 88 }));
        var row = await s.Db.ClinicVitalSigns.AsNoTracking().FirstAsync(x => x.VisitId == visit);
        Refused(await s.Visits.StrikeVitalsAsync(row.Id, " "), "reason");
        Ok(await s.Visits.StrikeVitalsAsync(row.Id, "Synthetic typing error"));
        Refused(await s.Visits.StrikeVitalsAsync(row.Id, "again"));
        await using var db = fx.NewContext();
        Assert.Equal(1, await db.ClinicVitalSigns.CountAsync(x => x.VisitId == visit));        // struck out, never deleted
        await Assert.ThrowsAsync<DbUpdateException>(async () =>
        {
            db.ClinicVitalSigns.Add(new ClinicVitalSign { VisitId = visit, StudentId = student, RecordedAt = DateTime.UtcNow, Pulse = 400, By = "Test" });
            await db.SaveChangesAsync();
        });
    }

    // ------------------------------------------------------------------ one open visit, board, permissions

    [Fact]
    public async Task A_student_has_at_most_one_open_visit_and_the_board_shows_names_and_times_only()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student, new CheckInForm { ComplaintText = "Synthetic dizziness 5512" });
        using (var s = AsNurse())
            Refused(await s.Visits.CheckInAsync(new CheckInForm { StudentId = student }), ClinicVisitService.OpenVisitExists);
        await using (var db = fx.NewContext())
        {
            var v = await db.ClinicVisits.AsNoTracking().FirstAsync(x => x.Id == visit);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(async () =>
            {
                db.ClinicVisits.Add(new ClinicVisit { Number = "CV-TEST-" + DbFixture.Unique()[..6], StudentId = student, Source = ClinicVisitSource.WalkIn, ArrivedAt = DateTime.UtcNow, RecordedWithoutConsent = true });
                await db.SaveChangesAsync();
            });
            Assert.Contains("IX_ClinicVisits_OneOpenPerStudent", ex.InnerException!.Message);
        }
        using (var s = AsNurse())
        {
            var board = await s.Visits.BoardAsync();
            var row = Assert.Single(board.InClinic, r => r.Id == visit);
            Assert.Equal(student, row.StudentId);
            // The board's rows carry no clinical field at all.
            Assert.DoesNotContain(typeof(BoardVisitRow).GetProperties(), p => p.Name.Contains("Complaint") || p.Name.Contains("Assessment") || p.Name.Contains("Treatment"));
            Assert.True(await s.Db.SensitiveAccessLogs.AnyAsync(l => l.RecordType == "ClinicBoard"));
            Ok(await s.Visits.VoidAsync(visit, "Synthetic: wrong student", await VersionAsync(visit)));
            Assert.DoesNotContain((await s.Visits.BoardAsync()).InClinic, r => r.Id == visit);
        }
        // A voided visit frees the student for a new one.
        await CheckInAsync(student);
    }

    [Fact]
    public async Task Visits_need_clinic_permissions_a_verified_sign_in_and_the_module_on_and_the_super_admin_holds_them_all()
    {
        var (student, _, _) = await StudentAsync();
        var visit = await CheckInAsync(student);
        using (var s = AsSuperAdmin())
        {
            await s.Visits.BoardAsync();
            Assert.NotNull(await s.Visits.GetAsync(visit));
        }
        using (var s = As(new Person(910_010), [ClinicPermission.BoardView, ClinicPermission.VisitsView]))
        {
            await s.Visits.BoardAsync();
            Assert.NotNull(await s.Visits.GetAsync(visit));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Visits.CloseAsync(visit, new CloseVisitForm()));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Visits.SendHomeAsync(visit, null, null));
        }
        using (var s = As(new Person(910_011, verified: false), Nurse))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Visits.BoardAsync());
        using (var s = As(new Person(910_012), Nurse, signIn: false))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Visits.BoardAsync());
        using (var s = As(new Person(910_013), Nurse, enabled: false))
            await Assert.ThrowsAsync<ClinicDisabledException>(() => s.Visits.BoardAsync());
        using (var s = As(new Person(910_014), []))
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Visits.ListAsync(new VisitQuery()));
    }

    // ------------------------------------------------------------------ Floor Management

    [Fact]
    public async Task A_movement_to_the_clinic_is_on_the_way_then_linked_and_its_return_is_confirmed_once_and_never_by_closing()
    {
        var area = await ClinicAreaAsync();
        var (student, cls, _) = await StudentAsync();
        var movement = await MovementToClinicAsync(student, cls, area, minutesAgo: 30);
        using (var s = AsNurse())
        {
            var board = await s.Visits.BoardAsync();
            var way = Assert.Single(board.OnTheWay, w => w.MovementId == movement);
            Assert.True(way.Overdue);                                                         // 30 minutes > the Floor Management overdue time
        }
        var visit = await CheckInAsync(student, new CheckInForm { MovementId = movement });
        var v = await VisitAsync(visit);
        Assert.Equal(movement, v.StudentMovementId);
        Assert.Equal(ClinicVisitSource.FloorMovement, v.Source);
        using (var s = AsNurse())
        {
            Assert.DoesNotContain((await s.Visits.BoardAsync()).OnTheWay, w => w.MovementId == movement);
            // A second visit cannot reuse the movement.
            var (other, _, _) = await StudentAsync();
            Refused(await s.Visits.CheckInAsync(new CheckInForm { StudentId = other, MovementId = movement }), "cannot be linked");
            // Closing the visit does not return the student on Floor Management.
            Ok(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.ReturnedToClass }));
        }
        await using (var db = fx.NewContext())
            Assert.Null((await db.StudentMovements.AsNoTracking().FirstAsync(m => m.Id == movement)).ReturnAt);
        // Presence outside the clinic: times only.
        using (var s = AsNurse())
        {
            var presence = await s.Presence.ForMovementsAsync([movement]);
            Assert.False(presence[movement].InClinicNow);
            Assert.NotNull(presence[movement].LeftAt);
            Ok(await s.Visits.ConfirmReturnAsync(visit));
            Refused(await s.Visits.ConfirmReturnAsync(visit), "already marked returned");
        }
        await using (var db = fx.NewContext())
        {
            var m = await db.StudentMovements.AsNoTracking().FirstAsync(x => x.Id == movement);
            Assert.NotNull(m.ReturnAt);
            Assert.Equal(1, await db.FloorAuditLog.CountAsync(l => l.Entity == "Movement" && l.EntityId == movement && l.Action == "Returned"));
            Assert.Equal(m.ReturnAt, (await db.ClinicVisits.AsNoTracking().FirstAsync(x => x.Id == visit)).ReturnConfirmedAt);
        }
        // Presence is empty while the module is off or the request is not a verified sign-in.
        using (var off = As(new Person(910_020), Nurse, enabled: false)) Assert.Empty(await off.Presence.ForMovementsAsync([movement]));
        using (var unverified = As(new Person(910_021, verified: false), Nurse)) Assert.Empty(await unverified.Presence.ForMovementsAsync([movement]));
    }

    [Fact]
    public async Task A_confirmed_return_ends_the_clinic_presence_while_the_visit_stays_open_to_be_closed()
    {
        var area = await ClinicAreaAsync();
        var (student, cls, _) = await StudentAsync();
        var movement = await MovementToClinicAsync(student, cls, area, minutesAgo: 5);
        var visit = await CheckInAsync(student, new CheckInForm { MovementId = movement });
        int inClinicBefore;
        await using (var db = fx.NewContext()) inClinicBefore = (await ClinicOverview.CountsAsync(db)).InClinicNow;
        using (var s = AsNurse())
        {
            Assert.True((await s.Presence.ForMovementsAsync([movement]))[movement].InClinicNow);
            Ok(await s.Visits.ConfirmReturnAsync(visit));
            // Blueprint §C.4: the lesson register and the Floor Management table stop showing "in the clinic" …
            var byMovement = (await s.Presence.ForMovementsAsync([movement]))[movement];
            Assert.False(byMovement.InClinicNow);
            var byStudent = (await s.Presence.ForStudentsAsync([student], SchoolTime.Current.Today))[student];
            Assert.Null(byStudent.Current);
            await using (var db = fx.NewContext())
            {
                var returnAt = (await db.StudentMovements.AsNoTracking().FirstAsync(m => m.Id == movement)).ReturnAt;
                Assert.Equal(returnAt, byMovement.LeftAt);
                Assert.Equal(inClinicBefore - 1, (await ClinicOverview.CountsAsync(db)).InClinicNow);
                // … but confirming never closes the visit: it stays on the board, marked back in class, until the nurse closes it.
                Assert.Equal(ClinicVisitStatus.InClinic, (await db.ClinicVisits.AsNoTracking().FirstAsync(v => v.Id == visit)).Status);
            }
            Assert.Equal(byMovement.LeftAt, Assert.Single((await s.Visits.BoardAsync()).InClinic, r => r.Id == visit).ReturnConfirmedAt);
            Ok(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.ReturnedToClass }));
        }
    }

    [Fact]
    public async Task A_lesson_exit_links_no_more_visits_than_students_counted()
    {
        var (a, cls, _) = await StudentAsync();
        var b = (await fx.NewStudentAsync(cls)).Item1;
        int exitId, slotId;
        await using (var db = fx.NewContext())
        {
            var floor = new SchoolFloor { Name = "Synthetic floor " + DbFixture.Unique()[..5], NormalizedName = "SYN" + DbFixture.Unique(), SortOrder = 902 };
            db.Floors.Add(floor);
            var start = new TimeOnly(9, 0);
            var slot = new TimeSlot { Number = 900 + Random.Shared.Next(90), Name = "HC " + DbFixture.Unique()[..5], StartTime = start, EndTime = start.AddMinutes(45),
                SchoolClassId = cls, DayMask = 0, IsActive = true, UpdatedAt = DateTime.UtcNow };
            db.TimeSlots.Add(slot);
            await db.SaveChangesAsync();
            var session = new FloorLessonSession
            {
                FloorId = floor.Id, FloorName = floor.Name, SchoolClassId = cls, ClassName = "Synthetic class", Date = SchoolTime.Current.Today, TimeSlotId = slot.Id,
                PeriodNumber = 3, SessionLabel = "Period 3", Start = start, Subject = "Synthetic",
            };
            db.FloorLessonSessions.Add(session);
            await db.SaveChangesAsync();
            var exit = new FloorLessonExit { SessionId = session.Id, StudentCount = 1, Destination = LessonExitDestination.Clinic, ExitTime = new TimeOnly(9, 30) };
            db.FloorLessonExits.Add(exit);
            await db.SaveChangesAsync();
            exitId = exit.Id;
            slotId = slot.Id;
        }
        try
        {
        var first = await CheckInAsync(a, new CheckInForm { ExitId = exitId });
        Assert.Equal(ClinicVisitSource.FloorLessonExit, (await VisitAsync(first)).Source);
        using var s = AsNurse();
        Refused(await s.Visits.CheckInAsync(new CheckInForm { StudentId = b, ExitId = exitId }), "already has a visit");
        var board = await s.Visits.BoardAsync();
        var row = Assert.Single(board.Exits, e => e.ExitId == exitId);
        Assert.Equal(1, row.VisitsLinked);
        }
        finally
        {
            // Retire the synthetic period as the Floor Audit tests do, so whole-timetable checks in other test classes never see it.
            await using var db = fx.NewContext();
            await db.TimeSlots.Where(t => t.Id == slotId).ExecuteUpdateAsync(u => u.SetProperty(t => t.ArchivedAt, DateTime.UtcNow).SetProperty(t => t.IsActive, false));
        }
    }

    // ------------------------------------------------------------------ send home (O8)

    [Fact]
    public async Task Send_home_needs_a_guardian_reached_and_creates_a_requested_dismissal_and_only_the_release_closes_the_visit()
    {
        var (student, _, guardian) = await StudentAsync();
        var visit = await CheckInAsync(student);
        using (var s = AsNurse())
            Refused(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)), "spoke with the guardian");
        await ContactAsync(visit, guardian, GuardianContactOutcome.NoAnswer);
        using (var s = AsNurse())
            Refused(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)), "spoke with the guardian");
        await ContactAsync(visit, guardian);
        using (var s = AsNurse())
            Ok(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)));
        var v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.AwaitingPickup, v.Status);
        Assert.Null(v.LeftAt);                                                                // a request is not a departure
        Assert.Null(v.Disposition);
        int request = v.DismissalRequestId!.Value;
        await using (var db = fx.NewContext())
        {
            var d = await db.DismissalRequests.AsNoTracking().FirstAsync(x => x.Id == request);
            Assert.Equal(DismissalStatus.Requested, d.Status);                               // never approved automatically
            Assert.Equal(RequestChannel.Clinic, d.Channel);
            Assert.Equal(DismissalService.ClinicReason, d.Reason);                           // no clinical text
            Assert.Equal(guardian, d.PickupGuardianId);
        }
        using (var s = AsNurse())
        {
            Refused(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)), "already exists");
            Refused(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.ReturnedToClass }), "release");
            Refused(await s.Visits.VoidAsync(visit, "x", await VersionAsync(visit)), "cancel it first");
        }
        // Approval alone does not mark the student as gone.
        using (var sa = AsStudentAffairs()) Ok(await sa.Dismissals.DecideAsync(request, true, null));
        using (var s = AsNurse()) await s.Visits.BoardAsync();
        Assert.Equal(ClinicVisitStatus.AwaitingPickup, (await VisitAsync(visit)).Status);
        // The release at the gate closes the visit, at the release time.
        using (var sa = AsStudentAffairs()) Ok(await sa.Dismissals.ReleaseAsync(new ReleaseForm { Id = request, ReleasedToGuardianId = guardian }));
        // Attendance and Floor Management see the release at once, before any clinic page settles the visit.
        using (var s = AsNurse())
        {
            Assert.Equal(ClinicVisitStatus.AwaitingPickup, (await VisitAsync(visit)).Status);
            var gone = (await s.Presence.ForStudentsAsync([v.StudentId], SchoolTime.Current.Today))[v.StudentId].Visits.Single(x => x.ArrivedAt == v.ArrivedAt);
            Assert.True(gone.SentHome);
            Assert.False(gone.InClinicNow);
            await using var db = fx.NewContext();
            Assert.Equal((await db.DismissalRequests.AsNoTracking().FirstAsync(x => x.Id == request)).ReleasedAt, gone.LeftAt);
        }
        using (var s = AsNurse())
        {
            var board = await s.Visits.BoardAsync();
            Assert.DoesNotContain(board.AwaitingPickup, r => r.Id == visit);
        }
        v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.Closed, v.Status);
        Assert.Equal(ClinicDisposition.SentHome, v.Disposition);
        await using (var db = fx.NewContext())
            Assert.Equal((await db.DismissalRequests.AsNoTracking().FirstAsync(x => x.Id == request)).ReleasedAt, v.LeftAt);
    }

    [Fact]
    public async Task A_rejected_or_cancelled_pickup_brings_the_student_back_to_the_clinic_with_a_warning()
    {
        foreach (var reject in new[] { true, false })
        {
            var (student, _, guardian) = await StudentAsync();
            var visit = await CheckInAsync(student);
            await ContactAsync(visit, guardian);
            using (var s = AsNurse()) Ok(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)));
            var request = (await VisitAsync(visit)).DismissalRequestId!.Value;
            using (var sa = AsStudentAffairs())
                Ok(reject ? await sa.Dismissals.DecideAsync(request, false, "Synthetic: guardian not reachable") : await sa.Dismissals.CancelAsync(request, "Synthetic: guardian not coming"));
            using (var s = AsNurse())
            {
                var board = await s.Visits.BoardAsync();
                var row = Assert.Single(board.InClinic, r => r.Id == visit);
                Assert.Contains(reject ? "rejected" : "cancelled", row.PickupIssue);
            }
            var v = await VisitAsync(visit);
            Assert.Equal(ClinicVisitStatus.InClinic, v.Status);
            Assert.Null(v.LeftAt);
            // The clinic can send home again (a new request).
            using (var s = AsNurse()) Ok(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)));
            Assert.NotEqual(request, (await VisitAsync(visit)).DismissalRequestId);
        }
    }

    [Fact]
    public async Task Send_home_refuses_a_restricted_or_non_pickup_guardian_and_saves_nothing_on_failure()
    {
        foreach (var (canPickUp, restricted, expect) in new[] { (false, false, "not registered to pick up"), (true, true, "pickup restriction") })
        {
            var (student, _, guardian) = await StudentAsync(canPickUp, restricted);
            var visit = await CheckInAsync(student);
            await ContactAsync(visit, guardian);
            int before;
            await using (var db = fx.NewContext()) before = await db.DismissalRequests.CountAsync(d => d.StudentId == student);
            using (var s = AsNurse()) Refused(await s.Visits.SendHomeAsync(visit, guardian, await VersionAsync(visit)), expect);
            await using (var db = fx.NewContext()) Assert.Equal(before, await db.DismissalRequests.CountAsync(d => d.StudentId == student));
            Assert.Equal(ClinicVisitStatus.InClinic, (await VisitAsync(visit)).Status);
        }
        // The clinic path cannot be called outside the clinic's transaction.
        var (st, _, g) = await StudentAsync();
        using var sa = AsStudentAffairs();
        await Assert.ThrowsAsync<InvalidOperationException>(() => sa.Dismissals.CreateFromClinicAsync(st, g, g));
    }

    // ------------------------------------------------------------------ close, lock, correct, void

    [Fact]
    public async Task Closing_needs_a_disposition_a_head_injury_needs_guardian_contact_and_a_closed_visit_is_corrected_only_with_a_reason()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student);
        using (var s = AsNurse())
        {
            Ok(await s.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), Assessment = "Synthetic bump", HeadInjury = true }));
            Refused(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit) }), "how the visit ended");
            Refused(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.SentHome }), "Send home");
            Refused(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.ReturnedToClass }), "head injury");
            Refused(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = "AAAAAAAAAAA=", Disposition = ClinicDisposition.ReturnedToClass }), "Someone else");
        }
        await ContactAsync(visit, guardian);
        using (var s = AsNurse())
        {
            Ok(await s.Visits.CloseAsync(visit, new CloseVisitForm { Version = await VersionAsync(visit), Disposition = ClinicDisposition.Referred, ReferralTarget = ClinicReferralTarget.Doctor }));
            Refused(await s.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), Assessment = "Changed" }), "closed");
            Refused(await s.Visits.AddVitalsAsync(visit, new VitalsForm { Pulse = 80 }), "closed");
            Refused(await s.Visits.MoveAsync(visit, ClinicVisitStatus.InClinic, ClinicVisitLocation.Bed, await VersionAsync(visit)));
        }
        using (var lead = AsLead())
        {
            Refused(await lead.Visits.SaveClinicalAsync(visit, new ClinicalForm { Version = await VersionAsync(visit), Assessment = "Corrected", HeadInjury = true, ReferralTarget = ClinicReferralTarget.Doctor }), "reason");
            Ok(await lead.Visits.SaveClinicalAsync(visit, new ClinicalForm
            {
                Version = await VersionAsync(visit), Assessment = "Synthetic corrected", HeadInjury = true, ReferralTarget = ClinicReferralTarget.Doctor, CorrectionReason = "Synthetic typo",
            }));
            Assert.Equal("Synthetic corrected", (await lead.Visits.GetAsync(visit))!.Assessment);
        }
        await using var db = fx.NewContext();
        var corrected = await db.ClinicVisitEvents.AsNoTracking().SingleAsync(e => e.VisitId == visit && e.Kind == ClinicVisitEventKind.Corrected);
        Assert.Contains("Synthetic typo", corrected.Summary);
        Assert.NotNull(corrected.BeforeValue);                                                // the earlier text kept, encrypted
        Assert.DoesNotContain("Synthetic bump", corrected.BeforeValue);
    }

    [Fact]
    public async Task Voiding_needs_a_reason_and_only_an_open_visit_can_be_voided()
    {
        var (student, _, _) = await StudentAsync();
        var visit = await CheckInAsync(student);
        using var s = AsNurse();
        Refused(await s.Visits.VoidAsync(visit, " ", await VersionAsync(visit)), "reason");
        Ok(await s.Visits.VoidAsync(visit, "Synthetic: opened by mistake", await VersionAsync(visit)));
        Refused(await s.Visits.VoidAsync(visit, "again", await VersionAsync(visit)), "Only an open visit");
        var v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.Voided, v.Status);
        Assert.NotNull(v.VoidedAt);
    }

    // ------------------------------------------------------------------ migration

    [Fact]
    public void The_phase_1c_rollback_refuses_to_drop_clinic_visits()
    {
        var migration = new SchoolManagement.Web.Data.Migrations.HealthClinicPhase1cVisits();
        var down = migration.DownOperations;
        var guard = Assert.IsType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>(down[0]);
        Assert.Contains("THROW 50003", guard.Sql);
        Assert.Contains("[ClinicVisits]", guard.Sql);
        Assert.Contains("[ClinicVitalSigns]", guard.Sql);
        Assert.Contains("[ClinicVisitEvents]", guard.Sql);
        Assert.All(migration.UpOperations, op => Assert.True(op is Microsoft.EntityFrameworkCore.Migrations.Operations.CreateTableOperation or Microsoft.EntityFrameworkCore.Migrations.Operations.CreateIndexOperation,
            $"Phase 1c only creates its own tables and indexes ({op.GetType().Name})."));
    }

    // ------------------------------------------------------------------ lesson-register presence and overview counts

    [Fact]
    public async Task The_lesson_register_presence_shows_times_only_and_the_overview_counts_name_no_one()
    {
        var (st, _, _) = await StudentAsync();
        var (other, _, _) = await StudentAsync();
        int before;
        await using (var db = fx.NewContext()) before = (await ClinicOverview.CountsAsync(db)).VisitsToday;
        var visit = await CheckInAsync(st);
        var today = SchoolTime.Current.Today;
        using (var s = AsNurse())
        {
            var presence = await s.Presence.ForStudentsAsync([st, other], today);
            Assert.False(presence.ContainsKey(other));
            var p = presence[st];
            Assert.NotNull(p.Current);
            Assert.Null(p.OnTheWaySince);
            Assert.Empty(await s.Presence.ForStudentsAsync([st], today.AddDays(-1)));
        }
        await using (var db = fx.NewContext())
        {
            var counts = await ClinicOverview.CountsAsync(db);
            Assert.Equal(before + 1, counts.VisitsToday);
            Assert.True(counts.InClinicNow >= 1);
            await db.ClinicVisits.Where(v => v.Id == visit).ExecuteUpdateAsync(u => u.SetProperty(v => v.Status, ClinicVisitStatus.Closed).SetProperty(v => v.LeftAt, DateTime.UtcNow)
                .SetProperty(v => v.Disposition, ClinicDisposition.ReturnedToClass));
        }
        using (var s = AsNurse())
        {
            var after = (await s.Presence.ForStudentsAsync([st], today))[st];
            Assert.Null(after.Current);
            var was = Assert.Single(after.Visits);
            Assert.NotNull(was.LeftAt);                                                                // "Was at the clinic 10:12–10:40"
        }
        // Module off or an unverified request: nothing is shown anywhere.
        using (var off = As(new Person(910_030), Nurse, enabled: false)) Assert.Empty(await off.Presence.ForStudentsAsync([st], today));
        using (var unverified = As(new Person(910_031, verified: false), Nurse)) Assert.Empty(await unverified.Presence.ForStudentsAsync([st], today));
    }
}
