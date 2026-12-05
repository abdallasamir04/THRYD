using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Discipline Policy: a read-only reference to the Ministry's discipline regulation (Decree No. 150 of 2024), translated into
/// English from the school's copy (<see cref="Services.DisciplinePolicy"/>). Nothing is read from or written to the database.
/// Once sign-in is required, every staff account may read it (the regulation applies to all staff; the page holds no school
/// records), like the other <see cref="StaffAccessRule.Self"/> pages.
/// </summary>
[Route("discipline-policy")]
[StaffAccess(StaffAccessRule.Self)]
public class DisciplinePolicyController : AppController
{
    public const string Href = "/discipline-policy";

    [HttpGet("")]
    public IActionResult Index() => View();
}
