using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// While <c>HealthClinic:Enabled</c> is false the clinic's actions are not selectable, so every /clinic address is an ordinary
/// 404 (decided while routing, before sign-in or any other check, so the module's existence is not revealed).
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ClinicEnabledAttribute : Attribute, IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        foreach (var selector in controller.Actions.SelectMany(a => a.Selectors)) selector.ActionConstraints.Add(new ClinicEnabledConstraint());
    }

    private sealed class ClinicEnabledConstraint : IActionConstraint
    {
        public int Order => 0;

        public bool Accept(ActionConstraintContext context) =>
            context.RouteContext.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<HealthClinicOptions>>().CurrentValue.Enabled;
    }
}

/// <summary>
/// The clinic's request gate: refuses (403) any request that is not from a verified sign-in, including the sign-in-off mode,
/// anonymous and "Working as" requests (which the global staff filter lets through when sign-in is off); marks every clinic
/// response no-store / noindex; and turns refusals into 403 and a switched-off module into 404.
/// </summary>
public sealed class ClinicGateAttribute : Attribute, IAsyncAuthorizationFilter, IExceptionFilter, IOrderedFilter
{
    // Before the global staff-access filter, so an unverified request is refused with the clinic's own message.
    public int Order => -1000;

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var headers = context.HttpContext.Response.Headers;
        headers.CacheControl = "no-store, no-cache, must-revalidate";
        headers.Pragma = "no-cache";
        headers["X-Robots-Tag"] = "noindex, nofollow";
        var clinic = context.HttpContext.RequestServices.GetRequiredService<IClinicAccess>();
        if (!clinic.Enabled) context.Result = new NotFoundResult();
        else if (!clinic.Verified) context.Result = HrDeniedAttribute.Denied(context, ClinicAccess.SignInRequired);
        return Task.CompletedTask;
    }

    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case ClinicDisabledException:
                context.ExceptionHandled = true;
                context.Result = new NotFoundResult();
                break;
            case BreakGlassExpiredException expired:
                context.ExceptionHandled = true;
                context.Result = HrDeniedAttribute.Denied(context, expired.Message);
                break;
            case UnauthorizedAccessException denied:
                context.ExceptionHandled = true;
                context.Result = HrDeniedAttribute.Denied(context, denied.Message);
                break;
        }
    }
}

/// <summary>
/// Health &amp; Clinic (Main sidebar → School Administration). Phase 1a: the security foundation only — overview, permissions,
/// the access log with break-glass review, and break-glass itself. No clinical record exists yet.
/// </summary>
[ClinicEnabled]
[ClinicGate]
[StaffAccess(StaffAccessRule.HealthClinic)]
[Route("clinic")]
public sealed class HealthClinicController(IClinicAccess clinic, IModuleGrantService grants, IBreakGlassService breakGlass,
    IClinicAccessLogService accessLog, ICurrentUser user, IOptionsMonitor<HealthClinicOptions> options, SchoolManagement.Web.Data.SchoolDbContext db) : AppController
{
    public const string Home = "/clinic";

    private static string V(string name) => $"~/Views/HealthClinic/{name}.cshtml";

    [HttpGet("")]
    public async Task<IActionResult> Index([FromServices] IClinicQueueService queue, CancellationToken ct)
    {
        await clinic.EnsureAsync(ClinicPermission.OverviewView, ct);
        return View(V("Index"), new ClinicOverviewPage
        {
            // Today's live figures (counts and who is on duty; the overview never names a student).
            Dashboard = await queue.DashboardAsync(ct),
            Notices = await breakGlass.NoticesAsync(ct),
            IsSuperAdmin = user.IsSuperAdmin,
            CanSeeAccessLog = await clinic.HasAsync(ClinicPermission.AccessLogView, ct),
            RealDataApproved = options.CurrentValue.RealDataApproved,
            RecordsLocked = options.CurrentValue.RecordsLocked,
            KeysMissing = options.CurrentValue.RealDataApproved && options.CurrentValue.ProductionKeysMissing,
            BreakGlassMinutes = (int)options.CurrentValue.BreakGlassDuration.TotalMinutes,
            Counts = await ClinicOverview.CountsAsync(db, ct),
            // Attendance excuses are the Super Admin's (O6): the count is shown to the verified Super Admin only.
            ExcusesWaiting = clinic.IsVerifiedSuperAdmin
                ? await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(db.AttendanceExcuses, e => e.Status == Entities.AttendanceExcuseStatus.Pending, ct) : 0,
        });
    }

    // ---------------------------------------------------------------- permissions (Super Admin only)

    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions([FromQuery] string? q, [FromQuery] ClinicAccountFilter filter, [FromQuery] int? staff, [FromQuery] string? account,
        [FromServices] IClinicPermissionsWorkspaceService workspace, CancellationToken ct)
    {
        EnsureSuperAdmin();
        return View(V("Permissions"), await workspace.PageAsync(q, filter, staff, account, ct));
    }

    /// <summary>Sets the chosen account's clinic permissions to exactly the ticked ones (nothing is saved while ticking).</summary>
    [HttpPost("permissions/accounts/{staffId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAccount(int staffId, ClinicAccountPermissionsForm form, [FromServices] IClinicPermissionsWorkspaceService workspace, CancellationToken ct)
    {
        EnsureSuperAdmin();
        var result = await workspace.SaveAsync(staffId, form, ct);
        var target = $"{Home}/permissions?staff={staffId}";
        if (result.Succeeded)
        {
            var message = form.Permissions.Count == 0 ? "All clinic access removed. The change is recorded."
                : result.EntityId == 1 ? "1 change saved. The account's clinic access is updated." : $"{result.EntityId} changes saved. The account's clinic access is updated.";
            if (IsAjax) return AjaxSuccess(message, target);
            Toast(message);
            return Redirect(target);
        }
        var first = result.Errors.FirstOrDefault().Value ?? "Nothing was saved.";
        if (IsAjax) return AjaxFailure(first);
        TempData["PermissionsError"] = first;
        return Redirect(target);
    }

    [HttpPost("permissions/grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(ModuleGrantForm form, CancellationToken ct)
    {
        EnsureSuperAdmin();
        // Clinic grants are whole-school only (no stage or department reach).
        if (form.Scope != Entities.ModuleGrantScope.WholeSchool) return Done(ServiceResult.Fail(nameof(form.Scope), "Health & Clinic access is given for the whole school only."), "", "permissions");
        var result = await grants.GrantAsync(ClinicCatalog.Catalog, form, ct);
        return Done(result, result.EntityId == 1 ? "Permission given." : $"{result.EntityId} permissions given.", "permissions");
    }

    [HttpPost("permissions/{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, CancellationToken ct)
    {
        EnsureSuperAdmin();
        return Done(await grants.RevokeAsync(ClinicCatalog.Catalog, id, ct), "Permission taken away.", "permissions");
    }

    // ---------------------------------------------------------------- access log (read-only) and break-glass review

    [HttpGet("access-log")]
    public async Task<IActionResult> AccessLog([FromQuery] ClinicAccessLogQuery query, [FromServices] IClinicOwnerAccessService ownerAccess, CancellationToken ct)
    {
        var page = await accessLog.PageAsync(query, ct);
        // Phase 1f oversight: every Super Admin clinical-access grant and removal (AccessLogView, checked again in the service).
        ViewData["OwnerGrants"] = await ownerAccess.OversightAsync(100, ct);
        return View(V("AccessLog"), page);
    }

    [HttpPost("break-glass/sessions/{id:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, BreakGlassReviewForm form, CancellationToken ct) =>
        Done(await breakGlass.ReviewAsync(id, form, ct), "Review recorded.", "access-log");

    // ---------------------------------------------------------------- break-glass (verified Super Admin only)

    [HttpGet("break-glass/{studentId:int}")]
    public async Task<IActionResult> BreakGlass(int studentId, CancellationToken ct) =>
        await breakGlass.StartPageAsync(studentId, ct) is { } page ? View(V("BreakGlass"), page) : NotFoundResult("This student no longer exists.");

    [HttpPost("break-glass/{studentId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartBreakGlass(int studentId, BreakGlassForm form, CancellationToken ct)
    {
        var result = await breakGlass.StartAsync(studentId, form, ct);
        if (result.Succeeded) return Redirect($"{Home}/break-glass/sessions/{result.EntityId}");
        AddErrors(result);
        var page = await breakGlass.StartPageAsync(studentId, ct);
        if (page is null) return NotFoundResult("This student no longer exists.");
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("BreakGlass"), new BreakGlassStartPage
        {
            Student = page.Student, AccountHolder = page.AccountHolder, Minutes = page.Minutes, ActorIsIndividual = page.ActorIsIndividual,
            RealDataApproved = page.RealDataApproved, Active = page.Active, Form = form,
        });
    }

    [HttpGet("break-glass/sessions/{id:int}")]
    public async Task<IActionResult> BreakGlassSession(int id, CancellationToken ct) =>
        await breakGlass.OpenAsync(id, ct) is { } page ? View(V("BreakGlassSession"), page) : NotFoundResult("This break-glass session no longer exists.");

    [HttpPost("break-glass/sessions/{id:int}/end")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndBreakGlass(int id, CancellationToken ct) =>
        Done(await breakGlass.EndAsync(id, ct), "Break-glass access ended.", "");

    private void EnsureSuperAdmin()
    {
        clinic.EnsureVerified();
        if (!clinic.IsVerifiedSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives Health & Clinic permissions.");
    }

    private IActionResult Done(ServiceResult result, string message, string page)
    {
        var target = page.Length == 0 ? Home : $"{Home}/{page}";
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

/// <summary>The clinic overview: today's counts (no names), security notices and the module's state.</summary>
public sealed class ClinicOverviewPage
{
    public required IReadOnlyList<BreakGlassNotice> Notices { get; init; }
    public required ClinicDashboard Dashboard { get; init; }
    public required bool IsSuperAdmin { get; init; }
    public required bool CanSeeAccessLog { get; init; }
    public required bool RealDataApproved { get; init; }
    public bool RecordsLocked { get; init; }
    /// <summary>Real data is approved, but this server has no production key: records are locked for that reason.</summary>
    public bool KeysMissing { get; init; }
    public required int BreakGlassMinutes { get; init; }

    /// <summary>Today's figures: counts only (S0), never a name (Phase 1e).</summary>
    public required ClinicOverviewCounts Counts { get; init; }

    /// <summary>Attendance excuses waiting for the Super Admin (0 for anyone else).</summary>
    public int ExcusesWaiting { get; init; }
}
