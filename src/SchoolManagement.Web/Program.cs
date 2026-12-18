using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Data.TestData;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Excel;
using SchoolManagement.Web.Services.Import;

// CSV files saved by Excel on Arabic Windows use code page 1256.
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

// "seed-test-data" / "test-data-status" / "remove-test-data": runs the command and exits (see TestDataCommand).
var testDataCommand = TestDataCommand.Parse(args);
// "seed-org-structure": records the official organizational structure (idempotent), prints the report and exits.
var orgSeedCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.OrgStructure.OrgStructureCommand.Name;
// "import-teaching-staff-2027": records the Teaching Staff 2027 roster (idempotent), prints the report and exits.
var rosterCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.TeachingRoster.TeachingRosterCommand.Name;
// "seed-floor-management": records the floors' teams for 2026/2027 (idempotent), prints the report and exits.
var floorCommand = args.Length > 0 && args[0] == "seed-floor-management";
// "reconcile-official-staff": reconciles the staff records with the two official sources (idempotent), prints the report and exits.
var officialStaffCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.OrgStructure.OfficialStaffCommand.Name;
// "import-official-timetable [--apply]": the class timetables from the official PDF, without teachers (see OfficialTimetableCommand).
var officialTimetableCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.Timetables.Official.OfficialTimetableCommand.Name;
// "provision-accounts" / "reset-super-admin-password": sign-in accounts and the confidential credentials workbook (see AccountProvisioningCommand).
var accountsCommand = args.Length > 0 && (args[0] == SchoolManagement.Web.Services.Accounts.AccountProvisioningCommand.Name
    || args[0] == SchoolManagement.Web.Services.Accounts.AccountProvisioningCommand.RecoveryName);
// "provision-student-accounts [--apply]": student accounts and their credentials workbook (see StudentProvisioningCommand).
var studentAccountsCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.StudentPortal.StudentProvisioningCommand.Name;
// "import-staff-sources --folder <dir> --preview <xlsx> [--apply]": the staff workbooks into the staff profiles (see StaffSourceImportCommand).
var staffSourcesCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.StaffRecords.StaffSourceImportCommand.Name;
var staffQualificationsCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.StaffRecords.StaffQualificationCorrectionCommand.Name;
// "reconcile-staff-records --folder <dir> --preview <xlsx> [--apply]": headers, qualification terminology, note translations, contract (see StaffRecordsReconcileCommand).
var staffRecordsCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.StaffRecords.StaffRecordsReconcileCommand.Name;
// "auto-resolve-staff-sources [--apply]": settles every open staff source value automatically (see StaffSourceAutoResolveCommand).
var staffAutoResolveCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.StaffRecords.StaffSourceAutoResolveCommand.Name;
// "clinic-keyring status|init|rotate": the production Health & Clinic key ring (HealthClinic:KeyRing); never touches the database.
var clinicKeyRingCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.HealthClinic.ClinicKeyRingCommand.Name;
// "clinic-setup [--apply]": the clinic's starting configuration from facts already in THRYD (timetable, Nurse room); preview without --apply.
var clinicSetupCommand = args.Length > 0 && args[0] == SchoolManagement.Web.Services.HealthClinic.ClinicSetupCommand.Name;
var builder = WebApplication.CreateBuilder(testDataCommand is null && !orgSeedCommand && !rosterCommand && !floorCommand && !officialStaffCommand && !accountsCommand && !officialTimetableCommand && !studentAccountsCommand && !staffSourcesCommand && !staffQualificationsCommand && !staffRecordsCommand && !staffAutoResolveCommand && !clinicKeyRingCommand && !clinicSetupCommand ? args : []);

if (clinicKeyRingCommand)
{
    Environment.ExitCode = SchoolManagement.Web.Services.HealthClinic.ClinicKeyRingCommand.Run(builder.Configuration, builder.Environment.ContentRootPath, args, Console.Out);
    return;
}

// The ASP.NET Core Data Protection key ring (sign-in cookies, anti-forgery tokens, PTC links; blueprint D14 Part 1). Off unless
// DataProtection:KeyDirectory is set: until the hosting checks H-1 to H-5 are answered the default key store stays in use.
SchoolManagement.Web.Services.DataProtectionSetup.Configure(builder.Services, builder.Configuration, builder.Environment.ContentRootPath);

var connectionString = builder.Configuration.GetConnectionString("SchoolDb")
    ?? throw new InvalidOperationException("Connection string 'SchoolDb' is not configured.");

// No retrying execution strategy: class deletion, imports and workload changes use explicit
// transactions (with locks), which a retrying strategy does not allow.
builder.Services.AddDbContext<SchoolDbContext>((sp, options) =>
{
    options.UseSqlServer(connectionString);
    if (testDataCommand is not null) options.AddInterceptors(sp.GetRequiredService<TestDataTracker>());
});

builder.Services.AddMemoryCache();
// One school time reference (Egyptian local time, Africa/Cairo, DST from the OS time zone database) for every module.
// Test-only: a simulated clock for demonstrations on an isolated database (Demo:ClockFile, Development only). Never set in
// production configuration: without it the system clock is used.
if (builder.Environment.IsDevelopment() && builder.Configuration[FileDemoClock.ConfigKey] is { Length: > 0 } demoClockFile)
    builder.Services.AddSingleton<TimeProvider>(new FileDemoClock(demoClockFile));
else
    builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISchoolTimeService>(sp => SchoolTimeService.FromConfiguration(
    sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<TimeProvider>(),
    message => sp.GetRequiredService<ILogger<SchoolTimeService>>().LogError("{Message}", message)));
builder.Services.AddScoped<IClassService, ClassService>();
builder.Services.AddScoped<IGradeService, GradeService>();
builder.Services.AddScoped<IStudentService, StudentService>();
// Who may add / edit / transfer / delete students ("StudentRecords" section; unrestricted until configured).
builder.Services.Configure<StudentRecordsOptions>(builder.Configuration.GetSection(StudentRecordsOptions.Section));
builder.Services.AddScoped<IStudentRecordsAccess, StudentRecordsAccess>();
builder.Services.AddSingleton<IStudentPhotoStore, DiskStudentPhotoStore>();
builder.Services.AddScoped<IStudentProfileService, StudentProfileService>();
builder.Services.AddScoped<IStudentStatusService, StudentStatusService>();
// Student accounts (Super Admin): provisioning, resets and the credentials workbooks kept outside the web root until deleted.
builder.Services.AddSingleton<SchoolManagement.Web.Services.StudentPortal.ICredentialExportStore, SchoolManagement.Web.Services.StudentPortal.DiskCredentialExportStore>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentPortal.IStudentAccountService, SchoolManagement.Web.Services.StudentPortal.StudentAccountService>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.StudentPortal.StudentProvisioningRunner>();
// Student Portal (/student): read-only views of the signed-in student's own records, plus photo and date-of-birth edits.
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentPortal.IStudentPortalService, SchoolManagement.Web.Services.StudentPortal.StudentPortalService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentPortal.IStudentProfileEditService, SchoolManagement.Web.Services.StudentPortal.StudentProfileEditService>();
builder.Services.AddScoped<ITeacherService, TeacherService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<IImportService, ImportService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
// Student Portal: the signed-in student comes only from the sign-in cookie's server-issued claim.
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentPortal.ICurrentStudent, SchoolManagement.Web.Services.StudentPortal.HttpCurrentStudent>();
// Approved sign-in limits: 600 attempts per IP and 10 per e-mail within 5 minutes (RateLimits:Login).
builder.Services.Configure<SchoolManagement.Web.Services.Accounts.LoginRateLimitOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.Accounts.LoginRateLimitOptions.Section));
builder.Services.AddSingleton<SchoolManagement.Web.Services.Accounts.LoginRateLimiter>();
// Behind a reverse proxy the client address comes from X-Forwarded-For, trusted only from the proxies listed in
// ForwardedHeaders:KnownProxies (none by default: the header is ignored, so it can never be used to dodge the per-IP limit).
var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
if (knownProxies.Length > 0)
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
        foreach (var p in knownProxies) o.KnownProxies.Add(System.Net.IPAddress.Parse(p));
        o.ForwardLimit = 1;
    });

// ---------------- Sign-in (ASP.NET Core Identity): one account per person; least-privilege staff access; unrestricted Super Admin.
builder.Services.AddOptions<SchoolManagement.Web.Services.Accounts.AccountOptions>()
    .Bind(builder.Configuration.GetSection(SchoolManagement.Web.Services.Accounts.AccountOptions.Section))
    // The single on/off switch: Authentication:Enabled (temporarily false; set true to require sign-in again).
    .Configure<IConfiguration>((o, c) => o.RequireAuthentication = c.GetValue(SchoolManagement.Web.Services.Accounts.AccountOptions.EnabledKey, false));
builder.Services.AddIdentity<SchoolManagement.Web.Entities.AppUser, Microsoft.AspNetCore.Identity.IdentityRole>(o =>
    {
        o.Password.RequiredLength = 12;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = true;
        o.Password.RequiredUniqueChars = 6;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.Lockout.AllowedForNewUsers = true;
        o.User.RequireUniqueEmail = true;
        o.SignIn.RequireConfirmedAccount = false;   // no confirmation step and no forced password change
        o.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<SchoolDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<SchoolManagement.Web.Services.Accounts.ThrydClaimsFactory>();
// Password-reset tokens expire after an hour; a disabled account's open session ends within a minute.
builder.Services.Configure<Microsoft.AspNetCore.Identity.DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.Configure<Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/account/login";
    o.LogoutPath = "/account/logout";
    o.AccessDeniedPath = "/account/denied";
    o.Cookie.Name = "thryd.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(10);
    o.SlidingExpiration = true;
});
// Every endpoint needs a signed-in account unless it is [AllowAnonymous] (sign-in pages, parent portal, error page, static files).
builder.Services.AddAuthorization(o => o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
    .AddRequirements(new SchoolManagement.Web.Services.Accounts.SignInRequiredRequirement()).Build());
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, SchoolManagement.Web.Services.Accounts.SignInRequiredHandler>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Accounts.IAccountAudit, SchoolManagement.Web.Services.Accounts.AccountAudit>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Accounts.IPeopleDirectoryService, SchoolManagement.Web.Services.Accounts.PeopleDirectoryService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Accounts.IAccountProvisioningService, SchoolManagement.Web.Services.Accounts.AccountProvisioningService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Accounts.IStaffAccessEvaluator, SchoolManagement.Web.Services.Accounts.StaffAccessEvaluator>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.Accounts.IAccountEmailSender, SchoolManagement.Web.Services.Accounts.SmtpAccountEmailSender>();
// Duty Audit is open only to the staff / positions / roles configured in "DutyAudit" (none by default).
builder.Services.Configure<DutyAuditOptions>(builder.Configuration.GetSection(DutyAuditOptions.Section));
builder.Services.AddScoped<IDutyAuditAccess, DutyAuditAccess>();
// Organizational structure (tiers, units, positions, assignments): viewing is open; changes need OrgStructure access.
builder.Services.Configure<SchoolManagement.Web.Services.OrgStructure.OrgStructureOptions>(
    builder.Configuration.GetSection(SchoolManagement.Web.Services.OrgStructure.OrgStructureOptions.Section));
builder.Services.AddScoped<SchoolManagement.Web.Services.OrgStructure.IOrgStructureAccess, SchoolManagement.Web.Services.OrgStructure.OrgStructureAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.OrgStructure.IOrgStructureService, SchoolManagement.Web.Services.OrgStructure.OrgStructureService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.OrgStructure.IOrgStructureSeeder, SchoolManagement.Web.Services.OrgStructure.OrgStructureSeeder>();
builder.Services.AddScoped<SchoolManagement.Web.Services.TeachingRoster.ITeachingRosterImporter, SchoolManagement.Web.Services.TeachingRoster.TeachingRosterImporter>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.Official.OfficialTimetableImporter>();
builder.Services.AddScoped<SchoolManagement.Web.Services.OrgStructure.IOfficialStaffReconciler, SchoolManagement.Web.Services.OrgStructure.OfficialStaffReconciler>();
builder.Services.AddScoped<SchoolManagement.Web.Services.TeachingRoster.IStaffRosterQuery, SchoolManagement.Web.Services.TeachingRoster.StaffRosterQuery>();
// Floor Management: floors' teams, reports / escalations, Social Worker tickets.
builder.Services.AddScoped<SchoolManagement.Web.Services.FloorManagement.IFloorManagementService, SchoolManagement.Web.Services.FloorManagement.FloorManagementService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.FloorManagement.IFloorMonitoringService, SchoolManagement.Web.Services.FloorManagement.FloorMonitoringService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.FloorManagement.IFloorManagementSeeder, SchoolManagement.Web.Services.FloorManagement.FloorManagementSeeder>();
builder.Services.AddScoped<IDutyService, DutyService>();
builder.Services.AddScoped<IDutyBoardService, DutyBoardService>();
builder.Services.AddScoped<IWorkloadService, WorkloadService>();
builder.Services.AddScoped<IStaffDutyService, StaffDutyService>();
builder.Services.AddScoped<IArrivalService, ArrivalService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IManagementService, ManagementService>();
builder.Services.AddSingleton<ITaskFileStore, DiskTaskFileStore>();
builder.Services.AddScoped<IManagementTaskService, ManagementTaskService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StaffRecords.IStaffRecordsService, SchoolManagement.Web.Services.StaffRecords.StaffRecordsService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StaffRecords.IStaffRecordsWorkspace, SchoolManagement.Web.Services.StaffRecords.StaffRecordsWorkspace>();
builder.Services.AddScoped<ITimetableService, TimetableService>();
builder.Services.AddScoped<IPeriodService, PeriodService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.Import.ITimetableImportService, SchoolManagement.Web.Services.Timetables.Import.TimetableImportService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IClassTeamService, ClassTeamService>();
builder.Services.AddScoped<IStaffDirectoryService, StaffDirectoryService>();
builder.Services.AddScoped<IStaffDirectoryExportService, StaffDirectoryExportService>();
builder.Services.AddScoped<IStaffAttendanceService, StaffAttendanceService>();
// HR Overview: a read-only summary of Staff, Staff Attendance, Workload, Timetables and Duties (no data of its own).
builder.Services.AddScoped<IHrOverviewService, HrOverviewService>();
// HR (Phase 2): one permission model (grants to positions / role types / staff, with a scope), documents, requests,
// work plans and reports — all over the existing staff, organizational structure and module data.
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrAccess, SchoolManagement.Web.Services.Hr.HrAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrPermissionService, SchoolManagement.Web.Services.Hr.HrPermissionService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrHomeService, SchoolManagement.Web.Services.Hr.HrHomeService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrDashboardService, SchoolManagement.Web.Services.Hr.HrDashboardService>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.Hr.IStaffDocumentStore, SchoolManagement.Web.Services.Hr.DiskStaffDocumentStore>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IStaffDocumentService, SchoolManagement.Web.Services.Hr.StaffDocumentService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrRequestService, SchoolManagement.Web.Services.Hr.HrRequestService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IWorkPlanService, SchoolManagement.Web.Services.Hr.WorkPlanService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Hr.IHrReportService, SchoolManagement.Web.Services.Hr.HrReportService>();
// ERP foundation (shared by the School Administration modules) and Student Affairs.
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.IModuleAccess, SchoolManagement.Web.Services.Erp.ModuleAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.ISerialNumberService, SchoolManagement.Web.Services.Erp.SerialNumberService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.IModuleActivityLog, SchoolManagement.Web.Services.Erp.ModuleActivityLog>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.ISensitiveAccessLogger, SchoolManagement.Web.Services.Erp.SensitiveAccessLogger>();
// The same scoped logger for batch recording (Health & Clinic staff notices).
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.ISensitiveAccessBatchLogger>(sp =>
    (SchoolManagement.Web.Services.Erp.ISensitiveAccessBatchLogger)sp.GetRequiredService<SchoolManagement.Web.Services.Erp.ISensitiveAccessLogger>());
builder.Services.AddScoped<SchoolManagement.Web.Services.Erp.IModuleGrantService, SchoolManagement.Web.Services.Erp.ModuleGrantService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentAffairsAccess, SchoolManagement.Web.Services.StudentAffairs.StudentAffairsAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IAdmissionService, SchoolManagement.Web.Services.StudentAffairs.AdmissionService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentRecordService, SchoolManagement.Web.Services.StudentAffairs.StudentRecordService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IGuardianService, SchoolManagement.Web.Services.StudentAffairs.GuardianService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IWithdrawalService, SchoolManagement.Web.Services.StudentAffairs.WithdrawalService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IDismissalService, SchoolManagement.Web.Services.StudentAffairs.DismissalService>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.StudentAffairs.StudentDocumentFiles>();
// School Policies (School Administration): reading published policies is open to every staff account; managing them uses the module grants.
builder.Services.AddScoped<SchoolManagement.Web.Services.SchoolPolicies.ISchoolPolicyAccess, SchoolManagement.Web.Services.SchoolPolicies.SchoolPolicyAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.SchoolPolicies.ISchoolPolicyService, SchoolManagement.Web.Services.SchoolPolicies.SchoolPolicyService>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.SchoolPolicies.SchoolPolicyFiles>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentDocumentService, SchoolManagement.Web.Services.StudentAffairs.StudentDocumentService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.ICertificateService, SchoolManagement.Web.Services.StudentAffairs.CertificateService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentAffairsSettingsService, SchoolManagement.Web.Services.StudentAffairs.StudentAffairsSettingsService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentAffairsOverviewService, SchoolManagement.Web.Services.StudentAffairs.StudentAffairsOverviewService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentAffairsReportService, SchoolManagement.Web.Services.StudentAffairs.StudentAffairsReportService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.ILegalEvidenceService, SchoolManagement.Web.Services.StudentAffairs.LegalEvidenceService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IConsentService, SchoolManagement.Web.Services.StudentAffairs.ConsentService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IEnrollmentRegisterService, SchoolManagement.Web.Services.StudentAffairs.EnrollmentRegisterService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IGuardianDuplicateService, SchoolManagement.Web.Services.StudentAffairs.GuardianDuplicateService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentAffairsIndicatorService, SchoolManagement.Web.Services.StudentAffairs.StudentAffairsIndicatorService>();
// Finance is not built: Student Affairs shows "Not configured" until a Finance module registers its own source.
builder.Services.AddScoped<SchoolManagement.Web.Services.StudentAffairs.IStudentFinanceStatusSource, SchoolManagement.Web.Services.StudentAffairs.NotConfiguredFinanceStatusSource>();
// Health & Clinic, Phase 1a (security foundation). Switched off unless HealthClinic:Enabled is true; real medical data is not
// approved unless HealthClinic:RealDataApproved is true (both default to false in HealthClinicOptions, not in appsettings).
builder.Services.Configure<SchoolManagement.Web.Services.HealthClinic.HealthClinicOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.HealthClinic.HealthClinicOptions.Section));
// Real data approved on a server with no production key (no HealthClinic:KeyRing, or an empty key folder): records stay locked and the
// module's setup pages work, instead of the whole application refusing to start. Keys that exist are still checked at startup.
builder.Services.AddSingleton<Microsoft.Extensions.Options.IPostConfigureOptions<SchoolManagement.Web.Services.HealthClinic.HealthClinicOptions>, SchoolManagement.Web.Services.HealthClinic.ClinicKeyRingPresence>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicAccess, SchoolManagement.Web.Services.HealthClinic.ClinicAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicPermissionsWorkspaceService, SchoolManagement.Web.Services.HealthClinic.ClinicPermissionsWorkspaceService>();
// An individual Super Admin account (O15, gate G15) is a Super Admin account linked to one active staff record; the shared
// Super Admin account never is.
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IIndividualAccountPolicy, SchoolManagement.Web.Services.HealthClinic.LinkedPersonSuperAdminPolicy>();
// The clinic key ring: production (HealthClinic:KeyRing, certificate-wrapped) when configured; the development key only on a
// synthetic database (HealthClinic:SyntheticDataOnly); otherwise none at all (clinical records locked). See ClinicKeyRings.
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IClinicKeyRing>(SchoolManagement.Web.Services.HealthClinic.ClinicKeyRings.Create);
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.ClinicFieldCipher>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IClinicFileStore, SchoolManagement.Web.Services.HealthClinic.EncryptedClinicFileStore>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.ClinicAccessRecorder>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IBreakGlassService, SchoolManagement.Web.Services.HealthClinic.BreakGlassService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicAccessLogService, SchoolManagement.Web.Services.HealthClinic.ClinicAccessLogService>();
// Health & Clinic, Phase 1b: health profiles and conditions, clinic consents (purposes 6–7), staff notices (logged; refresh
// interactions kept in memory per account), health document classification, the admission health upload (permission 56),
// the enrolment transfer of clinic files and the clinic's document opening (permission 55).
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IHealthProfileService, SchoolManagement.Web.Services.HealthClinic.HealthProfileService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicConsentService, SchoolManagement.Web.Services.HealthClinic.ClinicConsentService>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.HealthNoticeInteractions>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IHealthNoticeService, SchoolManagement.Web.Services.HealthClinic.HealthNoticeService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IDocumentClassificationService, SchoolManagement.Web.Services.HealthClinic.DocumentClassificationService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IAdmissionHealthUploadService, SchoolManagement.Web.Services.HealthClinic.AdmissionHealthUploadService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicFileTransfer, SchoolManagement.Web.Services.HealthClinic.ClinicFileTransfer>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicDocumentService, SchoolManagement.Web.Services.HealthClinic.ClinicDocumentService>();
// Health & Clinic, Phase 1c: clinic settings (one configured clinic area, complaint list), visits, vital signs, the board, the
// Floor Management link (D5, D6), send home through a Student Affairs early-dismissal request (D4, O8) and the presence line.
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicSettingsService, SchoolManagement.Web.Services.HealthClinic.ClinicSettingsService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicVisitService, SchoolManagement.Web.Services.HealthClinic.ClinicVisitService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicPresenceService, SchoolManagement.Web.Services.HealthClinic.ClinicPresenceService>();
// Health & Clinic, Phase 1d: medication orders, standing orders, the administration record and error reports (no stock, D10/O14),
// injury reports with the incident link (D7), sick-leave certificates, and Attendance's own excuses (D3; approval restricted, O6).
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.ClinicHistory>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicMedicationService, SchoolManagement.Web.Services.HealthClinic.ClinicMedicationService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicInjuryService, SchoolManagement.Web.Services.HealthClinic.ClinicInjuryService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IInjuryIncidentLinks, SchoolManagement.Web.Services.HealthClinic.InjuryIncidentLinks>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicSickLeaveService, SchoolManagement.Web.Services.HealthClinic.ClinicSickLeaveService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.IAttendanceExcuseService, SchoolManagement.Web.Services.AttendanceExcuseService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.IAttendanceExcuseLabels, SchoolManagement.Web.Services.AttendanceExcuseDays>();
// Health & Clinic, Phase 1e: the emergency card PDF, the daily clinic log and operational reports (built in memory, logged, never stored).
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicPrintService, SchoolManagement.Web.Services.HealthClinic.ClinicPrintService>();
// Health & Clinic, Phase 1f (owner directive, 15 Dec 2026): workflow settings and feature switches, the Super Admin's own explicit
// clinical permissions (password re-entered, audited), the medicine catalogue and the real-data readiness page.
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.ClinicWorkflowStore>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicWorkflowStore>(sp => sp.GetRequiredService<SchoolManagement.Web.Services.HealthClinic.ClinicWorkflowStore>());
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicOwnerAccessService, SchoolManagement.Web.Services.HealthClinic.ClinicOwnerAccessService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicWorkflowSettingsService, SchoolManagement.Web.Services.HealthClinic.ClinicWorkflowSettingsService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicMedicineCatalog, SchoolManagement.Web.Services.HealthClinic.ClinicMedicineCatalog>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicReadinessService, SchoolManagement.Web.Services.HealthClinic.ClinicReadinessService>();
// Health & Clinic Phase 2: the working clinic day (setup, duty, queue, care, medication & stock, beds, discharge, notifications, photos, history, reports).
builder.Services.Configure<SchoolManagement.Web.Services.HealthClinic.ClinicNotificationOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.HealthClinic.ClinicNotificationOptions.Section));
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.ClinicDayKit>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicSetupService, SchoolManagement.Web.Services.HealthClinic.ClinicSetupService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicStaffService, SchoolManagement.Web.Services.HealthClinic.ClinicStaffService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicQueueService, SchoolManagement.Web.Services.HealthClinic.ClinicQueueService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicCareService, SchoolManagement.Web.Services.HealthClinic.ClinicCareService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicVisitMedicationService, SchoolManagement.Web.Services.HealthClinic.ClinicVisitMedicationService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicStockService, SchoolManagement.Web.Services.HealthClinic.ClinicStockService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicObservationService, SchoolManagement.Web.Services.HealthClinic.ClinicObservationService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicDischargeService, SchoolManagement.Web.Services.HealthClinic.ClinicDischargeService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicFollowUpService, SchoolManagement.Web.Services.HealthClinic.ClinicFollowUpService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicNotificationService, SchoolManagement.Web.Services.HealthClinic.ClinicNotificationService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicPhotoService, SchoolManagement.Web.Services.HealthClinic.ClinicPhotoService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicHistoryService, SchoolManagement.Web.Services.HealthClinic.ClinicHistoryService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.HealthClinic.IClinicRegisterService, SchoolManagement.Web.Services.HealthClinic.ClinicRegisterService>();
// Message providers: only e-mail can be configured today (SMTP settings). SMS, WhatsApp and the guardian portal have no integration and never pretend to send.
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IGuardianMessageProvider, SchoolManagement.Web.Services.HealthClinic.SmtpGuardianProvider>();
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IGuardianMessageProvider>(new SchoolManagement.Web.Services.HealthClinic.UnconfiguredProvider(SchoolManagement.Web.Entities.NotificationChannel.Sms, "SMS gateway"));
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IGuardianMessageProvider>(new SchoolManagement.Web.Services.HealthClinic.UnconfiguredProvider(SchoolManagement.Web.Entities.NotificationChannel.WhatsApp, "WhatsApp Business"));
builder.Services.AddSingleton<SchoolManagement.Web.Services.HealthClinic.IGuardianMessageProvider>(new SchoolManagement.Web.Services.HealthClinic.UnconfiguredProvider(SchoolManagement.Web.Entities.NotificationChannel.Portal, "Guardian portal"));
builder.Services.AddScoped<IStaffEmploymentService, StaffEmploymentService>();
builder.Services.AddScoped<IClassRosterService, ClassRosterService>();
builder.Services.AddScoped<IAttendanceReportService, AttendanceReportService>();
builder.Services.AddScoped<IPeService, PeService>();
builder.Services.AddScoped<IBelongingsService, BelongingsService>();
builder.Services.AddScoped<IBelongingsDailyService, BelongingsDailyService>();
builder.Services.AddScoped<IBelongingsHistoryService, BelongingsHistoryService>();
builder.Services.AddScoped<ISchoolCalendarService, SchoolCalendarService>();
builder.Services.AddScoped<IAttendanceAlertService, AttendanceAlertService>();
builder.Services.AddScoped<ISessionAttendanceService, SessionAttendanceService>();
builder.Services.AddScoped<IAttendanceCalendarService, AttendanceCalendarService>();
// Timetables Center: every timetable type is an ITimetableSource; register a new source to add a type.
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.TimetableData>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.ClassTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.TeacherTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.SubjectTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.DepartmentTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.SchoolTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.PeTimetableSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.DutyRotaSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableSource, SchoolManagement.Web.Services.Timetables.BellScheduleSource>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Timetables.ITimetableCenter, SchoolManagement.Web.Services.Timetables.TimetableCenter>();
builder.Services.AddScoped<IIncidentService, IncidentService>();
// Floor Audit & Student Movement: floors and areas, session-based audit rounds, checklist, student access.
builder.Services.AddScoped<IFloorAuditAccessService, FloorAuditAccessService>();
builder.Services.AddScoped<IStudentMovementService, StudentMovementService>();
builder.Services.AddScoped<IFloorAuditService, FloorAuditService>();
builder.Services.AddScoped<IFloorConfigService, FloorConfigService>();
// PTC (Parent-Teacher Conference): Super Admin only; admin pages under /ptc, no parent-facing or public endpoints yet.
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcAccess, SchoolManagement.Web.Services.Ptc.PtcAccess>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcSetupService, SchoolManagement.Web.Services.Ptc.PtcSetupService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcBookingService, SchoolManagement.Web.Services.Ptc.PtcBookingService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcAdminService, SchoolManagement.Web.Services.Ptc.PtcAdminService>();
// PTC scheduling engine (event-wide analysis, conflict review, audited Admin schedule changes).
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcScheduleService, SchoolManagement.Web.Services.Ptc.PtcScheduleService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcCoverageService, SchoolManagement.Web.Services.Ptc.PtcCoverageService>();
builder.Services.Configure<SchoolManagement.Web.Services.Ptc.PtcFeedbackOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.Ptc.PtcFeedbackOptions.Section));
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcFeedbackService, SchoolManagement.Web.Services.Ptc.PtcFeedbackService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcReportService, SchoolManagement.Web.Services.Ptc.PtcReportService>();
// PTC live operations: teacher dashboard and interview timer (/ptc/my), Super Admin live view.
builder.Services.Configure<SchoolManagement.Web.Services.Ptc.PtcOperationsOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.Ptc.PtcOperationsOptions.Section));
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcOperationsService, SchoolManagement.Web.Services.Ptc.PtcOperationsService>();
// Public parent booking portal (/ptc-booking/{link code}): rate limited per client address; no staff account involved.
builder.Services.Configure<SchoolManagement.Web.Services.Ptc.PtcPortalOptions>(builder.Configuration.GetSection(SchoolManagement.Web.Services.Ptc.PtcPortalOptions.Section));
builder.Services.AddScoped<SchoolManagement.Web.Services.Ptc.IPtcPortalService, SchoolManagement.Web.Services.Ptc.PtcPortalService>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a few minutes and try again.", ct);
    };
    // Fixed windows per client address; limits from the "PtcPortal" section (read when a client's window is created).
    static System.Threading.RateLimiting.RateLimitPartition<string> Window(HttpContext http, string policy, Func<SchoolManagement.Web.Services.Ptc.PtcPortalOptions, int> limit)
    {
        var portal = http.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<SchoolManagement.Web.Services.Ptc.PtcPortalOptions>>().Value;
        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(policy + ":" + (http.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, limit(portal)), Window = TimeSpan.FromMinutes(Math.Max(1, portal.WindowMinutes)), QueueLimit = 0,
            });
    }
    o.AddPolicy(SchoolManagement.Web.Controllers.PtcPortalController.RequestPolicy, http => Window(http, "request", p => p.RequestPermitLimit));
    o.AddPolicy(SchoolManagement.Web.Controllers.PtcPortalController.SubmitPolicy, http => Window(http, "submit", p => p.SubmitPermitLimit));
});
if (testDataCommand is null) builder.Services.AddHostedService<AttendanceAlertSweep>();
if (testDataCommand is null) builder.Services.AddHostedService<SchoolManagement.Web.Services.HealthClinic.ClinicNotificationDispatcher>();
// After the 09:30 cutoff students with no arrival are Absent; ArrivalFinalizer stores those records (off in tests).
var automaticAbsences = builder.Configuration.GetValue("Attendance:AutoFinalize", true);
builder.Services.AddSingleton(new AttendanceOptions(automaticAbsences));
if (testDataCommand is null && automaticAbsences) builder.Services.AddHostedService<ArrivalFinalizer>();
// Staff attendance closes after 09:30 (StaffAttendance:Cutoff, school time); staff with no record are then Absent and
// StaffAttendanceFinalizer stores those records every minute (off with StaffAttendance:AutoFinalize=false, and in tests).
var staffAutomaticAbsences = builder.Configuration.GetValue("StaffAttendance:AutoFinalize", true);
var staffCutoff = TimeOnly.TryParseExact(builder.Configuration["StaffAttendance:Cutoff"], "HH:mm", System.Globalization.CultureInfo.InvariantCulture,
    System.Globalization.DateTimeStyles.None, out var configuredCutoff) ? configuredCutoff : StaffAttendanceOptions.DefaultCutoff;
builder.Services.AddSingleton(new StaffAttendanceOptions(staffAutomaticAbsences, staffCutoff));
if (testDataCommand is null && staffAutomaticAbsences) builder.Services.AddHostedService<StaffAttendanceFinalizer>();
// The arrival checklist saves rows as JSON; fetch() sends the antiforgery token in this header.
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.AddSingleton<IExcelExportService, ExcelExportService>();
// Branded PDF downloads of tables and timetables (one shared generator for every page).
builder.Services.AddScoped<SchoolManagement.Web.Services.Pdf.IPdfExportService, SchoolManagement.Web.Services.Pdf.PdfExportService>();
builder.Services.AddScoped<SchoolManagement.Web.Services.Pdf.ISchoolCalendarPdf, SchoolManagement.Web.Services.Pdf.SchoolCalendarPdf>();
if (testDataCommand is not null) TestDataCommand.Register(builder.Services);

builder.Services.AddControllersWithViews(options =>
{
    // Least privilege: once sign-in is required, a staff account opens only what it is allowed to (Super Admin: everything).
    options.Filters.Add<SchoolManagement.Web.Services.Accounts.StaffAccessFilter>();
    // Clear messages for values that cannot be parsed (e.g. letters in a number field).
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field => $"{field} must be a number.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, field) => $"\"{value}\" is not valid for {field}.");
});
builder.Services.AddRouting(options =>
{
    options.LowercaseUrls = true;
    // /duties/{type:dutytype}/…: any Main Duty in the catalog (the original three and duties added with Add Duty).
    options.ConstraintMap[DutyTypeRouteConstraint.Name] = typeof(DutyTypeRouteConstraint);
});

var app = builder.Build();

// Static helpers (SchoolWeek.Today, Ui.DateTime, views) use the same school clock as the injected services.
SchoolTime.Current = app.Services.GetRequiredService<ISchoolTimeService>();

// Health & Clinic: refuses to start with real medical data approved while the only clinic key is a development key.
SchoolManagement.Web.Services.HealthClinic.HealthClinicStartup.Validate(app.Services);

// Applies pending migrations (the first one creates the tables and the 25 default classes) only when
// Database:MigrateOnStartup is explicitly true; a missing setting never migrates (see StartupMigrations).
if (StartupMigrations.Enabled(app.Configuration))
{
    app.Logger.LogWarning("{Setting} is true: applying pending database migrations.", StartupMigrations.SettingKey);
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
    await db.Database.MigrateAsync();
}
else
{
    app.Logger.LogInformation("Automatic database migrations are off ({Setting} is not true).", StartupMigrations.SettingKey);
}

// Health & Clinic switched on needs a fully migrated database: refuses to start otherwise (reads the migration history only).
await SchoolManagement.Web.Services.HealthClinic.HealthClinicStartup.EnsureSchemaAsync(app.Services);

// Sub-Duty definitions (names, slugs, order) come from the database; the built-in list is the fallback until then.
{
    using var scope = app.Services.CreateScope();
    try { await DutyCatalog.LoadAsync(scope.ServiceProvider.GetRequiredService<SchoolDbContext>()); }
    catch (Exception ex) { app.Logger.LogWarning(ex, "Duty sections could not be loaded; using the built-in list."); }
}

if (testDataCommand is not null)
{
    Environment.ExitCode = await TestDataCommand.RunAsync(app, testDataCommand);
    return;
}

if (floorCommand)
{
    using var scope = app.Services.CreateScope();
    var floorReport = await scope.ServiceProvider.GetRequiredService<SchoolManagement.Web.Services.FloorManagement.IFloorManagementSeeder>().SeedAsync();
    Console.WriteLine($"Floor Management setup: floors created {floorReport.FloorsCreated}, grade ranges set {floorReport.FloorsUpdated}, staff reused {floorReport.StaffReused}, "
        + $"staff created {floorReport.StaffCreated}, assignments created {floorReport.AssignmentsCreated} (already {floorReport.AlreadyAssigned}), flagged {floorReport.Flagged}");
    foreach (var line in floorReport.Lines) Console.WriteLine("  " + line);
    return;
}

if (rosterCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.TeachingRoster.TeachingRosterCommand.RunAsync(app);
    return;
}

if (officialTimetableCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.Timetables.Official.OfficialTimetableCommand.RunAsync(app, args);
    return;
}

if (officialStaffCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.OrgStructure.OfficialStaffCommand.RunAsync(app);
    return;
}

if (staffSourcesCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.StaffRecords.StaffSourceImportCommand.RunAsync(app, args);
    return;
}

if (staffQualificationsCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.StaffRecords.StaffQualificationCorrectionCommand.RunAsync(app, args);
    return;
}

if (clinicSetupCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.HealthClinic.ClinicSetupCommand.RunAsync(app, args);
    return;
}

if (staffAutoResolveCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.StaffRecords.StaffSourceAutoResolveCommand.RunAsync(app, args);
    return;
}

if (staffRecordsCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.StaffRecords.StaffRecordsReconcileCommand.RunAsync(app, args);
    return;
}

if (studentAccountsCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.StudentPortal.StudentProvisioningCommand.RunAsync(app, args);
    return;
}

if (accountsCommand)
{
    Environment.ExitCode = args[0] == SchoolManagement.Web.Services.Accounts.AccountProvisioningCommand.Name
        ? await SchoolManagement.Web.Services.Accounts.AccountProvisioningCommand.RunAsync(app, args)
        : await SchoolManagement.Web.Services.Accounts.AccountProvisioningCommand.RecoverAsync(app, args);
    return;
}

if (orgSeedCommand)
{
    Environment.ExitCode = await SchoolManagement.Web.Services.OrgStructure.OrgStructureCommand.RunAsync(app);
    return;
}

if (knownProxies.Length > 0) app.UseForwardedHeaders(); // first, so every later step sees the real client address
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Sign-in switched off (Authentication:Enabled = false): every request is anonymous, so the identity is "Working as" as
// before sign-in existed, whatever sign-in cookie the browser still holds. Nothing of the Identity setup is removed.
// Super Admin portal (Accounts:SuperAdminOnly, default true): a session of any other account (opened before the portal
// existed) is ended here, server-side, so it is anonymous and sent back to the sign-in page like any visitor. A student
// session is kept only while the Student Portal is open (Accounts:StudentPortalEnabled); see SignInPolicy.
app.Use(async (context, next) =>
{
    var accounts = context.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<SchoolManagement.Web.Services.Accounts.AccountOptions>>().CurrentValue;
    if (!accounts.RequireAuthentication)
        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
    else if (context.User.Identity?.IsAuthenticated == true && !SchoolManagement.Web.Services.Accounts.SignInPolicy.Allows(accounts, context.User))
    {
        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
    }
    await next(context);
});
app.UseAuthorization();

// Static files (CSS, scripts, the login page's assets) never need a sign-in.
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
