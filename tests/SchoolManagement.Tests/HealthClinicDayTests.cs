using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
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
/// Health &amp; Clinic Phase 2, the clinic day, on the isolated test database with synthetic students and guardians only.
/// Scenarios: A routine illness (reception → nurse → doctor draft/finalize/revision → return to class), B injury (urgency,
/// consented encrypted photo with metadata stripped, every view logged), C observation (one student per bed, readings, bed to
/// cleaning), D guardian collection (Student Affairs early dismissal reused), E hospital referral (recommendation ≠ departure),
/// F medication safety (verified doctor, allergy block and override, antibiotic basis, consent, single/daily limits, interval,
/// expired stock, atomic never-negative stock, one dose per submission, compensating reversal), G operational failures
/// (permissions, stale versions, concurrent stock, failed provider with three automatic attempts, "sent" never "delivered",
/// no provider → pending, duty only from check-ins, own credential never self-verified, Super Admin never a prescriber).
/// </summary>
[Collection("db")]
public sealed class HealthClinicDayTests(DbFixture fx)
{
    // ------------------------------------------------------------------ doubles

    private sealed class Person(int? staffId = null, bool superAdmin = false, string? name = null) : ICurrentUser
    {
        public string? Name => name ?? (superAdmin ? "Super Admin" : $"Staff {staffId}");
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
        public string? AccountId => "acct-" + (staffId?.ToString() ?? "admin");
        public string? AccountUserName => superAdmin ? "superadmin@example.test" : $"staff{staffId}@example.test";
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

    /// <summary>A message provider for tests: answers what it is told to, and counts what it was asked to send.</summary>
    private sealed class FakeProvider(DeliveryAttemptResult answer, NotificationChannel channel = NotificationChannel.Sms) : IGuardianMessageProvider
    {
        public List<string> Sent { get; } = [];
        public NotificationChannel Channel => channel;
        public bool Configured => true;
        public string Name => "Synthetic test provider";
        public Task<ProviderResult> SendAsync(string recipient, string body, CancellationToken ct)
        {
            Sent.Add(body);
            return Task.FromResult(new ProviderResult(answer, answer == DeliveryAttemptResult.Failed ? "Synthetic failure" : "Synthetic answer", "syn-" + Guid.NewGuid().ToString("N")[..8]));
        }
    }

    private sealed record Day(IServiceScope Scope, SchoolDbContext Db, ClinicVisitService Visits, ClinicQueueService Queue, ClinicCareService Care,
        ClinicVisitMedicationService Meds, ClinicStockService Stock, ClinicNotificationService Notify, ClinicObservationService Observation,
        ClinicDischargeService Discharge, ClinicPhotoService Photos, ClinicStaffService Staff, ClinicSetupService Setup, ClinicHistoryService History) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Day As(ICurrentUser user, ClinicPermission[] held, params IGuardianMessageProvider[] providers)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var options = new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true, SyntheticDataOnly = true });
        var clinic = new ClinicAccess(new ClinicGrants(db, user, held), user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = true }), options);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var logger = new SensitiveAccessLogger(db, user, accessor);
        var recorder = new ClinicAccessRecorder(db, logger);
        var activity = new ModuleActivityLog(db, user);
        var serials = new SerialNumberService(db);
        var cipher = sp.GetRequiredService<ClinicFieldCipher>();
        var sa = new StudentAffairsAccess(new ModuleAccess(db, user), db);
        var dismissals = new DismissalService(db, sa, serials, activity, logger, user);
        var movements = new StudentMovementService(db, user, new FloorAuditAccessService(db, user), sp.GetRequiredService<ISchoolTimeService>());
        var settings = new ClinicSettingsService(db, clinic, activity);
        var visits = new ClinicVisitService(db, clinic, recorder, activity, cipher, user, serials, settings, dismissals, movements);
        var kit = new ClinicDayKit(db, clinic, recorder, activity, cipher, user);
        var setup = new ClinicSetupService(kit);
        var staff = new ClinicStaffService(kit);
        IGuardianMessageProvider[] channels = providers.Length > 0 ? providers : [new UnconfiguredProvider(NotificationChannel.Sms, "SMS")];
        var notify = new ClinicNotificationService(kit, channels, new Monitor<ClinicNotificationOptions>(new ClinicNotificationOptions()), NullLogger<ClinicNotificationService>.Instance);
        return new Day(scope, db, visits, new ClinicQueueService(kit, setup, staff), new ClinicCareService(kit, setup),
            new ClinicVisitMedicationService(kit, sp.GetRequiredService<IClinicWorkflowStore>(), notify), new ClinicStockService(kit), notify,
            new ClinicObservationService(kit, setup, notify), new ClinicDischargeService(kit, visits, setup, notify),
            new ClinicPhotoService(kit, sp.GetRequiredService<IClinicFileStore>()), staff, setup, new ClinicHistoryService(kit));
    }

    private static readonly ClinicPermission[] Nurse =
    [
        ClinicPermission.OverviewView, ClinicPermission.BoardView, ClinicPermission.VisitsView, ClinicPermission.VisitsLog, ClinicPermission.QueueManage,
        ClinicPermission.AssessmentRecord, ClinicPermission.ObservationManage, ClinicPermission.DischargeReturn, ClinicPermission.DischargeCollection,
        ClinicPermission.ReferralManage, ClinicPermission.EmergencyManage, ClinicPermission.MedicationsAdminister, ClinicPermission.PhotosCapture,
        ClinicPermission.NotificationsView, ClinicPermission.NotificationsSend, ClinicPermission.DutyCheckIn, ClinicPermission.StockView, ClinicPermission.FollowUpsManage,
    ];

    private static readonly ClinicPermission[] Doctor =
    [
        .. Nurse, ClinicPermission.ConsultationRecord, ClinicPermission.ConsultationAmend, ClinicPermission.MedicationsPrescribe, ClinicPermission.MedicationsOverride,
        ClinicPermission.PhotosView, ClinicPermission.HistoryView,
    ];

    private static readonly ClinicPermission[] Manager =
    [
        ClinicPermission.OverviewView, ClinicPermission.BoardView, ClinicPermission.StaffManage, ClinicPermission.CredentialsVerify, ClinicPermission.SetupManage,
        ClinicPermission.StockView, ClinicPermission.StockManage, ClinicPermission.PhotosView, ClinicPermission.PhotosManage, ClinicPermission.DutyCheckIn,
    ];

    private Day AsNurse(params IGuardianMessageProvider[] providers) => As(new Person(930_001, name: "Synthetic Nurse"), Nurse, providers);
    private Day AsManager() => As(new Person(930_002, name: "Synthetic Clinic Manager"), Manager);
    private Day AsDoctor(int staffId) => As(new Person(staffId, name: "Synthetic Doctor"), Doctor);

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

    /// <summary>Health-data consent covering clinic records (and photographs when asked).</summary>
    private async Task ClinicConsentAsync(int student, int guardian, bool photos = false)
    {
        await using var db = fx.NewContext();
        await db.GuardianConsents.Where(c => c.StudentId == student && c.Purpose == ConsentPurpose.HealthDataProcessing && c.SupersededAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.SupersededAt, DateTime.UtcNow));
        string[] scopes = photos ? [ConsentScopes.ClinicRecords, ConsentScopes.MedicalPhotographs] : [ConsentScopes.ClinicRecords];
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, Scope = ConsentScopes.Validate(scopes).Canonical, RecordedBy = "Test",
        });
        await db.SaveChangesAsync();
    }

    private async Task MedicineConsentAsync(int student, int guardian)
    {
        await using var db = fx.NewContext();
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.StandingMedication, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test",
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

    /// <summary>A synthetic catalogue entry with limits as the school doctor would record them (values are test numbers, not advice).</summary>
    private async Task<ClinicMedicine> MedicineAsync(bool antibiotic = false, string? allergyClass = null, decimal? maxSingle = 2, decimal? maxDaily = 4, int? interval = 240)
    {
        await using var db = fx.NewContext();
        var u = DbFixture.Unique();
        var now = DateTime.UtcNow;
        var m = new ClinicMedicine
        {
            Name = "Synthetic medicine " + u, Form = "Tablet", Route = "By mouth", ActiveIngredient = "synthingredient-" + u, AllergyClass = allergyClass, IsAntibiotic = antibiotic,
            DoseUnit = "tablet", MaxSingleDose = maxSingle, MaxDailyDose = maxDaily, MinIntervalMinutes = interval, CreatedAt = now, UpdatedAt = now,
        };
        db.ClinicMedicines.Add(m);
        await db.SaveChangesAsync();
        return m;
    }

    /// <summary>A real staff member with an active Doctor profile, verified by the clinic manager (never by the doctor).</summary>
    private async Task<int> DoctorAsync(bool verified = true)
    {
        var (doc, _) = await fx.NewTeacherAsync("Synthetic school doctor");
        using var m = AsManager();
        Ok(await m.Staff.SaveProfileAsync(new ClinicStaffForm
        {
            StaffMemberId = doc, Role = ClinicStaffRole.Doctor, LicenseNumber = "SYN-" + DbFixture.Unique(), LicenseIssuer = "Synthetic issuer",
            LicenseExpiresOn = SchoolTime.Current.Today.AddYears(1), IsActive = true,
        }));
        if (verified)
        {
            var p = await m.Db.ClinicStaffProfiles.AsNoTracking().FirstAsync(x => x.StaffMemberId == doc);
            Ok(await m.Staff.VerifyAsync(p.Id, CredentialVerification.VerifiedByDocument, "Synthetic licence card seen", SaVersion.Encode(p.RowVersion)));
        }
        return doc;
    }

    private async Task<int> CheckInAsync(int student, ClinicUrgency urgency = ClinicUrgency.Routine, params string[] reasons)
    {
        using var s = AsNurse();
        var r = await s.Visits.CheckInAsync(new CheckInForm
        {
            StudentId = student, Urgency = urgency, SentBy = ClinicSentBy.Teacher, ReferringName = "Synthetic teacher", Escorted = true, Origin = "Synthetic classroom",
            Reasons = [.. reasons],
        });
        Ok(r);
        return r.EntityId!.Value;
    }

    private async Task<ClinicVisit> VisitAsync(int visit)
    {
        await using var db = fx.NewContext();
        return await db.ClinicVisits.AsNoTracking().FirstAsync(v => v.Id == visit);
    }

    private async Task<string> VersionAsync(int visit) => SaVersion.Encode((await VisitAsync(visit)).RowVersion);

    private async Task<int> StockAsync(int medicine, decimal quantity, int expiresInDays = 200)
    {
        using var m = AsManager();
        var r = await m.Stock.ReceiveAsync(new StockReceiptForm
        {
            MedicineId = medicine, BatchNumber = "SYN-B-" + DbFixture.Unique(), ExpiresOn = SchoolTime.Current.Today.AddDays(expiresInDays), Unit = "tablet", Quantity = quantity,
        });
        Ok(r);
        return r.EntityId!.Value;
    }

    private static VisitDoseForm Dose(int orderId, decimal? stock = 1) => new()
    {
        SubmissionKey = Guid.NewGuid(), OrderId = orderId, Outcome = MedicationOutcome.Given, IdentityCheck = "Synthetic: name and photo checked", StockQuantity = stock,
        Rights = [MedicationRights.Student, MedicationRights.Drug, MedicationRights.Dose, MedicationRights.Route, MedicationRights.Time],
    };

    private async Task<int> PrescribeAsync(int doctor, int visit, int medicine, decimal dose = 1)
    {
        using var d = AsDoctor(doctor);
        var (r, _) = await d.Meds.OrderAsync(visit, new VisitOrderForm { MedicineId = medicine, Basis = ClinicOrderBasis.DoctorPrescription, DoseAmount = dose, DoseUnit = "tablet", Route = "By mouth" });
        Ok(r);
        return r.EntityId!.Value;
    }

    // ================================================================== A. routine illness

    [Fact]
    public async Task A_Routine_illness_goes_from_reception_through_nurse_and_doctor_back_to_class()
    {
        var (student, cls, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var doctor = await DoctorAsync();
        var visit = await CheckInAsync(student, ClinicUrgency.Routine, ClinicReasons.Standard[0].Code);

        // Reception: one active visit per student; the reception details are kept.
        using (var n = AsNurse())
            Refused(await n.Visits.CheckInAsync(new CheckInForm { StudentId = student }), ClinicVisitService.OpenVisitExists);
        var v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStage.Waiting, v.Stage);
        Assert.Equal(ClinicUrgency.Routine, v.Urgency);
        Assert.Equal(ClinicSentBy.Teacher, v.SentBy);
        Assert.True(v.Escorted);

        // Nurse assessment: vitals and AVPU are saved; THRYD adds no diagnosis.
        using (var n = AsNurse())
        {
            var (r, _) = await n.Care.RecordAssessmentAsync(visit, new AssessmentForm
            {
                MainComplaint = "Synthetic headache", TemperatureC = 37.1m, Pulse = 88, Avpu = AvpuLevel.Alert, Urgency = ClinicUrgency.Routine,
                Decision = AssessmentDecision.ToDoctor, Version = await VersionAsync(visit),
            });
            Ok(r);
        }
        Assert.Equal(ClinicVisitStage.WaitingForDoctor, (await VisitAsync(visit)).Stage);

        // Doctor: a draft, then the final record; later changes are revisions with a reason.
        using (var d = AsDoctor(doctor))
        {
            Ok(await d.Care.SaveConsultationAsync(visit, new ConsultationForm { Findings = "Synthetic findings" }, finalize: false));
            var c = await d.Db.DoctorConsultations.AsNoTracking().FirstAsync(x => x.VisitId == visit);
            Assert.Equal(ConsultationStatus.Draft, c.Status);
            Ok(await d.Care.SaveConsultationAsync(visit, new ConsultationForm
            {
                Findings = "Synthetic findings", Diagnosis = "Synthetic diagnosis written by the doctor", Plan = "Synthetic plan", CanReturnToClass = true, Referral = ReferralDecision.None,
                GuardianCollectionRequired = false, Version = SaVersion.Encode(c.RowVersion),
            }, finalize: true));
        }
        using (var d = AsDoctor(doctor))
        {
            var c = await d.Db.DoctorConsultations.AsNoTracking().FirstAsync(x => x.VisitId == visit);
            Assert.Equal(ConsultationStatus.Finalized, c.Status);
            Refused(await d.Care.SaveConsultationAsync(visit, new ConsultationForm { Findings = "Changed", Version = SaVersion.Encode(c.RowVersion) }, finalize: false), "amend it with a reason");
            Refused(await d.Care.AmendConsultationAsync(visit, new ConsultationForm
            {
                Findings = "Synthetic findings", Diagnosis = "Synthetic diagnosis written by the doctor", Plan = "Synthetic plan, revised", CanReturnToClass = true, Referral = ReferralDecision.None,
                GuardianCollectionRequired = false, Version = SaVersion.Encode(c.RowVersion),
            }), "reason");
            Ok(await d.Care.AmendConsultationAsync(visit, new ConsultationForm
            {
                Findings = "Synthetic findings", Diagnosis = "Synthetic diagnosis written by the doctor", Plan = "Synthetic plan, revised", CanReturnToClass = true, Referral = ReferralDecision.None,
                GuardianCollectionRequired = false, Reason = "Synthetic correction", Version = SaVersion.Encode(c.RowVersion),
            }));
            // The old version no longer applies (concurrency).
            Refused(await d.Care.AmendConsultationAsync(visit, new ConsultationForm
            {
                Findings = "Other", Diagnosis = "Other", Plan = "Other", CanReturnToClass = true, Referral = ReferralDecision.None, GuardianCollectionRequired = false, Reason = "Second edit", Version = SaVersion.Encode(c.RowVersion),
            }), SaVersion.StaleMessage);
            Assert.True(await d.Db.ConsultationRevisions.AnyAsync(x => x.ConsultationId == c.Id));
        }

        // A. Return to class: the visit closes, the queue step is Completed, the guardian message waits for a call (no provider).
        using (var n = AsNurse())
            Ok(await n.Discharge.ReturnToClassAsync(visit, new ReturnForm { TeacherNotified = true, Version = await VersionAsync(visit) }));
        v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.Closed, v.Status);
        Assert.Equal(ClinicDisposition.ReturnedToClass, v.Disposition);
        Assert.Equal(ClinicVisitStage.Completed, v.Stage);
        Assert.Equal(cls, v.ReturnClassId);
        Assert.NotNull(v.DischargedAt);
        await using var db = fx.NewContext();
        var note = await db.GuardianNotifications.AsNoTracking().SingleAsync(x => x.VisitId == visit && x.Event == ClinicNotificationEvent.ReturnedToClass);
        Assert.Equal(NotificationStatus.Pending, note.Status);
        Assert.Null(note.DeliveredAt);
        Assert.True(await db.ClinicVisitStepLogs.CountAsync(x => x.VisitId == visit) >= 3);
    }

    // ================================================================== B. injury and photographs

    [Fact]
    public async Task B_Injury_photo_needs_photo_consent_is_encrypted_without_metadata_and_every_view_is_logged()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student, ClinicUrgency.Urgent);
        Assert.Equal(ClinicUrgency.Urgent, (await VisitAsync(visit)).Urgency);

        var jpeg = SyntheticJpeg("GPS 30.0444N 31.2357E Synthetic camera serial");
        // Clinic-records consent alone does not cover photographs.
        using (var n = AsNurse())
            Refused(await n.Photos.UploadAsync(visit, new PhotoUploadForm { Description = "Synthetic graze" }, File(jpeg)), "consent to medical photographs");

        await ClinicConsentAsync(student, guardian, photos: true);
        int photo;
        using (var n = AsNurse())
        {
            var r = await n.Photos.UploadAsync(visit, new PhotoUploadForm { Description = "Synthetic graze" }, File(jpeg));
            Ok(r);
            photo = r.EntityId!.Value;
            // Capturing is not viewing: the nurse has no PhotosView.
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => n.Photos.OpenAsync(photo, download: false));
        }
        using (var d = AsManager())
        {
            var opened = await d.Photos.OpenAsync(photo, download: false);
            Assert.NotNull(opened);
            using var ms = new MemoryStream();
            await opened!.Value.Content.CopyToAsync(ms);
            var bytes = ms.ToArray();
            Assert.Equal(0xFF, bytes[0]);
            Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(bytes), StringComparison.Ordinal);
            Assert.DoesNotContain("Exif", Encoding.ASCII.GetString(bytes), StringComparison.Ordinal);
            await d.Photos.OpenAsync(photo, download: true);
        }
        await using var db = fx.NewContext();
        var row = await db.ClinicAttachments.AsNoTracking().FirstAsync(a => a.Id == photo);
        Assert.Equal(2, await db.SensitiveAccessLogs.CountAsync(l => l.RecordType == ClinicPhotoService.RecordType && l.RecordId == photo
            && (l.Action == SensitiveAccessAction.View || l.Action == SensitiveAccessAction.Download)));
        Assert.True(row.RetainUntil > SchoolTime.Current.Today);

        // Legal hold blocks removal; removal needs a reason; the row is kept.
        using (var m = AsManager())
        {
            Ok(await m.Photos.SetLegalHoldAsync(photo, true, "Synthetic legal hold"));
            Refused(await m.Photos.RemoveAsync(photo, "Synthetic removal"), "legal hold");
            Ok(await m.Photos.SetLegalHoldAsync(photo, false, "Synthetic release"));
            Ok(await m.Photos.RemoveAsync(photo, "Synthetic removal"));
        }
        Assert.True(await db.ClinicAttachments.AnyAsync(a => a.Id == photo && a.RemovedAt != null));
    }

    [Fact]
    public void B_Metadata_is_stripped_from_JPEG_and_PNG_without_touching_image_data()
    {
        var jpeg = SyntheticJpeg("GPS 30.0444N Synthetic");
        var clean = ImageMetadata.Strip(jpeg, "jpg")!;
        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(clean), StringComparison.Ordinal);
        Assert.Contains("JFIF", Encoding.ASCII.GetString(clean), StringComparison.Ordinal);
        Assert.Equal(jpeg[^6..], clean[^6..]);   // the scan data is unchanged

        var png = SyntheticPng("Synthetic GPS text chunk");
        var cleanPng = ImageMetadata.Strip(png, "png")!;
        Assert.DoesNotContain("Synthetic GPS", Encoding.ASCII.GetString(cleanPng), StringComparison.Ordinal);
        Assert.Contains("IEND", Encoding.ASCII.GetString(cleanPng), StringComparison.Ordinal);
        Assert.Null(ImageMetadata.Strip([0x00, 0x01, 0x02, 0x03], "jpg"));
    }

    // ================================================================== C. observation

    [Fact]
    public async Task C_Observation_holds_one_student_per_bed_records_readings_and_sends_the_bed_to_cleaning()
    {
        var (s1, _, g1) = await StudentAsync();
        var (s2, _, g2) = await StudentAsync();
        await ClinicConsentAsync(s1, g1);
        await ClinicConsentAsync(s2, g2);
        var v1 = await CheckInAsync(s1);
        var v2 = await CheckInAsync(s2);
        int bed;
        using (var m = AsManager())
        {
            var r = await m.Setup.AddBedAsync("Synthetic bed " + DbFixture.Unique()[..4], null);
            Ok(r);
            bed = r.EntityId!.Value;
        }
        using (var n = AsNurse())
        {
            Ok(await n.Observation.StartAsync(v1, bed, 15, null));
            Refused(await n.Observation.StartAsync(v2, bed, 15, null), "choose a free bed");
            // While in observation the student cannot be sent back to class.
            Refused(await n.Discharge.ReturnToClassAsync(v1, new ReturnForm { Version = await VersionAsync(v1) }), "end the observation first");
        }
        await using var db = fx.NewContext();
        var session = await db.ClinicObservationSessions.AsNoTracking().FirstAsync(x => x.VisitId == v1 && x.EndedAt == null);
        Assert.Equal(15, session.IntervalMinutes);
        Assert.Equal(ClinicVisitStage.Observation, (await VisitAsync(v1)).Stage);
        using (var n = AsNurse())
        {
            Ok(await n.Observation.ReadingAsync(session.Id, new ObservationReadingForm { TemperatureC = 37.4m, Pulse = 90, Trend = SymptomTrend.Better, Note = "Synthetic reading" }));
            Refused(await n.Observation.ReadingAsync(session.Id, new ObservationReadingForm { Trend = SymptomTrend.Same }), "at least one reading");
            var fresh = await n.Db.ClinicObservationSessions.AsNoTracking().FirstAsync(x => x.Id == session.Id);
            Ok(await n.Observation.EndAsync(session.Id, ObservationDecision.ReturnToClass, "Synthetic: settled", SaVersion.Encode(fresh.RowVersion)));
            Refused(await n.Observation.EndAsync(session.Id, ObservationDecision.ReturnToClass, null, SaVersion.Encode(fresh.RowVersion)), "already ended");
        }
        Assert.Equal(ClinicBedStatus.Cleaning, (await db.ClinicBeds.AsNoTracking().FirstAsync(b => b.Id == bed)).Status);
        Assert.Equal(1, await db.ClinicObservationReadings.CountAsync(r => r.SessionId == session.Id));
    }

    // ================================================================== D. guardian collection

    [Fact]
    public async Task D_Guardian_collection_reuses_the_Student_Affairs_early_dismissal_and_blocks_return_to_class()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student);
        using (var n = AsNurse())
        {
            Ok(await n.Discharge.StartCollectionAsync(visit, new CollectionForm { Reason = "Unwell, needs to rest at home" }));
            Refused(await n.Discharge.StartCollectionAsync(visit, new CollectionForm { Reason = "Again" }), "already under way");
            Ok(await n.Discharge.RecordCallAsync(visit, new CollectionForm { GuardianId = guardian, Channel = GuardianContactChannel.Phone, Outcome = GuardianContactOutcome.Reached }));
            Ok(await n.Discharge.RequestPickupAsync(visit, new CollectionForm { PickupGuardianId = guardian }));
        }
        var v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.AwaitingPickup, v.Status);
        Assert.Equal(ClinicVisitStage.WaitingForGuardian, v.Stage);
        Assert.NotNull(v.DismissalRequestId);
        await using var db = fx.NewContext();
        Assert.True(await db.DismissalRequests.AnyAsync(r => r.Id == v.DismissalRequestId && r.StudentId == student));
        using (var n = AsNurse())
        {
            Refused(await n.Discharge.ReturnToClassAsync(visit, new ReturnForm { Version = await VersionAsync(visit) }), "waiting for the guardian");
            Ok(await n.Discharge.RecordArrivalAsync(visit, new CollectionForm { ArrivedPersonName = "Synthetic guardian" }));
        }
        Assert.True(await db.GuardianNotifications.AnyAsync(x => x.VisitId == visit && x.Event == ClinicNotificationEvent.CollectionRequired && x.RequiresResponse));
    }

    // ================================================================== E. hospital referral

    [Fact]
    public async Task E_Hospital_referral_is_a_recommendation_until_the_departure_is_confirmed()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var doctor = await DoctorAsync();
        var visit = await CheckInAsync(student, ClinicUrgency.Urgent);
        using (var n = AsNurse())
        {
            Ok(await n.Queue.DeclareEmergencyAsync(visit, null, "Synthetic emergency"));
            Ok(await n.Queue.AddEmergencyActionAsync(visit, EmergencyActionKind.AmbulanceCalled, "Synthetic call"));
        }
        Assert.Equal(ClinicUrgency.Emergency, (await VisitAsync(visit)).Urgency);
        using (var d = AsDoctor(doctor))
            Ok(await d.Discharge.ReferAsync(visit, new ReferralForm { Reason = "Synthetic referral", Destination = "Synthetic hospital", Transport = ReferralTransport.Ambulance, AmbulanceCalled = true }));
        var v = await VisitAsync(visit);
        Assert.True(v.IsOpen);
        Assert.Equal(ClinicVisitStage.HospitalReferral, v.Stage);
        await using var db = fx.NewContext();
        var referral = await db.ClinicHospitalReferrals.AsNoTracking().FirstAsync(r => r.VisitId == visit);
        Assert.Equal(HospitalReferralStatus.Recommended, referral.Status);
        Assert.Null(referral.DepartedAt);
        Assert.True(await db.GuardianNotifications.AnyAsync(x => x.VisitId == visit && x.Event == ClinicNotificationEvent.HospitalReferral && x.RequiresResponse));
        using (var n = AsNurse())
        {
            Refused(await n.Discharge.ReturnToClassAsync(visit, new ReturnForm { Version = await VersionAsync(visit) }), "hospital referral is open");
            Assert.NotNull(await n.Discharge.ReferralPrintAsync(visit));
            Ok(await n.Discharge.ConfirmDepartureAsync(referral.Id, SaVersion.Encode(referral.RowVersion)));
            Refused(await n.Discharge.ConfirmDepartureAsync(referral.Id, SaVersion.Encode(referral.RowVersion)), "not waiting for departure");
        }
        v = await VisitAsync(visit);
        Assert.Equal(ClinicVisitStatus.Closed, v.Status);
        Assert.Equal(ClinicDisposition.Ambulance, v.Disposition);
        Assert.Equal(ClinicVisitStage.Completed, v.Stage);
        Assert.NotNull((await db.ClinicHospitalReferrals.AsNoTracking().FirstAsync(r => r.Id == referral.Id)).DepartedAt);
    }

    // ================================================================== F. medication safety

    [Fact]
    public async Task F_Only_a_verified_doctor_prescribes_and_the_Super_Admin_role_does_not_replace_the_credential()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        await MedicineConsentAsync(student, guardian);
        var medicine = await MedicineAsync();
        var visit = await CheckInAsync(student);
        var unverified = await DoctorAsync(verified: false);
        var order = new VisitOrderForm { MedicineId = medicine.Id, Basis = ClinicOrderBasis.DoctorPrescription, DoseAmount = 1, DoseUnit = "tablet", Route = "By mouth" };
        using (var d = AsDoctor(unverified))
            Refused((await d.Meds.OrderAsync(visit, order)).Result, "has not been verified");
        // The Super Admin holds the prescribing permission through the role, but prescribing still needs a verified doctor's
        // clinic profile linked to the account: the clinical safeguard is not a permission and is not bypassed.
        using (var admin = As(new Person(superAdmin: true), []))
            Refused((await admin.Meds.OrderAsync(visit, order)).Result, "Only a doctor with an active clinic profile");
        using (var n = AsNurse())
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => n.Meds.OrderAsync(visit, order));

        // Nobody verifies their own credential.
        using (var self = As(new Person(unverified, name: "Synthetic Doctor"), [ClinicPermission.CredentialsVerify]))
        {
            var p = await self.Db.ClinicStaffProfiles.AsNoTracking().FirstAsync(x => x.StaffMemberId == unverified);
            Refused(await self.Staff.VerifyAsync(p.Id, CredentialVerification.VerifiedByDocument, "My own card", SaVersion.Encode(p.RowVersion)), "their own");
        }
        // A changed licence returns to unverified.
        var doctor = await DoctorAsync();
        using (var m = AsManager())
        {
            var p = await m.Db.ClinicStaffProfiles.AsNoTracking().FirstAsync(x => x.StaffMemberId == doctor);
            Assert.Equal(CredentialVerification.VerifiedByDocument, p.Verification);
            Ok(await m.Staff.SaveProfileAsync(new ClinicStaffForm
            {
                Id = p.Id, StaffMemberId = doctor, Role = ClinicStaffRole.Doctor, LicenseNumber = "SYN-CHANGED-" + DbFixture.Unique(), LicenseIssuer = p.LicenseIssuer,
                LicenseExpiresOn = p.LicenseExpiresOn, IsActive = true, Version = SaVersion.Encode(p.RowVersion),
            }));
            Assert.Equal(CredentialVerification.Unverified, (await m.Db.ClinicStaffProfiles.AsNoTracking().FirstAsync(x => x.Id == p.Id)).Verification);
        }
    }

    [Fact]
    public async Task F_Allergy_blocks_until_a_doctor_overrides_with_a_reason_and_antibiotics_never_run_on_a_standing_order()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        await MedicineConsentAsync(student, guardian);
        var cls = "SYNCLASS" + DbFixture.Unique()[..5];
        await AllergyAsync(student, cls);
        var allergic = await MedicineAsync(allergyClass: cls);
        var antibiotic = await MedicineAsync(antibiotic: true);
        var doctor = await DoctorAsync();
        var visit = await CheckInAsync(student);
        using (var d = AsDoctor(doctor))
        {
            var form = new VisitOrderForm { MedicineId = allergic.Id, DoseAmount = 1, DoseUnit = "tablet", Route = "By mouth" };
            var (blocked, warnings) = await d.Meds.OrderAsync(visit, form);
            Refused(blocked, "matches one of the student's recorded allergies");
            Assert.NotEmpty(warnings);
            form.OverrideAllergy = true;
            Refused((await d.Meds.OrderAsync(visit, form)).Result, "reason");
            form.OverrideReason = "Synthetic clinical reason";
            Ok((await d.Meds.OrderAsync(visit, form)).Result);
            // Above the catalogue's single dose.
            Refused((await d.Meds.OrderAsync(visit, new VisitOrderForm { MedicineId = antibiotic.Id, DoseAmount = 3, DoseUnit = "tablet", Route = "By mouth" })).Result, "maximum single dose");
        }
        // Antibiotic under a standing order: refused even with a valid standing order and consent.
        await using var db = fx.NewContext();
        var today = SchoolTime.Current.Today;
        var so = new StandingOrder
        {
            DrugName = antibiotic.Name, Form = "Tablet", Dose = "1 tablet", Route = "By mouth", Indication = "Synthetic", MedicineId = antibiotic.Id, ApprovedByName = "Dr Synthetic",
            ApprovedOn = today, ValidFrom = today.AddDays(-1), ValidUntil = today.AddDays(30), CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        };
        db.StandingOrders.Add(so);
        await db.SaveChangesAsync();
        using (var n = AsNurse())
            Refused((await n.Meds.OrderAsync(visit, new VisitOrderForm { MedicineId = antibiotic.Id, Basis = ClinicOrderBasis.StandingOrder, StandingOrderId = so.Id, DoseAmount = 1, DoseUnit = "tablet", Route = "By mouth" })).Result,
                "need a doctor's prescription");
        var order = await db.ClinicMedicationOrders.AsNoTracking().FirstAsync(o => o.VisitId == visit);
        Assert.True(order.AllergyOverridden);
        Assert.NotEqual("Synthetic clinical reason", order.OverrideReason);   // stored encrypted
    }

    [Fact]
    public async Task F_Without_medicine_consent_nothing_is_ordered_and_consent_is_not_a_prescription()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var medicine = await MedicineAsync();
        var doctor = await DoctorAsync();
        var visit = await CheckInAsync(student);
        using (var d = AsDoctor(doctor))
            Refused((await d.Meds.OrderAsync(visit, new VisitOrderForm { MedicineId = medicine.Id, DoseAmount = 1, DoseUnit = "tablet", Route = "By mouth" })).Result, "No valid guardian consent");
        await MedicineConsentAsync(student, guardian);
        // Consent alone lets nobody but a doctor write a prescription.
        using (var n = AsNurse())
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => n.Meds.OrderAsync(visit, new VisitOrderForm { MedicineId = medicine.Id, DoseAmount = 1, DoseUnit = "tablet", Route = "By mouth" }));
    }

    [Fact]
    public async Task F_Doses_use_unexpired_stock_once_never_below_zero_and_respect_the_daily_maximum_and_interval()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        await MedicineConsentAsync(student, guardian);
        var medicine = await MedicineAsync(maxSingle: 2, maxDaily: 2, interval: 240);
        var doctor = await DoctorAsync();
        var visit = await CheckInAsync(student);

        // An expired batch (inserted directly: receiving refuses expired stock) and a good one.
        await using (var raw = fx.NewContext())
        {
            raw.ClinicStockBatches.Add(new ClinicStockBatch
            {
                MedicineId = medicine.Id, BatchNumber = "SYN-EXPIRED-" + DbFixture.Unique(), ExpiresOn = SchoolTime.Current.Today.AddDays(-1), Unit = "tablet",
                ReceivedOn = SchoolTime.Current.Today.AddDays(-100), ReceivedQuantity = 5, Balance = 5, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            await raw.SaveChangesAsync();
        }
        using (var m = AsManager())
            Refused(await m.Stock.ReceiveAsync(new StockReceiptForm { MedicineId = medicine.Id, BatchNumber = "SYN-OLD", ExpiresOn = SchoolTime.Current.Today.AddDays(-2), Unit = "tablet", Quantity = 3 }), "already expired");
        var good = await StockAsync(medicine.Id, 3);
        var order = await PrescribeAsync(doctor, visit, medicine.Id, dose: 1);

        var first = Dose(order);
        using (var n = AsNurse())
        {
            Refused(await n.Meds.GiveAsync(visit, new VisitDoseForm { SubmissionKey = Guid.NewGuid(), OrderId = order, Outcome = MedicationOutcome.Given, StockQuantity = 1 }), "Confirm the right student");
            Ok(await n.Meds.GiveAsync(visit, first));
        }
        // The same submission is recorded once.
        using (var n = AsNurse())
            Refused(await n.Meds.GiveAsync(visit, first), ClinicMedicationService.DuplicateDose);
        await using var db = fx.NewContext();
        Assert.Equal(2, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.Id == good)).Balance);
        Assert.Equal(5, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.MedicineId == medicine.Id && b.Id != good)).Balance);   // expired untouched
        Assert.Equal(1, await db.ClinicStockTransactions.CountAsync(t => t.BatchId == good && t.Kind == StockTransactionKind.Issue));

        // Interval: within 240 minutes the nurse (no override permission) is stopped; the doctor needs a reason.
        using (var n = AsNurse())
            Refused(await n.Meds.GiveAsync(visit, Dose(order)), "less than 240 minutes");
        using (var d = AsDoctor(doctor))
        {
            Refused(await d.Meds.GiveAsync(visit, Dose(order)), "Give the reason");
            var withReason = Dose(order);
            withReason.OverrideReason = "Synthetic doctor's reason";
            Ok(await d.Meds.GiveAsync(visit, withReason));
            // Daily maximum (2 tablets) reached: a hard stop, no override.
            var third = Dose(order);
            third.OverrideReason = "Synthetic";
            Refused(await d.Meds.GiveAsync(visit, third), "daily maximum");
        }
        Assert.Equal(1, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.Id == good)).Balance);
        Assert.True(await db.MedicationAdministrations.AnyAsync(a => a.ClinicOrderId == order && a.Overrides.HasFlag(MedicationOverride.Interval) && a.OverrideReason != null));
    }

    [Fact]
    public async Task F_Stock_moves_are_atomic_never_negative_and_reversed_by_a_compensating_movement()
    {
        var medicine = await MedicineAsync();
        var batch = await StockAsync(medicine.Id, 4);
        using (var m = AsManager())
        {
            Refused(await m.Stock.AdjustAsync(batch, StockTransactionKind.Damaged, 5, "Synthetic damage"), "below zero");
            Refused(await m.Stock.AdjustAsync(batch, StockTransactionKind.Damaged, 1, null), null);
            Ok(await m.Stock.AdjustAsync(batch, StockTransactionKind.Damaged, 1, "Synthetic damage"));
            Ok(await m.Stock.ReconcileAsync(batch, 2, "Synthetic count"));
        }
        await using var db = fx.NewContext();
        Assert.Equal(2, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.Id == batch)).Balance);
        var damaged = await db.ClinicStockTransactions.AsNoTracking().FirstAsync(t => t.BatchId == batch && t.Kind == StockTransactionKind.Damaged);
        using (var m = AsManager())
        {
            Ok(await m.Stock.ReverseAsync(damaged.Id, "Synthetic: counted wrongly"));
            Refused(await m.Stock.ReverseAsync(damaged.Id, "Again"), "already reversed");
        }
        Assert.Equal(3, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.Id == batch)).Balance);
        Assert.True(await db.ClinicStockTransactions.AnyAsync(t => t.ReversesId == damaged.Id && t.Kind == StockTransactionKind.Reversal && t.Quantity == 1));
        // Nothing is deleted: every movement stays.
        Assert.Equal(4, await db.ClinicStockTransactions.CountAsync(t => t.BatchId == batch));
    }

    // ================================================================== G. operational failures

    [Fact]
    public async Task G_Two_nurses_giving_the_last_tablet_at_once_never_take_the_stock_below_zero()
    {
        var (s1, _, g1) = await StudentAsync();
        var (s2, _, g2) = await StudentAsync();
        foreach (var (s, g) in new[] { (s1, g1), (s2, g2) }) { await ClinicConsentAsync(s, g); await MedicineConsentAsync(s, g); }
        var medicine = await MedicineAsync(interval: null, maxDaily: null);
        var doctor = await DoctorAsync();
        var v1 = await CheckInAsync(s1);
        var v2 = await CheckInAsync(s2);
        var batch = await StockAsync(medicine.Id, 1);
        var o1 = await PrescribeAsync(doctor, v1, medicine.Id);
        var o2 = await PrescribeAsync(doctor, v2, medicine.Id);
        using var n1 = AsNurse();
        using var n2 = AsNurse();
        var results = await Task.WhenAll(n1.Meds.GiveAsync(v1, Dose(o1)), n2.Meds.GiveAsync(v2, Dose(o2)));
        Assert.Equal(1, results.Count(r => r.Succeeded));
        await using var db = fx.NewContext();
        Assert.Equal(0, (await db.ClinicStockBatches.AsNoTracking().FirstAsync(b => b.Id == batch)).Balance);
        Assert.Equal(1, await db.ClinicStockTransactions.CountAsync(t => t.BatchId == batch && t.Kind == StockTransactionKind.Issue));
        Assert.Equal(1, await db.MedicationAdministrations.CountAsync(a => (a.ClinicOrderId == o1 || a.ClinicOrderId == o2) && a.Outcome == MedicationOutcome.Given));
    }

    [Fact]
    public async Task G_Unauthorized_people_and_stale_versions_change_nothing()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student);
        var stale = await VersionAsync(visit);
        using (var stranger = As(new Person(930_099, name: "Synthetic stranger"), [ClinicPermission.OverviewView]))
        {
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.Queue.SetStageAsync(visit, ClinicVisitStage.NurseAssessment, null, stale));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.Care.AssessmentAsync(visit));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.History.StudentAsync(student));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.Notify.PageAsync(null, null));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.Stock.PageAsync());
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => stranger.Photos.PageAsync(visit));
        }
        using (var n = AsNurse())
        {
            Ok(await n.Queue.SetStageAsync(visit, ClinicVisitStage.NurseAssessment, null, stale));
            Refused(await n.Queue.SetStageAsync(visit, ClinicVisitStage.WaitingForDoctor, null, stale), SaVersion.StaleMessage);
            // Raising urgency needs no reason; lowering it does, and every change is logged.
            Ok(await n.Queue.SetUrgencyAsync(visit, ClinicUrgency.Urgent, null, await VersionAsync(visit)));
            Refused(await n.Queue.SetUrgencyAsync(visit, ClinicUrgency.Routine, null, await VersionAsync(visit)), "lowered");
            Ok(await n.Queue.SetUrgencyAsync(visit, ClinicUrgency.Routine, "Synthetic: settled", await VersionAsync(visit)));
            // The automatic stages are not set by hand.
            Refused(await n.Queue.SetStageAsync(visit, ClinicVisitStage.Completed, null, await VersionAsync(visit)));
        }
        await using var db = fx.NewContext();
        Assert.True(await db.ClinicVisitStepLogs.CountAsync(x => x.VisitId == visit) >= 3);
        Assert.Equal(ClinicVisitStage.NurseAssessment, (await VisitAsync(visit)).Stage);
    }

    [Fact]
    public async Task G_A_failing_provider_is_tried_three_times_and_an_accepted_message_is_never_called_delivered()
    {
        var (student, _, guardian) = await StudentAsync();
        await ClinicConsentAsync(student, guardian);
        var visit = await CheckInAsync(student);
        var failing = new FakeProvider(DeliveryAttemptResult.Failed);
        int id;
        using (var n = AsNurse(failing))
        {
            Ok(await n.Notify.SendAsync(visit, ClinicNotificationEvent.Arrived, null));
            id = await n.Db.GuardianNotifications.Where(x => x.VisitId == visit).Select(x => x.Id).SingleAsync();
            Ok(await n.Notify.RetryAsync(id));
        }
        await using var db = fx.NewContext();
        var row = await db.GuardianNotifications.AsNoTracking().FirstAsync(x => x.Id == id);
        Assert.Equal(NotificationStatus.Failed, row.Status);
        Assert.Equal(2, row.Attempts);
        Assert.NotNull(row.NextAttemptAt);
        using (var n = AsNurse(failing))
            Ok(await n.Notify.RetryAsync(id));
        row = await db.GuardianNotifications.AsNoTracking().FirstAsync(x => x.Id == id);
        Assert.Equal(3, row.Attempts);
        Assert.Null(row.NextAttemptAt);   // no further automatic attempt after three
        Assert.Equal(3, await db.NotificationDeliveryAttempts.CountAsync(a => a.NotificationId == id && a.Result == DeliveryAttemptResult.Failed));
        // The message carries no diagnosis or clinical detail: it is the template wording.
        Assert.All(failing.Sent, body => Assert.DoesNotContain("diagnos", body, StringComparison.OrdinalIgnoreCase));

        // A provider that only accepts the message: "Sent to provider", never "Delivered".
        var accepting = new FakeProvider(DeliveryAttemptResult.SentToProvider);
        using (var n = AsNurse(accepting))
            Ok(await n.Notify.SendAsync(visit, ClinicNotificationEvent.ReturnedToClass, guardian));
        var sent = await db.GuardianNotifications.AsNoTracking().FirstAsync(x => x.VisitId == visit && x.Event == ClinicNotificationEvent.ReturnedToClass);
        Assert.Equal(NotificationStatus.SentToProvider, sent.Status);
        Assert.Null(sent.DeliveredAt);

        // No provider: Pending for a manual call, which is recorded.
        using (var n = AsNurse())
        {
            Ok(await n.Notify.SendAsync(visit, ClinicNotificationEvent.FollowUpRequired, guardian));
            var pending = await n.Db.GuardianNotifications.AsNoTracking().FirstAsync(x => x.VisitId == visit && x.Event == ClinicNotificationEvent.FollowUpRequired);
            Assert.Equal(NotificationStatus.Pending, pending.Status);
            Ok(await n.Notify.ManualContactAsync(pending.Id, new ManualContactForm { Channel = GuardianContactChannel.Phone, Outcome = GuardianContactOutcome.Reached, Responded = true }));
            var page = await n.Notify.PageAsync("pending", visit);
            Assert.DoesNotContain(page.Rows, r => r.Id == pending.Id);
        }
    }

    [Fact]
    public async Task G_On_duty_comes_only_from_check_ins_and_the_dashboard_flags_a_missing_doctor()
    {
        var (nurseStaff, _) = await fx.NewTeacherAsync("Synthetic school nurse");
        int profile;
        using (var m = AsManager())
        {
            Ok(await m.Staff.SaveProfileAsync(new ClinicStaffForm { StaffMemberId = nurseStaff, Role = ClinicStaffRole.Nurse, IsActive = true }));
            profile = (await m.Db.ClinicStaffProfiles.AsNoTracking().FirstAsync(x => x.StaffMemberId == nurseStaff)).Id;
            Ok(await m.Staff.AddShiftAsync(new ClinicShiftForm { StaffProfileId = profile, Date = SchoolTime.Current.Today, StartsAt = new TimeOnly(0, 0), EndsAt = new TimeOnly(23, 59) }));
        }
        using (var me = As(new Person(nurseStaff, name: "Synthetic school nurse"), Nurse))
        {
            Assert.DoesNotContain(await me.Staff.OnDutyAsync(), p => p.StaffMemberId == nurseStaff);   // planned is not on duty
            var shift = await me.Db.ClinicDutyShifts.AsNoTracking().FirstAsync(s => s.StaffProfileId == profile);
            Ok(await me.Staff.CheckInAsync(shift.Id));
            Refused(await me.Staff.CheckInAsync(null), "Already checked in");
            Assert.Contains(await me.Staff.OnDutyAsync(), p => p.StaffMemberId == nurseStaff);
            var dash = await me.Queue.DashboardAsync();
            Assert.Contains(dash.OnDuty, p => p.StaffMemberId == nurseStaff);
            if (dash.OnDuty.All(p => p.Role != ClinicStaffRole.Doctor)) Assert.True(dash.NoDoctorOnDuty);
            Ok(await me.Staff.CheckOutAsync(shift.Id));
            Assert.DoesNotContain(await me.Staff.OnDutyAsync(), p => p.StaffMemberId == nurseStaff);
        }
    }

    [Fact]
    public async Task G_Student_history_is_gated_logged_and_withholds_clinical_detail_without_consent()
    {
        var (student, _, _) = await StudentAsync();
        // Without consent reception records the operational facts only: visit reasons are refused.
        using (var n = AsNurse())
            Refused(await n.Visits.CheckInAsync(new CheckInForm { StudentId = student, Reasons = [ClinicReasons.Standard[1].Code] }), "no valid health data consent");
        var visit = await CheckInAsync(student);
        var doctor = await DoctorAsync();
        using (var d = AsDoctor(doctor))
        {
            var page = await d.History.StudentAsync(student);
            Assert.NotNull(page);
            Assert.False(page!.ClinicalAllowed);
            Assert.Contains(page.Visits, v => v.Id == visit && v.Reasons == null);   // reasons withheld without consent
        }
        await using var db = fx.NewContext();
        Assert.True(await db.SensitiveAccessLogs.AnyAsync(l => l.SubjectStudentId == student && l.Action == SensitiveAccessAction.View));
    }

    // ------------------------------------------------------------------ synthetic images

    private static IFormFile File(byte[] bytes) =>
        new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "synthetic.jpg") { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };

    /// <summary>A tiny JPEG-shaped file: JFIF header, an EXIF segment carrying the given text, a start of scan and data.</summary>
    private static byte[] SyntheticJpeg(string exifText)
    {
        var o = new List<byte> { 0xFF, 0xD8 };
        byte[] jfif = [.. "JFIF"u8.ToArray(), 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00];
        o.AddRange([0xFF, 0xE0, (byte)((jfif.Length + 2) >> 8), (byte)(jfif.Length + 2)]);
        o.AddRange(jfif);
        byte[] exif = [.. "Exif"u8.ToArray(), 0x00, 0x00, .. Encoding.ASCII.GetBytes(exifText)];
        o.AddRange([0xFF, 0xE1, (byte)((exif.Length + 2) >> 8), (byte)(exif.Length + 2)]);
        o.AddRange(exif);
        o.AddRange([0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00, 0x12, 0x34, 0x56, 0x78, 0xFF, 0xD9]);
        return [.. o];
    }

    private static byte[] SyntheticPng(string text)
    {
        static byte[] Chunk(string type, byte[] data) =>
            [(byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length, .. Encoding.ASCII.GetBytes(type), .. data, 0, 0, 0, 0];
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Chunk("IHDR", new byte[13]), .. Chunk("tEXt", Encoding.ASCII.GetBytes("Comment\0" + text)),
            .. Chunk("IDAT", [1, 2, 3]), .. Chunk("IEND", [])];
    }
}
