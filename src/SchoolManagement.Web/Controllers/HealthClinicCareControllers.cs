using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>A "choose a student" step shared by the Phase 1d pages.</summary>
public sealed class ClinicPickPage
{
    public required string Title { get; init; }
    public required string Tab { get; init; }
    public required string Action { get; init; }
    public required string Target { get; init; }
    public required IReadOnlyList<ClinicSearchRow> Results { get; init; }
    public string? Term { get; init; }
}

/// <summary>
/// Health &amp; Clinic, Phase 1d (clinic pages): medication (orders, standing orders, the administration record, error reports),
/// injury reports and sick-leave certificates. Every action is checked again in its service (permission, consent, logging);
/// the gate refuses unverified requests and answers 404 while the module is off.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicCareController(IClinicMedicationService medications, IClinicInjuryService injuries, IClinicSickLeaveService sickLeave,
    IClinicAccess clinic, SchoolDbContext db, IStudentPhotoStore photos) : AppController
{
    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";

    // ---------------------------------------------------------------- choose a student

    private static readonly Dictionary<string, (string Title, string Tab, string Target, ClinicPermission[] Needs)> Picks = new()
    {
        ["medication"] = ("New medication order", "medications", "/clinic/medications/orders/new?studentId=", [ClinicPermission.MedicationsAdminister, ClinicPermission.MedicationsAuthorize]),
        ["error"] = ("Report a medication error", "medications", "/clinic/medications/errors/new?studentId=", [ClinicPermission.MedicationErrorsReport]),
        ["injury"] = ("New injury report", "injuries", "/clinic/injuries/new?studentId=", [ClinicPermission.InjuriesReport]),
        ["sick-leave"] = ("Receive a sick-leave certificate", "sick-leave", "/clinic/sick-leave/new?studentId=", [ClinicPermission.SickLeaveReceive]),
    };

    [HttpGet("pick/{kind}")]
    public async Task<IActionResult> Pick(string kind, [FromQuery] string? q, [FromQuery] int? standingOrderId, CancellationToken ct)
    {
        if (kind == "standing" && standingOrderId is { } so)
        {
            await clinic.EnsureAsync(ClinicPermission.MedicationsAdminister, ct);
            return View(V("PickStudent"), new ClinicPickPage
            {
                Title = "Give a dose under a standing order", Tab = "medications", Action = $"/clinic/pick/standing?standingOrderId={so}",
                Target = $"/clinic/medications/standing/{so}/give?studentId=", Results = await ClinicStudentSearch.SearchAsync(db, q, ct), Term = q,
            });
        }
        if (!Picks.TryGetValue(kind, out var p)) return NotFoundResult("This page does not exist.");
        await clinic.EnsureAnyAsync(ct, p.Needs);
        return View(V("PickStudent"), new ClinicPickPage
        {
            Title = p.Title, Tab = p.Tab, Action = $"/clinic/pick/{kind}", Target = p.Target, Results = await ClinicStudentSearch.SearchAsync(db, q, ct), Term = q,
        });
    }

    /// <summary>The student's photo for the right-student check before a dose (no-store, from the clinic gate).</summary>
    [HttpGet("students/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        // The identity photo (not a medical photo): for the medicine check, and for reception and the queue (right student).
        await clinic.EnsureAnyAsync(ct, ClinicPermission.MedicationsAdminister, ClinicPermission.QueueManage, ClinicPermission.VisitsLog, ClinicPermission.BoardView);
        if (photos.Find(id) is not { } photo) return NotFound();
        return PhysicalFile(photo.Path, photo.ContentType);
    }

    // ---------------------------------------------------------------- medication

    [HttpGet("medications")]
    public async Task<IActionResult> Medications(CancellationToken ct) => View(V("Medications"), await medications.PageAsync(ct));

    [HttpGet("medications/orders/new")]
    public async Task<IActionResult> NewOrder([FromQuery] int? studentId, CancellationToken ct)
    {
        if (studentId is not { } sid) return Redirect("/clinic/pick/medication");
        return await medications.NewOrderAsync(sid, null, ct) is { } page ? View(V("MedicationOrderForm"), page) : NotFoundResult("This student no longer exists.");
    }

    [HttpPost("medications/orders")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(34 * 1024 * 1024)]
    public async Task<IActionResult> CreateOrder(MedicationOrderForm order, CancellationToken ct)
    {
        // Named "order": MedicationOrderForm has a property called Form (the dosage form), which a parameter named "form" would shadow.
        var form = order;
        var result = await medications.CreateOrderAsync(form, ct);
        if (result.Succeeded) { Toast("Medication order recorded. It must be authorized before any dose is given."); return Redirect($"/clinic/medications/orders/{result.EntityId}"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return await medications.NewOrderAsync(form.StudentId, form, ct) is { } page ? View(V("MedicationOrderForm"), page) : NotFoundResult("This student no longer exists.");
    }

    [HttpGet("medications/orders/{id:int}")]
    public async Task<IActionResult> Order(int id, CancellationToken ct) =>
        await medications.OrderAsync(id, ct) is { } page ? View(V("MedicationOrder"), page) : NotFoundResult("This order no longer exists.");

    [HttpPost("medications/orders/{id:int}/activate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, [FromForm] string? version, [FromForm] string? overrideReason, CancellationToken ct) =>
        Done(await medications.ActivateAsync(id, version, overrideReason, ct), "Order authorized.", $"/clinic/medications/orders/{id}");

    [HttpPost("medications/orders/{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OrderStatus(int id, [FromForm] MedicationAuthorizationStatus status, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await medications.SetStatusAsync(id, status, reason, version, ct), "Order updated.", $"/clinic/medications/orders/{id}");

    [HttpPost("medications/doses")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordDose(DoseForm form, [FromForm] string? back, CancellationToken ct) =>
        Done(await medications.RecordDoseAsync(form, ct), "Dose recorded.", Local(back, "/clinic/medications"));

    [HttpPost("medications/doses/{id:long}/correct")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CorrectDose(long id, DoseCorrectionForm form, [FromForm] string? back, CancellationToken ct)
    {
        var result = await medications.CorrectDoseAsync(id, form, ct);
        if (result.Succeeded) { Toast("Correction recorded and a medication error report opened."); return Redirect($"/clinic/medications/errors/{result.EntityId}"); }
        return Done(result, "", Local(back, "/clinic/medications"));
    }

    [HttpGet("medications/standing/new")]
    public async Task<IActionResult> NewStanding(CancellationToken ct)
    {
        await clinic.EnsureAsync(ClinicPermission.StandingOrdersManage, ct);
        return View(V("StandingOrderForm"), new StandingOrderForm());
    }

    [HttpPost("medications/standing")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStanding(StandingOrderForm standing, CancellationToken ct)
    {
        var form = standing;
        var result = await medications.CreateStandingOrderAsync(form, ct);
        if (result.Succeeded) { Toast("Standing order recorded."); return Redirect("/clinic/medications"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("StandingOrderForm"), form);
    }

    [HttpPost("medications/standing/{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeStanding(int id, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await medications.RevokeStandingOrderAsync(id, reason, version, ct), "Standing order revoked.", "/clinic/medications");

    [HttpGet("medications/standing/{id:int}/give")]
    public async Task<IActionResult> StandingDose(int id, [FromQuery] int? studentId, CancellationToken ct)
    {
        if (studentId is not { } sid) return Redirect($"/clinic/pick/standing?standingOrderId={id}");
        return await medications.StandingDoseAsync(id, sid, ct) is { } page ? View(V("StandingDose"), page) : NotFoundResult("This standing order or student no longer exists.");
    }

    [HttpGet("medications/errors")]
    public async Task<IActionResult> Errors(CancellationToken ct) => View(V("MedicationErrors"), await medications.ErrorsAsync(ct));

    [HttpGet("medications/errors/new")]
    public async Task<IActionResult> NewError([FromQuery] int? studentId, [FromQuery] int? orderId, CancellationToken ct)
    {
        await clinic.EnsureAsync(ClinicPermission.MedicationErrorsReport, ct);
        if (studentId is not { } sid) return Redirect("/clinic/pick/error");
        if (await ClinicStudents.FindAsync(db, sid, ct) is not { } student) return NotFoundResult("This student no longer exists.");
        ViewData["Student"] = student;
        return View(V("MedicationErrorForm"), new MedicationErrorForm { StudentId = sid, AuthorizationId = orderId, OccurredAt = SchoolTime.Current.Now });
    }

    [HttpPost("medications/errors")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateError(MedicationErrorForm form, CancellationToken ct)
    {
        var result = await medications.CreateErrorAsync(form, ct);
        if (result.Succeeded) { Toast("Medication error reported."); return Redirect($"/clinic/medications/errors/{result.EntityId}"); }
        AddErrors(result);
        if (form.StudentId is { } sid) ViewData["Student"] = await ClinicStudents.FindAsync(db, sid, ct);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("MedicationErrorForm"), form);
    }

    [HttpGet("medications/errors/{id:int}")]
    public async Task<IActionResult> Error(int id, CancellationToken ct) =>
        await medications.ErrorAsync(id, ct) is { } page ? View(V("MedicationError"), page) : NotFoundResult("This report no longer exists.");

    [HttpPost("medications/errors/{id:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewError(int id, MedicationErrorReviewForm form, CancellationToken ct) =>
        Done(await medications.ReviewErrorAsync(id, form, ct), "Review saved.", $"/clinic/medications/errors/{id}");

    // ---------------------------------------------------------------- injuries

    [HttpGet("injuries")]
    public async Task<IActionResult> Injuries(CancellationToken ct) => View(V("Injuries"), await injuries.ListAsync(ct));

    [HttpGet("injuries/new")]
    public async Task<IActionResult> NewInjury([FromQuery] int? studentId, [FromQuery] int? visitId, CancellationToken ct)
    {
        if (studentId is not { } sid) return Redirect("/clinic/pick/injury");
        return await injuries.FormAsync(sid, visitId, null, null, ct) is { } page ? View(V("InjuryForm"), page) : NotFoundResult("This student no longer exists.");
    }

    [HttpGet("injuries/{id:int}/edit")]
    public async Task<IActionResult> EditInjury(int id, CancellationToken ct) =>
        await injuries.FormAsync(0, null, id, null, ct) is { } page ? View(V("InjuryForm"), page) : NotFoundResult("This draft is not available.");

    [HttpPost("injuries")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateInjury(InjuryForm form, CancellationToken ct) => SaveInjury(null, form, ct);

    [HttpPost("injuries/{id:int}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateInjury(int id, InjuryForm form, CancellationToken ct) => SaveInjury(id, form, ct);

    private async Task<IActionResult> SaveInjury(int? id, InjuryForm form, CancellationToken ct)
    {
        var result = await injuries.SaveAsync(id, form, ct);
        if (result.Succeeded) { Toast("Injury report saved as a draft."); return Redirect($"/clinic/injuries/{result.EntityId}"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return await injuries.FormAsync(form.StudentId ?? 0, form.ClinicVisitId, id, form, ct) is { } page ? View(V("InjuryForm"), page) : NotFoundResult("This report is not available.");
    }

    [HttpGet("injuries/{id:int}")]
    public async Task<IActionResult> Injury(int id, CancellationToken ct) =>
        await injuries.GetAsync(id, ct) is { } page ? View(V("Injury"), page) : NotFoundResult("This report no longer exists.");

    /// <summary>The printed injury report for signing: submitted reports only, built and logged by the service, sent once with no-store.</summary>
    [HttpGet("injuries/{id:int}/pdf")]
    public async Task<IActionResult> InjuryPdf(int id, CancellationToken ct)
    {
        if (await injuries.PdfAsync(id, ct) is not { } document) return NotFoundResult("Only a submitted injury report can be printed.");
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        return File(document.Content, "application/pdf", document.FileName);
    }

    [HttpPost("injuries/{id:int}/submit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitInjury(int id, [FromForm] string? version, CancellationToken ct) =>
        Done(await injuries.SubmitAsync(id, version, ct), "Injury report submitted.", $"/clinic/injuries/{id}");

    [HttpPost("injuries/{id:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewInjury(int id, [FromForm] string? note, [FromForm] bool close, [FromForm] string? version, CancellationToken ct) =>
        Done(await injuries.ReviewAsync(id, note, close, version, ct), close ? "Injury report closed." : "Review saved.", $"/clinic/injuries/{id}");

    [HttpPost("injuries/{id:int}/incident")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkIncident(int id, [FromForm] string? reference, [FromForm] string? version, CancellationToken ct) =>
        Done(await injuries.LinkIncidentAsync(id, reference, version, ct), "Incident linked.", $"/clinic/injuries/{id}");

    // ---------------------------------------------------------------- sick leave

    [HttpGet("sick-leave")]
    public async Task<IActionResult> SickLeave(CancellationToken ct) => View(V("SickLeave"), await sickLeave.ListAsync(ct));

    [HttpGet("sick-leave/new")]
    public async Task<IActionResult> NewSickLeave([FromQuery] int? studentId, CancellationToken ct)
    {
        if (studentId is null) return Redirect("/clinic/pick/sick-leave");
        var page = await sickLeave.IntakePageAsync(studentId, null, null, ct);
        return page.Student is null ? NotFoundResult("This student no longer exists.") : View(V("SickLeaveForm"), page);
    }

    [HttpPost("sick-leave")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(17 * 1024 * 1024)]
    public async Task<IActionResult> ReceiveSickLeave(SickLeaveIntakeForm form, CancellationToken ct)
    {
        var result = await sickLeave.ReceiveAsync(form, ct);
        if (result.Succeeded) { Toast("Certificate received. The clinic reviews it; nothing is excused until it is accepted and Attendance approves."); return Redirect("/clinic/sick-leave"); }
        AddErrors(result);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("SickLeaveForm"), await sickLeave.IntakePageAsync(form.StudentId, null, form, ct));
    }

    [HttpGet("sick-leave/{id:int}")]
    public async Task<IActionResult> Certificate(int id, CancellationToken ct) =>
        await sickLeave.GetAsync(id, ct) is { } page ? View(V("SickLeaveReview"), page) : NotFoundResult("This certificate no longer exists.");

    [HttpPost("sick-leave/{id:int}/decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideSickLeave(int id, [FromForm] bool accept, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await sickLeave.DecideAsync(id, accept, reason, version, ct),
            accept ? "Certificate accepted. An attendance excuse is waiting for Attendance approval." : "Certificate not accepted.", $"/clinic/sick-leave/{id}");

    [HttpPost("sick-leave/{id:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawSickLeave(int id, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await sickLeave.WithdrawAsync(id, reason, version, ct), "Certificate withdrawn.", $"/clinic/sick-leave/{id}");

    [HttpGet("sick-leave/{id:int}/file")]
    public async Task<IActionResult> SickLeaveFile(int id, CancellationToken ct)
    {
        if (await sickLeave.FileAsync(id, ct) is not { } file) return NotFoundResult("This file is not available.");
        Response.Headers.ContentDisposition = new System.Net.Mime.ContentDisposition { FileName = file.FileName, Inline = false }.ToString();
        return File(file.Content, file.ContentType);
    }

    // ---------------------------------------------------------------- helpers

    private static string Local(string? back, string fallback) =>
        back is { Length: > 1 } b && b.StartsWith("/clinic/", StringComparison.Ordinal) && !b.StartsWith("//", StringComparison.Ordinal) ? b : fallback;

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
/// Attendance → Excuses (blueprint D3). Attendance's own records; until the owner decides who approves (O6) only a verified Super
/// Admin uses this page (checked in the service). No StaffAccess rule: staff accounts are refused by the global filter.
/// </summary>
[ClinicEnabled] // excuses are only ever requested by the clinic: with the module off this page does not exist (404), like /clinic
[HrDenied]
[Route("attendance/excuses")]
public sealed class AttendanceExcusesController(IAttendanceExcuseService excuses) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AttendanceExcuseStatus? status, CancellationToken ct)
    {
        ViewData["Status"] = status;
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        return View("~/Views/Attendance/Excuses.cshtml", await excuses.ListAsync(status, ct));
    }

    [HttpPost("{id:int}/decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, [FromForm] bool approve, [FromForm] string? note, [FromForm] string? version, CancellationToken ct) =>
        Done(await excuses.DecideAsync(id, approve, note, version, ct), approve ? "Excuse approved." : "Excuse rejected.");

    [HttpPost("{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, [FromForm] string? reason, [FromForm] string? version, CancellationToken ct) =>
        Done(await excuses.RevokeAsync(id, reason, version, ct), "Excuse revoked.");

    private IActionResult Done(ServiceResult result, string message)
    {
        if (result.Succeeded) { Toast(message); return Redirect("/attendance/excuses"); }
        Toast(result.Errors.FirstOrDefault().Value ?? "This could not be saved.", "error");
        return Redirect("/attendance/excuses");
    }
}

/// <summary>
/// Health &amp; Clinic, Phase 1e: the emergency card PDF, the daily clinic log and the operational reports. Documents are built in
/// memory after the service has checked the permission and logged the print or export, sent once with no-store and never kept.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicReportsController(IClinicPrintService print) : AppController
{
    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";

    private FileContentResult Pdf(ClinicPdf document)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        return File(document.Content, "application/pdf", document.FileName);
    }

    [HttpGet("students/{id:int}/emergency-card")]
    public async Task<IActionResult> EmergencyCard(int id, CancellationToken ct) =>
        await print.EmergencyCardAsync(id, ct) is { } card ? Pdf(card) : NotFoundResult("This student no longer exists.");

    [HttpGet("daily-log")]
    public async Task<IActionResult> DailyLog([FromQuery] DateOnly? date, CancellationToken ct) => View(V("DailyLog"), await print.DailyLogAsync(date, ct));

    [HttpGet("daily-log/pdf")]
    public async Task<IActionResult> DailyLogPdf([FromQuery] DateOnly? date, CancellationToken ct) => Pdf(await print.DailyLogPdfAsync(date, ct));

    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] ClinicReportQuery query, CancellationToken ct) => View(V("Reports"), await print.ReportsAsync(query, ct));

    [HttpGet("reports/pdf")]
    public async Task<IActionResult> ReportsPdf([FromQuery] ClinicReportQuery query, CancellationToken ct) => Pdf(await print.ReportsPdfAsync(query, ct));
}
