using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>Shared helpers of the Phase 2 clinic pages (every rule is enforced again in the services).</summary>
public abstract class ClinicDayControllerBase : AppController
{
    protected static string V(string name) => $"~/Views/HealthClinic/Day/{name}.cshtml";

    protected IActionResult Done(ServiceResult result, string message, string target, string? failTarget = null)
    {
        if (result.Succeeded)
        {
            if (IsAjax) return AjaxSuccess(message, target);
            Toast(message);
            return Redirect(target);
        }
        var first = result.Errors.FirstOrDefault().Value ?? "This could not be saved.";
        if (IsAjax) return AjaxFailure(first, StatusCodes.Status422UnprocessableEntity);
        Toast(first, "error");
        return Redirect(failTarget ?? target);
    }

    protected IActionResult Invalid(string view, object model, ServiceResult result)
    {
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V(view), model);
    }
}

/// <summary>
/// Health &amp; Clinic Phase 2, the clinic day: dashboard, reception queue, urgency, emergency, nurse assessment and doctor
/// consultation.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicDayController(IClinicQueueService queue, IClinicCareService care) : ClinicDayControllerBase
{
    private static string Visit(int id) => $"/clinic/visits/{id}";

    [HttpGet("today")]
    public async Task<IActionResult> Today(CancellationToken ct)
    {
        var page = await queue.DashboardAsync(ct);
        return IsAjax ? PartialView(V("_Today"), page) : View(V("Today"), page);
    }

    [HttpGet("queue")]
    public async Task<IActionResult> Queue(CancellationToken ct)
    {
        var page = await queue.QueueAsync(ct);
        return IsAjax ? PartialView(V("_Queue"), page) : View(V("Queue"), page);
    }

    [HttpPost("visits/{id:int}/stage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stage(int id, [FromForm] ClinicVisitStage stage, [FromForm] string? reason, [FromForm] string? version, [FromForm] string? back, CancellationToken ct) =>
        Done(await queue.SetStageAsync(id, stage, reason, version, ct), "Queue step updated.", Back(back, "/clinic/queue"));

    [HttpPost("visits/{id:int}/urgency")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Urgency(int id, [FromForm] ClinicUrgency urgency, [FromForm] string? reason, [FromForm] string? version, [FromForm] string? back, CancellationToken ct) =>
        Done(await queue.SetUrgencyAsync(id, urgency, reason, version, ct), "Urgency updated.", Back(back, "/clinic/queue"));

    [HttpPost("visits/{id:int}/assign")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, [FromForm] int? nurseId, [FromForm] int? doctorId, [FromForm] string? version, [FromForm] string? back, CancellationToken ct) =>
        Done(await queue.AssignAsync(id, nurseId, doctorId, version, ct), "Assignment saved.", Back(back, "/clinic/queue"));

    // ---------------------------------------------------------------- emergency

    [HttpGet("visits/{id:int}/emergency")]
    public async Task<IActionResult> Emergency(int id, CancellationToken ct) =>
        await queue.EmergencyAsync(id, ct) is { } page ? View(V("Emergency"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/emergency")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Declare(int id, [FromForm] int? responsibleId, [FromForm] string? reason, CancellationToken ct) =>
        Done(await queue.DeclareEmergencyAsync(id, responsibleId, reason, ct), "Emergency declared. Call emergency services without waiting for anything in THRYD.", $"{Visit(id)}/emergency");

    [HttpPost("visits/{id:int}/emergency/actions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmergencyAction(int id, [FromForm] EmergencyActionKind kind, [FromForm] string? note, CancellationToken ct) =>
        Done(await queue.AddEmergencyActionAsync(id, kind, note, ct), "Action recorded.", $"{Visit(id)}/emergency");

    [HttpPost("visits/{id:int}/emergency/basis")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmergencyBasis(int id, [FromForm] string? reason, CancellationToken ct) =>
        Done(await queue.RecordEmergencyBasisAsync(id, reason, ct), "Emergency basis recorded: clinical care can be recorded for this visit.", $"{Visit(id)}/emergency");

    [HttpPost("visits/{id:int}/emergency/close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseEmergency(int id, [FromForm] string? review, CancellationToken ct) =>
        Done(await queue.CloseEmergencyAsync(id, review, ct), "Emergency closed with its review.", $"{Visit(id)}/emergency");

    // ---------------------------------------------------------------- nurse assessment

    [HttpGet("visits/{id:int}/assessment")]
    public async Task<IActionResult> Assessment(int id, CancellationToken ct) =>
        await care.AssessmentAsync(id, null, null, ct) is { } page ? View(V("Assessment"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/assessment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAssessment(int id, AssessmentForm form, CancellationToken ct)
    {
        var (result, warnings) = await care.RecordAssessmentAsync(id, form, ct);
        if (result.Succeeded) { Toast("Assessment recorded."); return Redirect($"{Visit(id)}/assessment"); }
        if (await care.AssessmentAsync(id, form, warnings, ct) is not { } page) return NotFoundResult("This visit no longer exists.");
        return Invalid("Assessment", page, result);
    }

    // ---------------------------------------------------------------- doctor consultation

    [HttpGet("visits/{id:int}/consultation")]
    public async Task<IActionResult> Consultation(int id, CancellationToken ct) =>
        await care.ConsultationAsync(id, null, ct) is { } page ? View(V("Consultation"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/consultation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveConsultation(int id, ConsultationForm form, [FromForm] string? intent, CancellationToken ct)
    {
        var result = intent switch
        {
            "amend" => await care.AmendConsultationAsync(id, form, ct),
            "finalize" => await care.SaveConsultationAsync(id, form, true, ct),
            _ => await care.SaveConsultationAsync(id, form, false, ct),
        };
        if (result.Succeeded)
        {
            Toast(intent switch { "amend" => "Amendment saved as a new revision.", "finalize" => "Consultation finalized.", _ => "Draft saved." });
            return Redirect($"{Visit(id)}/consultation");
        }
        if (await care.ConsultationAsync(id, form, ct) is not { } page) return NotFoundResult("This visit no longer exists.");
        return Invalid("Consultation", page, result);
    }

    private static string Back(string? back, string fallback) =>
        back is { Length: > 1 } b && b.StartsWith("/clinic", StringComparison.Ordinal) && !b.StartsWith("//", StringComparison.Ordinal) ? b : fallback;
}

/// <summary>Health &amp; Clinic Phase 2: visit medication (orders, doses, reactions) and the clinic's own medicine stock.</summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicDayMedicationController(IClinicVisitMedicationService meds, IClinicStockService stock) : ClinicDayControllerBase
{
    private static string Page(int id) => $"/clinic/visits/{id}/medication";

    [HttpGet("visits/{id:int}/medication")]
    public async Task<IActionResult> Medication(int id, CancellationToken ct) =>
        await meds.PageAsync(id, null, null, ct) is { } page ? View(V("Medication"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/medication/orders")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Order(int id, VisitOrderForm form, CancellationToken ct)
    {
        var (result, warnings) = await meds.OrderAsync(id, form, ct);
        if (result.Succeeded)
        {
            Toast(warnings.Count > 0 ? $"Order saved. {string.Join(" ", warnings)}" : "Order saved.");
            return Redirect(Page(id));
        }
        if (await meds.PageAsync(id, form, warnings, ct) is not { } page) return NotFoundResult("This visit no longer exists.");
        return Invalid("Medication", page, result);
    }

    [HttpPost("visits/{id:int}/medication/orders/{orderId:int}/end")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndOrder(int id, int orderId, [FromForm] ClinicOrderStatus status, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await meds.EndOrderAsync(orderId, status, reason, version, ct), status == ClinicOrderStatus.Completed ? "Order completed." : "Order cancelled.", Page(id));

    [HttpPost("visits/{id:int}/medication/doses")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Give(int id, VisitDoseForm form, CancellationToken ct) =>
        Done(await meds.GiveAsync(id, form, ct), "Dose recorded.", Page(id));

    [HttpPost("visits/{id:int}/medication/reactions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reaction(int id, ReactionForm form, CancellationToken ct) =>
        Done(await meds.ReactionAsync(id, form, ct), "Adverse reaction recorded and escalated. A follow-up was created.", Page(id));

    // ---------------------------------------------------------------- stock

    [HttpGet("stock")]
    public async Task<IActionResult> Stock(CancellationToken ct) => View(V("Stock"), await stock.PageAsync(null, ct));

    [HttpPost("stock/receipts")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(StockReceiptForm form, CancellationToken ct)
    {
        var result = await stock.ReceiveAsync(form, ct);
        if (result.Succeeded) { Toast("Stock received."); return Redirect("/clinic/stock"); }
        return Invalid("Stock", await stock.PageAsync(form, ct), result);
    }

    [HttpPost("stock/batches/{batchId:int}/adjust")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(int batchId, [FromForm] StockTransactionKind kind, [FromForm] decimal? quantity, [FromForm] string? reason, CancellationToken ct) =>
        Done(await stock.AdjustAsync(batchId, kind, quantity, reason, ct), "Stock movement recorded.", "/clinic/stock");

    [HttpPost("stock/batches/{batchId:int}/count")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Count(int batchId, [FromForm] decimal? counted, [FromForm] string? reason, CancellationToken ct) =>
        Done(await stock.ReconcileAsync(batchId, counted, reason, ct), "Count recorded.", "/clinic/stock");

    [HttpPost("stock/movements/{moveId:long}/reverse")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reverse(long moveId, [FromForm] string? reason, CancellationToken ct) =>
        Done(await stock.ReverseAsync(moveId, reason, ct), "Movement reversed.", "/clinic/stock");

    [HttpPost("stock/interactions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddInteraction([FromForm] string? a, [FromForm] string? b, [FromForm] string? note, CancellationToken ct) =>
        Done(await stock.AddInteractionAsync(a, b, note, ct), "Interaction pair listed.", "/clinic/stock#interactions");

    [HttpPost("stock/interactions/{pairId:int}/active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InteractionActive(int pairId, [FromForm] bool active, CancellationToken ct) =>
        Done(await stock.SetInteractionActiveAsync(pairId, active, ct), active ? "Pair re-activated." : "Pair deactivated.", "/clinic/stock#interactions");
}

/// <summary>Health &amp; Clinic Phase 2: observation beds, discharge (class, guardian, hospital), follow-ups and medical photos.</summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicDayDischargeController(IClinicObservationService observation, IClinicDischargeService discharge, IClinicFollowUpService followUps,
    IClinicPhotoService photos, IClinicSetupService setup) : ClinicDayControllerBase
{
    private static string Discharge(int id) => $"/clinic/visits/{id}/discharge";

    [HttpGet("observation")]
    public async Task<IActionResult> Observation([FromQuery] int? visitId, CancellationToken ct)
    {
        var page = await observation.PageAsync(visitId, ct);
        return IsAjax ? PartialView(V("_Observation"), page) : View(V("Observation"), page);
    }

    [HttpPost("observation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start([FromForm] int visitId, [FromForm] int bedId, [FromForm] int? interval, [FromForm] int? responsibleId, CancellationToken ct) =>
        Done(await observation.StartAsync(visitId, bedId, interval, responsibleId, ct), "Observation started.", "/clinic/observation");

    [HttpPost("observation/{sessionId:int}/readings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reading(int sessionId, ObservationReadingForm form, CancellationToken ct) =>
        Done(await observation.ReadingAsync(sessionId, form, ct), "Reading recorded.", "/clinic/observation");

    [HttpPost("observation/{sessionId:int}/end")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> End(int sessionId, [FromForm] ObservationDecision decision, [FromForm] string? note, [FromForm] string? version, CancellationToken ct) =>
        Done(await observation.EndAsync(sessionId, decision, note, version, ct), "Observation ended. The bed is marked for cleaning.", "/clinic/observation");

    [HttpPost("beds/{bedId:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BedStatus(int bedId, [FromForm] ClinicBedStatus status, [FromForm] string? notes, [FromForm] string? version, [FromForm] string? back, CancellationToken ct) =>
        Done(await setup.SetBedStatusAsync(bedId, status, notes, version, ct), "Bed status updated.", back == "setup" ? "/clinic/setup#beds" : "/clinic/observation");

    // ---------------------------------------------------------------- discharge

    [HttpGet("visits/{id:int}/discharge")]
    public async Task<IActionResult> DischargePage(int id, CancellationToken ct) =>
        await discharge.PageAsync(id, ct) is { } page ? View(V("Discharge"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/discharge/class")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnToClass(int id, ReturnForm form, CancellationToken ct) =>
        Done(await discharge.ReturnToClassAsync(id, form, ct), "Returned to class: the visit is closed.", $"/clinic/visits/{id}", Discharge(id));

    [HttpPost("visits/{id:int}/discharge/collection")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Collection(int id, CollectionForm form, [FromForm] string? step, CancellationToken ct)
    {
        var result = step switch
        {
            "call" => await discharge.RecordCallAsync(id, form, ct),
            "pickup" => await discharge.RequestPickupAsync(id, form, ct),
            "arrived" => await discharge.RecordArrivalAsync(id, form, ct),
            _ => await discharge.StartCollectionAsync(id, form, ct),
        };
        return Done(result, step switch
        {
            "call" => "Guardian call recorded.",
            "pickup" => "Early-dismissal request sent to Student Affairs. The student stays in the clinic until released at the gate.",
            "arrived" => "Collector arrival recorded.",
            _ => "Guardian collection started.",
        }, Discharge(id));
    }

    [HttpPost("visits/{id:int}/discharge/referral")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Refer(int id, ReferralForm form, CancellationToken ct) =>
        Done(await discharge.ReferAsync(id, form, ct), "Hospital referral recorded (not departed yet). Guardians are being notified.", Discharge(id));

    [HttpPost("referrals/{referralId:int}/departed")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Departed(int referralId, [FromForm] int visitId, [FromForm] string? version, CancellationToken ct) =>
        Done(await discharge.ConfirmDepartureAsync(referralId, version, ct), "Departure confirmed: the visit is closed.", Discharge(visitId));

    [HttpPost("referrals/{referralId:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelReferral(int referralId, [FromForm] int visitId, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await discharge.CancelReferralAsync(referralId, reason, version, ct), "Referral cancelled.", Discharge(visitId));

    [HttpGet("visits/{id:int}/referral/print")]
    public async Task<IActionResult> ReferralPrint(int id, CancellationToken ct) =>
        await discharge.ReferralPrintAsync(id, ct) is { } page ? View(V("ReferralPrint"), page) : NotFoundResult("No referral to print for this visit.");

    // ---------------------------------------------------------------- follow-ups

    [HttpGet("follow-ups")]
    public async Task<IActionResult> FollowUps([FromQuery] bool all, CancellationToken ct)
    {
        ViewData["All"] = all;
        return View(V("FollowUps"), await followUps.ListAsync(!all, ct));
    }

    [HttpPost("follow-ups/{fid:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteFollowUp(int fid, [FromForm] FollowUpStatus status, [FromForm] string? outcome, [FromForm] string? version, CancellationToken ct) =>
        Done(await followUps.CompleteAsync(fid, status, outcome, version, ct), "Follow-up updated.", "/clinic/follow-ups");

    // ---------------------------------------------------------------- medical photos

    [HttpGet("visits/{id:int}/photos")]
    public async Task<IActionResult> Photos(int id, CancellationToken ct) =>
        await photos.PageAsync(id, ct) is { } page ? View(V("Photos"), page) : NotFoundResult("This visit no longer exists.");

    [HttpPost("visits/{id:int}/photos")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, PhotoUploadForm form, IFormFile? file, CancellationToken ct) =>
        Done(await photos.UploadAsync(id, form, file, ct), "Photo saved (encrypted, location and camera data removed).", $"/clinic/visits/{id}/photos");

    [HttpGet("photos/{pid:int}")]
    public async Task<IActionResult> Photo(int pid, [FromQuery] bool download, CancellationToken ct)
    {
        if (await photos.OpenAsync(pid, download, ct) is not { } f) return NotFound();
        // Never cached, never public: each view goes through the permission check and the access log.
        Response.Headers.CacheControl = "no-store, private";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return download ? File(f.Content, f.ContentType, f.FileName) : File(f.Content, f.ContentType);
    }

    [HttpPost("photos/{pid:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto(int pid, [FromForm] int visitId, [FromForm] string? reason, CancellationToken ct) =>
        Done(await photos.RemoveAsync(pid, reason, ct), "Photo removed.", $"/clinic/visits/{visitId}/photos");

    [HttpPost("photos/{pid:int}/hold")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(int pid, [FromForm] int visitId, [FromForm] bool hold, [FromForm] string? reason, CancellationToken ct) =>
        Done(await photos.SetLegalHoldAsync(pid, hold, reason, ct), hold ? "Legal hold set." : "Legal hold released.", $"/clinic/visits/{visitId}/photos");

    [HttpPost("photos/destroy-expired")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DestroyExpired(CancellationToken ct)
    {
        var n = await photos.DestroyExpiredAsync(ct);
        Toast(n == 0 ? "No photo is past its retention period." : $"{n} photo file(s) past retention securely deleted.");
        return Redirect("/clinic/setup#photos");
    }
}

/// <summary>Health &amp; Clinic Phase 2: clinic setup, staff and duty, guardian notifications, student history and the register.</summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicDayAdminController(IClinicSetupService setup, IClinicStaffService staff, IClinicNotificationService notifications,
    IClinicHistoryService history, IClinicRegisterService register) : ClinicDayControllerBase
{
    // ---------------------------------------------------------------- facilities & setup

    [HttpGet("setup")]
    public async Task<IActionResult> Setup(CancellationToken ct)
    {
        ViewData["Templates"] = await TemplatesOrNullAsync(ct);
        return View(V("Setup"), await setup.PageAsync(null, ct));
    }

    private async Task<IReadOnlyList<TemplateRow>?> TemplatesOrNullAsync(CancellationToken ct)
    {
        try { return await notifications.TemplatesAsync(ct); }
        catch (SchoolManagement.Web.Services.Erp.ModuleAccessDeniedException) { return null; }
    }

    [HttpPost("setup/profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(ClinicProfileForm form, CancellationToken ct)
    {
        var result = await setup.SaveProfileAsync(form, ct);
        if (result.Succeeded) { Toast("Clinic profile saved."); return Redirect("/clinic/setup"); }
        ViewData["Templates"] = await TemplatesOrNullAsync(ct);
        return Invalid("Setup", await setup.PageAsync(form, ct), result);
    }

    [HttpPost("setup/alerts")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAlerts(CancellationToken ct)
    {
        var values = Request.Form.Where(f => f.Key.StartsWith("alert.", StringComparison.Ordinal)).ToDictionary(f => f.Key[6..], f => (string?)f.Value.ToString());
        return Done(await setup.SaveAlertRangesAsync(values, ct), "Alert ranges saved.", "/clinic/setup#alerts");
    }

    [HttpPost("setup/facilities")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFacility(ClinicFacilityForm form, CancellationToken ct) =>
        Done(await setup.SaveFacilityAsync(form, ct), "Facility saved.", "/clinic/setup#facilities");

    [HttpPost("setup/facilities/{fid:int}/archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveFacility(int fid, CancellationToken ct) =>
        Done(await setup.ArchiveFacilityAsync(fid, ct), "Facility archived.", "/clinic/setup#facilities");

    [HttpPost("setup/beds")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBed([FromForm] string? label, [FromForm] string? notes, CancellationToken ct) =>
        Done(await setup.AddBedAsync(label, notes, ct), "Bed added.", "/clinic/setup#beds");

    [HttpPost("setup/beds/{bedId:int}/archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveBed(int bedId, CancellationToken ct) =>
        Done(await setup.ArchiveBedAsync(bedId, ct), "Bed archived.", "/clinic/setup#beds");

    [HttpPost("setup/templates")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTemplate([FromForm] ClinicNotificationEvent ev, [FromForm] string language, [FromForm] string? body, CancellationToken ct) =>
        Done(await notifications.SaveTemplateAsync(ev, language, body, ct), "Message template saved.", "/clinic/setup#templates");

    // ---------------------------------------------------------------- staff & duty

    [HttpGet("staff")]
    public async Task<IActionResult> Staff([FromQuery] DateOnly? date, CancellationToken ct) => View(V("Staff"), await staff.PageAsync(date, null, ct));

    [HttpPost("staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStaff(ClinicStaffForm form, CancellationToken ct)
    {
        var result = await staff.SaveProfileAsync(form, ct);
        if (result.Succeeded) { Toast("Clinic staff profile saved."); return Redirect("/clinic/staff"); }
        return Invalid("Staff", await staff.PageAsync(null, form, ct), result);
    }

    [HttpPost("staff/{pid:int}/verify")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int pid, [FromForm] CredentialVerification decision, [FromForm] string? note, [FromForm] string? version, CancellationToken ct) =>
        Done(await staff.VerifyAsync(pid, decision, note, version, ct), "Credential check recorded.", "/clinic/staff");

    [HttpPost("staff/shifts")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddShift(ClinicShiftForm form, CancellationToken ct) =>
        Done(await staff.AddShiftAsync(form, ct), "Shift planned.", $"/clinic/staff?date={form.Date:yyyy-MM-dd}");

    [HttpPost("staff/shifts/{sid:int}/absent")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Absent(int sid, [FromForm] string? reason, [FromForm] int? replacementId, CancellationToken ct) =>
        Done(await staff.MarkAbsentAsync(sid, reason, replacementId, ct), "Absence recorded.", "/clinic/staff");

    [HttpPost("staff/shifts/{sid:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelShift(int sid, [FromForm] string? reason, CancellationToken ct) =>
        Done(await staff.CancelShiftAsync(sid, reason, ct), "Shift cancelled.", "/clinic/staff");

    [HttpPost("staff/check-in")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn([FromForm] int? shiftId, CancellationToken ct) =>
        Done(await staff.CheckInAsync(shiftId, ct), "Checked in: on duty.", "/clinic/staff");

    [HttpPost("staff/shifts/{sid:int}/check-out")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int sid, CancellationToken ct) =>
        Done(await staff.CheckOutAsync(sid, ct), "Checked out.", "/clinic/staff");

    // ---------------------------------------------------------------- guardian notifications

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications([FromQuery] string? filter, [FromQuery] int? visitId, CancellationToken ct) =>
        View(V("Notifications"), await notifications.PageAsync(filter, visitId, ct));

    [HttpPost("visits/{id:int}/notify")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Notify(int id, [FromForm] ClinicNotificationEvent ev, [FromForm] int? guardianId, CancellationToken ct) =>
        Done(await notifications.SendAsync(id, ev, guardianId, ct), "Guardian message prepared. Its delivery state shows on Notifications.", $"/clinic/notifications?visitId={id}");

    [HttpPost("notifications/{nid:int}/retry")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(int nid, CancellationToken ct) =>
        Done(await notifications.RetryAsync(nid, ct), "Delivery tried again.", "/clinic/notifications");

    [HttpPost("notifications/{nid:int}/manual")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manual(int nid, ManualContactForm form, CancellationToken ct) =>
        Done(await notifications.ManualContactAsync(nid, form, ct), "Manual contact recorded.", "/clinic/notifications");

    [HttpPost("notifications/{nid:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelNotification(int nid, [FromForm] string? reason, CancellationToken ct) =>
        Done(await notifications.CancelAsync(nid, reason, ct), "Notification cancelled.", "/clinic/notifications");

    // ---------------------------------------------------------------- history and register

    [HttpGet("students/{id:int}/history")]
    public async Task<IActionResult> History(int id, CancellationToken ct) =>
        await history.StudentAsync(id, ct) is { } page ? View(V("History"), page) : NotFoundResult("This student no longer exists.");

    [HttpGet("register")]
    public async Task<IActionResult> Register([FromQuery] RegisterQuery query, CancellationToken ct) => View(V("Register"), await register.RegisterAsync(query, ct));

    [HttpGet("register/export")]
    public async Task<IActionResult> Export([FromQuery] RegisterQuery query, CancellationToken ct)
    {
        var (content, name) = await register.ExportAsync(query, ct);
        Response.Headers.CacheControl = "no-store, private";
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }
}
