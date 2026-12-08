using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.StaffRecords;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// Staff → Staff Records (Super Admin only): the administrative employee records, organized like the source workbooks —
/// Current Employees (the Staff List) and New Employees (the hiring report) — plus the review queue of everything the sources
/// leave for a decision. Notes, qualifications and record details are edited here without opening a staff profile, and every
/// change is kept in the field history.
/// No [StaffAccess] grant: a signed-in staff account is refused by the StaffAccessFilter; each action also checks the Super Admin
/// itself, so HR notes, personal data and the history are never shown to anyone else.
/// </summary>
[Route("staff/records")]
public class StaffRecordsController(IStaffRecordsWorkspace records, IStaffRecordsService profileRecords, ICurrentUser currentUser) : AppController
{
    private IActionResult? Refuse()
    {
        if (currentUser.IsSuperAdmin) return null;
        const string message = "Staff Records are open to the Super Admin only.";
        if (IsAjax) return AjaxFailure(message, StatusCodes.Status403Forbidden);
        return StatusCode(StatusCodes.Status403Forbidden, message);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? section, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var s = section?.ToLowerInvariant() switch { "new" => RecordsSection.New, "review" => RecordsSection.Review, _ => RecordsSection.Current };
        return View(await records.PageAsync(s, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var d = await records.DetailsAsync(id, ct);
        return d is null ? NotFoundResult("This staff member no longer exists.") : PageOrPartial("Details", d);
    }

    // ------------------------------------------------------------------ notes

    [HttpGet("{id:int}/notes")]
    public async Task<IActionResult> Notes(int id, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var m = await records.NoteEditorAsync(id, ct);
        return m is null ? NotFoundResult("This staff member no longer exists.") : PageOrPartial("NoteEditor", m);
    }

    [HttpPost("{id:int}/notes"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Notes(int id, string? text, int? currentId, string? reason, string? back, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var result = await records.SaveNoteAsync(id, text, currentId, reason, ct);
        if (result.Succeeded) return Saved("Note saved. The previous version is kept in the history.", back);
        AddErrors(result);
        var m = await records.NoteEditorAsync(id, ct);
        if (m is null) return NotFoundResult("This staff member no longer exists.");
        m.Text = text; m.Reason = reason;
        return FormView("NoteEditor", m);
    }

    // ------------------------------------------------------------------ qualifications

    [HttpGet("{id:int}/qualification")]
    public async Task<IActionResult> Qualification(int id, int? qid, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var m = await records.QualificationEditorAsync(id, qid, null, ct);
        return m is null ? NotFoundResult("This qualification no longer exists.") : PageOrPartial("QualificationEditor", m);
    }

    [HttpGet("{id:int}/qualification/new")]
    public async Task<IActionResult> NewQualification(int id, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var m = await records.QualificationEditorAsync(id, null, new QualificationEditorInput(), ct);
        return m is null ? NotFoundResult("This staff member no longer exists.") : PageOrPartial("QualificationEditor", m);
    }

    [HttpPost("{id:int}/qualification"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Qualification(int id, QualificationEditorInput input, string? back, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var result = await records.SaveQualificationAsync(id, input, ct);
        if (result.Succeeded) return Saved("Qualification saved. The change is kept in the history.", back);
        AddErrors(result, "Input.");
        var m = await records.QualificationEditorAsync(id, input.Id, input, ct);
        return m is null ? NotFoundResult("This qualification no longer exists.") : FormView("QualificationEditor", m);
    }

    // ------------------------------------------------------------------ record details

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var m = await records.DetailsFormAsync(id, ct);
        return m is null ? NotFoundResult("This staff member no longer exists.") : PageOrPartial("DetailsForm", m);
    }

    [HttpPost("{id:int}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RecordDetailsInput input, string? back, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var result = await records.SaveDetailsAsync(id, input, ct);
        if (result.Succeeded) return Saved("Record saved. Every change is kept in the history.", back);
        AddErrors(result, "Input.");
        var m = await records.DetailsFormAsync(id, ct);
        if (m is null) return NotFoundResult("This staff member no longer exists.");
        var form = new RecordDetailsForm { StaffId = m.StaffId, StaffName = m.StaffName, CurrentStart = m.CurrentStart, Input = input };
        return FormView("DetailsForm", form);
    }

    // ------------------------------------------------------------------ history and source decisions

    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> History(int id, string? field, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        if (field is not null && !StaffRecordsWorkspace.HistoryFields.ContainsKey(field)) field = null;
        var details = await records.DetailsAsync(id, ct);
        if (details is null) return NotFoundResult("This staff member no longer exists.");
        ViewData["Field"] = field;
        return PageOrPartial("History", (details.Staff.FullName, id, await records.HistoryAsync(id, field, ct)));
    }

    [HttpGet("{id:int}/source/{valueId:int}/decide")]
    public async Task<IActionResult> Decide(int id, int valueId, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var v = await profileRecords.SourceValueAsync(id, valueId, ct);
        if (v is null) return NotFoundResult("This source value is not on this staff member's record.");
        var d = await records.DetailsAsync(id, ct);
        return PageOrPartial("Decide", new SourceDecision(id, d!.Staff.FullName, v, profileRecords.Choices(v), null, null));
    }

    [HttpPost("{id:int}/source/{valueId:int}/decide"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, int valueId, string? choice, string? note, CancellationToken ct)
    {
        if (Refuse() is { } no) return no;
        var result = await profileRecords.ResolveSourceAsync(id, valueId, choice, note, ct);
        if (result.Succeeded) return Saved("Decision recorded.", "/staff/records?section=review");
        AddErrors(result);
        var v = await profileRecords.SourceValueAsync(id, valueId, ct);
        if (v is null) return NotFoundResult("This source value is not on this staff member's record.");
        var d = await records.DetailsAsync(id, ct);
        return FormView("Decide", new SourceDecision(id, d!.Staff.FullName, v, profileRecords.Choices(v), choice, note));
    }

    private IActionResult Saved(string message, string? back)
    {
        var target = back is { Length: > 0 } b && Url.IsLocalUrl(b) && b.StartsWith("/staff/records", StringComparison.Ordinal) ? b : "/staff/records";
        if (IsAjax) return AjaxSuccess(message, target);
        Toast(message);
        return Redirect(target);
    }

    private void AddErrors(ServiceResult result, string prefix)
    {
        foreach (var (key, message) in result.Errors) ModelState.AddModelError(key.Length == 0 ? "" : prefix + key, message);
    }
}

public sealed record SourceDecision(int StaffId, string StaffName, Entities.StaffSourceValue Value, IReadOnlyList<SourceChoice> Choices, string? Choice, string? Note);
