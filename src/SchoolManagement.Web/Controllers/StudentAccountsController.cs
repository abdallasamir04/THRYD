using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.StudentPortal;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Students → Student accounts (Super Admin only): create every student's account in one background run (after a dry run),
/// create or reset one account, reset a class, change a student's status (leavers keep their records; their account is
/// disabled), review profile changes, and download or delete the credentials workbooks. Generated passwords are never shown
/// on screen: they exist only in the workbook, which only the Super Admin who generated it can download (any Super Admin can
/// delete it). Every action needs a signed-in Super Admin account. No staff marker: the least-privilege filter refuses it to
/// every other account, and every action checks again.
/// </summary>
[Route("students/accounts")]
public class StudentAccountsController(ICurrentUser currentUser, IStudentAccountService accounts, StudentProvisioningRunner runner,
    IStudentStatusService status, SchoolDbContext db) : AppController
{
    /// <summary>The signed-in Super Admin account, or null (sign-in switched off: nothing can be created or downloaded).</summary>
    private Actor? Me =>
        User.Identity?.IsAuthenticated == true && User.IsInRole(AppRoles.SuperAdmin) && User.FindFirstValue(ClaimTypes.NameIdentifier) is { } id
            ? new Actor(id, User.FindFirstValue(AccountClaims.DisplayName) ?? User.Identity.Name ?? CurrentUserNames.SuperAdmin)
            : null;

    private const string SignInNeeded = "Sign in with the Super Admin account to manage student accounts.";

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!currentUser.IsSuperAdmin) { context.Result = StaffAccessFilter.Denied(context); return; }
        Response.Headers.CacheControl = "no-store";
        await next();
    }

    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpGet("")]
    public async Task<IActionResult> Index(int? classId, string? state, string? q, CancellationToken ct)
    {
        var me = Me;
        return View(new StudentAccountsModel
        {
            Rows = await accounts.ListAsync(ct),
            Classes = await db.Classes.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(c => new LookupItem(c.Id, c.Name)).ToListAsync(ct),
            Exports = me is null ? [] : await accounts.ExportsAsync(me, ct),
            Run = runner.Current,
            CanManage = me is not null,
            PendingReviews = await db.StudentProfileChanges.CountAsync(c => c.ReviewedAt == null, ct),
            ClassId = classId, State = state, Query = q,
        });
    }

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(CancellationToken ct) => View(await accounts.PreviewAsync(ct));

    [HttpPost("provision"), ValidateAntiForgeryToken]
    public IActionResult Provision(bool confirmed)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect("/students/accounts"); }
        if (!confirmed) { Toast("Review the dry run and confirm before creating the accounts.", "error"); return Redirect("/students/accounts/preview"); }
        Toast(runner.TryStart(me)
            ? "Creating student accounts. When it finishes, download the workbook under Exports."
            : "Account creation is already running.", runner.Current?.StartedByUserId == me.UserId ? "success" : "error");
        return Redirect("/students/accounts");
    }

    [HttpGet("run")]
    public IActionResult Run() => Json(runner.Current is { } r
        ? new { r.Running, r.Done, r.Total, r.Issued, r.Failed, r.Error, Finished = r.FinishedAt is not null }
        : null);

    private IActionResult Outcome(StudentAccountResult result, string done, string back)
    {
        if (!result.Ok) Toast(result.Error ?? "Nothing was changed.", "error");
        else if (result.Verification is not null) Toast($"{done}, but the workbook check failed: {result.Verification} Delete it and try again.", "error");
        else Toast($"{done}. The new password{(result.Issued == 1 ? " is" : "s are")} only in the workbook: download it under Exports.");
        return Redirect(back);
    }

    [HttpPost("{studentId:int}/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int studentId, CancellationToken ct)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect($"/students/accounts/{studentId}"); }
        return Outcome(await accounts.CreateOneAsync(studentId, me, ct), "Account created", $"/students/accounts/{studentId}");
    }

    [HttpPost("{studentId:int}/reset"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(int studentId, CancellationToken ct)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect($"/students/accounts/{studentId}"); }
        return Outcome(await accounts.ResetOneAsync(studentId, me, ct), "Password reset", $"/students/accounts/{studentId}");
    }

    [HttpPost("class/{classId:int}/reset"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetClass(int classId, bool confirmed, CancellationToken ct)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect("/students/accounts"); }
        if (!confirmed) { Toast("Confirm the class reset: every password of the class changes.", "error"); return Redirect($"/students/accounts?classId={classId}"); }
        var result = await accounts.ResetClassAsync(classId, me, ct);
        return Outcome(result, $"{result.Issued} password{(result.Issued == 1 ? "" : "s")} reset", $"/students/accounts?classId={classId}");
    }

    [HttpGet("{studentId:int}")]
    public async Task<IActionResult> Details(int studentId, CancellationToken ct)
    {
        var row = (await accounts.ListAsync(ct)).FirstOrDefault(r => r.StudentId == studentId);
        if (row is null) return NotFound();
        return View(new StudentAccountDetailsModel
        {
            Row = row,
            StatusHistory = await status.HistoryAsync(studentId),
            Changes = await db.StudentProfileChanges.AsNoTracking().Where(c => c.StudentId == studentId).OrderByDescending(c => c.ChangedAt).Take(50).ToListAsync(ct),
            Audit = await db.AccountAuditEvents.AsNoTracking().Where(e => e.TargetStudentId == studentId).OrderByDescending(e => e.At).Take(50).ToListAsync(ct),
            CanManage = Me is not null,
            Today = SchoolTime.Current.Today,
        });
    }

    [HttpPost("{studentId:int}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int studentId, StudentStatus newStatus, DateOnly? effectiveFrom, string? reason)
    {
        if (Me is null) { Toast(SignInNeeded, "error"); return Redirect($"/students/accounts/{studentId}"); }
        var result = await status.ChangeAsync(studentId, newStatus, effectiveFrom ?? SchoolTime.Current.Today, reason);
        if (!result.Ok) Toast(result.Error!, "error");
        else Toast($"Status changed to {StudentStatusScope.Label(newStatus)}." + (result.AccountChanged
            ? newStatus == StudentStatus.Active ? " The account is active again." : " The account is disabled and its open session ends within a minute."
            : ""));
        return Redirect($"/students/accounts/{studentId}");
    }

    // ------------------------------------------------------------------ profile changes (Decision 17: applied at once, reviewed afterwards)

    [HttpGet("changes")]
    public async Task<IActionResult> Changes(bool all, CancellationToken ct)
    {
        var q = db.StudentProfileChanges.AsNoTracking().Where(c => all || c.ReviewedAt == null);
        var rows = await q.OrderByDescending(c => c.ChangedAt).Take(500)
            .Select(c => new ProfileChangeRow(c.Id, c.StudentId, c.Student.FullName, c.Student.SchoolClass.Name, c.Field, c.OldValue, c.NewValue, c.Source,
                c.ChangedAt, c.ActorName, c.ReviewedAt, c.ReviewedBy))
            .ToListAsync(ct);
        return View(new ProfileChangesModel { Rows = rows, All = all });
    }

    [HttpPost("changes/{id:int}/review"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, CancellationToken ct)
    {
        var name = Me?.Name ?? CurrentUserNames.SuperAdmin;
        var n = await db.StudentProfileChanges.Where(c => c.Id == id && c.ReviewedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ReviewedAt, DateTime.UtcNow).SetProperty(c => c.ReviewedBy, name), ct);
        Toast(n == 1 ? "Marked as reviewed." : "Already reviewed.");
        return Redirect("/students/accounts/changes");
    }

    // ------------------------------------------------------------------ exports

    /// <summary>Only the Super Admin who generated the workbook; any number of times; each download audited.</summary>
    [HttpGet("exports/{id}")]
    public async Task<IActionResult> Download(string id, CancellationToken ct)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect("/students/accounts"); }
        var (file, error) = await accounts.DownloadAsync(id, me, Ip, ct);
        if (file is null)
        {
            if (error == "Export not found.") return NotFound();
            Response.StatusCode = StatusCodes.Status403Forbidden;
            ViewData["Message"] = error;
            return View("~/Views/Account/Denied.cshtml");
        }
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName);
    }

    /// <summary>Any Super Admin may delete a workbook (with confirmation); nothing else ever deletes one.</summary>
    [HttpPost("exports/{id}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteExport(string id, bool confirmed, CancellationToken ct)
    {
        if (Me is not { } me) { Toast(SignInNeeded, "error"); return Redirect("/students/accounts"); }
        if (!confirmed) { Toast("Confirm the deletion: the workbook cannot be recovered.", "error"); return Redirect("/students/accounts"); }
        var result = await accounts.DeleteExportAsync(id, me, Ip, ct);
        if (result.Succeeded) Toast("Workbook deleted."); else Toast(string.Join(" ", result.Errors.Select(e => e.Value)), "error");
        return Redirect("/students/accounts");
    }
}
