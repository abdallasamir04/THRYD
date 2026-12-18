using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Health &amp; Clinic, Phase 1c (clinic pages): the "Currently in clinic" board, visits (check-in, the consent-gated clinical
/// part, vital signs, guardian contact, send home, return to class, close, void, correction) and the clinic's operational
/// settings. Every action is checked again in its service (permission, consent, logging); the gate refuses unverified requests
/// and answers 404 while the module is off.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicVisitsController(IClinicVisitService visits, IClinicSettingsService settings) : AppController
{
    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";
    private static string Visit(int id) => $"/clinic/visits/{id}";

    // ---------------------------------------------------------------- board

    [HttpGet("board")]
    public async Task<IActionResult> Board([FromQuery] string? q, CancellationToken ct)
    {
        var page = await visits.BoardAsync(q, ct);
        // The page refreshes the board part in place (every refresh is logged like a page view).
        return IsAjax ? PartialView(V("_Board"), page) : View(V("Board"), page);
    }

    // ---------------------------------------------------------------- visits

    [HttpGet("visits")]
    public async Task<IActionResult> Visits([FromQuery] VisitQuery query, CancellationToken ct) => View(V("Visits"), await visits.ListAsync(query, ct));

    [HttpGet("visits/new")]
    public async Task<IActionResult> CheckIn([FromQuery] int? studentId, [FromQuery] int? movementId, [FromQuery] string? q, [FromQuery] int? classId, CancellationToken ct) =>
        View(V("CheckIn"), await visits.CheckInPageAsync(studentId, movementId, q, classId, null, ct));

    [HttpPost("visits")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCheckIn(CheckInForm form, CancellationToken ct)
    {
        var result = await visits.CheckInAsync(form, ct);
        if (result.Succeeded) { Toast("Student checked in to the clinic."); return Redirect(Visit(result.EntityId!.Value)); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("CheckIn"), await visits.CheckInPageAsync(form.StudentId, form.MovementId, null, null, form, ct));
    }

    [HttpGet("visits/{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        await visits.GetAsync(id, ct) is { } page ? View(V("Visit"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/clinical")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClinical(int id, ClinicalForm form, CancellationToken ct)
    {
        var result = await visits.SaveClinicalAsync(id, form, ct);
        if (result.Succeeded) { Toast("Visit details saved."); return Redirect(Visit(id)); }
        // Shown again with what was typed, so nothing is lost on a validation error.
        if (await visits.GetAsync(id, ct) is not { } page) return NotFoundResult("This visit no longer exists.");
        AddErrors(result);
        ViewData["ClinicalForm"] = form;
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("Visit"), page);
    }

    [HttpPost("visits/{id:int}/vitals")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVitals(int id, VitalsForm form, CancellationToken ct)
    {
        var result = await visits.AddVitalsAsync(id, form, ct);
        if (result.Succeeded) { Toast("Vital signs recorded."); return Redirect(Visit(id)); }
        if (await visits.GetAsync(id, ct) is not { } page) return NotFoundResult("This visit no longer exists.");
        AddErrors(result);
        ViewData["VitalsForm"] = form;
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("Visit"), page);
    }

    [HttpPost("vitals/{vitalsId:int}/strike")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StrikeVitals(int vitalsId, [FromForm] int visitId, [FromForm] string? reason, CancellationToken ct) =>
        Done(await visits.StrikeVitalsAsync(vitalsId, reason, ct), "Vital signs struck out.", Visit(visitId));

    [HttpPost("visits/{id:int}/move")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, [FromForm] ClinicVisitStatus status, [FromForm] ClinicVisitLocation location, [FromForm] string? version, CancellationToken ct) =>
        Done(await visits.MoveAsync(id, status, location, version, ct), "Saved.", Visit(id));

    [HttpPost("visits/{id:int}/guardian-contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardianContact(int id, GuardianContactForm form, CancellationToken ct) =>
        Done(await visits.RecordGuardianContactAsync(id, form, ct), "Guardian contact recorded.", Visit(id));

    [HttpPost("visits/{id:int}/send-home")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendHome(int id, [FromForm] int? pickupGuardianId, [FromForm] string? version, CancellationToken ct) =>
        Done(await visits.SendHomeAsync(id, pickupGuardianId, version, ct),
            "Early-dismissal request sent to Student Affairs. The student stays in the clinic until released to the guardian.", Visit(id));

    [HttpPost("visits/{id:int}/return")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmReturn(int id, CancellationToken ct) =>
        Done(await visits.ConfirmReturnAsync(id, ct), "Return to class confirmed on the Floor Management movement.", Visit(id));

    [HttpPost("visits/{id:int}/close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, CloseVisitForm form, CancellationToken ct) =>
        Done(await visits.CloseAsync(id, form, ct), "Visit closed.", Visit(id));

    [HttpPost("visits/{id:int}/void")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Void(int id, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await visits.VoidAsync(id, reason, version, ct), "Visit voided.", Visit(id));

    // ---------------------------------------------------------------- operational settings (SetupManage)

    [HttpGet("settings/clinic")]
    public async Task<IActionResult> ClinicSettings(CancellationToken ct) => View(V("ClinicSettings"), await settings.PageAsync(null, ct));

    [HttpPost("settings/clinic")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClinicSettings(ClinicSettingsForm form, CancellationToken ct)
    {
        var result = await settings.SaveAsync(form, ct);
        if (result.Succeeded) { Toast("Clinic settings saved."); return Redirect("/clinic/settings/clinic"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("ClinicSettings"), await settings.PageAsync(form, ct));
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
