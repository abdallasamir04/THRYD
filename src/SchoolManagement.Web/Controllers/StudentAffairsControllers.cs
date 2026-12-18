using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Base of the Student Affairs pages (Main sidebar → School Administration → Student Affairs). A staff account opens them
/// with any Student Affairs grant; every action is still checked by its own permission in the services, and a refused
/// permission (<see cref="ModuleAccessDeniedException"/>) answers 403 through <see cref="HrDeniedAttribute"/>.
/// </summary>
[HrDenied]
[StaffAccess(StaffAccessRule.StudentAffairs)]
public abstract class StudentAffairsAreaController : AppController
{
    public const string Home = "/student-affairs";

    protected static string V(string name) => $"~/Views/StudentAffairs/{name}.cshtml";

    protected IActionResult Result(ServiceResult result, string message, string? redirect = null)
    {
        if (result.Succeeded)
        {
            if (IsAjax) return AjaxSuccess(message, redirect ?? Back());
            Toast(message);
            return Redirect(redirect ?? Back());
        }
        var first = result.Errors.FirstOrDefault().Value ?? "This could not be saved.";
        if (IsAjax) return AjaxFailure(first);
        Toast(first, "error");
        return Redirect(Back());
    }

    /// <summary>The form again with its messages (422 for the modal), or the success answer.</summary>
    protected IActionResult FormResult(ServiceResult result, string view, object model, string message, string redirect)
    {
        if (result.Succeeded) return IsAjax ? AjaxSuccess(message, redirect) : RedirectWithToast(message, redirect);
        AddErrors(result);
        return FormView(V(view), model);
    }

    private IActionResult RedirectWithToast(string message, string redirect)
    {
        Toast(message);
        return Redirect(redirect);
    }

    private string Back() => Request.Headers.Referer.ToString() is { Length: > 0 } back && Url.IsLocalUrl(new Uri(back).PathAndQuery) ? new Uri(back).PathAndQuery : Home;

    /// <summary>A small confirmation form that needs a reason (reject, cancel, void…).</summary>
    protected IActionResult Prompt(ReasonPrompt prompt) => PageOrPartial(V("_Reason"), prompt);
}

/// <summary>A reason / note prompt in the modal: the action, its title and the posted field.</summary>
public sealed record ReasonPrompt(string Action, string Title, string Sub, string Label, string Button, string Icon = "check", string Tone = "primary",
    bool Required = true, string Field = "note", string? Placeholder = null, IReadOnlyList<(string Name, string Value)>? Hidden = null,
    IReadOnlyList<(string Name, string Label, bool Checked)>? Checks = null, (string Name, string Label, DateOnly Value)? Date = null);

// ============================================================ overview, attendance, reports, settings, permissions

[Route("student-affairs")]
public sealed class StudentAffairsController(IStudentAffairsOverviewService overview, IStudentAffairsReportService reports,
    IStudentAffairsSettingsService settings, ICertificateService certificates, IModuleGrantService grants, ICurrentUser user,
    IStudentAffairsIndicatorService indicators) : StudentAffairsAreaController
{
    /// <summary>Data quality: every figure with its formula, source and how missing data is handled.</summary>
    [HttpGet("data-quality")]
    public async Task<IActionResult> DataQuality(CancellationToken ct) => View(V("DataQuality"), await indicators.PageAsync(ct));

    [HttpPost("settings/data-quality")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDataQuality(DataQualitySettingsForm form, CancellationToken ct) =>
        Result(ModelState.IsValid ? await settings.SaveDataQualityAsync(form, ct) : ServiceResult.Fail("", ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Check the values."),
            "Data-quality settings saved.", $"{Home}/settings#data-quality");

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var can = await overview.AbilitiesAsync(ct);
        if (!can.Overview)
        {
            // A person without the overview opens the first part they can use.
            var first = can.Dismissals ? "dismissals" : can.Admissions ? "admissions" : can.Records ? "records" : can.Guardians ? "guardians"
                : can.Withdrawals ? "withdrawals" : can.Documents ? "documents" : can.Attendance ? "attendance" : can.Reports ? "reports" : can.Settings ? "settings" : null;
            if (first is not null) return Redirect($"{Home}/{first}");
        }
        return View(V("Index"), await overview.OverviewAsync(ct));
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance(CancellationToken ct) => View(V("Attendance"), await overview.AttendanceAsync(ct));

    [HttpGet("reports")]
    public async Task<IActionResult> Reports(CancellationToken ct) => View(V("Reports"), await reports.AvailableAsync(ct));

    [HttpGet("reports/{key}.xlsx")]
    public async Task<IActionResult> Report(string key, CancellationToken ct)
    {
        var file = await reports.ExcelAsync(key, ct);
        return file is { } f ? File(f.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", f.FileName) : NotFound();
    }

    [HttpGet("certificates")]
    public async Task<IActionResult> Certificates(CancellationToken ct) => View(V("Certificates"), await certificates.LogAsync(ct));

    // ---------------------------------------------------------------- settings

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken ct) => View(V("Settings"), await settings.PageAsync(ct));

    [HttpGet("settings/periods/new")]
    [HttpGet("settings/periods/{id:int}")]
    public async Task<IActionResult> Period(int? id, CancellationToken ct) =>
        await settings.PeriodFormAsync(id, ct) is { } form ? PageOrPartial(V("PeriodForm"), form) : NotFoundResult("This period no longer exists.");

    [HttpPost("settings/periods")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePeriod(AdmissionPeriodForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await settings.SavePeriodAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded) await settings.FillYearsAsync(form, ct);
        return FormResult(result, "PeriodForm", form, "Admission period saved.", $"{Home}/settings#periods");
    }

    [HttpGet("settings/age-rules/new")]
    [HttpGet("settings/age-rules/{id:int}")]
    public async Task<IActionResult> AgeRule(int? id, CancellationToken ct) =>
        await settings.AgeRuleFormAsync(id, ct) is { } form ? PageOrPartial(V("AgeRuleForm"), form) : NotFoundResult("This age rule no longer exists.");

    [HttpPost("settings/age-rules")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAgeRule(AgeRuleForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await settings.SaveAgeRuleAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "AgeRuleForm", form, "Age rule saved.", $"{Home}/settings#age-rules");
    }

    [HttpPost("settings/register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRegisterStart(int? firstNumber, CancellationToken ct) =>
        Result(await settings.SaveRegisterStartAsync(firstNumber, ct), "Register first number saved.", $"{Home}/settings#register");

    [HttpGet("settings/document-types/new")]
    [HttpGet("settings/document-types/{id:int}")]
    public async Task<IActionResult> DocumentType(int? id, CancellationToken ct) =>
        await settings.DocumentTypeFormAsync(id, ct) is { } form ? PageOrPartial(V("DocumentTypeForm"), form) : NotFoundResult("This document type no longer exists.");

    [HttpPost("settings/document-types")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDocumentType(DocumentTypeForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await settings.SaveDocumentTypeAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "DocumentTypeForm", form, "Document type saved.", $"{Home}/settings#documents");
    }

    [HttpGet("settings/departments/new")]
    [HttpGet("settings/departments/{id:int}")]
    public async Task<IActionResult> Department(int? id, CancellationToken ct) =>
        await settings.DepartmentFormAsync(id, ct) is { } form ? PageOrPartial(V("DepartmentForm"), form) : NotFoundResult("This department no longer exists.");

    [HttpPost("settings/departments")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDepartment(ClearanceDepartmentForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await settings.SaveDepartmentAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "DepartmentForm", form, "Clearance department saved.", $"{Home}/settings#clearance");
    }

    [HttpPost("settings/header")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHeader(OfficialHeader header, CancellationToken ct) =>
        Result(await certificates.SaveHeaderAsync(header, ct), "Certificate header saved.", $"{Home}/settings#header");

    // ---------------------------------------------------------------- permissions (Super Admin only)

    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions(CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives Student Affairs permissions.");
        return View(V("Permissions"), await grants.PageAsync(StudentAffairsCatalog.Catalog, ct));
    }

    [HttpPost("permissions/grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(ModuleGrantForm form, CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives Student Affairs permissions.");
        var result = await grants.GrantAsync(StudentAffairsCatalog.Catalog, form, ct);
        return Result(result, result.EntityId == 1 ? "Permission given." : $"{result.EntityId} permissions given.", $"{Home}/permissions");
    }

    [HttpPost("permissions/{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives Student Affairs permissions.");
        return Result(await grants.RevokeAsync(StudentAffairsCatalog.Catalog, id, ct), "Permission taken away.", $"{Home}/permissions");
    }
}

// ============================================================ admissions

[Route("student-affairs/admissions")]
public sealed class SaAdmissionsController(IAdmissionService admissions) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AdmissionQuery query, CancellationToken ct) => View(V("Admissions"), await admissions.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await admissions.GetAsync(id, ct) is { } d ? View(V("Admission"), d) : NotFound();

    [HttpGet("new")]
    public async Task<IActionResult> New(bool inquiry, CancellationToken ct) => PageOrPartial(V("AdmissionForm"), await admissions.NewFormAsync(!inquiry, ct));

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct) =>
        await admissions.EditFormAsync(id, ct) is { } f ? PageOrPartial(V("AdmissionForm"), f) : NotFoundResult("This application no longer exists.");

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(AdmissionForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await admissions.SaveAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded) await admissions.FillOptionsAsync(form, ct);
        return FormResult(result, "AdmissionForm", form, form.Id is null ? "Saved." : "Changes saved.", $"{Home}/admissions/{(result.Succeeded ? result.EntityId : form.Id)}");
    }

    [HttpGet("{id:int}/move/{to}")]
    public IActionResult MovePrompt(int id, AdmissionStatus to)
    {
        var needsReason = to is AdmissionStatus.Rejected or AdmissionStatus.Withdrawn or AdmissionStatus.Declined;
        var hidden = new List<(string, string)> { ("to", to.ToString()) };
        return Prompt(new ReasonPrompt($"{Home}/admissions/{id}/move", $"Move to “{SaLabels.Admission(to)}”", MoveText(to), needsReason ? "Reason" : "Note (optional)",
            $"Move to {SaLabels.Admission(to)}", needsReason ? "x-circle" : "arrow-right", needsReason ? "danger" : "primary", needsReason, Hidden: hidden));
    }

    private static string MoveText(AdmissionStatus to) => to switch
    {
        AdmissionStatus.Rejected => "The family is told the application is not accepted. The reason stays on the record.",
        AdmissionStatus.Withdrawn => "The family no longer wants a place.",
        AdmissionStatus.Declined => "The family turned down the offer.",
        AdmissionStatus.Waitlisted => "The application waits for a place in the grade.",
        AdmissionStatus.Offered => "A place is offered to the family.",
        AdmissionStatus.Approved => "The application is accepted.",
        _ => "The application moves to the next step.",
    };

    [HttpPost("{id:int}/move")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, AdmissionStatus to, string? note, int? waitlistRank, DateOnly? offerExpires, CancellationToken ct) =>
        Result(await admissions.MoveAsync(id, to, note, waitlistRank, offerExpires, ct), $"Moved to {SaLabels.Admission(to)}.", $"{Home}/admissions/{id}");

    [HttpGet("{id:int}/age-override")]
    public IActionResult AgeOverridePrompt(int id) => Prompt(new ReasonPrompt($"{Home}/admissions/{id}/age-override", "Override the age check",
        "The applicant is outside the grade's age range, or the age cannot be checked. Say why the school proceeds (for example the educational administration's approval and its reference). The reason is kept on the application.",
        "Reason", "Record the override", "shield-check", "danger"));

    [HttpPost("{id:int}/age-override")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgeOverride(int id, string? note, CancellationToken ct) =>
        Result(await admissions.OverrideAgeAsync(id, note, ct), "Age override recorded.", $"{Home}/admissions/{id}");

    [HttpPost("{id:int}/assess")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assess(int id, AdmissionAssessmentForm form, CancellationToken ct) =>
        Result(await admissions.AssessAsync(id, form, ct), "Assessment saved.", $"{Home}/admissions/{id}");

    [HttpPost("{id:int}/enroll")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int id, AdmissionEnrollForm form, CancellationToken ct)
    {
        var result = await admissions.EnrollAsync(id, form, ct);
        return Result(result, "Enrolled. The student is now in the class register.", result.Succeeded ? $"{Home}/records/{result.EntityId}" : $"{Home}/admissions/{id}");
    }
}

// ============================================================ student records

[Route("student-affairs/records")]
public sealed class SaRecordsController(IStudentRecordService records, IStudentAffairsAccess access, Data.SchoolDbContext db) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] RecordQuery query, CancellationToken ct) => View(V("Records"), await records.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await records.GetAsync(id, ct) is { } r ? View(V("Record"), r) : NotFound();

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct) =>
        await records.EditFormAsync(id, ct) is { } f ? PageOrPartial(V("RegistrationForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, RegistrationForm form, CancellationToken ct)
    {
        form.StudentId = id;
        var result = ModelState.IsValid ? await records.SaveAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "RegistrationForm", form, "Record saved.", $"{Home}/records/{id}");
    }

    [HttpPost("{id:int}/reveal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reveal(int id, CancellationToken ct)
    {
        var numbers = await records.RevealAsync(id, ct);
        if (numbers is null) return NotFoundResult("This student no longer exists.");
        return Json(new { success = true, nationalId = numbers.Value.NationalId ?? SaLabels.NotRecorded, passport = numbers.Value.Passport ?? SaLabels.NotRecorded });
    }

    /// <summary>Student search for pickers (Dismissals → New request).</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(string? q, CancellationToken ct)
    {
        var rows = await SaStudents.SearchAsync(db, access, StudentAffairsPermission.DismissalsRequest, q, true, ct);
        return Json(rows.Select(r => new { id = r.Id, name = r.FullName, @class = r.ClassName }));
    }
}

// ============================================================ guardians

[Route("student-affairs/guardians")]
public sealed class SaGuardiansController(IGuardianService guardians) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken ct = default) => View(V("Guardians"), await guardians.ListAsync(search, page, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await guardians.GetAsync(id, ct) is { } g ? View(V("Guardian"), g) : NotFound();

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct) =>
        await guardians.EditFormAsync(id, ct) is { } f ? PageOrPartial(V("GuardianForm"), f) : NotFoundResult("This guardian no longer exists.");

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(GuardianForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await guardians.SaveAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "GuardianForm", form, "Guardian saved.", $"{Home}/guardians/{(result.Succeeded ? result.EntityId : form.Id)}");
    }

    [HttpPost("{id:int}/archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, bool archive, CancellationToken ct) =>
        Result(await guardians.ArchiveAsync(id, archive, ct), archive ? "Guardian archived." : "Guardian restored.", $"{Home}/guardians/{id}");

    [HttpGet("link/{studentId:int}")]
    public async Task<IActionResult> Link(int studentId, int? linkId, CancellationToken ct) =>
        await guardians.LinkFormAsync(studentId, linkId, ct) is { } f ? PageOrPartial(V("GuardianLinkForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("link")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLink(GuardianLinkForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await guardians.SaveLinkAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded) await guardians.FillLinkOptionsAsync(form, ct);
        return FormResult(result, "GuardianLinkForm", form, form.LinkId is null ? "Guardian linked." : "Rights saved.", $"{Home}/records/{form.StudentId}#guardians");
    }

    [HttpGet("link/{linkId:int}/end")]
    public async Task<IActionResult> EndLinkPrompt(int linkId, CancellationToken ct) =>
        await guardians.EndLinkContextAsync(linkId, ct) is { } c
            ? Prompt(new ReasonPrompt($"{Home}/guardians/link/{linkId}/end", "End the guardian link",
                $"{c.GuardianName} will no longer be a guardian of {c.StudentName}. The link and its history stay on record.", "Reason", "End link", "x", "danger",
                Hidden: [("version", c.Version)]))
            : NotFoundResult("This link was already ended.");

    [HttpPost("link/{linkId:int}/end")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndLink(int linkId, string? note, string? version, CancellationToken ct)
    {
        var result = await guardians.EndLinkAsync(linkId, note, version, ct);
        return Result(result, "Guardian link ended. The history is kept.", result.Succeeded ? $"{Home}/records/{result.EntityId}#guardians" : null);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(string? q, CancellationToken ct) =>
        Json((await guardians.SearchAsync(q, ct)).Select(g => new { id = g.Id, name = g.FullName, phone = g.Phone, students = g.Students }));
}

// ============================================================ withdrawals and transfers out

[Route("student-affairs/withdrawals")]
public sealed class SaWithdrawalsController(IWithdrawalService withdrawals) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? tab, CancellationToken ct) => View(V("Withdrawals"), await withdrawals.ListAsync(tab, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await withdrawals.GetAsync(id, ct) is { } w ? View(V("Withdrawal"), w) : NotFound();

    [HttpGet("new/{studentId:int}")]
    public async Task<IActionResult> New(int studentId, CancellationToken ct) =>
        await withdrawals.NewFormAsync(studentId, ct) is { } f ? PageOrPartial(V("WithdrawalForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WithdrawalForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await withdrawals.CreateAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded && await withdrawals.NewFormAsync(form.StudentId, ct) is { } options)
        {
            form.Guardians = options.Guardians; form.StudentName = options.StudentName; form.CanOverrideAuthority = options.CanOverrideAuthority;
        }
        return FormResult(result, "WithdrawalForm", form, "Withdrawal recorded. Clearance has started.", $"{Home}/withdrawals/{result.EntityId}");
    }

    [HttpGet("clearance/{clearanceId:int}/{status}")]
    public IActionResult ClearPrompt(int clearanceId, ClearanceStatus status) => Prompt(status == ClearanceStatus.Blocked
        ? new ReasonPrompt($"{Home}/withdrawals/clearance/{clearanceId}", "Not cleared", "Say what is outstanding so the family knows what to settle.", "What is outstanding",
            "Mark not cleared", "alert-triangle", "danger", Hidden: [("status", status.ToString())])
        : new ReasonPrompt($"{Home}/withdrawals/clearance/{clearanceId}", "Cleared", "Nothing is outstanding with your department.", "Note (optional)",
            "Mark cleared", "check", "primary", false, Hidden: [("status", status.ToString())]));

    [HttpPost("clearance/{clearanceId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(int clearanceId, ClearanceStatus status, string? note, CancellationToken ct)
    {
        var result = await withdrawals.ClearAsync(clearanceId, status, note, ct);
        return Result(result, $"Marked {SaLabels.Clearance(status).ToLowerInvariant()}.", result.Succeeded ? $"{Home}/withdrawals/{result.EntityId}" : null);
    }

    [HttpGet("{id:int}/decide/{approve:bool}")]
    public IActionResult DecidePrompt(int id, bool approve) => Prompt(approve
        ? new ReasonPrompt($"{Home}/withdrawals/{id}/decide", "Approve the withdrawal", "Departments that have not cleared are overridden with your reason.", "Note (required to override a department)",
            "Approve", "check", "primary", false, Hidden: [("approve", "true")])
        : new ReasonPrompt($"{Home}/withdrawals/{id}/decide", "Reject the withdrawal", "The student stays enrolled.", "Reason", "Reject", "x-circle", "danger", Hidden: [("approve", "false")]));

    [HttpPost("{id:int}/decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, bool approve, string? note, CancellationToken ct) =>
        Result(await withdrawals.DecideAsync(id, approve, note, ct), approve ? "Withdrawal approved." : "Withdrawal rejected.", $"{Home}/withdrawals/{id}");

    [HttpPost("{id:int}/complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CancellationToken ct) =>
        Result(await withdrawals.CompleteAsync(id, ct), "Completed. The student's status was changed and their account disabled.", $"{Home}/withdrawals/{id}");

    [HttpGet("{id:int}/authority-override")]
    public IActionResult AuthorityOverridePrompt(int id) => Prompt(new ReasonPrompt($"{Home}/withdrawals/{id}/authority-override", "Override guardian authority",
        "The person who asked is not an established educational guardian. Say why the school proceeds anyway (for example the court decision it relies on). The reason is kept on the withdrawal.",
        "Reason", "Record the override", "shield-check", "danger"));

    [HttpPost("{id:int}/authority-override")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AuthorityOverride(int id, string? note, CancellationToken ct) =>
        Result(await withdrawals.OverrideAuthorityAsync(id, note, ct), "Override recorded.", $"{Home}/withdrawals/{id}");

    [HttpGet("{id:int}/cancel")]
    public IActionResult CancelPrompt(int id) => Prompt(new ReasonPrompt($"{Home}/withdrawals/{id}/cancel", "Cancel the withdrawal",
        "The student stays enrolled. The request and its clearance stay on record.", "Reason", "Cancel withdrawal", "x", "danger", Field: "reason"));

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct) =>
        Result(await withdrawals.CancelAsync(id, reason, ct), "Withdrawal cancelled.", $"{Home}/withdrawals/{id}");
}

// ============================================================ pickup and early dismissal

[Route("student-affairs/dismissals")]
public sealed class SaDismissalsController(IDismissalService dismissals) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(DateOnly? date, CancellationToken ct) => View(V("Dismissals"), await dismissals.BoardAsync(date, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await dismissals.GetAsync(id, ct) is { } d ? View(V("Dismissal"), d) : NotFound();

    [HttpGet("new")]
    public async Task<IActionResult> New(int? studentId, CancellationToken ct) => PageOrPartial(V("DismissalForm"), await dismissals.NewFormAsync(studentId, ct));

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DismissalForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await dismissals.CreateAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded)
        {
            var options = await dismissals.NewFormAsync(form.StudentId, ct);
            form.Guardians = options.Guardians;
            form.StudentName = options.StudentName;
        }
        return FormResult(result, "DismissalForm", form, "Request recorded. It now needs approval.", $"{Home}/dismissals/{result.EntityId}");
    }

    [HttpGet("{id:int}/decide/{approve:bool}")]
    public IActionResult DecidePrompt(int id, bool approve) => Prompt(approve
        ? new ReasonPrompt($"{Home}/dismissals/{id}/decide", "Approve the request", "The student stays in class until the release is recorded at the gate.", "Note (optional)",
            "Approve", "check", "primary", false, Hidden: [("approve", "true")])
        : new ReasonPrompt($"{Home}/dismissals/{id}/decide", "Reject the request", "The student stays at school until the end of the day.", "Reason", "Reject", "x-circle", "danger",
            Hidden: [("approve", "false")]));

    [HttpPost("{id:int}/decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, bool approve, string? note, CancellationToken ct) =>
        Result(await dismissals.DecideAsync(id, approve, note, ct), approve ? "Approved." : "Rejected.", $"{Home}/dismissals/{id}");

    [HttpGet("{id:int}/release")]
    public async Task<IActionResult> Release(int id, CancellationToken ct) =>
        await dismissals.GetAsync(id, ct) is { } d ? PageOrPartial(V("ReleaseForm"), d) : NotFoundResult("This request no longer exists.");

    [HttpPost("{id:int}/release")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRelease(int id, ReleaseForm form, CancellationToken ct)
    {
        form.Id = id;
        return Result(await dismissals.ReleaseAsync(form, ct), "Release recorded.", $"{Home}/dismissals/{id}");
    }

    [HttpGet("{id:int}/cancel")]
    public IActionResult CancelPrompt(int id) => Prompt(new ReasonPrompt($"{Home}/dismissals/{id}/cancel", "Cancel the request",
        "The student stays at school. The request stays on record.", "Reason", "Cancel request", "x", "danger", Field: "reason"));

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct) =>
        Result(await dismissals.CancelAsync(id, reason, ct), "Request cancelled.", $"{Home}/dismissals/{id}");
}

// ============================================================ documents and certificates

[Route("student-affairs/documents")]
public sealed class SaDocumentsController(IStudentDocumentService documents, ICertificateService certificates, IStudentRecordService records)
    : StudentAffairsAreaController
{
    /// <summary>The documents area: students with documents to check, and the way into one student's file.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] RecordQuery query, CancellationToken ct)
    {
        query.Show ??= "incomplete";
        return View(V("Documents"), await records.ListAsync(query, ct));
    }

    [HttpGet("student/{studentId:int}")]
    public async Task<IActionResult> Student(int studentId, CancellationToken ct) =>
        await documents.StudentAsync(studentId, ct) is { } p ? View(V("StudentDocuments"), p) : NotFound();

    [HttpGet("upload")]
    public async Task<IActionResult> Upload(int? studentId, int? applicationId, int typeId, CancellationToken ct) =>
        await documents.UploadFormAsync(studentId, applicationId, typeId, ct) is { } f ? PageOrPartial(V("DocumentUpload"), f) : NotFoundResult("This record no longer exists.");

    [HttpPost("upload")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(StudentDocumentFiles.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> SaveUpload(DocumentUploadForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await documents.UploadAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        var back = form.StudentId is { } s ? $"{Home}/documents/student/{s}" : $"{Home}/admissions/{form.ApplicationId}";
        return FormResult(result, "DocumentUpload", form, "Document saved.", back);
    }

    [HttpGet("{id:int}/status/{status}")]
    public IActionResult StatusPrompt(int id, StudentDocumentStatus status) => Prompt(status == StudentDocumentStatus.Rejected
        ? new ReasonPrompt($"{Home}/documents/{id}/status", "Reject the document", "Say what is wrong so the family can bring a correct copy.", "Reason", "Reject",
            "x-circle", "danger", Hidden: [("status", status.ToString())])
        : new ReasonPrompt($"{Home}/documents/{id}/status", "Verify the document", "You checked the copy and it is correct.", "Note (optional)", "Verify", "check", "primary", false,
            Hidden: [("status", status.ToString())], Checks: [("originalSeen", "I saw the original document", false)]));

    [HttpPost("{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, StudentDocumentStatus status, string? note, bool originalSeen, CancellationToken ct) =>
        Result(await documents.SetStatusAsync(id, status, note, originalSeen, ct), $"Document {SaLabels.Document(status).ToLowerInvariant()}.");

    [HttpGet("waive/{studentId:int}/{typeId:int}")]
    public IActionResult WaivePrompt(int studentId, int typeId) => Prompt(new ReasonPrompt($"{Home}/documents/waive/{studentId}/{typeId}", "Not applicable",
        "This document is not needed for this student (for example, no previous school).", "Reason", "Mark not applicable", "check", "primary"));

    [HttpPost("waive/{studentId:int}/{typeId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Waive(int studentId, int typeId, string? note, CancellationToken ct) =>
        Result(await documents.WaiveAsync(studentId, typeId, note, ct), "Marked not applicable.", $"{Home}/documents/student/{studentId}");

    [HttpGet("follow-up/{studentId:int}/{typeId:int}")]
    public async Task<IActionResult> FollowUp(int studentId, int typeId, CancellationToken ct) =>
        await documents.FollowUpFormAsync(studentId, typeId, ct) is { } f ? PageOrPartial(V("DocumentFollowUpForm"), f) : NotFoundResult("This record no longer exists.");

    [HttpPost("follow-up")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFollowUp(DocumentFollowUpForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await documents.SaveFollowUpAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "DocumentFollowUpForm", form, "Follow-up saved.", $"{Home}/documents/student/{form.StudentId}");
    }

    [HttpGet("{id:int}/remove")]
    public IActionResult RemovePrompt(int id) => Prompt(new ReasonPrompt($"{Home}/documents/{id}/remove", "Remove the document",
        "It disappears from the file. The record of it, who removed it and why stay in the history.", "Reason", "Remove", "trash", "danger", Field: "reason"));

    [HttpPost("{id:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, string? reason, CancellationToken ct) =>
        Result(await documents.RemoveAsync(id, reason, ct), "Document removed.");

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var file = await documents.OpenAsync(id, ct);
        if (file is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---------------------------------------------------------------- certificates

    [HttpGet("certificate/{studentId:int}")]
    public async Task<IActionResult> Certificate(int studentId, CancellationToken ct) =>
        await certificates.FormAsync(studentId, ct) is { } f ? PageOrPartial(V("CertificateForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("certificate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(CertificateForm form, CancellationToken ct)
    {
        var result = await certificates.IssueAsync(form, ct);
        if (!result.Succeeded) form.MissingHeader = (await certificates.HeaderAsync(ct)).Missing();
        return FormResult(result, "CertificateForm", form, "Certificate issued.", $"{Home}/documents/student/{form.StudentId}");
    }

    [HttpGet("certificates/{id:int}.pdf")]
    public async Task<IActionResult> CertificatePdf(int id, bool print, CancellationToken ct) =>
        await certificates.PdfAsync(id, print, ct) is { } pdf ? File(pdf.Pdf, "application/pdf", pdf.FileName) : NotFound();

    [HttpGet("certificates/{id:int}/void")]
    public IActionResult VoidPrompt(int id) => Prompt(new ReasonPrompt($"{Home}/documents/certificates/{id}/void", "Void the certificate",
        "The certificate stays on record and prints with VOID across it.", "Reason", "Void", "x-circle", "danger", Field: "reason"));

    [HttpPost("certificates/{id:int}/void")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Void(int id, string? reason, CancellationToken ct) =>
        Result(await certificates.VoidAsync(id, reason, ct), "Certificate voided.");
}

// ============================================================ legal evidence

[Route("student-affairs/evidence")]
public sealed class SaEvidenceController(ILegalEvidenceService evidence) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? show, int page = 1, CancellationToken ct = default) => View(V("Evidence"), await evidence.ListAsync(show, page, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await evidence.GetAsync(id, ct) is { } e ? View(V("EvidenceDetail"), e) : NotFound();

    [HttpGet("new/{guardianId:int}")]
    public async Task<IActionResult> New(int guardianId, CancellationToken ct) =>
        await evidence.FormAsync(guardianId, null, ct) is { } f ? PageOrPartial(V("EvidenceForm"), f)
            : NotFoundResult("Evidence can be recorded only for a current guardian linked to a student you can reach.");

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, int guardianId, CancellationToken ct) =>
        await evidence.FormAsync(guardianId, id, ct) is { } f ? PageOrPartial(V("EvidenceForm"), f) : NotFoundResult("This evidence can no longer be edited.");

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(StudentDocumentFiles.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Save(EvidenceForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await evidence.SaveAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        return FormResult(result, "EvidenceForm", form, "Evidence saved.", $"{Home}/evidence/{(result.Succeeded ? result.EntityId : form.Id)}");
    }

    [HttpPost("{id:int}/send")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id, string? version, CancellationToken ct) =>
        Result(await evidence.SendForReviewAsync(id, version, ct), "Sent for review.", $"{Home}/evidence/{id}");

    [HttpGet("{id:int}/review/{accept:bool}")]
    public async Task<IActionResult> ReviewPrompt(int id, bool accept, CancellationToken ct)
    {
        if (await evidence.GetAsync(id, ct) is not { } e) return NotFoundResult("This evidence no longer exists.");
        return Prompt(accept
            ? new ReasonPrompt($"{Home}/evidence/{id}/review", "Mark as reviewed",
                "You compared the copy and its details with the original. This records the check; it is not a decision that the document is legally sufficient.",
                "Note (optional)", "Mark reviewed", "check", "primary", false, Hidden: [("accept", "true"), ("version", e.Version)])
            : new ReasonPrompt($"{Home}/evidence/{id}/review", "Reject the evidence", "Say what is wrong, so the office knows what to ask the family for.", "Reason",
                "Reject", "x-circle", "danger", Hidden: [("accept", "false"), ("version", e.Version)]));
    }

    [HttpPost("{id:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool accept, string? note, string? version, CancellationToken ct) =>
        Result(await evidence.ReviewAsync(id, accept, note, version, ct), accept ? "Marked as reviewed." : "Evidence rejected.", $"{Home}/evidence/{id}");

    [HttpGet("{id:int}/withdraw")]
    public async Task<IActionResult> WithdrawPrompt(int id, CancellationToken ct) =>
        await evidence.GetAsync(id, ct) is { } e
            ? Prompt(new ReasonPrompt($"{Home}/evidence/{id}/withdraw", "Withdraw the evidence",
                "It stops counting for the guardian. The record, its copy and its history stay.", "Reason", "Withdraw", "x", "danger", Hidden: [("version", e.Version)]))
            : NotFoundResult("This evidence no longer exists.");

    [HttpPost("{id:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id, string? note, string? version, CancellationToken ct) =>
        Result(await evidence.WithdrawAsync(id, note, version, ct), "Evidence withdrawn.", $"{Home}/evidence/{id}");

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var file = await evidence.OpenAsync(id, ct);
        if (file is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }
}

// ============================================================ duplicate guardian review

[Route("student-affairs/guardians/duplicates")]
public sealed class SaDuplicatesController(IGuardianDuplicateService duplicates) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(DuplicateProposalStatus status = DuplicateProposalStatus.Pending, int page = 1, CancellationToken ct = default) =>
        View(V("Duplicates"), await duplicates.ListAsync(status, page, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await duplicates.GetAsync(id, ct) is { } d ? View(V("Duplicate"), d) : NotFound();

    [HttpPost("detect")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detect(CancellationToken ct)
    {
        var (matches, opened) = await duplicates.DetectAsync(ct);
        return Result(ServiceResult.Ok(), $"{matches} matching pairs checked; {opened} new proposal{(opened == 1 ? "" : "s")} to review. Nothing was merged.", $"{Home}/guardians/duplicates");
    }

    [HttpGet("{id:int}/reject")]
    public async Task<IActionResult> RejectPrompt(int id, CancellationToken ct) =>
        await duplicates.GetAsync(id, ct) is { } d
            ? Prompt(new ReasonPrompt($"{Home}/guardians/duplicates/{id}/reject", "Not the same person",
                $"{d.A.FullName} and {d.B.FullName} stay separate records. The proposal is kept as history.", "Why they are different people", "Keep separate",
                "x-circle", "primary", Hidden: [("version", d.ProposalVersion)]))
            : NotFoundResult("This proposal no longer exists.");

    [HttpPost("{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? note, string? version, CancellationToken ct) =>
        Result(await duplicates.RejectAsync(id, note, version, ct), "Kept as separate records.", $"{Home}/guardians/duplicates/{id}");

    [HttpPost("merge")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Merge(MergeForm form, CancellationToken ct)
    {
        var result = await duplicates.MergeAsync(form, ct);
        return Result(result, "Records merged. The other record is archived and points to this one.",
            result.Succeeded ? $"{Home}/guardians/{result.EntityId}" : $"{Home}/guardians/duplicates/{form.ProposalId}");
    }
}

// ============================================================ consents

[Route("student-affairs/consents")]
public sealed class SaConsentsController(IConsentService consents) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] ConsentQuery query, CancellationToken ct) => View(V("Consents"), await consents.ListAsync(query, ct));

    [HttpGet("student/{studentId:int}")]
    public async Task<IActionResult> Student(int studentId, CancellationToken ct) =>
        await consents.StudentAsync(studentId, ct) is { } page ? View(V("StudentConsents"), page) : NotFound();

    [HttpGet("student/{studentId:int}/record/{purpose}")]
    public async Task<IActionResult> Record(int studentId, ConsentPurpose purpose, CancellationToken ct) =>
        await consents.FormAsync(studentId, purpose, ct) is { } f ? PageOrPartial(V("ConsentForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("record")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(StudentDocumentFiles.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Save(ConsentForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await consents.RecordAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded) await consents.FillOptionsAsync(form, ct);
        return FormResult(result, "ConsentForm", form, "Consent recorded.", $"{Home}/consents/student/{form.StudentId}");
    }

    [HttpGet("{id:int}/revoke")]
    public IActionResult RevokePrompt(int id, int studentId) => Prompt(new ReasonPrompt($"{Home}/consents/{id}/revoke", "Record a revocation",
        "The guardian withdrew this consent. It stops counting from the revocation date; the original answer and the revocation both stay in the history.",
        "Reason given", "Record the revocation", "x-circle", "danger", Hidden: [("studentId", studentId.ToString(System.Globalization.CultureInfo.InvariantCulture))],
        Date: ("revokedOn", "Date of the revocation", SchoolTime.Current.Today)));

    [HttpPost("{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, int studentId, DateOnly? revokedOn, string? note, CancellationToken ct) =>
        Result(await consents.RevokeAsync(id, revokedOn, note, ct), "Revocation recorded.", $"{Home}/consents/student/{studentId}");

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var file = await consents.OpenAsync(id, ct);
        if (file is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }
}

// ============================================================ general enrolment register

[Route("student-affairs/register")]
public sealed class SaRegisterController(IEnrollmentRegisterService register) : StudentAffairsAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] RegisterQuery query, CancellationToken ct) => View(V("Register"), await register.ListAsync(query, ct));

    [HttpGet("register.pdf")]
    public async Task<IActionResult> Pdf([FromQuery] RegisterQuery query, CancellationToken ct)
    {
        var (pdf, name) = await register.PdfAsync(query, ct);
        return File(pdf, "application/pdf", name);
    }

    [HttpGet("assign/{studentId:int}")]
    public async Task<IActionResult> Assign(int studentId, CancellationToken ct) =>
        await register.AssignFormAsync(studentId, ct) is { } f ? PageOrPartial(V("RegisterAssignForm"), f) : NotFoundResult("This student no longer exists.");

    [HttpPost("assign")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAssign(RegisterAssignForm form, CancellationToken ct)
    {
        var result = ModelState.IsValid ? await register.AssignAsync(form, ct) : ServiceResult.Fail("", "Check the highlighted fields.");
        if (!result.Succeeded && await register.AssignFormAsync(form.StudentId, ct) is { } options)
        {
            form.Years = options.Years; form.NextNumber = options.NextNumber; form.StudentName = options.StudentName; form.RecordedAdmissionDate = options.RecordedAdmissionDate;
        }
        return FormResult(result, "RegisterAssignForm", form, "Register number given.", $"{Home}/register?missing=true");
    }
}
