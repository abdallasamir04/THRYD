using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Common;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Excel;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Controllers;

[StaffAccess(StaffAccessRule.StudentRecords)]
public class StudentsController(IStudentService students, IClassService classes, IExcelExportService excel, IArrivalService arrivals,
    IStudentRecordsAccess access, IStudentProfileService profiles, IStudentPhotoStore photos) : AppController
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Students landing page (sidebar → Students): Belongings, Student Attendance and Behavioural / Discipline.
    /// Each card opens the existing module at its own route (/belongings, /attendance); the student list stays at /students.
    /// </summary>
    [HttpGet("/students/hub")]
    public async Task<IActionResult> Hub(CancellationToken ct)
    {
        var total = await students.CountAsync(ct);
        var active = (await classes.OptionsAsync(null, ct)).Count;
        return View("~/Views/Staff/Hub.cshtml", new HubViewModel
        {
            Title = "Students",
            Subtitle = $"{Common.Ui.Plural(total, "student", "students")} across {Common.Ui.Plural(active, "active class", "active classes")}. Choose an area.",
            Crumbs = [("Dashboard", "/"), ("Students", null)],
            Large = true,
            Variant = "three",
            Nav = "Students",
            StudentDownloads = true,
            Cards =
            [
                new("/belongings", "inbox", "Belongings",
                    "Daily personal belongings and academic materials per student, with readiness by day, week and quarter.", "Personal belongings · academic materials", "teal"),
                new("/attendance", "clock", "Student Attendance",
                    "School Attendance for the whole day and Session Attendance for every scheduled lesson, with absence alerts.", "School · Sessions · Alerts", "blue"),
                new("/students/behaviour", "flag", "Behavioural / Discipline",
                    "Official student incident reports, and the discipline section.", "Incident · Discipline", "amber"),
            ],
            Extra = [("Student list", "/students", "users"), ("Import students", "/import-export?kind=Students", "upload")],
        });
    }

    // ------------------------------------------------------------------ student profile (one page per tab)

    /// <summary>
    /// Student profile → Overview: identity, quick statistics and a compact summary of the student's information. The full
    /// information and the operational records each have their own tab.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Profile(int id, string? from, string? to, string? order, CancellationToken ct)
    {
        // Links saved before the attendance history had its own page keep working: its filters open that page.
        if (from is not null || to is not null || order is not null)
            return RedirectToAction(nameof(Attendance), new { id, from, to, order });
        if (await profiles.HeaderAsync(id, ct) is not { } header) return NotFound();
        return View(new StudentOverviewViewModel
        {
            Header = header,
            Attendance = (await arrivals.StudentHistoryAsync(id, null, null, true, ct)).Summary,
        });
    }

    /// <summary>Student profile → Personal Information.</summary>
    [HttpGet("/students/profile/{id:int}/personal")]
    public Task<IActionResult> Personal(int id, CancellationToken ct) => InfoPage(id, "Personal", ct);

    /// <summary>Student profile → Academic Information.</summary>
    [HttpGet("/students/profile/{id:int}/academic")]
    public Task<IActionResult> Academic(int id, CancellationToken ct) => InfoPage(id, "Academic", ct);

    /// <summary>Student profile → Parent / Guardian.</summary>
    [HttpGet("/students/profile/{id:int}/guardian")]
    public Task<IActionResult> Guardian(int id, CancellationToken ct) => InfoPage(id, "Guardian", ct);

    private async Task<IActionResult> InfoPage(int id, string view, CancellationToken ct) =>
        await profiles.HeaderAsync(id, ct) is { } header ? View(view, new StudentInfoViewModel { Header = header }) : NotFound();

    /// <summary>Student profile → Attendance &amp; Records: the Arrival &amp; Attendance History (recorded days only), its statistics and corrections.</summary>
    [HttpGet("/students/profile/{id:int}/attendance")]
    public async Task<IActionResult> Attendance(int id, string? from, string? to, string? order, CancellationToken ct)
    {
        if (await profiles.HeaderAsync(id, ct) is not { } header) return NotFound();
        static DateOnly? Parse(string? v) => DateOnly.TryParseExact(v, "yyyy-MM-dd", out var d) ? d : null;
        var newestFirst = order != "oldest";
        return View(new StudentAttendanceViewModel
        {
            Header = header,
            History = await arrivals.StudentHistoryAsync(id, Parse(from), Parse(to), newestFirst, ct),
            From = from,
            To = to,
            NewestFirst = newestFirst,
        });
    }

    /// <summary>Student profile → Class Transfer History (every recorded transfer, newest first; never changed here).</summary>
    [HttpGet("/students/profile/{id:int}/transfers")]
    public async Task<IActionResult> Transfers(int id, CancellationToken ct)
    {
        if (await profiles.HeaderAsync(id, ct) is not { } header) return NotFound();
        return View(new StudentTransfersViewModel { Header = header, TransferHistory = await students.GetTransferHistoryAsync(id, ct) });
    }

    /// <summary>
    /// The student's profile photo (Student Records access, like the profile). The URL carries the photo's version, so the
    /// browser may keep it; a replaced photo gets a new URL.
    /// </summary>
    [HttpGet("/students/photo/{id:int}")]
    public IActionResult Photo(int id)
    {
        if (photos.Find(id) is not { } photo) return NotFound();
        Response.Headers.CacheControl = "private, max-age=2592000";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(photo.Path, photo.ContentType);
    }

    [HttpGet]
    public async Task<IActionResult> Transfer(int id, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var student = await students.GetAsync(id, ct);
        if (student is null) return NotFoundResult("This student no longer exists.");

        var model = new StudentTransferModel
        {
            StudentId = id,
            Student = student,
            AvailableClasses = await classes.AllOptionsAsync(ct),
        };
        return PageOrPartial("Transfer", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(int id, StudentTransferModel model, [FromServices] ICurrentUser currentUser, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var student = await students.GetAsync(id, ct);
        if (student is null) return NotFoundResult("This student no longer exists.");

        var result = await students.TransferClassAsync(id, model.TargetClassId, currentUser.Name, ct);
        if (result.Succeeded)
        {
            var targetClass = (await classes.GetAsync(model.TargetClassId, ct))?.Name ?? "new class";
            var message = $"{student.FullName} was transferred to {targetClass}.";
            if (IsAjax) return AjaxSuccess(message);
            Toast(message);
            return RedirectToAction(nameof(Profile), new { id });
        }

        AddErrors(result);
        model.StudentId = id;
        model.Student = student;
        model.AvailableClasses = await classes.AllOptionsAsync(ct);
        return FormView("Transfer", model);
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] StudentListQuery query, CancellationToken ct)
    {
        var model = new StudentIndexViewModel
        {
            Query = query,
            Result = await students.ListAsync(query, ct),
            ShowSecondLanguage = await students.AnySecondLanguageAsync(query, ct),
            Classes = await classes.AllOptionsAsync(ct),
            TotalStudents = await students.CountAsync(ct),
            CanEdit = await access.CanEditAsync(ct),
        };
        return IsAjax ? PartialView("_Table", model) : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var student = await students.GetAsync(id, ct);
        if (student is null) return NotFoundResult("This student no longer exists.");
        return PageOrPartial("Details", student);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? classId, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var model = new StudentFormModel { SchoolClassId = classId, ClassOptions = await classes.OptionsAsync(null, ct) };
        return PageOrPartial("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentFormModel model, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        model.Id = null;
        if (ModelState.IsValid)
        {
            var result = await students.CreateAsync(model.FullName, model.SchoolClassId!.Value, ct, model.Details());
            if (result.Succeeded) return Saved($"{model.FullName.Trim()} was added.");
            AddErrors(result);
        }
        model.ClassOptions = await classes.OptionsAsync(model.SchoolClassId, ct);
        return FormView("Form", model);
    }

    /// <summary>
    /// Add a student from inside a class. The class comes from the route, never from a form field, so
    /// the form shows no class dropdown and a tampered field cannot move the student elsewhere.
    /// </summary>
    [HttpGet("/classes/{classId:int}/students/create")]
    public async Task<IActionResult> CreateInClass(int classId, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var cls = await classes.GetAsync(classId, ct);
        if (cls is null) return NotFoundResult("This class no longer exists.");
        return PageOrPartial("Form", new StudentFormModel { SchoolClassId = classId, LockedClass = cls });
    }

    [HttpPost("/classes/{classId:int}/students/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInClass(int classId, StudentFormModel model, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var cls = await classes.GetAsync(classId, ct);
        if (cls is null) return NotFoundResult("This class no longer exists.");
        model.Id = null;
        model.SchoolClassId = classId;
        ModelState.Remove(nameof(StudentFormModel.SchoolClassId));
        if (ModelState.IsValid)
        {
            var result = await students.CreateAsync(model.FullName, classId, ct, model.Details());
            if (result.Succeeded)
            {
                var message = $"{model.FullName.Trim()} was added to {cls.Name}.";
                if (IsAjax) return AjaxSuccess(message);
                Toast(message);
                return RedirectToAction(nameof(Index), new { classId });
            }
            AddErrors(result);
        }
        model.LockedClass = await classes.GetAsync(classId, ct) ?? cls;
        return FormView("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var student = await students.GetAsync(id, ct);
        if (student is null) return NotFoundResult("This student no longer exists.");
        // Every stored value is put back in the form, so saving an unrelated change never empties a field.
        var model = new StudentFormModel
        {
            Id = student.Id,
            FullName = student.FullName,
            SchoolClassId = student.ClassId,
            BirthDate = student.BirthDate,
            AdmissionApplicationDate = student.AdmissionApplicationDate,
            DismissalMethod = student.DismissalMethod,
            ParentContactNumber = student.ParentContactNumber,
            CurrentPhotoUrl = photos.Find(id)?.Url(id),
            ClassOptions = await classes.OptionsAsync(student.ClassId, ct),
        };
        return PageOrPartial("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormModel model, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        model.Id = id;
        // The photo is checked before anything is saved: an unusable file leaves the student unchanged.
        MemoryStream? photo = null;
        string? photoExtension = null;
        if (model.Photo is { } file)
        {
            var (content, extension, error) = await StudentPhotoRules.ReadAsync(file, ct);
            if (error is not null) ModelState.AddModelError(nameof(model.Photo), error);
            (photo, photoExtension) = (content, extension);
        }
        await using (photo)
        {
            if (ModelState.IsValid)
            {
                var result = await students.UpdateAsync(id, model.FullName, model.SchoolClassId!.Value, ct, model.Details());
                if (result.Succeeded)
                {
                    if (photo is not null) await photos.SaveAsync(id, photoExtension!, photo, ct);
                    else if (model.RemovePhoto) photos.Delete(id);
                    return Saved($"{model.FullName.Trim()} was updated.");
                }
                AddErrors(result);
            }
        }
        model.CurrentPhotoUrl = photos.Find(id)?.Url(id);
        var current = await students.GetAsync(id, ct);
        model.ClassOptions = await classes.OptionsAsync(current?.ClassId ?? model.SchoolClassId, ct);
        return FormView("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (!await access.CanEditAsync(ct)) return Denied();
        var student = await students.GetAsync(id, ct);
        var result = await students.DeleteAsync(id, ct);
        if (result.Succeeded) photos.Delete(id);      // the photo belongs to the deleted record only
        var message = result.Succeeded ? $"{student?.FullName} was deleted." : result.Errors[0].Value;
        if (IsAjax) return result.Succeeded ? AjaxSuccess(message) : AjaxFailure(message, 404);
        Toast(message, result.Succeeded ? "success" : "error");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export([FromQuery] StudentListQuery query, CancellationToken ct)
    {
        var rows = await students.ListAllAsync(query, ct);
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Search)) filters.Add($"Search \"{query.Search.Trim()}\"");
        if (query.ClassId is { } classId)
        {
            var c = await classes.GetAsync(classId, ct);
            if (c is not null) filters.Add($"Class: {c.Name}");
        }
        var bytes = excel.Students(rows, filters.Count == 0 ? "All students" : string.Join("; ", filters));
        return File(bytes, ExcelContentType, $"students-{SchoolTime.Now:yyyy-MM-dd}.xlsx");
    }

    /// <summary>Download Report: every student matching the list's filters, in its sort order.</summary>
    [HttpGet]
    public async Task<IActionResult> Pdf([FromQuery] StudentListQuery query, CancellationToken ct)
    {
        var className = query.ClassId is { } classId ? (await classes.GetAsync(classId, ct))?.Name : null;
        return await PdfFile(Services.Pdf.PdfReports.Students(await students.ListAllAsync(query, ct), query.Search, className), ct);
    }

    /// <summary>
    /// Live duplicate check used by the [Remote] rule on StudentFormModel.FullName. The action name must
    /// match that attribute: when it did not, the browser's check got a 404, stayed pending, and the
    /// form never submitted. The server repeats the check on save.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CheckDuplicate(string? fullName, int? schoolClassId, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fullName) || schoolClassId is not > 0) return Json(true);
        var duplicate = await students.FindDuplicateAsync(fullName, schoolClassId.Value, id, ct);
        return duplicate is null ? Json(true) : Json($"\"{duplicate.FullName}\" is already in {duplicate.ClassName}.");
    }

    /// <summary>403: changing student records needs StudentRecords access (checked on the server for every change).</summary>
    private IActionResult Denied()
    {
        if (IsAjax) return AjaxFailure(StudentRecordsAccess.DeniedMessage, StatusCodes.Status403Forbidden);
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Denied");
    }

    private IActionResult Saved(string message)
    {
        if (IsAjax) return AjaxSuccess(message);
        Toast(message);
        return RedirectToAction(nameof(Index));
    }
}
