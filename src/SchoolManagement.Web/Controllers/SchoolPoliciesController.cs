using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.SchoolPolicies;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// School Administration → School Policies. Every staff account may open it to read the published policies (the policies in
/// force apply to every member of staff, like the Discipline Policy). Everything else — drafts, archived policies, adding,
/// editing, attachments, categories, publishing and archiving — is checked in <see cref="ISchoolPolicyService"/> against the
/// School Policies permissions (the Super Admin holds all of them; anyone else only what the Super Admin gives on the
/// Permissions page). A refused permission answers 403 through <see cref="HrDeniedAttribute"/>.
/// </summary>
[HrDenied]
[StaffAccess(StaffAccessRule.Self)]
[Route("school-policies")]
public sealed class SchoolPoliciesController(ISchoolPolicyService policies, ISchoolPolicyAccess access, IModuleGrantService grants, ICurrentUser user) : AppController
{
    public const string Home = "/school-policies";

    private static string V(string name) => $"~/Views/SchoolPolicies/{name}.cshtml";

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] PolicyQuery query, CancellationToken ct) =>
        View(V("Index"), await policies.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct) =>
        await policies.DetailsAsync(id, ct) is { } page ? View(V("Details"), page) : NotFound();

    // ---------------------------------------------------------------- add and edit

    [HttpGet("new")]
    public async Task<IActionResult> New(CancellationToken ct) => View(V("Form"), await policies.NewFormAsync(ct));

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct) =>
        await policies.EditFormAsync(id, ct) is { } form ? View(V("Form"), form) : NotFound();

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(1_000_000)]
    public async Task<IActionResult> Save(PolicyForm form, CancellationToken ct)
    {
        // The service validates everything itself; the attribute messages are not needed twice.
        ModelState.Clear();
        var result = await policies.SaveAsync(form, ct);
        if (result.Succeeded)
        {
            Toast(form.Id is null ? "Policy added as a draft." : "Policy saved.");
            return Redirect($"{Home}/{result.EntityId}");
        }
        AddErrors(result);
        await policies.FillChoicesAsync(form, ct);
        Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return View(V("Form"), form);
    }

    // ---------------------------------------------------------------- status

    [HttpPost("{id:int}/publish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id, string? version, CancellationToken ct) =>
        Done(await policies.PublishAsync(id, version, ct), "Policy published. Every staff member can now read it.", id);

    [HttpPost("{id:int}/unpublish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unpublish(int id, string? version, CancellationToken ct) =>
        Done(await policies.UnpublishAsync(id, version, ct), "Policy unpublished. It is a draft again.", id);

    [HttpPost("{id:int}/archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, string? version, CancellationToken ct) =>
        Done(await policies.ArchiveAsync(id, version, ct), "Policy archived.", id);

    [HttpPost("{id:int}/restore")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, string? version, CancellationToken ct) =>
        Done(await policies.RestoreAsync(id, version, ct), "Policy restored to draft.", id);

    // ---------------------------------------------------------------- attachments

    [HttpPost("{id:int}/attachments")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(TaskAttachmentRules.MaxBytes + 1_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = TaskAttachmentRules.MaxBytes + 1_000_000)]
    public async Task<IActionResult> Attach(int id, IFormFile? file, CancellationToken ct)
    {
        ServiceResult result;
        if (file is null) result = ServiceResult.Fail("File", "Choose the file to attach.");
        else
        {
            await using var stream = file.OpenReadStream();
            result = await policies.AttachAsync(id, file.FileName, file.Length, stream, ct);
        }
        return Done(result, "Document attached.", id, "#attachments");
    }

    [HttpPost("{id:int}/attachments/{attachmentId:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAttachment(int id, int attachmentId, CancellationToken ct) =>
        Done(await policies.RemoveAttachmentAsync(id, attachmentId, ct), "Attachment removed.", id, "#attachments");

    /// <summary>The file: PDFs and images open in the browser, Office files download. Never cached.</summary>
    [HttpGet("{id:int}/attachments/{attachmentId:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Attachment(int id, int attachmentId, bool download, CancellationToken ct)
    {
        var file = await policies.OpenAttachmentAsync(id, attachmentId, download, ct);
        if (file is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (file.Inline)
        {
            Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(file.FileName)}";
            return File(file.Content, file.ContentType);
        }
        return File(file.Content, file.ContentType, file.FileName);
    }

    // ---------------------------------------------------------------- categories

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)
    {
        var rows = await policies.CategoriesAsync(ct);
        ViewData["Rights"] = await SchoolPolicyRights.OfAsync(access, ct);
        return View(V("Categories"), rows);
    }

    [HttpPost("categories/add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string? name, CancellationToken ct) =>
        Back(await policies.AddCategoryAsync(name, ct), "Category added.", $"{Home}/categories");

    [HttpPost("categories/{id:int}/rename")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenameCategory(int id, string? name, CancellationToken ct) =>
        Back(await policies.RenameCategoryAsync(id, name, ct), "Category renamed.", $"{Home}/categories");

    [HttpPost("categories/{id:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCategory(int id, CancellationToken ct) =>
        Back(await policies.RemoveCategoryAsync(id, ct), "Category removed.", $"{Home}/categories");

    // ---------------------------------------------------------------- permissions (Super Admin only)

    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions(CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives School Policies permissions.");
        ViewData["Rights"] = await SchoolPolicyRights.OfAsync(access, ct);
        return View(V("Permissions"), await grants.PageAsync(SchoolPolicyCatalog.Catalog, ct));
    }

    [HttpPost("permissions/grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(ModuleGrantForm form, CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives School Policies permissions.");
        // School Policies permissions always cover the whole school, and there are no role templates.
        form.Scope = ModuleGrantScope.WholeSchool;
        form.TemplateKey = null;
        var result = await grants.GrantAsync(SchoolPolicyCatalog.Catalog, form, ct);
        return Back(result, result.EntityId == 1 ? "Permission given." : $"{result.EntityId} permissions given.", $"{Home}/permissions");
    }

    [HttpPost("permissions/{id:int}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, CancellationToken ct)
    {
        if (!user.IsSuperAdmin) throw new ModuleAccessDeniedException("Only the Super Admin gives School Policies permissions.");
        return Back(await grants.RevokeAsync(SchoolPolicyCatalog.Catalog, id, ct), "Permission taken away.", $"{Home}/permissions");
    }

    // ---------------------------------------------------------------- helpers

    private IActionResult Done(ServiceResult result, string message, int id, string anchor = "") =>
        Back(result, message, $"{Home}/{id}{anchor}");

    private IActionResult Back(ServiceResult result, string message, string redirect)
    {
        if (result.Succeeded)
        {
            if (IsAjax) return AjaxSuccess(message, redirect);
            Toast(message);
        }
        else
        {
            var first = result.Errors.FirstOrDefault().Value ?? "This could not be saved.";
            if (IsAjax) return AjaxFailure(first);
            Toast(first, "error");
        }
        return Redirect(redirect);
    }
}
