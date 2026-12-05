using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Excel;
using SchoolManagement.Web.Services.Hr;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// A refused HR permission (<see cref="HrAccessDeniedException"/>, or the Super Admin-only Permissions page) answers 403:
/// the explanation page, or JSON for AJAX — the same response as the sign-in least-privilege filter.
/// </summary>
public sealed class HrDeniedAttribute : Attribute, IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not UnauthorizedAccessException denied) return;
        context.ExceptionHandled = true;
        context.Result = Denied(context, denied.Message);
    }

    public static IActionResult Denied(FilterContext context, string message)
    {
        if (context.HttpContext.Request.IsAjax())
            return new JsonResult(new { success = false, message }) { StatusCode = StatusCodes.Status403Forbidden };
        return new ViewResult
        {
            ViewName = "~/Views/Hr/Denied.cshtml",
            StatusCode = StatusCodes.Status403Forbidden,
            ViewData = new ViewDataDictionary(context.HttpContext.RequestServices.GetRequiredService<IModelMetadataProvider>(), context.ModelState) { ["Message"] = message },
        };
    }
}

/// <summary>Base of the HR pages: the denied filter, and a 403 for a permission that is not held.</summary>
[HrDenied]
public abstract class HrAreaController : AppController
{
    protected IActionResult Forbidden(string message = HrAccess.DeniedMessage)
    {
        if (IsAjax) return AjaxFailure(message, StatusCodes.Status403Forbidden);
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["Message"] = message;
        return View("~/Views/Hr/Denied.cshtml");
    }

    protected IActionResult Result(ServiceResult result, string message, string? redirect = null)
    {
        if (result.Succeeded) return IsAjax ? AjaxSuccess(message, redirect) : RedirectWithToast(message, redirect);
        var first = result.Errors.FirstOrDefault().Value ?? "This could not be saved.";
        if (IsAjax) return AjaxFailure(first);
        Toast(first, "error");
        return Redirect(redirect ?? (Request.Headers.Referer.ToString() is { Length: > 0 } back ? back : "/hr"));
    }

    private IActionResult RedirectWithToast(string message, string? redirect)
    {
        Toast(message);
        return Redirect(redirect ?? (Request.Headers.Referer.ToString() is { Length: > 0 } back ? back : "/hr"));
    }
}

// ============================================================ Documents Center

[Route("hr/documents")]
[StaffAccess(StaffAccessRule.Self)]
public sealed class HrDocumentsController(IStaffDocumentService documents) : HrAreaController
{
    /// <summary>Every staff member's documents at a glance (within the person's document permissions).</summary>
    [HttpGet("")]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> Index([FromQuery] StaffDocumentQuery query, CancellationToken ct)
    {
        // A category now has its own page: earlier links (?type=…) open it with the same filters.
        if (query.Type is { } type && !IsAjax)
        {
            var rest = string.Join("&", new[] { ("search", query.Search), ("department", query.Department), ("category", query.Category), ("state", query.State) }
                .Where(x => !string.IsNullOrEmpty(x.Item2)).Select(x => $"{x.Item1}={Uri.EscapeDataString(x.Item2!)}"));
            return Redirect($"/hr/documents/category/{type}" + (rest.Length > 0 ? "?" + rest : ""));
        }
        var model = await documents.IndexAsync(query, ct);
        if (model is null) return Forbidden();
        return PageOrPartial(IsAjax ? "_DocumentsList" : "Documents", model);
    }

    /// <summary>
    /// One category folder of the Documents Center: every staff member in the person's scope with their document of the
    /// category (file, status, expiry, last change) and the actions they may take. Filters reload only the list.
    /// </summary>
    [HttpGet("category/{typeId:int}")]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> Folder(int typeId, [FromQuery] StaffDocumentQuery query, CancellationToken ct)
    {
        var model = await documents.CategoryAsync(typeId, query, ct);
        if (model is null) return await documents.IndexAsync(new StaffDocumentQuery(), ct) is null ? Forbidden() : NotFound();
        return PageOrPartial(IsAjax ? "_CategoryList" : "DocumentFolder", model);
    }

    /// <summary>One staff member's documents, by category: their own, or within the person's document permissions.</summary>
    [HttpGet("staff/{id:int}")]
    public async Task<IActionResult> Staff(int id, CancellationToken ct)
    {
        var model = await documents.StaffAsync(id, ct);
        if (model is null) return NotFound();
        if (!model.Rights.View) return Forbidden("You can see your own documents and, with an HR document permission, those of the staff in its scope.");
        return View("StaffDocuments", model);
    }

    /// <summary>The upload form for one category: the one Upload was pressed on (?type=), never chosen in the form.</summary>
    [HttpGet("staff/{id:int}/upload")]
    public async Task<IActionResult> Upload(int id, int? type, CancellationToken ct)
    {
        var page = await documents.StaffAsync(id, ct);
        if (page is null) return NotFound();
        if (!page.Rights.Upload) return Forbidden();
        if (page.UploadTypes.FirstOrDefault(t => t.Id == type) is null)
        {
            const string message = "Use Upload on the document's category to add a document to it.";
            if (IsAjax) return AjaxFailure(message);
            Toast(message, "error");
            return Redirect($"/hr/documents/staff/{id}");
        }
        return PageOrPartial("DocumentUpload", new DocumentUploadModel(page, null, new StaffDocumentForm { StaffMemberId = id, TypeId = type!.Value }));
    }

    [HttpPost("staff/{id:int}/upload")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(TaskAttachmentRules.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, StaffDocumentForm form, IFormFile? file, CancellationToken ct)
    {
        form.StaffMemberId = id;
        await using var stream = file?.OpenReadStream() ?? Stream.Null;
        var result = await documents.UploadAsync(form, file?.FileName, file?.Length ?? 0, stream, null, ct);
        if (result.Succeeded) return Result(result, "Document uploaded.");
        return await UploadForm(id, null, form, result, ct);
    }

    [HttpGet("{docId:int}/replace")]
    public async Task<IActionResult> Replace(int docId, CancellationToken ct)
    {
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        var page = (await documents.StaffAsync(doc.StaffMemberId, ct))!;
        if (!page.Rights.CanReplace(doc)) return Forbidden();
        return PageOrPartial("DocumentUpload", new DocumentUploadModel(page, doc, new StaffDocumentForm
        {
            StaffMemberId = doc.StaffMemberId, TypeId = doc.TypeId, Title = doc.Title, DocumentNumber = doc.Number, IssueDate = doc.IssueDate,
            ExpiryDate = doc.ExpiryDate, Notes = doc.Notes,
        }));
    }

    [HttpPost("{docId:int}/replace")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(TaskAttachmentRules.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Replace(int docId, StaffDocumentForm form, IFormFile? file, CancellationToken ct)
    {
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        await using var stream = file?.OpenReadStream() ?? Stream.Null;
        var result = await documents.UploadAsync(form, file?.FileName, file?.Length ?? 0, stream, docId, ct);
        if (result.Succeeded) return Result(result, "Document replaced. The earlier file is kept in the history.");
        return await UploadForm(doc.StaffMemberId, doc, form, result, ct);
    }

    [HttpGet("{docId:int}/edit")]
    public async Task<IActionResult> Edit(int docId, CancellationToken ct)
    {
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        var page = (await documents.StaffAsync(doc.StaffMemberId, ct))!;
        if (!page.Rights.CanReplace(doc)) return Forbidden();
        return PageOrPartial("DocumentEdit", new DocumentUploadModel(page, doc, new StaffDocumentForm
        {
            StaffMemberId = doc.StaffMemberId, TypeId = doc.TypeId, Title = doc.Title, DocumentNumber = doc.Number, IssueDate = doc.IssueDate,
            ExpiryDate = doc.ExpiryDate, Notes = doc.Notes,
        }));
    }

    [HttpPost("{docId:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int docId, StaffDocumentForm form, CancellationToken ct)
    {
        var result = await documents.EditAsync(docId, form, ct);
        if (result.Succeeded) return Result(result, "Document details saved.");
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        AddErrors(result);
        return FormView("DocumentEdit", new DocumentUploadModel((await documents.StaffAsync(doc.StaffMemberId, ct))!, doc, form));
    }

    [HttpGet("{docId:int}/review")]
    public async Task<IActionResult> Review(int docId, CancellationToken ct)
    {
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        var page = (await documents.StaffAsync(doc.StaffMemberId, ct))!;
        if (!page.Rights.Verify) return Forbidden("Verifying documents needs the “Verify documents” permission for this staff member, and nobody verifies their own.");
        return PageOrPartial("DocumentReview", new DocumentUploadModel(page, doc, new StaffDocumentForm()));
    }

    [HttpPost("{docId:int}/review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int docId, bool verified, string? note, CancellationToken ct)
    {
        var result = await documents.SetStatusAsync(docId, verified, note, ct);
        if (result.Succeeded) return Result(result, verified ? "Document verified." : "Document rejected. The staff member can upload a new file.");
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        AddErrors(result);
        ViewData["Note"] = note;
        return FormView("DocumentReview", new DocumentUploadModel((await documents.StaffAsync(doc.StaffMemberId, ct))!, doc, new StaffDocumentForm()));
    }

    [HttpGet("{docId:int}/remove")]
    public async Task<IActionResult> Remove(int docId, CancellationToken ct)
    {
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        var page = (await documents.StaffAsync(doc.StaffMemberId, ct))!;
        if (!page.Rights.Remove) return Forbidden();
        return PageOrPartial("DocumentRemove", new DocumentUploadModel(page, doc, new StaffDocumentForm()));
    }

    [HttpPost("{docId:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int docId, string? reason, CancellationToken ct)
    {
        var result = await documents.RemoveAsync(docId, reason, ct);
        if (result.Succeeded) return Result(result, "Document removed. It stays in the document history.");
        var doc = await documents.GetAsync(docId, ct);
        if (doc is null) return NotFoundResult("Document not found.");
        AddErrors(result);
        ViewData["Reason"] = reason;
        return FormView("DocumentRemove", new DocumentUploadModel((await documents.StaffAsync(doc.StaffMemberId, ct))!, doc, new StaffDocumentForm()));
    }

    /// <summary>The file: PDFs and images open in the browser, Office files download. Never cached.</summary>
    [HttpGet("{docId:int}/file")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> File(int docId, bool download, CancellationToken ct)
    {
        var file = await documents.OpenAsync(docId, download, ct);
        if (file is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (file.Inline)
        {
            Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(file.FileName)}";
            return File(file.Content, file.ContentType);
        }
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ------------------------------------------------------------------ categories

    [HttpGet("categories")]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> Categories([FromServices] IHrAccess access, CancellationToken ct)
    {
        if (!await access.HasAsync(HrPermission.DocumentTypesManage, ct)) return Forbidden();
        return View("DocumentCategories", await documents.TypesAsync(false, ct));
    }

    /// <summary>Adjust one of the school's approved categories. Categories are never added: the list is fixed (StaffDocumentTypeSeed).</summary>
    [HttpGet("categories/{typeId:int}/edit")]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> Category(int typeId, [FromServices] IHrAccess access, CancellationToken ct)
    {
        if (!await access.HasAsync(HrPermission.DocumentTypesManage, ct)) return Forbidden();
        var t = (await documents.TypesAsync(false, ct)).FirstOrDefault(x => x.Id == typeId);
        if (t is null) return NotFoundResult("Category not found.");
        return PageOrPartial("DocumentCategory", new StaffDocumentTypeForm { Id = t.Id, Name = t.Name, Description = t.Description, IsRequired = t.IsRequired,
            Audience = t.Audience, TracksExpiry = t.TracksExpiry, SortOrder = t.SortOrder, IsActive = t.IsActive });
    }

    [HttpPost("categories/save")]
    [ValidateAntiForgeryToken]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> SaveCategory(StaffDocumentTypeForm form, CancellationToken ct)
    {
        var result = await documents.SaveTypeAsync(form, ct);
        if (result.Succeeded || form.Id is null) return Result(result, "Category saved.", "/hr/documents/categories");
        // The name is the approved one, never taken from the form.
        form.Name = (await documents.TypesAsync(false, ct)).FirstOrDefault(x => x.Id == form.Id)?.Name;
        AddErrors(result);
        return FormView("DocumentCategory", form);
    }

    private async Task<IActionResult> UploadForm(int staffId, StaffDocumentView? doc, StaffDocumentForm form, ServiceResult result, CancellationToken ct)
    {
        var page = await documents.StaffAsync(staffId, ct);
        if (page is null) return NotFoundResult("Staff member not found.");
        AddErrors(result);
        return FormView("DocumentUpload", new DocumentUploadModel(page, doc, form));
    }
}

public sealed record DocumentUploadModel(StaffDocumentsPage Page, StaffDocumentView? Document, StaffDocumentForm Form);

// ============================================================ Requests

[Route("hr/requests")]
[StaffAccess(StaffAccessRule.Self)]
public sealed class HrRequestsController(IHrRequestService requests, IStaffDocumentService documents, ICurrentUser currentUser) : HrAreaController
{
    /// <summary>Requests to decide or follow, within the person's request permissions.</summary>
    [HttpGet("")]
    [StaffAccess(StaffAccessRule.Hr)]
    public async Task<IActionResult> Index([FromQuery] HrRequestQuery query, CancellationToken ct)
    {
        var model = await requests.ListAsync(query, ct);
        if (model is null) return Forbidden();
        return PageOrPartial(IsAjax ? "_RequestsList" : "Requests", model);
    }

    /// <summary>The current staff member's own requests.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken ct) =>
        View("MyRequests", new MyRequestsModel(currentUser.StaffId is not null, currentUser.Name, await requests.MineAsync(ct)));

    [HttpGet("new")]
    public async Task<IActionResult> New(HrRequestType? type, CancellationToken ct) =>
        PageOrPartial("RequestForm", await FormModel(null, new HrRequestForm { Type = type is { } t && Enum.IsDefined(t) ? t : HrRequestType.General }, ct));

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(HrRequestForm form, CancellationToken ct)
    {
        var result = await requests.SubmitAsync(form, ct);
        if (result.Succeeded) return Result(result, "Request submitted.", $"/hr/requests/{result.EntityId}");
        AddErrors(result);
        return FormView("RequestForm", await FormModel(null, form, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await requests.GetAsync(id, ct);
        if (model is null) return NotFound();
        return View("RequestDetails", model);
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var r = await requests.GetAsync(id, ct);
        if (r is null) return NotFoundResult("Request not found.");
        if (!r.CanResubmit) return Forbidden("Only the requester can edit a request, and only when it was returned for clarification.");
        return PageOrPartial("RequestForm", await FormModel(r, new HrRequestForm
            { Type = r.Row.Type, Subject = r.Row.Subject, Details = r.Details, DocumentTypeId = r.DocumentTypeId, DutyAssignmentId = r.Duty?.Id }, ct));
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HrRequestForm form, CancellationToken ct)
    {
        var result = await requests.ResubmitAsync(id, form, ct);
        if (result.Succeeded) return Result(result, "Request resubmitted.", $"/hr/requests/{id}");
        var r = await requests.GetAsync(id, ct);
        if (r is null) return NotFoundResult("Request not found.");
        AddErrors(result);
        return FormView("RequestForm", await FormModel(r, form, ct));
    }

    [HttpPost("{id:int}/decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, HrDecision decision, string? note, CancellationToken ct)
    {
        var result = await requests.DecideAsync(id, decision, note, ct);
        var message = decision switch { HrDecision.Approve => "Request approved.", HrDecision.Reject => "Request rejected.", _ => "Request returned for clarification." };
        return Result(result, message, $"/hr/requests/{id}");
    }

    [HttpPost("{id:int}/withdraw")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id, string? note, CancellationToken ct) =>
        Result(await requests.WithdrawAsync(id, note, ct), "Request withdrawn.", $"/hr/requests/{id}");

    [HttpPost("{id:int}/comment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comment(int id, string? note, CancellationToken ct) =>
        Result(await requests.CommentAsync(id, note, ct), "Comment added.", $"/hr/requests/{id}");

    private async Task<RequestFormModel> FormModel(HrRequestDetail? existing, HrRequestForm form, CancellationToken ct) =>
        new(existing, form, await documents.TypesAsync(true, ct), await requests.MyDutiesAsync(ct), currentUser.StaffId is not null);
}

public sealed record MyRequestsModel(bool HasPerson, string? Name, IReadOnlyList<HrRequestRow> Requests);
public sealed record RequestFormModel(HrRequestDetail? Existing, HrRequestForm Form, IReadOnlyList<StaffDocumentTypeView> DocumentTypes, IReadOnlyList<HrDutyOption> Duties, bool HasPerson);

// ============================================================ Work plans

[Route("hr/work-plans")]
[StaffAccess(StaffAccessRule.Hr)]
public sealed class HrWorkPlansController(IWorkPlanService plans) : HrAreaController
{
    [HttpGet("")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index([FromQuery] WorkPlanQuery query, CancellationToken ct)
    {
        var model = await plans.DayAsync(query, ct);
        if (model is null) return Forbidden();
        return PageOrPartial(IsAjax ? "_WorkPlanDay" : "WorkPlans", model);
    }

    [HttpGet("staff/{id:int}")]
    public async Task<IActionResult> Staff(int id, string? week, CancellationToken ct)
    {
        var model = await plans.WeekAsync(id, SchoolWeek.ParseOrCurrent(week), ct);
        if (model is null) return Forbidden("This staff member's plan is outside your work plan permission.");
        return View("WorkPlanWeek", model);
    }
}

// ============================================================ Reports

[Route("hr/reports")]
[StaffAccess(StaffAccessRule.Hr)]
public sealed class HrReportsController(IHrReportService reports) : HrAreaController
{
    [HttpGet("")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index([FromQuery] HrReportQuery query, CancellationToken ct)
    {
        var model = await reports.BuildAsync(query, ct);
        if (model is null) return Forbidden();
        return PageOrPartial(IsAjax ? "_Report" : "Reports", model);
    }

    [HttpGet("excel")]
    public async Task<IActionResult> Excel([FromQuery] HrReportQuery query, [FromServices] IExcelExportService excel, [FromServices] ISettingsService settings,
        [FromServices] IHrAccess access, CancellationToken ct)
    {
        if (!await access.HasAsync(HrPermission.ReportsExport, ct)) return Forbidden("Downloading reports needs the “Export HR reports” permission.");
        var model = await reports.BuildAsync(query, ct);
        if (model is null) return Forbidden();
        var profile = await settings.GetProfileAsync(ct);
        var bytes = excel.HrReport(model, profile.SchoolName);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"HR {model.Title} {SchoolWeek.Iso(SchoolTime.Current.Today)}.xlsx");
    }
}

// ============================================================ Permissions (Super Admin only)

/// <summary>No [StaffAccess]: with sign-in on, the least-privilege filter keeps it to the Super Admin; the service checks too.</summary>
[Route("hr/permissions")]
public sealed class HrPermissionsController(IHrPermissionService permissions, ICurrentUser currentUser) : HrAreaController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? person, CancellationToken ct)
    {
        if (!currentUser.IsSuperAdmin) return Forbidden(HrPermissionService.DeniedMessage);
        return View("Permissions", await permissions.PageAsync(person, ct));
    }

    [HttpPost("grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(HrGrantForm form, CancellationToken ct)
    {
        var result = await permissions.GrantAsync(form, ct);
        return Result(result, result.EntityId == 1 ? "Permission given." : $"{result.EntityId} permissions given.", "/hr/permissions");
    }

    [HttpPost("{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, CancellationToken ct) =>
        Result(await permissions.RevokeAsync(id, ct), "Permission taken away.", "/hr/permissions");
}
