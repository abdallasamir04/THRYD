using System.Text.RegularExpressions;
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
using UglyToad.PdfPig;

namespace SchoolManagement.Tests;

/// <summary>
/// Health &amp; Clinic Phase 1e on the isolated test database with synthetic records only: the emergency card (health
/// information only with the emergency-card consent scope, otherwise withheld; contacts and numbers always; logged as a print;
/// confidential line and development banner), the daily clinic log (complaint only with consent; dose and injury counts only
/// for their permissions) and the operational reports (counts; complaint categories only for consented visits; the PDF needs
/// the export permission and is logged as an export). The Super Admin role alone opens none of them.
/// </summary>
[Collection("db")]
public sealed class HealthClinicPrintTests(DbFixture fx)
{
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

    private sealed record Svc(IServiceScope Scope, SchoolDbContext Db, ClinicPrintService Print, ClinicSettingsService Settings) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Svc As(ICurrentUser user, ClinicPermission[] held, bool realDataApproved = false)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var options = new Monitor<HealthClinicOptions>(new HealthClinicOptions { Enabled = true, RealDataApproved = realDataApproved, SyntheticDataOnly = !realDataApproved });
        var clinic = new ClinicAccess(new ClinicGrants(db, user, held), user, new Monitor<AccountOptions>(new AccountOptions { RequireAuthentication = true }), options);
        var logger = new SensitiveAccessLogger(db, user, new HttpContextAccessor { HttpContext = new DefaultHttpContext() });
        var activity = new ModuleActivityLog(db, user);
        var settings = new ClinicSettingsService(db, clinic, activity);
        return new Svc(scope, db, new ClinicPrintService(db, clinic, new ClinicAccessRecorder(db, logger), activity,
            new ClinicHistory(db, sp.GetRequiredService<ClinicFieldCipher>(), user), sp.GetRequiredService<IPdfExportService>(), options, settings), settings);
    }

    private static readonly ClinicPermission[] Printer =
        [ClinicPermission.EmergencyCardsPrint, ClinicPermission.VisitsView, ClinicPermission.ReportsView, ClinicPermission.ReportsExport, ClinicPermission.SetupManage];

    private static string Text(byte[] pdf)
    {
        using var doc = PdfDocument.Open(pdf);
        return Regex.Replace(string.Concat(doc.GetPages().Select(p => p.Text)), "\\s+", "");
    }

    private static string Squash(string s) => Regex.Replace(s, "\\s+", "");

    private async Task<(int Student, int Class, int Guardian, string GuardianName)> StudentAsync()
    {
        await using var db = fx.NewContext();
        var cls = await fx.NewClassAsync();
        var student = (await fx.NewStudentAsync(cls)).Item1;
        var phone = "012" + Random.Shared.Next(10_000_000, 99_999_999);
        var guardian = new Guardian { FullName = "Guardian " + DbFixture.Unique()[..6], Phone = phone, NormalizedPhone = phone };
        db.Guardians.Add(guardian);
        await db.SaveChangesAsync();
        db.StudentGuardians.Add(new StudentGuardian
        {
            StudentId = student, GuardianId = guardian.Id, Relationship = GuardianRelationship.Father, IsPrimary = true, HasEducationalGuardianship = true, CanPickUp = true,
            IsEmergencyContact = true,
        });
        await db.SaveChangesAsync();
        return (student, cls, guardian.Id, guardian.FullName);
    }

    private async Task ConsentAsync(int student, int guardian, params string[] scopes)
    {
        await using var db = fx.NewContext();
        await db.GuardianConsents.Where(c => c.StudentId == student && c.Purpose == ConsentPurpose.HealthDataProcessing && c.SupersededAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.SupersededAt, DateTime.UtcNow));
        db.GuardianConsents.Add(new GuardianConsent
        {
            StudentId = student, GuardianId = guardian, Purpose = ConsentPurpose.HealthDataProcessing, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
            AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, Scope = ConsentScopes.Validate(scopes).Canonical, RecordedBy = "Test",
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task The_emergency_card_prints_the_emergency_treatment_consent_always_and_the_blood_group_only_with_the_emergency_card_consent()
    {
        var (st, _, g, guardianName) = await StudentAsync();
        await using (var db = fx.NewContext())
        {
            db.StudentHealthProfiles.Add(new StudentHealthProfile { StudentId = st, BloodGroup = BloodGroup.AB, Rh = RhFactor.Negative, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            db.GuardianConsents.Add(new GuardianConsent
            {
                StudentId = st, GuardianId = g, Purpose = ConsentPurpose.EmergencyMedical, Status = ConsentStatus.Granted, WordingVersion = "Synthetic v1",
                AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper, RecordedBy = "Test",
            });
            await db.SaveChangesAsync();
        }
        using var s = As(new Person(930_011), Printer);
        var withheld = Text((await s.Print.EmergencyCardAsync(st))!.Content);
        Assert.Contains("Emergencymedicalproceduresconsent", withheld);                              // purpose 4 status: always
        Assert.Contains(Squash(guardianName), withheld);
        Assert.DoesNotContain("AB−", withheld);                                                        // blood group: health information
        Assert.DoesNotContain("Bloodgroup(asrecorded", withheld);

        await ConsentAsync(st, g, ConsentScopes.EmergencyCard);
        var shown = Text((await s.Print.EmergencyCardAsync(st))!.Content);
        Assert.Contains("AB−", shown);
        Assert.Contains("Emergencymedicalproceduresconsent", shown);
    }

    [Fact]
    public async Task The_emergency_card_shows_health_information_only_with_the_emergency_card_consent_and_is_logged_as_a_print()
    {
        var (st, _, g, guardianName) = await StudentAsync();
        var condition = "Synthetic peanut allergy " + DbFixture.Unique()[..5];
        await using (var db = fx.NewContext())
        {
            db.HealthConditions.Add(new HealthCondition
            {
                StudentId = st, Category = HealthConditionCategory.Allergy, Name = condition, Severity = ConditionSeverity.Critical, Source = ConditionSource.Guardian,
                StaffAction = "Synthetic: call the clinic", RequiresEpinephrine = true, EpinephrineLocation = "Clinic cabinet", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        using var s = As(new Person(930_001, name: "Synthetic Nurse"), Printer);
        Ok(await s.Settings.SaveAsync(new ClinicSettingsForm { EmergencyNumbers = "Ambulance 123" }));

        // No consent at all, then a consent for clinic records only: withheld both times.
        foreach (var scopes in new[] { Array.Empty<string>(), new[] { ConsentScopes.ClinicRecords } })
        {
            if (scopes.Length > 0) await ConsentAsync(st, g, scopes);
            var withheld = Text((await s.Print.EmergencyCardAsync(st))!.Content);
            Assert.Contains(Squash(ClinicPrintService.Withheld), withheld);
            Assert.DoesNotContain(Squash(condition), withheld);
            Assert.Contains(Squash(guardianName), withheld);                                 // contacts are always on the card
            Assert.Contains("Ambulance123", withheld);
        }

        await ConsentAsync(st, g, ConsentScopes.ClinicRecords, ConsentScopes.EmergencyCard);
        var card = await s.Print.EmergencyCardAsync(st);
        Assert.EndsWith(".pdf", card!.FileName);
        Assert.DoesNotContain("/", card.FileName);
        var text = Text(card.Content);
        Assert.Contains(Squash(condition), text);
        Assert.Contains("CONFIDENTIAL", text);
        Assert.Contains(Squash(HealthClinicOptions.DevelopmentBanner), text);
        Assert.DoesNotContain(Squash(ClinicPrintService.Withheld), text);
        Assert.DoesNotContain("App_Data", text);

        await using (var db = fx.NewContext())
        {
            var prints = await db.SensitiveAccessLogs.AsNoTracking()
                .Where(l => l.Module == ErpModule.HealthClinic && l.RecordType == "EmergencyCard" && l.RecordId == st).ToListAsync();
            Assert.Equal(3, prints.Count);
            Assert.All(prints, p => Assert.Equal(SensitiveAccessAction.Print, p.Action));
            Assert.Equal(2, prints.Count(p => p.Section.Contains("withheld")));
        }

        // Once real data is approved, the development banner is no longer printed.
        using (var approved = As(new Person(930_001), Printer, realDataApproved: true))
            Assert.DoesNotContain(Squash(HealthClinicOptions.DevelopmentBanner), Text((await approved.Print.EmergencyCardAsync(st))!.Content));

        // Without the print permission: refused, nothing logged (the Super Admin holds it through the role: see the ownership tests).
        using var viewer = As(new Person(930_002), [ClinicPermission.VisitsView, ClinicPermission.ProfilesView]);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => viewer.Print.EmergencyCardAsync(st));
        await using (var db = fx.NewContext())
            Assert.Equal(4, await db.SensitiveAccessLogs.CountAsync(l => l.RecordType == "EmergencyCard" && l.RecordId == st));
    }

    [Fact]
    public async Task The_daily_log_and_reports_count_complaints_only_for_consented_visits_and_follow_their_permissions()
    {
        var (consented, cls, g, _) = await StudentAsync();
        var (without, _, _, _) = await StudentAsync();
        await ConsentAsync(consented, g, ConsentScopes.ClinicRecords);
        var category = "Synthetic category " + DbFixture.Unique()[..5];
        var now = DateTime.UtcNow;
        await using (var db = fx.NewContext())
        {
            db.ClinicVisits.AddRange(
                new ClinicVisit
                {
                    Number = "CV-PR-" + DbFixture.Unique()[..6], StudentId = consented, SchoolClassId = cls, Source = ClinicVisitSource.WalkIn, Status = ClinicVisitStatus.Closed,
                    ArrivedAt = now.AddMinutes(-40), LeftAt = now.AddMinutes(-20), Disposition = ClinicDisposition.ReturnedToClass, ComplaintCategory = category, CreatedAt = now, UpdatedAt = now,
                },
                new ClinicVisit
                {
                    Number = "CV-PR-" + DbFixture.Unique()[..6], StudentId = without, Source = ClinicVisitSource.WalkIn, Status = ClinicVisitStatus.Closed, RecordedWithoutConsent = true,
                    ArrivedAt = now.AddMinutes(-30), LeftAt = now.AddMinutes(-10), Disposition = ClinicDisposition.Rested, CreatedAt = now, UpdatedAt = now,
                });
            await db.SaveChangesAsync();
        }
        using var s = As(new Person(930_003), [ClinicPermission.VisitsView, ClinicPermission.ReportsView]);
        var log = await s.Print.DailyLogAsync(null);
        var mine = log.Visits.Where(v => v.StudentName.Length > 0 && (v.ComplaintCategory == category || v.OperationalOnly)).ToList();
        Assert.Contains(log.Visits, v => v.ComplaintCategory == category);
        Assert.Contains(log.Visits, v => v.OperationalOnly && v.ComplaintCategory is null);
        Assert.Null(log.Doses);                                                               // no medication permission
        Assert.Null(log.Injuries);                                                            // no injury permission
        Assert.Contains(Squash(category), Text((await s.Print.DailyLogPdfAsync(null)).Content));

        // The consent ends: the category is no longer shown nor counted.
        await using (var db = fx.NewContext())
            await db.GuardianConsents.Where(c => c.StudentId == consented && c.SupersededAt == null).ExecuteUpdateAsync(u => u.SetProperty(c => c.RevokedAt, DateTime.UtcNow));
        Assert.DoesNotContain((await s.Print.DailyLogAsync(null)).Visits, v => v.ComplaintCategory == category);
        var reports = await s.Print.ReportsAsync(new ClinicReportQuery());
        Assert.DoesNotContain(reports.ByComplaint, r => r.Label == category);
        Assert.False(reports.CanExport);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => s.Print.ReportsPdfAsync(new ClinicReportQuery()));

        await ConsentAsync(consented, g, ConsentScopes.ClinicRecords);
        using var exporter = As(new Person(930_004), Printer);
        reports = await exporter.Print.ReportsAsync(new ClinicReportQuery { From = SchoolTime.Current.Today.AddDays(5), To = SchoolTime.Current.Today.AddDays(-5) });
        Assert.True(reports.From < reports.To);                                              // a reversed range is put right
        Assert.Contains(reports.ByComplaint, r => r.Label == category && r.Count >= 1);
        Assert.True(reports.WithoutCategory >= 1);
        var pdf = await exporter.Print.ReportsPdfAsync(new ClinicReportQuery());
        var text = Text(pdf.Content);
        Assert.Contains("Clinicreport", text);
        Assert.Contains("CONFIDENTIAL", text);
        await using (var db = fx.NewContext())
            Assert.True(await db.SensitiveAccessLogs.AnyAsync(l => l.RecordType == "ClinicReports" && l.Action == SensitiveAccessAction.Export));

        // A year at most.
        var wide = await exporter.Print.ReportsAsync(new ClinicReportQuery { From = new DateOnly(2020, 1, 1), To = SchoolTime.Current.Today });
        Assert.True(wide.To.DayNumber - wide.From.DayNumber < ClinicPrintService.MaxReportDays);

        using var plain = As(new Person(930_077), [ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage]);
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => plain.Print.DailyLogAsync(null));
        await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => plain.Print.ReportsAsync(new ClinicReportQuery()));
        using var admin = As(new Person(superAdmin: true), []);
        Assert.NotNull(await admin.Print.ReportsAsync(new ClinicReportQuery()));                  // held through the role
        _ = mine;
    }

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));
}
