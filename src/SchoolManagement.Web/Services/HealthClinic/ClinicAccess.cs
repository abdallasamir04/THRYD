using Microsoft.Extensions.Options;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// Health &amp; Clinic permissions (stored in <see cref="ModuleAccessGrant.Permission"/> with Module = HealthClinic). Numbers are
/// stored: never reuse one. Clinic grants are whole-school only. Phase 1a builds the catalogue; most pages come later.
/// </summary>
public enum ClinicPermission
{
    OverviewView = 1,
    BoardView = 2,

    /// <summary>Phase 2: register arrivals at reception, move visits through the queue, set urgency and assign clinic staff.</summary>
    QueueManage = 3,
    VisitsLog = 10,
    VisitsView = 11,
    VisitsCorrect = 12,

    /// <summary>Phase 2: record a nurse assessment (triage, vital signs, AVPU).</summary>
    AssessmentRecord = 13,

    /// <summary>Phase 2: record and finalize a doctor consultation. Also needs an active Doctor clinic profile linked to the account.</summary>
    ConsultationRecord = 14,

    /// <summary>Phase 2: amend a finalized consultation (a new revision with a reason).</summary>
    ConsultationAmend = 15,

    /// <summary>Phase 2: observation beds, sessions and readings.</summary>
    ObservationManage = 16,

    /// <summary>Phase 2: discharge a student back to class.</summary>
    DischargeReturn = 17,

    /// <summary>Phase 2: the guardian-collection path (call, expected and actual arrival; the release stays Student Affairs').</summary>
    DischargeCollection = 18,

    /// <summary>Phase 2: hospital referrals (recommendation, departure, referral document).</summary>
    ReferralManage = 19,
    ProfilesView = 20,
    ProfilesManage = 21,
    StaffNoticesManage = 22,
    ConsentsRecord = 23,

    /// <summary>Phase 2: declare and run an emergency (time-stamped actions, responsible person, review).</summary>
    EmergencyManage = 24,

    /// <summary>Phase 2: follow-ups and reminders after a visit.</summary>
    FollowUpsManage = 25,

    /// <summary>Phase 2: a student's full clinic history (sensitive; every opening logged).</summary>
    HistoryView = 26,
    MedicationsAdminister = 30,
    MedicationsAuthorize = 31,
    MedicationsOverride = 32,
    StandingOrdersManage = 33,
    MedicationErrorsReport = 34,
    MedicationErrorsReview = 35,

    /// <summary>
    /// Give a controlled medicine (Phase 1f): only while the school has switched controlled-medicine doses on (Settings → Workflows),
    /// with the locked-store check and, when the setting asks for one, a named staff witness.
    /// </summary>
    MedicationsControlledAdminister = 36,

    /// <summary>
    /// Phase 2: write a doctor's prescription on a visit. Also needs an active Doctor clinic profile linked to the signed-in account
    /// whose credential was verified by document and has not expired: the Super Admin role never makes anyone a prescriber.
    /// </summary>
    MedicationsPrescribe = 37,

    /// <summary>Phase 2: see medicine stock, batches and movements.</summary>
    StockView = 38,

    /// <summary>Phase 2: receive, adjust, write off and reconcile medicine stock.</summary>
    StockManage = 39,
    InjuriesReport = 40,
    InjuriesReview = 41,

    /// <summary>Phase 2: take or upload a medical photograph of a visit.</summary>
    PhotosCapture = 42,

    /// <summary>Phase 2: open medical photographs (every opening logged; never in notifications or exports).</summary>
    PhotosView = 43,

    /// <summary>Phase 2: remove a medical photograph with a reason, set a legal hold, destroy after retention.</summary>
    PhotosManage = 44,
    SickLeaveReceive = 50,
    SickLeaveReview = 51,
    HealthDocumentsOpen = 55,

    /// <summary>
    /// Write-only: upload a health document for an admission application into protected clinic storage (blueprint O12, rev.
    /// 4.1). In no role template; granted by name. It opens no clinic page, never opens, lists or previews a clinic file and
    /// does not count as clinic access (<see cref="IClinicAccess.AnyAsync"/>, the sidebar). Student Affairs permissions never
    /// replace it.
    /// </summary>
    HealthDocumentsAdmissionUpload = 56,
    EmergencyCardsPrint = 60,

    /// <summary>Phase 2: prepare and send guardian notifications, retry them and record a manual contact.</summary>
    NotificationsSend = 61,

    /// <summary>Phase 2: see guardian notifications and their delivery state.</summary>
    NotificationsView = 62,
    ReportsView = 70,
    ReportsExport = 71,
    AccessLogView = 75,
    SetupManage = 80,

    /// <summary>Phase 2: check oneself in and out of a clinic duty shift (needs one's own clinic profile).</summary>
    DutyCheckIn = 81,

    /// <summary>Phase 2: clinic staff profiles, the duty roster, absences and replacements.</summary>
    StaffManage = 82,

    /// <summary>Phase 2: record that a professional credential was checked against a document (never inferred).</summary>
    CredentialsVerify = 83,
}

/// <summary>The Health &amp; Clinic permission catalogue and role templates (Permissions page). Nothing is given automatically.</summary>
public static class ClinicCatalog
{
    private static ModulePermissionInfo P(ClinicPermission p, string group, string name, string description, ModulePermissionAction action) =>
        new((int)p, group, name, description, action);

    private static readonly int[] Nurse = [1, 2, 3, 10, 11, 13, 16, 17, 18, 19, 20, 21, 23, 24, 25, 26, 30, 34, 38, 40, 42, 43, 50, 51, 55, 60, 61, 62, 70, 81];
    private static readonly int[] Doctor = [.. Nurse, 12, 14, 15, 22, 31, 32, 33, 35, 36, 37, 41, 44];
    private static readonly int[] ClinicLead = [.. Doctor, 39, 71, 75, 80, 82, 83];

    public static readonly ModuleCatalog Catalog = new(ErpModule.HealthClinic, "Health & Clinic", "/clinic",
    [
        P(ClinicPermission.OverviewView, "Overview", "View the overview", "Clinic figures without any student's health details.", ModulePermissionAction.View),
        P(ClinicPermission.BoardView, "Overview", "View the clinic board", "Who is in the clinic now and who is on the way.", ModulePermissionAction.View),
        P(ClinicPermission.QueueManage, "Reception and queue", "Run reception and the queue", "Register arrivals, move visits through the queue, set urgency and assign staff.", ModulePermissionAction.Change),
        P(ClinicPermission.VisitsLog, "Visits", "Record visits", "Open and close clinic visits, with the complaint, care given and outcome.", ModulePermissionAction.Change),
        P(ClinicPermission.VisitsView, "Visits", "View visits", "Clinic visits and their details. Every view is logged.", ModulePermissionAction.Restricted),
        P(ClinicPermission.VisitsCorrect, "Visits", "Correct visits", "Correct a closed visit with a reason; the earlier text is kept.", ModulePermissionAction.Decide),
        P(ClinicPermission.AssessmentRecord, "Care", "Record nurse assessments", "Triage, vital signs and responsiveness. Never a diagnosis.", ModulePermissionAction.Change),
        P(ClinicPermission.ConsultationRecord, "Care", "Record doctor consultations", "Write and finalize a consultation. Needs an active Doctor clinic profile.", ModulePermissionAction.Decide),
        P(ClinicPermission.ConsultationAmend, "Care", "Amend finalized consultations", "Change a finalized consultation with a reason; every earlier revision is kept.", ModulePermissionAction.Decide),
        P(ClinicPermission.ObservationManage, "Care", "Manage observation", "Assign beds, record observation readings, end observation, confirm cleaning.", ModulePermissionAction.Change),
        P(ClinicPermission.EmergencyManage, "Care", "Run emergencies", "Declare an emergency and record its time-stamped actions and review.", ModulePermissionAction.Change),
        P(ClinicPermission.FollowUpsManage, "Care", "Manage follow-ups", "Follow-ups and reminders after a visit.", ModulePermissionAction.Change),
        P(ClinicPermission.HistoryView, "Care", "View clinic history", "A student's full clinic history. Every opening is logged.", ModulePermissionAction.Restricted),
        P(ClinicPermission.DischargeReturn, "Discharge", "Return students to class", "Discharge a student back to class and close the floor movement.", ModulePermissionAction.Change),
        P(ClinicPermission.DischargeCollection, "Discharge", "Guardian collection", "Call the guardian, record the expected and actual arrival. Release stays with Student Affairs.", ModulePermissionAction.Change),
        P(ClinicPermission.ReferralManage, "Discharge", "Hospital referrals", "Refer a student to hospital and confirm the departure.", ModulePermissionAction.Decide),
        P(ClinicPermission.ProfilesView, "Health profiles", "View health profiles", "Conditions, allergies and care notes. Every view is logged.", ModulePermissionAction.Restricted),
        P(ClinicPermission.ProfilesManage, "Health profiles", "Manage health profiles", "Record and update conditions, allergies and care notes.", ModulePermissionAction.Change),
        P(ClinicPermission.StaffNoticesManage, "Health profiles", "Approve staff notices", "Approve the short safety notice teachers see, only with a valid consent that covers it.", ModulePermissionAction.Decide),
        P(ClinicPermission.ConsentsRecord, "Health profiles", "Record health consents", "Record a guardian's health-data or medication consent and its scope.", ModulePermissionAction.Change),
        P(ClinicPermission.MedicationsAdminister, "Medications", "Give medicines", "Record a dose given under an authorisation or standing order.", ModulePermissionAction.Change),
        P(ClinicPermission.MedicationsAuthorize, "Medications", "Authorise medicines", "Authorise a student's medicine from the guardian's request and prescription.", ModulePermissionAction.Decide),
        P(ClinicPermission.MedicationsOverride, "Medications", "Override a dose check", "Give a dose although a check warns, with a reason that is kept.", ModulePermissionAction.Decide),
        P(ClinicPermission.StandingOrdersManage, "Medications", "Manage standing orders", "The school doctor's standing orders for common medicines.", ModulePermissionAction.Configure),
        P(ClinicPermission.MedicationErrorsReport, "Medications", "Report medication errors", "Report a medication error or near miss.", ModulePermissionAction.Change),
        P(ClinicPermission.MedicationErrorsReview, "Medications", "Review medication errors", "Review reported medication errors and record the follow-up.", ModulePermissionAction.Decide),
        P(ClinicPermission.MedicationsControlledAdminister, "Medications", "Give controlled medicines",
            "Record a dose of a controlled medicine, when the school has switched controlled doses on. Store check and witness as set.", ModulePermissionAction.Decide),
        P(ClinicPermission.MedicationsPrescribe, "Medications", "Prescribe on a visit",
            "Write a doctor's order on a visit. Needs a verified, unexpired Doctor credential linked to the account.", ModulePermissionAction.Decide),
        P(ClinicPermission.StockView, "Stock", "View medicine stock", "Batches, balances, expiry and movements.", ModulePermissionAction.View),
        P(ClinicPermission.StockManage, "Stock", "Manage medicine stock", "Receive, adjust, write off and reconcile stock.", ModulePermissionAction.Change),
        P(ClinicPermission.InjuriesReport, "Injuries", "Report injuries", "Record an injury report.", ModulePermissionAction.Change),
        P(ClinicPermission.InjuriesReview, "Injuries", "Review injuries", "Review injury reports and record the follow-up.", ModulePermissionAction.Decide),
        P(ClinicPermission.PhotosCapture, "Photographs", "Take medical photographs", "Take or upload a photograph of a wound or injury on a visit.", ModulePermissionAction.Change),
        P(ClinicPermission.PhotosView, "Photographs", "View medical photographs", "Open medical photographs. Every opening is logged.", ModulePermissionAction.Restricted),
        P(ClinicPermission.PhotosManage, "Photographs", "Manage medical photographs", "Remove with a reason, legal hold, destruction after retention.", ModulePermissionAction.Decide),
        P(ClinicPermission.SickLeaveReceive, "Sick leave", "Receive sick notes", "Receive a student's medical certificate.", ModulePermissionAction.Change),
        P(ClinicPermission.SickLeaveReview, "Sick leave", "Review sick notes", "Accept or question a medical certificate.", ModulePermissionAction.Decide),
        P(ClinicPermission.HealthDocumentsOpen, "Documents", "Open health documents", "Open stored health documents. Every opening is logged.", ModulePermissionAction.Restricted),
        P(ClinicPermission.HealthDocumentsAdmissionUpload, "Documents", "Upload admission health documents",
            "Upload a health document for an admission application (upload only: never opens a file, gives no other clinic access).", ModulePermissionAction.Change),
        P(ClinicPermission.EmergencyCardsPrint, "Documents", "Print emergency cards", "Print emergency cards within the consent's scope. Every print is logged.", ModulePermissionAction.Export),
        P(ClinicPermission.NotificationsSend, "Notifications", "Notify guardians", "Prepare, send and retry guardian notifications and record manual contact.", ModulePermissionAction.Change),
        P(ClinicPermission.NotificationsView, "Notifications", "View notifications", "Guardian notifications and their delivery state.", ModulePermissionAction.View),
        P(ClinicPermission.ReportsView, "Reports", "View reports", "Clinic reports without students' names.", ModulePermissionAction.View),
        P(ClinicPermission.ReportsExport, "Reports", "Export reports", "Download clinic reports. Every export is logged.", ModulePermissionAction.Export),
        P(ClinicPermission.AccessLogView, "Oversight", "View the access log", "Who opened health information, break-glass sessions and their review.", ModulePermissionAction.Restricted),
        P(ClinicPermission.SetupManage, "Settings", "Manage clinic setup", "Clinic lists and areas, and which document types are health documents.", ModulePermissionAction.Configure),
        P(ClinicPermission.DutyCheckIn, "Staff and duty", "Check in for duty", "Check oneself in and out of a clinic shift.", ModulePermissionAction.Change),
        P(ClinicPermission.StaffManage, "Staff and duty", "Manage clinic staff", "Clinic profiles, the duty roster, absences and replacements.", ModulePermissionAction.Configure),
        P(ClinicPermission.CredentialsVerify, "Staff and duty", "Verify credentials", "Record that a licence was checked against a document.", ModulePermissionAction.Decide),
    ],
    [
        new("nurse", "Nurse", "Runs the clinic day to day: visits, profiles, consents, medicines given, injuries, sick notes, emergency cards.", Nurse),
        new("doctor", "School Doctor", "Everything the nurse does, plus corrections, staff notices, medicine authorisation and reviews.", Doctor),
        new("clinic-lead", "Clinic Lead", "Everything the doctor does, plus exports, the access log and clinic setup.", ClinicLead),
        new("clinic-manager", "Clinic Manager", "Runs the clinic's operations without clinical records: queue, stock, staff, duty, credentials, reports and setup.",
            [1, 2, 3, 10, 38, 39, 62, 70, 71, 80, 81, 82, 83]),
        new("clinic-assistant", "Clinic Assistant", "Reception and the queue, returning students to class, notification states and own duty.", [1, 2, 3, 10, 17, 62, 81]),
        new("first-aid", "First Aid", "Reception, emergencies and injury reports, and own duty.", [1, 2, 3, 10, 24, 40, 81]),
        new("principal", "Principal", "Overview, reviews of medication errors and injuries, reports and the access log.", [1, 35, 41, 70, 75]),
        new("registrar", "Registrar", "Receives students' medical certificates.", [50]),
        new("dpo", "Data Protection Officer", "Overview and the access log, for oversight.", [1, 75]),
    ]);
}

/// <summary>
/// The Health &amp; Clinic access policy (owner decision, 16 Dec 2026). A verified Super Admin holds <b>every</b> clinic permission,
/// including any permission added later: it is a rule of the role, never a stored assignment, and nothing has to be granted to the
/// Super Admin. Every other account holds only the clinic permissions the Super Admin gave it on the Permissions page (by name, or
/// through a position or role type). Every clinic request needs a verified sign-in: with sign-in switched off, anonymous, or
/// "Working as" (never verified), nothing is allowed. The server-wide record lock and switched-off features apply to everyone,
/// and the clinical prerequisites stay (a verified doctor credential to prescribe, consent for clinical text). Every service
/// method checks here; hiding a link is never the guard.
/// </summary>
public interface IClinicAccess
{
    /// <summary>The module is switched on for this installation.</summary>
    bool Enabled { get; }

    /// <summary>Sign-in is required and this request comes from a signed-in account.</summary>
    bool Verified { get; }

    /// <summary>
    /// Clinical records are locked on this server (real medical data not approved, database not synthetic): only the permissions in
    /// <see cref="ClinicAccess.AvailableWhileRecordsLocked"/> answer true, break-glass and staff notices are unavailable.
    /// </summary>
    bool RecordsLocked { get; }

    /// <summary>A verified Super Admin: holds every clinic permission automatically and gives the permissions of every other account.</summary>
    bool IsVerifiedSuperAdmin { get; }

    int? StaffId { get; }

    Task<bool> HasAsync(ClinicPermission permission, CancellationToken ct = default);

    /// <summary>
    /// Any clinic permission that opens the module (each page checks its own). The write-only admission upload permission
    /// (<see cref="ClinicPermission.HealthDocumentsAdmissionUpload"/>) does not count.
    /// </summary>
    Task<bool> AnyAsync(CancellationToken ct = default);

    /// <summary>Throws <see cref="ModuleAccessDeniedException"/> unless <see cref="HasAsync"/>.</summary>
    Task EnsureAsync(ClinicPermission permission, CancellationToken ct = default);

    /// <summary>Throws unless the module is on and the request is verified.</summary>
    void EnsureVerified();
}

public sealed class ClinicAccess(IModuleAccess modules, ICurrentUser user, IOptionsMonitor<AccountOptions> accounts,
    IOptionsMonitor<HealthClinicOptions> options, IClinicWorkflowStore? workflow = null) : IClinicAccess
{
    public const string SignInRequired = "Health & Clinic requires sign-in.";

    /// <summary>
    /// What stays usable while clinical records are locked (<see cref="HealthClinicOptions.RecordsLocked"/>): the overview counts, the
    /// access log and clinic setup. None of them records or shows a student's clinic data. (The Permissions page is the verified
    /// Super Admin's and does not depend on a permission.)
    /// </summary>
    public static readonly IReadOnlySet<ClinicPermission> AvailableWhileRecordsLocked =
        new HashSet<ClinicPermission> { ClinicPermission.OverviewView, ClinicPermission.AccessLogView, ClinicPermission.SetupManage };

    public bool Enabled => options.CurrentValue.Enabled;
    public bool RecordsLocked => options.CurrentValue.RecordsLocked;
    public bool Verified => accounts.CurrentValue.RequireAuthentication && user.IsVerified;
    public bool IsVerifiedSuperAdmin => Enabled && Verified && user.IsSuperAdmin;
    public int? StaffId => Verified ? user.StaffId : null;

    public async Task<bool> HasAsync(ClinicPermission permission, CancellationToken ct = default)
    {
        if (!Enabled || !Verified || !Enum.IsDefined(permission)) return false;
        if (RecordsLocked && !AvailableWhileRecordsLocked.Contains(permission)) return false;
        if (await FeatureOffAsync(permission, ct) is not null) return false;
        // The verified Super Admin holds every clinic permission, present and future (owner decision, 16 Dec 2026): no grant is
        // stored or needed. The record lock and switched-off features above still apply.
        if (user.IsSuperAdmin) return true;
        // A staff account: only whole-school clinic grants count (ModuleAccess's Super Admin shortcut never applies here).
        return (await modules.ReachAsync(ErpModule.HealthClinic, (int)permission, ct)).All;
    }

    public async Task<bool> AnyAsync(CancellationToken ct = default)
    {
        if (!Enabled || !Verified) return false;
        if (user.IsSuperAdmin) return true;
        foreach (var p in Enum.GetValues<ClinicPermission>())
            if (p != ClinicPermission.HealthDocumentsAdmissionUpload && await HasAsync(p, ct)) return true;
        return false;
    }

    public async Task EnsureAsync(ClinicPermission permission, CancellationToken ct = default)
    {
        EnsureVerified();
        if (RecordsLocked && !AvailableWhileRecordsLocked.Contains(permission)) throw new ModuleAccessDeniedException(HealthClinicOptions.RecordsLockedMessage);
        if (await FeatureOffAsync(permission, ct) is { } off) throw new ModuleAccessDeniedException(ClinicWorkflowLabels.FeatureOff(off));
        if (!await HasAsync(permission, ct)) throw new ModuleAccessDeniedException();
    }

    /// <summary>The switched-off feature (Settings → Workflows) that the permission belongs to, or null.</summary>
    private async Task<ClinicFeature?> FeatureOffAsync(ClinicPermission permission, CancellationToken ct) =>
        workflow is null || !ClinicFeatureMap.FeaturesOf(permission).Any() ? null : ClinicFeatureMap.OffFeature(permission, await workflow.GetAsync(ct));

    public void EnsureVerified()
    {
        if (!Enabled) throw new ClinicDisabledException();
        if (!Verified) throw new ModuleAccessDeniedException(SignInRequired);
    }
}

/// <summary>The module is switched off: callers answer 404.</summary>
public sealed class ClinicDisabledException() : InvalidOperationException("Health & Clinic is not enabled.");
