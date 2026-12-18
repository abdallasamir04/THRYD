using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Health &amp; Clinic, Phase 1b (clinic pages): students, the health record (profile, conditions, history), health consents,
/// health documents and the document classification. Every action is checked again in its service (permission, consent,
/// logging); the gate refuses unverified requests and answers 404 while the module is off.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicRecordsController(IHealthProfileService profiles, IClinicConsentService consents, IClinicDocumentService documents,
    IDocumentClassificationService classification) : AppController
{
    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";
    private static string Student(int id, string tab = "") => $"/clinic/students/{id}{(tab.Length == 0 ? "" : "/" + tab)}";

    // ---------------------------------------------------------------- students and the health record

    [HttpGet("students")]
    public async Task<IActionResult> Students([FromQuery] ClinicStudentQuery query, CancellationToken ct) =>
        View(V("Students"), await profiles.StudentsAsync(query, ct));

    [HttpGet("students/{id:int}")]
    public async Task<IActionResult> Record(int id, CancellationToken ct) =>
        await profiles.RecordAsync(id, ct) is { } page ? View(V("Record"), page) : NotFoundResult("This student no longer exists.");

    [HttpGet("students/{id:int}/profile")]
    public async Task<IActionResult> ProfileForm(int id, CancellationToken ct) =>
        await profiles.ProfileFormAsync(id, ct) is { } form ? View(V("ProfileForm"), form) : NotFoundResult("This student no longer exists.");

    [HttpPost("students/{id:int}/profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(int id, HealthProfileForm form, CancellationToken ct)
    {
        form.StudentId = id;
        var result = await profiles.SaveProfileAsync(form, ct);
        if (result.Succeeded) { Toast("Health profile saved."); return Redirect(Student(id)); }
        return Invalid(result, "ProfileForm", form);
    }

    // The condition actions name the student {studentId}, not {id}: an {id} route value would fill the form's own Id (the
    // condition) — rendered into the hidden field and bound back on save — turning a new condition into an edit of condition
    // #studentId. Same addresses as before.
    [HttpGet("students/{studentId:int}/conditions/new")]
    public async Task<IActionResult> NewCondition(int studentId, CancellationToken ct) =>
        await profiles.ConditionFormAsync(studentId, null, ct) is { } form ? View(V("ConditionForm"), form) : NotFoundResult("This student no longer exists.");

    [HttpGet("students/{studentId:int}/conditions/{conditionId:int}")]
    public async Task<IActionResult> EditCondition(int studentId, int conditionId, CancellationToken ct) =>
        await profiles.ConditionFormAsync(studentId, conditionId, ct) is { } form ? View(V("ConditionForm"), form) : NotFoundResult("This condition is not available.");

    [HttpPost("students/{studentId:int}/conditions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCondition(int studentId, HealthConditionForm form, CancellationToken ct)
    {
        form.StudentId = studentId;
        var result = await profiles.SaveConditionAsync(form, ct);
        if (result.Succeeded) { Toast(form.Id is null ? "Condition recorded." : "Condition saved."); return Redirect(Student(studentId)); }
        return Invalid(result, "ConditionForm", form);
    }

    [HttpPost("conditions/{conditionId:int}/end")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndCondition(int conditionId, [FromForm] int studentId, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await profiles.EndConditionAsync(conditionId, reason, version, ct), "Condition ended.", Student(studentId));

    [HttpPost("conditions/{conditionId:int}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveShare(int conditionId, [FromForm] int studentId, [FromForm] string? version, CancellationToken ct) =>
        Done(await profiles.ApproveShareAsync(conditionId, version, ct), "Staff notice approved: staff in reach see it while the consent stays valid.", Student(studentId));

    [HttpPost("conditions/{conditionId:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawShare(int conditionId, [FromForm] int studentId, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await profiles.WithdrawShareAsync(conditionId, reason, version, ct), "Staff notice withdrawn.", Student(studentId));

    // ---------------------------------------------------------------- consents (purposes 6–7; purpose 4 read)

    [HttpGet("students/{id:int}/consents")]
    public async Task<IActionResult> Consents(int id, CancellationToken ct) =>
        await consents.StudentAsync(id, ct) is { } page ? View(V("Consents"), page) : NotFoundResult("This student no longer exists.");

    [HttpGet("students/{id:int}/consents/new")]
    public async Task<IActionResult> ConsentForm(int id, [FromQuery] ConsentPurpose purpose, CancellationToken ct) =>
        await consents.FormAsync(id, purpose, ct) is { } form ? View(V("ConsentForm"), form) : NotFoundResult("This consent cannot be recorded here.");

    [HttpPost("students/{id:int}/consents")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordConsent(int id, ClinicConsentForm form, CancellationToken ct)
    {
        form.StudentId = id;
        var result = await consents.RecordAsync(form, ct);
        if (result.Succeeded) { Toast("Consent recorded."); return Redirect(Student(id, "consents")); }
        await consents.FillOptionsAsync(form, ct);
        return Invalid(result, "ConsentForm", form);
    }

    [HttpPost("consents/{consentId:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeConsent(int consentId, [FromForm] int studentId, [FromForm] DateOnly? revokedOn, [FromForm] string? reason, CancellationToken ct) =>
        Done(await consents.RevokeAsync(consentId, revokedOn, reason, ct), "Consent revoked.", Student(studentId, "consents"));

    // ---------------------------------------------------------------- health documents (permission 55)

    [HttpGet("students/{id:int}/documents")]
    public async Task<IActionResult> Documents(int id, CancellationToken ct) =>
        await documents.StudentAsync(id, ct) is { } page ? View(V("Documents"), page) : NotFoundResult("This student no longer exists.");

    [HttpGet("documents")]
    public async Task<IActionResult> ApplicationDocuments(CancellationToken ct) =>
        View(V("ApplicationDocuments"), await documents.ApplicationFilesAsync(ct));

    /// <summary>A clinic file (encrypted store): permission 55, logged first, sent as an attachment, never cached.</summary>
    [HttpGet("files/{id:int}")]
    public async Task<IActionResult> OpenClinicFile(int id, CancellationToken ct) =>
        Attachment(await documents.OpenClinicFileAsync(id, ct));

    /// <summary>An existing Student Affairs file of a health or not-yet-assessed type, read in place: permission 55, logged.</summary>
    [HttpGet("student-documents/{id:int}")]
    public async Task<IActionResult> OpenStudentAffairsFile(int id, CancellationToken ct) =>
        Attachment(await documents.OpenStudentAffairsFileAsync(id, ct));

    private IActionResult Attachment(ClinicFileContent? file)
    {
        if (file is null) return NotFoundResult("This document is not available.");
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---------------------------------------------------------------- settings: document classification (SetupManage)

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken ct) => View(V("Settings"), await classification.PageAsync(ct));

    [HttpGet("settings/document-types/{id:int}")]
    public async Task<IActionResult> ClassifyForm(int id, CancellationToken ct) =>
        await classification.FormAsync(id, ct) is { } form ? View(V("ClassifyForm"), form) : NotFoundResult("This document type no longer exists.");

    [HttpPost("settings/document-types/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Classify(int id, ClassificationForm form, CancellationToken ct)
    {
        form.TypeId = id;
        var result = await classification.ClassifyAsync(form, ct);
        if (result.Succeeded) { Toast("Classification recorded."); return Redirect("/clinic/settings"); }
        if (form.Type is null) return NotFoundResult("This document type no longer exists.");
        return Invalid(result, "ClassifyForm", form);
    }

    // ---------------------------------------------------------------- helpers

    private IActionResult Invalid(ServiceResult result, string view, object form)
    {
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V(view), form);
    }

    private IActionResult Done(ServiceResult result, string message, string target)
    {
        if (result.Succeeded)
        {
            if (IsAjax) return AjaxSuccess(message, target);
            Toast(message);
            return Redirect(target);
        }
        var first = result.Errors.FirstOrDefault().Value ?? "This could not be saved.";
        if (IsAjax) return AjaxFailure(first);
        Toast(first, "error");
        return Redirect(target);
    }
}

/// <summary>
/// Staff notices outside the clinic (blueprint D8, §7 H): the text reveal and the printable lists. Any signed-in staff account
/// may call these; the service decides reach, approval and consent again on every call and logs before showing. Refused
/// (403) without a verified sign-in; 404 while the module is off.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.Self)]
[Route("health-notices")]
public sealed class HealthNoticesController(IHealthNoticeService notices) : AppController
{
    public const string Unavailable = "This health notice is not available.";

    [HttpPost("reveal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reveal([FromForm] int studentId, [FromForm] HealthNoticeLocation location, CancellationToken ct)
    {
        StaffNoticeReveal? reveal;
        try { reveal = await notices.RevealAsync(studentId, location, ct); }
        catch (Exception ex) when (ex is Microsoft.EntityFrameworkCore.DbUpdateException or Services.Erp.PendingChangesException)
        {
            return AjaxFailure(Unavailable, StatusCodes.Status503ServiceUnavailable);   // rule 7: not logged, so not shown
        }
        if (reveal is null) return AjaxFailure(Unavailable, StatusCodes.Status404NotFound);
        return Json(new
        {
            success = true,
            student = reveal.StudentName,
            notices = reveal.Notices.Select(n => new { notice = n.Notice, action = n.Action, severity = n.SeverityLabel, epinephrine = n.RequiresEpinephrine }),
        });
    }

    [HttpGet("print/class/{classId:int}")]
    public async Task<IActionResult> PrintClass(int classId, CancellationToken ct) =>
        await notices.PrintClassAsync(classId, ct) is { } print ? View("~/Views/HealthClinic/NoticePrint.cshtml", print) : NotFoundResult(Unavailable);

    [HttpGet("print/student/{studentId:int}")]
    public async Task<IActionResult> PrintStudent(int studentId, [FromQuery] HealthNoticeLocation location, CancellationToken ct) =>
        await notices.PrintStudentAsync(studentId, location, ct) is { } print ? View("~/Views/HealthClinic/NoticePrint.cshtml", print) : NotFoundResult(Unavailable);
}

/// <summary>
/// The admission health upload (blueprint O12): POST only, outside the clinic navigation, for holders of the write-only
/// permission 56 with admission access to the application. Nothing here opens or lists a clinic file.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.StudentAffairs)]
[Route("student-affairs/admissions")]
public sealed class AdmissionHealthUploadController(IAdmissionHealthUploadService uploads) : AppController
{
    [HttpPost("{id:int}/health-documents")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, [FromForm] int typeId, IFormFile? file, [FromForm] string? note, CancellationToken ct)
    {
        var result = await uploads.UploadAsync(id, typeId, file, note, ct);
        var target = $"/student-affairs/admissions/{id}";
        if (result.Succeeded)
        {
            if (IsAjax) return AjaxSuccess("Health document uploaded to protected clinic storage.", target);
            Toast("Health document uploaded to protected clinic storage.");
            return Redirect(target);
        }
        var first = result.Errors.FirstOrDefault().Value ?? "The document could not be uploaded.";
        if (IsAjax) return AjaxFailure(first);
        Toast(first, "error");
        return Redirect(target);
    }
}
