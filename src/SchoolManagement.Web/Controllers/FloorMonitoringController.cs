using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.FloorManagement;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Floor Management → Floor Monitoring Workflow: the floors as cards, then one floor's workflow — one timetable session at a
/// time (the current one by default, switching by itself), every class of the floor under it with its three checks and its
/// student exits — and the floor's monitoring history. Access is Floor Management's (checked again in the service).
/// </summary>
[Route("floor-management/workflow")]
public class FloorMonitoringController(IFloorMonitoringService monitoring) : AppController
{
    public const string Href = "/floor-management/workflow";

    public static string FloorHref(int floorId, DateOnly? date = null, int? session = null)
    {
        var q = new List<string>();
        if (date is { } d) q.Add($"date={SchoolWeek.Iso(d)}");
        if (session is { } s) q.Add($"session={s}");
        return $"{Href}/{floorId}" + (q.Count > 0 ? "?" + string.Join("&", q) : "");
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await monitoring.CurrentAsync(ct);
        if (!u.HasAccess) return Denied();
        return View(new FloorMonitoringIndexModel(u, await monitoring.FloorsAsync(ct)));
    }

    /// <summary>A floor's workflow. Without a session: the current one (the page follows the clock); AJAX: the board only.</summary>
    [HttpGet("{floorId:int}")]
    public async Task<IActionResult> Floor(int floorId, string? date, int? session, CancellationToken ct)
    {
        var u = await monitoring.CurrentAsync(ct);
        if (!u.HasAccess || !u.CanView(floorId)) return Denied();
        var page = await monitoring.FloorAsync(floorId, ParseDate(date), session, ct);
        if (page is null) return NotFoundResult("This floor no longer exists.");
        return IsAjax ? PartialView("_Board", page) : View(page);
    }

    [HttpGet("{floorId:int}/check")]
    public async Task<IActionResult> Check(int floorId, int classId, string date, int session, int check, CancellationToken ct)
    {
        if (ParseDate(date) is not { } d) return NotFoundResult("The date is not valid.");
        var form = await monitoring.CheckFormAsync(floorId, classId, d, session, check, ct);
        if (form is null) return NotFoundResult("This class has no lesson in this session.");
        return PageOrPartial("CheckForm", form);
    }

    [HttpPost("{floorId:int}/check"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Check(int floorId, CheckFormModel model, CancellationToken ct)
    {
        model.FloorId = floorId;
        var result = await monitoring.SaveCheckAsync(model, ct);
        if (result.Succeeded) return Saved($"{LessonChecks.Name(model.Check)} saved.", floorId, model.Date, model.Session);
        // A refusal that is not about a field (already saved, not due…): a message, not the form again.
        if (result.Errors.All(e => e.Key == "")) return Refused(result.Errors[0].Value, floorId, model.Date, model.Session);
        AddErrors(result);
        if (ParseDate(model.Date) is { } d && await monitoring.CheckFormAsync(floorId, model.ClassId, d, model.Session, model.Check, ct) is { } fresh)
        {
            // The form again with what was entered (kept) and the lesson's details.
            (model.FloorName, model.ClassName, model.Subject, model.Teacher, model.Start, model.End, model.Due, model.State) =
                (fresh.FloorName, fresh.ClassName, fresh.Subject, fresh.Teacher, fresh.Start, fresh.End, fresh.Due, fresh.State);
        }
        return FormView("CheckForm", model);
    }

    [HttpGet("{floorId:int}/exits")]
    public async Task<IActionResult> Exits(int floorId, int classId, string date, int session, CancellationToken ct)
    {
        if (ParseDate(date) is not { } d) return NotFoundResult("The date is not valid.");
        var form = await monitoring.ExitFormAsync(floorId, classId, d, session, ct);
        if (form is null) return NotFoundResult("This class has no lesson in this session.");
        return PageOrPartial("ExitForm", form);
    }

    [HttpPost("{floorId:int}/exits"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Exits(int floorId, ExitFormModel model, CancellationToken ct)
    {
        model.FloorId = floorId;
        var result = await monitoring.AddExitAsync(model, ct);
        if (result.Succeeded)
        {
            var n = model.StudentCount ?? 0;
            return Saved($"Exit recorded: {Ui.Plural(n, "student", "students")} to {(model.Destination == Entities.LessonExitDestination.Other ? model.CustomDestination?.Trim() : FloorMonitoringService.DestinationLabel(model.Destination!.Value))}.",
                floorId, model.Date, model.Session);
        }
        if (result.Errors.All(e => e.Key == "")) return Refused(result.Errors[0].Value, floorId, model.Date, model.Session);
        AddErrors(result);
        if (ParseDate(model.Date) is { } d && await monitoring.ExitFormAsync(floorId, model.ClassId, d, model.Session, ct) is { } fresh)
        {
            (model.FloorName, model.ClassName, model.Subject, model.Start, model.End, model.Exits, model.Summary, model.Suggestions, model.CanAdd, model.CannotAddReason) =
                (fresh.FloorName, fresh.ClassName, fresh.Subject, fresh.Start, fresh.End, fresh.Exits, fresh.Summary, fresh.Suggestions, fresh.CanAdd, fresh.CannotAddReason);
        }
        return FormView("ExitForm", model);
    }

    // ================================================================== editing and cancelling saved records

    [HttpGet("{floorId:int}/checks/{id:int}/edit")]
    public async Task<IActionResult> EditCheck(int floorId, int id, CancellationToken ct)
    {
        var form = await monitoring.EditCheckFormAsync(floorId, id, ct);
        if (form is null) return NotFoundResult("This check no longer exists.");
        return PageOrPartial("CheckForm", form);
    }

    [HttpPost("{floorId:int}/checks/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCheck(int floorId, int id, CheckFormModel model, CancellationToken ct)
    {
        model.FloorId = floorId;
        var result = await monitoring.EditCheckAsync(floorId, id, model, ct);
        if (result.Succeeded) return Saved($"{LessonChecks.Name(model.Check)} updated. The earlier answers are kept in its history.", floorId, model.Date, model.Session);
        if (result.Errors.All(e => e.Key == "")) return Refused(result.Errors[0].Value, floorId, model.Date, model.Session);
        AddErrors(result);
        if (await monitoring.EditCheckFormAsync(floorId, id, ct) is { } fresh)
        {
            (model.FloorName, model.ClassName, model.Subject, model.Teacher, model.Start, model.End, model.Due, model.State, model.EditId, model.Check,
                model.SavedId, model.SubmittedBy, model.SubmittedAt, model.History, model.CanChange) =
                (fresh.FloorName, fresh.ClassName, fresh.Subject, fresh.Teacher, fresh.Start, fresh.End, fresh.Due, fresh.State, id, fresh.Check,
                    fresh.SavedId, fresh.SubmittedBy, fresh.SubmittedAt, fresh.History, fresh.CanChange);
        }
        return FormView("CheckForm", model);
    }

    [HttpGet("{floorId:int}/exits/{id:int}/edit")]
    public async Task<IActionResult> EditExit(int floorId, int id, CancellationToken ct)
    {
        var form = await monitoring.EditExitFormAsync(floorId, id, ct);
        if (form is null) return NotFoundResult("This exit no longer exists.");
        return PageOrPartial("ExitForm", form);
    }

    [HttpPost("{floorId:int}/exits/{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditExit(int floorId, int id, ExitFormModel model, CancellationToken ct)
    {
        model.FloorId = floorId;
        var result = await monitoring.EditExitAsync(floorId, id, model, ct);
        if (result.Succeeded) return Saved("Exit updated. The earlier values are kept in its history.", floorId, model.Date, model.Session);
        if (result.Errors.All(e => e.Key == "")) return Refused(result.Errors[0].Value, floorId, model.Date, model.Session);
        AddErrors(result);
        if (await monitoring.EditExitFormAsync(floorId, id, ct) is { } fresh)
        {
            (model.FloorName, model.ClassName, model.Subject, model.Start, model.End, model.Exits, model.Summary, model.Suggestions, model.CanAdd,
                model.CannotAddReason, model.History, model.EditId, model.ClassId, model.Date, model.Session) =
                (fresh.FloorName, fresh.ClassName, fresh.Subject, fresh.Start, fresh.End, fresh.Exits, fresh.Summary, fresh.Suggestions, fresh.CanAdd,
                    fresh.CannotAddReason, fresh.History, id, fresh.ClassId, fresh.Date, fresh.Session);
        }
        return FormView("ExitForm", model);
    }

    /// <summary>Cancel (void) a saved check or exit: kept with who, when and why; no longer counted.</summary>
    [HttpGet("{floorId:int}/{kind:regex(^(checks|exits)$)}/{id:int}/cancel")]
    public async Task<IActionResult> Void(int floorId, string kind, int id, CancellationToken ct)
    {
        var form = await monitoring.VoidFormAsync(floorId, kind == "checks" ? "check" : "exit", id, ct);
        if (form is null) return NotFoundResult("This record no longer exists.");
        return PageOrPartial("VoidForm", form);
    }

    [HttpPost("{floorId:int}/{kind:regex(^(checks|exits)$)}/{id:int}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Void(int floorId, string kind, int id, VoidFormModel model, CancellationToken ct)
    {
        var single = kind == "checks" ? "check" : "exit";
        var result = await monitoring.VoidAsync(floorId, single, id, model.Reason, ct);
        if (result.Succeeded) return Saved(single == "check" ? "Check cancelled. It is kept in the history and no longer counted." : "Exit cancelled. It is kept in the history and no longer counted.",
            floorId, model.Date, model.Session);
        if (result.Errors.All(e => e.Key == "")) return Refused(result.Errors[0].Value, floorId, model.Date, model.Session);
        AddErrors(result);
        var fresh = await monitoring.VoidFormAsync(floorId, single, id, ct);
        if (fresh is null) return NotFoundResult("This record no longer exists.");
        fresh.Reason = model.Reason;
        return FormView("VoidForm", fresh);
    }

    [HttpGet("{floorId:int}/history")]
    public async Task<IActionResult> History(int floorId, string? from, string? to, CancellationToken ct)
    {
        var u = await monitoring.CurrentAsync(ct);
        if (!u.HasAccess || !u.CanView(floorId)) return Denied();
        var end = ParseDate(to) ?? SchoolWeek.Today;
        var start = ParseDate(from) ?? end.AddDays(-6);
        var history = await monitoring.HistoryAsync(floorId, start, end, ct);
        if (history is null) return NotFound();
        return View(history);
    }

    // ================================================================== helpers

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) ? d : null;

    private static string Back(int floorId, string? date, int session) =>
        ParseDate(date) is { } d && d != SchoolWeek.Today ? FloorHref(floorId, d, session) : FloorHref(floorId, null, session);

    /// <summary>AJAX: a toast, and the board reloads in place (the page's own URL, so a live page keeps following the clock).</summary>
    private IActionResult Saved(string message, int floorId, string? date, int session)
    {
        if (IsAjax) return AjaxSuccess(message);
        Toast(message);
        return Redirect(Back(floorId, date, session));
    }

    private IActionResult Refused(string message, int floorId, string? date, int session)
    {
        if (IsAjax) return AjaxFailure(message, StatusCodes.Status409Conflict);
        Toast(message, "error");
        return Redirect(Back(floorId, date, session));
    }

    private IActionResult Denied()
    {
        const string message = "Floor Management is open to the Super Admin, the School Consultant, Floor Management administrators and the staff assigned to a floor.";
        if (IsAjax) return AjaxFailure(message, StatusCodes.Status403Forbidden);
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["Message"] = message;
        return View("~/Views/FloorManagement/Denied.cshtml");
    }
}

public sealed record FloorMonitoringIndexModel(FloorUser User, IReadOnlyList<MonitorFloorCard> Floors);
