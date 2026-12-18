using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>Student Affairs permissions. Numbers are stored in <see cref="ModuleAccessGrant.Permission"/>: never reuse one.</summary>
public enum StudentAffairsPermission
{
    OverviewView = 1,

    AdmissionsView = 10,
    /// <summary>Add inquiries and applications, edit them, move them through review, record assessments.</summary>
    AdmissionsManage = 11,
    /// <summary>Approve, waitlist or reject an application.</summary>
    AdmissionsDecide = 12,
    /// <summary>Enrol an accepted applicant (creates the student).</summary>
    AdmissionsEnroll = 13,
    /// <summary>Record a decision to proceed although the applicant's age check did not pass (reason required).</summary>
    AdmissionsAgeOverride = 14,

    RecordsView = 20,
    RecordsManage = 21,
    /// <summary>See national ID, passport and release identity numbers (every view is logged).</summary>
    RestrictedView = 22,

    GuardiansView = 30,
    GuardiansManage = 31,
    /// <summary>Review possible duplicate guardian records and reject a proposal (never merges).</summary>
    DuplicatesReview = 32,
    /// <summary>Approve a merge of two guardian records (needs <see cref="DuplicatesReview"/> too).</summary>
    GuardiansMerge = 33,
    /// <summary>See legal evidence (custody, guardianship, court orders) and open its copies.</summary>
    EvidenceView = 34,
    /// <summary>Record legal evidence, attach copies, send for review, withdraw.</summary>
    EvidenceManage = 35,
    /// <summary>Mark legal evidence reviewed or rejected.</summary>
    EvidenceReview = 36,
    /// <summary>Record that a guardian holds educational guardianship on a school decision (no legal document), with a note.</summary>
    GuardianshipConfirm = 37,

    WithdrawalsView = 40,
    WithdrawalsManage = 41,
    /// <summary>Sign off a clearance department (a department scope limits it to that department).</summary>
    WithdrawalsClear = 42,
    WithdrawalsApprove = 43,
    /// <summary>Let a withdrawal or transfer go ahead although the requester's educational authority is not established (reason required).</summary>
    WithdrawalsAuthorityOverride = 44,

    DismissalsView = 50,
    DismissalsRequest = 51,
    DismissalsApprove = 52,
    /// <summary>Record the actual release of a student to the person collecting them.</summary>
    DismissalsRelease = 53,

    DocumentsView = 60,
    DocumentsManage = 61,
    DocumentsVerify = 62,
    CertificatesIssue = 63,
    CertificatesVoid = 64,

    AttendanceView = 70,

    ReportsView = 80,
    ReportsExport = 81,

    SettingsManage = 90,

    /// <summary>See guardians' consent records (personal data, photos, trips, emergency medical, electronic communication). Every view is logged.</summary>
    ConsentsView = 100,
    /// <summary>Record, replace and revoke consent answers.</summary>
    ConsentsManage = 101,

    /// <summary>See the general enrolment register.</summary>
    RegisterView = 110,
    /// <summary>Give a register number to a student who has none, and correct an entry's details.</summary>
    RegisterManage = 111,
    /// <summary>Print or download the register.</summary>
    RegisterExport = 112,
}

/// <summary>Student Affairs permissions of the person in this request (typed wrapper over <see cref="IModuleAccess"/>).</summary>
public interface IStudentAffairsAccess
{
    int? StaffId { get; }
    bool IsSuperAdmin { get; }
    Task<bool> HasAsync(StudentAffairsPermission permission, CancellationToken ct = default);
    Task<bool> AnyAsync(CancellationToken ct = default);
    Task EnsureAsync(StudentAffairsPermission permission, CancellationToken ct = default);

    /// <summary>The classes whose students the permission reaches (stage-scoped grants narrow it).</summary>
    Task<StudentReach> StudentsAsync(StudentAffairsPermission permission, CancellationToken ct = default);

    /// <summary>The clearance departments (ids) the person may sign off; All for a whole-school grant.</summary>
    Task<ModuleReach> DepartmentsAsync(CancellationToken ct = default);
}

public sealed class StudentAffairsAccess(IModuleAccess access, SchoolDbContext db) : IStudentAffairsAccess
{
    private readonly Dictionary<StudentAffairsPermission, StudentReach> _students = [];

    public int? StaffId => access.StaffId;
    public bool IsSuperAdmin => access.IsSuperAdmin;

    public Task<bool> HasAsync(StudentAffairsPermission permission, CancellationToken ct = default) =>
        access.HasAsync(ErpModule.StudentAffairs, (int)permission, ct);

    public Task<bool> AnyAsync(CancellationToken ct = default) => access.AnyAsync(ErpModule.StudentAffairs, ct);

    public async Task EnsureAsync(StudentAffairsPermission permission, CancellationToken ct = default)
    {
        if (!await HasAsync(permission, ct)) throw new ModuleAccessDeniedException();
    }

    public async Task<StudentReach> StudentsAsync(StudentAffairsPermission permission, CancellationToken ct = default)
    {
        if (_students.TryGetValue(permission, out var cached)) return cached;
        var reach = await access.ReachAsync(ErpModule.StudentAffairs, (int)permission, ct);
        return _students[permission] = await StudentReach.FromAsync(db, reach, ct);
    }

    public Task<ModuleReach> DepartmentsAsync(CancellationToken ct = default) =>
        access.ReachAsync(ErpModule.StudentAffairs, (int)StudentAffairsPermission.WithdrawalsClear, ct);
}

/// <summary>The Student Affairs permission catalog and role templates (Permissions page).</summary>
public static class StudentAffairsCatalog
{
    private static ModulePermissionInfo P(StudentAffairsPermission p, string group, string name, string description, ModulePermissionAction action,
        bool stage = false, bool department = false) => new((int)p, group, name, description, action, stage, department);

    public static readonly ModuleCatalog Catalog = new(ErpModule.StudentAffairs, "Student Affairs", "/student-affairs",
    [
        P(StudentAffairsPermission.OverviewView, "Overview", "View the overview", "Whole-school Student Affairs figures and recent activity.", ModulePermissionAction.View),
        P(StudentAffairsPermission.AdmissionsView, "Admissions", "View admissions", "Inquiries and applications, their documents and history.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.AdmissionsManage, "Admissions", "Manage admissions", "Add and edit inquiries and applications, move them through review, record assessments.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.AdmissionsDecide, "Admissions", "Decide applications", "Approve, waitlist or reject an application, and make offers.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.AdmissionsEnroll, "Admissions", "Enrol applicants", "Enrol an accepted applicant: creates the student and links the guardians.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.AdmissionsAgeOverride, "Admissions", "Override the age check", "Let an application go ahead although the applicant is outside the grade's age range or the age cannot be checked. A reason is required and kept.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.RecordsView, "Student records", "View registration details", "Arabic name, nationality, gender, place of birth, previous school, admission date.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.RecordsManage, "Student records", "Edit registration details", "Change a student's registration details.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.RestrictedView, "Student records", "See identity numbers", "National ID, passport and release identity numbers. Every view is logged.", ModulePermissionAction.Restricted, stage: true),
        P(StudentAffairsPermission.GuardiansView, "Guardians", "View guardians", "Guardians, their contact details and linked students.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.GuardiansManage, "Guardians", "Manage guardians", "Add and edit guardians, link them to students, set pickup and emergency rights.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.DuplicatesReview, "Guardians", "Review duplicates", "See possible duplicate guardian records with the reasons, and reject a proposal. Never merges.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.GuardiansMerge, "Guardians", "Merge guardians", "Approve the merge of two guardian records into one (with Review duplicates). Every reference moves; nothing is deleted.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.EvidenceView, "Legal evidence", "View legal evidence", "Custody, guardianship and court-order documents and their review state.", ModulePermissionAction.Restricted, stage: true),
        P(StudentAffairsPermission.EvidenceManage, "Legal evidence", "Record legal evidence", "Record evidence, attach copies, send them for review, withdraw them.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.EvidenceReview, "Legal evidence", "Review legal evidence", "Mark evidence reviewed or rejected. A review checks the copy against the original; it is not a legal finding.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.GuardianshipConfirm, "Legal evidence", "Confirm educational guardianship", "Record that a guardian holds educational guardianship on a school decision when there is no legal document (for example the father, with no dispute recorded). A note is required.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.WithdrawalsView, "Withdrawals", "View withdrawals", "Withdrawal requests, clearance and history.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.WithdrawalsManage, "Withdrawals", "Manage withdrawals", "Record withdrawal requests and complete approved withdrawals.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.WithdrawalsClear, "Withdrawals", "Sign off clearance", "Clear or block a department's clearance. A department scope limits it to that department.", ModulePermissionAction.Decide, department: true),
        P(StudentAffairsPermission.WithdrawalsApprove, "Withdrawals", "Approve withdrawals", "Approve or reject a withdrawal and override a clearance with a reason.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.WithdrawalsAuthorityOverride, "Withdrawals", "Override guardian authority", "Let a withdrawal or transfer go ahead although the person asking is not an established educational guardian. A reason is required and kept.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.DismissalsView, "Pickup & dismissal", "View dismissals", "Early dismissals and temporary pickup authorisations.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.DismissalsRequest, "Pickup & dismissal", "Record requests", "Record an early dismissal or temporary pickup request.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.DismissalsApprove, "Pickup & dismissal", "Approve requests", "Approve or reject a dismissal request.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.DismissalsRelease, "Pickup & dismissal", "Release students", "Record the actual handover of a student, with the identity check.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.DocumentsView, "Documents", "View documents", "Student document checklists, files and issued certificates.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.DocumentsManage, "Documents", "Manage documents", "Upload, replace and remove student documents.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.DocumentsVerify, "Documents", "Verify documents", "Verify, reject or waive a document.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.CertificatesIssue, "Documents", "Issue certificates", "Issue official certificates (needs the certificate header in Settings).", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.CertificatesVoid, "Documents", "Void certificates", "Void an issued certificate with a reason.", ModulePermissionAction.Decide, stage: true),
        P(StudentAffairsPermission.AttendanceView, "Attendance", "View attendance follow-up", "Repeated absences and late arrivals from the existing attendance records.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.ReportsView, "Reports", "View reports", "Admissions funnel, enrolment, withdrawals, transfers and record completeness.", ModulePermissionAction.View),
        P(StudentAffairsPermission.ReportsExport, "Reports", "Export reports", "Download reports as Excel.", ModulePermissionAction.Export),
        P(StudentAffairsPermission.SettingsManage, "Settings", "Manage settings", "Admission periods, age rules, document types, clearance departments, the register's first number and the certificate header.", ModulePermissionAction.Configure),
        P(StudentAffairsPermission.ConsentsView, "Consents", "View consents", "Guardians' consent answers for each purpose and their history. Every view is logged.", ModulePermissionAction.Restricted, stage: true),
        P(StudentAffairsPermission.ConsentsManage, "Consents", "Record consents", "Record a guardian's answer for a purpose, replace it with a newer one, or record a revocation with its reason.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.RegisterView, "Enrolment register", "View the register", "The general enrolment register: register numbers, joining and leaving dates.", ModulePermissionAction.View, stage: true),
        P(StudentAffairsPermission.RegisterManage, "Enrolment register", "Give register numbers", "Give the next register number to a student who has none, and correct an entry's year or notes. Numbers are never changed or reused.", ModulePermissionAction.Change, stage: true),
        P(StudentAffairsPermission.RegisterExport, "Enrolment register", "Print the register", "Print the Arabic register as a numbered PDF.", ModulePermissionAction.Export, stage: true),
    ],
    [
        new("registrar", "Registrar", "Runs admissions, student records, guardians, documents and withdrawals.",
        [
            1, 10, 11, 13, 20, 21, 30, 31, 32, 34, 35, 40, 41, 50, 60, 61, 62, 63, 70, 80, 100, 101, 110, 111, 112,
        ]),
        new("admissions-officer", "Admissions Officer", "Handles inquiries and applications and collects documents.",
        [
            1, 10, 11, 30, 60, 61, 80,
        ]),
        new("gate-reception", "Gate / Reception", "Records dismissal requests and releases students at the gate.",
        [
            30, 50, 51, 53,
        ]),
        new("clearance-officer", "Clearance Officer", "Signs off a department's withdrawal clearance (choose a department scope).",
        [
            40, 42,
        ]),
        new("student-affairs-head", "Student Affairs Head", "Decides, approves and overrides; sees everything in Student Affairs.",
        [
            1, 10, 11, 12, 13, 14, 20, 21, 22, 30, 31, 32, 33, 34, 35, 36, 37, 40, 41, 42, 43, 44, 50, 51, 52, 53, 60, 61, 62, 63, 64, 70, 80, 81, 90,
            100, 101, 110, 111, 112,
        ]),
        new("viewer", "Read-only Viewer", "Sees Student Affairs pages without changing anything (no identity numbers).",
        [
            1, 10, 20, 30, 40, 50, 60, 70, 80,
        ]),
    ]);
}
