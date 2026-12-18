using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Health &amp; Clinic, Phase 1f (owner control, 15 Dec 2026): Settings → Workflows (O6 excuses, controlled medicines, catalogue
/// rule, feature switches, overview notices, board refresh), Settings → Medicine catalogue, Settings → Readiness and removing a
/// wrong incident link (the Super Admin's former self-grants were replaced on 16 Dec 2026 by automatic Super Admin access). Every action is checked again in its
/// service; the gate refuses unverified requests and answers 404 while the module is off.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicOwnerController(IClinicWorkflowSettingsService workflow, IClinicMedicineCatalog medicines, IClinicReadinessService readiness,
    IClinicInjuryService injuries) : AppController
{
    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";

    // ---------------------------------------------------------------- workflows (SetupManage)

    [HttpGet("settings/workflows")]
    public async Task<IActionResult> Workflows(CancellationToken ct) => View(V("Workflows"), await workflow.PageAsync(null, ct));

    [HttpPost("settings/workflows")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveWorkflows(ClinicWorkflowForm form, CancellationToken ct)
    {
        var result = await workflow.SaveAsync(form, ct);
        if (result.Succeeded) { Toast("Workflow settings saved."); return Redirect("/clinic/settings/workflows"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("Workflows"), await workflow.PageAsync(form, ct));
    }

    // ---------------------------------------------------------------- medicine catalogue

    [HttpGet("settings/medicines")]
    public async Task<IActionResult> Medicines([FromQuery] int? edit, CancellationToken ct) => View(V("Medicines"), await medicines.PageAsync(null, edit, ct));

    [HttpPost("settings/medicines")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMedicine(ClinicMedicineForm medicine, CancellationToken ct)
    {
        // Named "medicine": ClinicMedicineForm has a property called Form (the dosage form), which a parameter named "form" would shadow.
        var result = await medicines.SaveAsync(medicine, ct);
        if (result.Succeeded) { Toast(medicine.Id is null ? "Medicine added." : "Medicine saved."); return Redirect("/clinic/settings/medicines"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("Medicines"), await medicines.PageAsync(medicine, null, ct));
    }

    [HttpPost("settings/medicines/{id:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMedicineActive(int id, [FromForm] bool active, CancellationToken ct) =>
        Done(await medicines.SetActiveAsync(id, active, ct), active ? "Medicine reactivated." : "Medicine deactivated.", "/clinic/settings/medicines");

    // ---------------------------------------------------------------- readiness (SetupManage; read-only)

    [HttpGet("settings/readiness")]
    public async Task<IActionResult> Readiness(CancellationToken ct) => View(V("Readiness"), await readiness.PageAsync(ct));

    // ---------------------------------------------------------------- injury ↔ incident (O9): remove a wrong link (InjuriesReview)

    [HttpPost("injuries/{id:int}/incident/unlink")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlinkIncident(int id, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await injuries.UnlinkIncidentAsync(id, reason, version, ct), "Incident link removed.", $"/clinic/injuries/{id}");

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
