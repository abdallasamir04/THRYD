using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.StudentPortal;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// The Student Portal (/student): the signed-in student's own home, profile, attendance, timetable and the school calendar.
/// The student is always <see cref="ICurrentStudent"/> (the sign-in cookie's server-issued claim): no action takes a student
/// id, and every query is limited to that student (or their current class's timetable). A student who is no longer Active is
/// signed out. Only the photo and the date of birth can be changed here (applied at once, audited, reviewed by the school).
/// Pages are never cached.
/// </summary>
[Route("student"), StudentPortal]
public class StudentPortalController(ICurrentStudent current, IStudentPortalService portal, IStudentProfileEditService edits,
    IStudentPhotoStore photos, ISchoolCalendarService calendar, SignInManager<AppUser> signIn) : AppController
{
    private int _me;

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        if (current.StudentId is not { } me)
        {
            // Not a student account (the Super Admin, or sign-in switched off): the portal has nobody's records to show.
            context.Result = View("NoStudent");
            return;
        }
        var student = await portal.StudentAsync(me, HttpContext.RequestAborted);
        if (student is null || student.Status != StudentStatus.Active)
        {
            await signIn.SignOutAsync();
            context.Result = Redirect("/account/login");
            return;
        }
        _me = me;
        ViewData["StudentFirstName"] = student.FirstName;
        ViewData["StudentHasPhoto"] = photos.Find(me) is not null;
        await next();
    }

    private ProfileEditor Editor => new(StudentChangeSource.Student, current.UserId, User.FindFirst(Services.Accounts.AccountClaims.DisplayName)?.Value,
        HttpContext.Connection.RemoteIpAddress?.ToString());

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["PortalNav"] = "Home";
        return View(await portal.HomeAsync(_me, ct));
    }

    [HttpGet("profile")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        ViewData["PortalNav"] = "Profile";
        var (year, quarter) = await portal.PeriodAsync(ct);
        return View(new StudentPortalProfileModel { Student = (await portal.StudentAsync(_me, ct))!, HasPhoto = photos.Find(_me) is not null, YearName = year, QuarterName = quarter });
    }

    /// <summary>Only the photo file is bound: nothing else of the record can be posted.</summary>
    [HttpPost("profile/photo"), ValidateAntiForgeryToken, RequestSizeLimit(StudentPhotoRules.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> Photo(IFormFile? photo, CancellationToken ct)
    {
        var result = await edits.SetPhotoAsync(_me, photo, Editor, ct);
        if (result.Ok) Toast("Your photo was updated."); else Toast(result.Error!, "error");
        return Redirect("/student/profile");
    }

    [HttpPost("profile/photo/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto(CancellationToken ct)
    {
        var result = await edits.RemovePhotoAsync(_me, Editor, ct);
        if (result.Ok) Toast("Your photo was removed."); else Toast(result.Error!, "error");
        return Redirect("/student/profile");
    }

    /// <summary>Only the date of birth (and the version seen, for concurrency) is bound.</summary>
    [HttpPost("profile/birthdate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> BirthDate(DateOnly? birthDate, long? version, CancellationToken ct)
    {
        var result = await edits.SetBirthDateAsync(_me, birthDate, version, Editor, ct);
        if (result.Ok) Toast("Your date of birth was saved."); else Toast(result.Error!, "error");
        return Redirect("/student/profile");
    }

    /// <summary>The signed-in student's own photo (never another student's).</summary>
    [HttpGet("photo")]
    public IActionResult OwnPhoto()
    {
        var photo = photos.Find(_me);
        if (photo is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(photo.Path, photo.ContentType);
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance(string? month, CancellationToken ct)
    {
        ViewData["PortalNav"] = "Attendance";
        DateOnly? m = DateOnly.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
        return View(await portal.AttendanceAsync(_me, m, ct));
    }

    [HttpGet("timetable")]
    public async Task<IActionResult> Timetable(string? week, CancellationToken ct)
    {
        ViewData["PortalNav"] = "Timetable";
        var start = SchoolWeek.ParseOrCurrent(week);
        return View(await portal.TimetableAsync(_me, start, ct));
    }

    [HttpGet("calendar")]
    public async Task<IActionResult> Calendar(CancellationToken ct)
    {
        ViewData["PortalNav"] = "Calendar";
        var (year, events) = await calendar.StudentEventsAsync(ct);
        return View(new StudentPortalCalendarModel { YearName = year, Events = events, Today = SchoolTime.Today });
    }
}
