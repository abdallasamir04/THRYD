using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Hr;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// HR. The main sidebar has one HR entry; it opens the HR landing page: navigation cards only (Overview, Documents Center,
/// Requests, Work Plans, Reports, Organization, Permissions), each opening its own page. A card appears only for a page the
/// person can open. Overview (/hr/overview) is the workforce dashboard; its filters reload only its body (app.js
/// data-list-filter → the _Dashboard partial).
/// </summary>
[Route("hr")]
[StaffAccess(StaffAccessRule.Hr)]
public class HrController(IHrHomeService home, IHrDashboardService dashboard, IHrAccess access) : HrAreaController
{
    [HttpGet("")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // As before: the HR area opens with an HR permission (the Super Admin holds all). Own documents and requests stay
        // reachable from My dashboard without one.
        if (!await access.AnyAsync(ct)) return Forbidden();
        return View("Index", await home.BuildAsync(ct));
    }

    [HttpGet("overview")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Overview([FromQuery] HrOverviewQuery query, CancellationToken ct)
    {
        if (!await access.HasAsync(HrPermission.OverviewView, ct)) return Forbidden();
        var model = await dashboard.BuildAsync(query, ct);
        return PageOrPartial(IsAjax ? "_Dashboard" : "Overview", model);
    }
}
