using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Accounts;
using SchoolManagement.Web.Services.Hr;
using SchoolManagement.Web.Services.StaffRecords;
using SchoolManagement.Web.ViewModels;

namespace SchoolManagement.Web.Controllers;

/// <summary>
/// The one staff profile, for teachers and the Management Team alike, as tabbed pages:
/// <list type="bullet">
/// <item>/staff/{id}/… — every tab, Super Admin only (personal data, employment, qualifications, HR notes, history, source data).</item>
/// <item>/management/members/{id}/… — the same profile for a Management Team member. A staff account with the Organizational
/// Structure permission sees only Overview, Organization and Tasks (no restricted HR data); the Super Admin sees everything.</item>
/// </list>
/// The controller-level grant lets Organizational Structure staff in; every action then checks the prefix and the tab.
/// </summary>
[StaffAccess(StaffAccessRule.OrgStructure)]
public class StaffProfileController(IStaffRecordsService records, ICurrentUser currentUser, IManagementService management, IManagementTaskService tasks,
    IStaffDutyService staffDuty, IWorkloadService workload, IClassTeamService classTeams, IStaffEmploymentService employment, IStaffDocumentService documents,
    Services.OrgStructure.IOrgStructureAccess orgAccess, Services.TeachingRoster.IStaffRosterQuery roster, SchoolDbContext db) : AppController
{
    private const string Staff = "staff/{id:int}";
    private const string Member = "management/members/{id:int}";

    // ------------------------------------------------------------------ access

    private bool ViaManagement => Request.Path.StartsWithSegments("/management");

    /// <summary>The header when this viewer may open <paramref name="tab"/> of this person under the requested prefix; otherwise the refusal.</summary>
    private async Task<(StaffProfileHeader? Header, IActionResult? Refusal)> OpenAsync(int id, StaffTab tab, CancellationToken ct)
    {
        var super = currentUser.IsSuperAdmin;
        if (!ViaManagement && !super) return (null, Denied());
        var baseUrl = ViaManagement ? $"/management/members/{id}" : $"/staff/{id}";
        var header = await records.HeaderAsync(id, baseUrl, super, ct);
        if (header is null) return (null, NotFoundResult("This staff member no longer exists."));
        // The Management Team address is for Management Team members (a teacher's profile lives at /staff/{id}).
        if (ViaManagement && !header.IsManagement)
            return (null, super ? Redirect($"/staff/{id}{(tab == StaffTab.Overview ? "" : "/" + StaffProfileHeader.Slug(tab))}") : NotFoundResult("This Management Team member no longer exists."));
        if (!header.CanOpen(tab)) return (null, Denied());
        return (header, null);
    }

    private IActionResult Denied()
    {
        const string message = "Your account does not have access to this page. Ask the Super Admin if you need it.";
        if (IsAjax) return AjaxFailure(message, StatusCodes.Status403Forbidden);
        return new ViewResult
        {
            ViewName = "~/Views/StaffProfile/Denied.cshtml",
            StatusCode = StatusCodes.Status403Forbidden,
            ViewData = new ViewDataDictionary(HttpContext.RequestServices.GetRequiredService<IModelMetadataProvider>(), ModelState) { ["Message"] = message },
        };
    }

    private IActionResult Page(StaffRecordPage page) => View("~/Views/StaffProfile/" + page.Tab + ".cshtml", page);

    // ------------------------------------------------------------------ tabs

    [HttpGet(Staff), HttpGet(Member)]
    public async Task<IActionResult> Overview(int id, CancellationToken ct)
    {
        // Earlier links filtered the member's task list on this address: they now open the Tasks tab with the same filters.
        if (Request.Query.Count > 0 && !IsAjax) return Redirect($"{Request.Path.Value!.TrimEnd('/')}/tasks{Request.QueryString}");
        if (IsAjax) return await TasksList(id, new TaskListQuery(), ct);
        var (h, refusal) = await OpenAsync(id, StaffTab.Overview, ct);
        if (h is null) return refusal!;
        var recent = await tasks.ListAsync(new TaskListQuery { MemberId = id, Status = "open", PageSize = 5 }, ct);
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Overview,
            RecentTasks = recent.Items,
            Positions = h.IsManagement ? await management.PositionHistoryAsync(id, ct) : [],
            DutySummary = h.CanSeeRecord ? (await staffDuty.ProfileAsync(id, ct))?.Summary : null,
            Qualifications = h.CanSeeRecord ? await records.QualificationsAsync(id, ct) : [],
            Documents = h.CanSeeDocuments ? await documents.StaffAsync(id, ct) : null,
            Changes = h.CanSeeRecord ? await records.ChangesAsync(id, 5, ct) : [],
        });
    }

    [HttpGet(Staff + "/personal"), HttpGet(Member + "/personal")]
    public async Task<IActionResult> Personal(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Personal, ct);
        if (h is null) return refusal!;
        var values = await records.SourceValuesAsync(id, ct);
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Personal,
            SourceValues = values.Where(v => v.Field is StaffSourceField.Name or StaffSourceField.Phone or StaffSourceField.DateOfBirth).ToList(),
        });
    }

    [HttpGet(Staff + "/employment"), HttpGet(Member + "/employment")]
    public async Task<IActionResult> Employment(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Employment, ct);
        if (h is null) return refusal!;
        var values = await records.SourceValuesAsync(id, ct);
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Employment,
            SourceValues = values.Where(v => v.Field is StaffSourceField.JobTitle or StaffSourceField.StartDate or StaffSourceField.Contract).ToList(),
        });
    }

    [HttpGet(Staff + "/qualifications"), HttpGet(Member + "/qualifications")]
    public async Task<IActionResult> Qualifications(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Qualifications, ct);
        if (h is null) return refusal!;
        var values = await records.SourceValuesAsync(id, ct);
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Qualifications,
            Qualifications = await records.QualificationsAsync(id, ct),
            // The hiring report's qualification and year, and the Staff List's column D (no header: shown as written, never renamed).
            SourceValues = values.Where(v => v.Field is StaffSourceField.Qualification or StaffSourceField.GraduationYear
                || (v.Field == StaffSourceField.Unlabelled && v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == "Sheet1" && v.Column == "D")).ToList(),
        });
    }

    [HttpGet(Staff + "/organization"), HttpGet(Member + "/organization")]
    public async Task<IActionResult> Organization(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Organization, ct);
        if (h is null) return refusal!;
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Organization,
            Positions = h.IsManagement ? await management.PositionHistoryAsync(id, ct) : [],
            CanManageOrg = await orgAccess.CanManageAsync(ct),
            Roster = await roster.ProfileAsync(id, ct),
            ClassAssignments = await classTeams.ForStaffAsync(id, ct),
        });
    }

    [HttpGet(Staff + "/documents"), HttpGet(Member + "/documents")]
    public async Task<IActionResult> Documents(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Documents, ct);
        if (h is null) return refusal!;
        return Page(new StaffRecordPage { Header = h, Tab = StaffTab.Documents, Documents = await documents.StaffAsync(id, ct) });
    }

    [HttpGet(Staff + "/tasks"), HttpGet(Member + "/tasks")]
    public async Task<IActionResult> Tasks(int id, [FromQuery] TaskListQuery query, CancellationToken ct)
    {
        if (IsAjax) return await TasksList(id, query, ct);
        var (h, refusal) = await OpenAsync(id, StaffTab.Tasks, ct);
        if (h is null) return refusal!;
        query.MemberId = id;
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Tasks,
            Tasks = new TaskIndexViewModel { Query = query, Result = await tasks.ListAsync(query, ct), Counts = h.Tasks, BaseUrl = h.Href(StaffTab.Tasks) },
            TaskHistory = await tasks.HistoryAsync(id, 40, ct),
        });
    }

    private async Task<IActionResult> TasksList(int id, TaskListQuery query, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Tasks, ct);
        if (h is null) return refusal!;
        query.MemberId = id;
        return PartialView("~/Views/ManagementTasks/_TaskList.cshtml",
            new TaskIndexViewModel { Query = query, Result = await tasks.ListAsync(query, ct), Counts = h.Tasks, BaseUrl = h.Href(StaffTab.Tasks) });
    }

    [HttpGet(Staff + "/duties"), HttpGet(Member + "/duties")]
    public async Task<IActionResult> Duties(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Duties, ct);
        if (h is null) return refusal!;
        var duty = await staffDuty.ProfileAsync(id, ct);
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Duties, Duty = duty,
            Workload = h.IsManagement ? null : await workload.SummaryAsync(id, SchoolWeek.Current, ct),
        });
    }

    [HttpGet(Staff + "/notes"), HttpGet(Member + "/notes")]
    public async Task<IActionResult> Notes(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Notes, ct);
        if (h is null) return refusal!;
        return Page(new StaffRecordPage
        {
            Header = h, Tab = StaffTab.Notes,
            Notes = await records.NotesAsync(id, ct),
            Changes = await records.ChangesAsync(id, 200, ct),
        });
    }

    [HttpGet(Staff + "/source"), HttpGet(Member + "/source")]
    public async Task<IActionResult> Source(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Source, ct);
        if (h is null) return refusal!;
        return Page(new StaffRecordPage { Header = h, Tab = StaffTab.Source, SourceGroups = StaffRecordsService.Group(await records.SourceValuesAsync(id, ct)) });
    }

    /// <summary>
    /// Staff → Staff workbook review (Super Admin): every staff member's open source values (conflicting phones, dates that
    /// cannot be read with certainty), the rows that matched no staff member (kept with their original values; no record was
    /// created for them), and the decisions already taken.
    /// </summary>
    [HttpGet("staff/source-review")]
    public async Task<IActionResult> SourceReview(CancellationToken ct)
    {
        if (!currentUser.IsSuperAdmin) return Denied();
        return View("~/Views/StaffProfile/SourceReview.cshtml", await records.ReviewAsync(ct));
    }

    // ------------------------------------------------------------------ edits (Super Admin: the restricted tabs)

    [HttpGet(Staff + "/personal/edit"), HttpGet(Member + "/personal/edit")]
    public async Task<IActionResult> EditPersonal(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Personal, ct);
        if (h is null) return refusal!;
        return PageOrPartial("~/Views/StaffProfile/PersonalForm.cshtml", new StaffPersonalForm
        {
            StaffId = id, StaffName = h.FullName, BaseUrl = h.BaseUrl, DateOfBirth = h.DateOfBirth, SecondaryPhone = h.SecondaryPhone,
        });
    }

    [HttpPost(Staff + "/personal/edit"), HttpPost(Member + "/personal/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPersonal(int id, StaffPersonalForm model, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Personal, ct);
        if (h is null) return refusal!;
        var result = await records.SavePersonalAsync(id, model.DateOfBirth, model.SecondaryPhone, ct);
        if (result.Succeeded) return Saved("Personal details saved.", h.Href(StaffTab.Personal));
        AddErrors(result);
        model.StaffId = id; model.StaffName = h.FullName; model.BaseUrl = h.BaseUrl;
        return FormView("~/Views/StaffProfile/PersonalForm.cshtml", model);
    }

    [HttpGet(Staff + "/employment/edit"), HttpGet(Member + "/employment/edit")]
    public async Task<IActionResult> EditEmployment(int id, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Employment, ct);
        if (h is null) return refusal!;
        var presets = StaffEmploymentService.ProbationPresets;
        var days = h.ProbationUnit == ProbationUnit.Days && h.ProbationLength is { } l && presets.Contains(l) ? l : (int?)null;
        return PageOrPartial("~/Views/StaffProfile/EmploymentForm.cshtml", new StaffEmploymentForm
        {
            StaffId = id, StaffName = h.FullName, BaseUrl = h.BaseUrl,
            ContractStartDate = h.ContractStart, ContractEndDate = h.ContractEnd, ProbationDays = days, ProbationStartDate = days is null ? null : h.ProbationStart,
            LegacyProbation = days is null && h.ProbationLength is { } legacy ? StaffProfileText.Probation(legacy, h.ProbationUnit) : null,
            EmploymentType = h.EmploymentType, WorkingDays = h.WorkingDays.ToList(), WorkingHoursType = h.WorkingHoursType,
            WorkStart = h.WorkStart?.ToString("HH:mm"), WorkEnd = h.WorkEnd?.ToString("HH:mm"),
        });
    }

    [HttpPost(Staff + "/employment/edit"), HttpPost(Member + "/employment/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEmployment(int id, StaffEmploymentForm model, [FromForm] bool keepProbation, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Employment, ct);
        if (h is null) return refusal!;
        model.StaffId = id; model.StaffName = h.FullName; model.BaseUrl = h.BaseUrl;
        var result = await employment.SaveAsync(id, model.Input(), ct);
        if (result.Succeeded)
        {
            // An earlier probation that is not a 30/60/90-day preset is kept as it was unless a preset was chosen.
            if (keepProbation && model.ProbationDays is null && h.ProbationLength is not null)
            {
                var s = await db.StaffMembers.FirstAsync(x => x.Id == id, ct);
                (s.ProbationLength, s.ProbationUnit, s.ProbationStartDate, s.ProbationEndDate) = (h.ProbationLength, h.ProbationUnit, h.ProbationStart, h.ProbationEnd);
                await db.SaveChangesAsync(ct);
            }
            return Saved("Employment details saved.", h.Href(StaffTab.Employment));
        }
        AddErrors(result);
        model.LegacyProbation = keepProbation && h.ProbationLength is { } legacy ? StaffProfileText.Probation(legacy, h.ProbationUnit) : null;
        return FormView("~/Views/StaffProfile/EmploymentForm.cshtml", model);
    }

    [HttpGet(Staff + "/qualifications/add"), HttpGet(Member + "/qualifications/add")]
    public async Task<IActionResult> AddQualification(int id, int? fromSource, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Qualifications, ct);
        if (h is null) return refusal!;
        var model = new StaffQualificationForm { StaffId = id, StaffName = h.FullName, BaseUrl = h.BaseUrl };
        // From a source value: its checked English reading is offered when there is one (QualificationReadings), otherwise the
        // text as written; the source text itself is always kept verbatim as the original.
        if (fromSource is { } sid && await records.SourceValueAsync(id, sid, ct) is { } v)
        {
            model.FromSource = sid;
            var reading = QualificationReadings.Read(v.Value);
            model.Input.Title = reading?.Title ?? TextNormalizer.CleanText(v.Value);
            (model.Input.Specialization, model.Input.Institution, model.Input.Grade) = (reading?.Specialization, reading?.Institution, reading?.Grade);
            model.Input.OriginalText = v.Value;
            model.Input.Source = $"{v.Workbook} · {v.Worksheet} · row {v.RowNumber} · column {v.Column}{(v.Header is null ? " (no header)" : "")}";
        }
        return PageOrPartial("~/Views/StaffProfile/QualificationForm.cshtml", model);
    }

    [HttpGet(Staff + "/qualifications/{qid:int}/edit"), HttpGet(Member + "/qualifications/{qid:int}/edit")]
    public async Task<IActionResult> EditQualification(int id, int qid, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Qualifications, ct);
        if (h is null) return refusal!;
        var q = (await records.QualificationsAsync(id, ct)).FirstOrDefault(x => x.Id == qid);
        if (q is null) return NotFoundResult("This qualification no longer exists.");
        return PageOrPartial("~/Views/StaffProfile/QualificationForm.cshtml", new StaffQualificationForm
        {
            StaffId = id, StaffName = h.FullName, BaseUrl = h.BaseUrl,
            Input = new QualificationInput
            {
                Id = q.Id, Title = q.Title, Specialization = q.Specialization, Institution = q.Institution, GraduationYear = q.GraduationYear,
                Grade = q.Grade, Notes = q.Notes, OriginalText = q.OriginalText, Source = q.Source,
            },
        });
    }

    [HttpPost(Staff + "/qualifications/save"), HttpPost(Member + "/qualifications/save"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveQualification(int id, StaffQualificationForm model, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Qualifications, ct);
        if (h is null) return refusal!;
        if (model.Input.Id is null && model.FromSource is { } sid)
        {
            // The original text and its source are taken from the stored value, never from the form.
            var v = await records.SourceValueAsync(id, sid, ct);
            model.Input.OriginalText = v?.Value;
            model.Input.SourceValueId = v?.Id;
            model.Input.Source = v is null ? null : $"{v.Workbook} · {v.Worksheet} · row {v.RowNumber} · column {v.Column}{(v.Header is null ? " (no header)" : "")}";
        }
        else if (model.Input.Id is null) { model.Input.OriginalText = null; model.Input.Source = null; }
        var result = await records.SaveQualificationAsync(id, model.Input, ct);
        if (result.Succeeded) return Saved("Qualification saved.", h.Href(StaffTab.Qualifications));
        AddErrors(result);
        model.StaffId = id; model.StaffName = h.FullName; model.BaseUrl = h.BaseUrl;
        return FormView("~/Views/StaffProfile/QualificationForm.cshtml", model);
    }

    [HttpPost(Staff + "/qualifications/{qid:int}/delete"), HttpPost(Member + "/qualifications/{qid:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQualification(int id, int qid, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Qualifications, ct);
        if (h is null) return refusal!;
        var result = await records.RemoveQualificationAsync(id, qid, ct);
        return result.Succeeded ? Saved("Qualification removed. The change is kept in the history.", h.Href(StaffTab.Qualifications)) : Failed(result);
    }

    [HttpPost(Staff + "/notes/add"), HttpPost(Member + "/notes/add"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, StaffNoteCategory category, string? text, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Notes, ct);
        if (h is null) return refusal!;
        var result = await records.AddNoteAsync(id, category, text, ct);
        return result.Succeeded ? Saved("Note added.", h.Href(StaffTab.Notes)) : Failed(result);
    }

    [HttpPost(Staff + "/notes/{noteId:int}/remove"), HttpPost(Member + "/notes/{noteId:int}/remove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveNote(int id, int noteId, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Notes, ct);
        if (h is null) return refusal!;
        var result = await records.RemoveNoteAsync(id, noteId, ct);
        return result.Succeeded ? Saved("Note removed. It stays in the record as removed.", h.Href(StaffTab.Notes)) : Failed(result);
    }

    [HttpGet(Staff + "/source/{valueId:int}/resolve"), HttpGet(Member + "/source/{valueId:int}/resolve")]
    public async Task<IActionResult> Resolve(int id, int valueId, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Source, ct);
        if (h is null) return refusal!;
        var v = await records.SourceValueAsync(id, valueId, ct);
        if (v is null) return NotFoundResult("This source value is not on this staff member's record.");
        return PageOrPartial("~/Views/StaffProfile/ResolveForm.cshtml", ResolveModel(h, v));
    }

    [HttpPost(Staff + "/source/{valueId:int}/resolve"), HttpPost(Member + "/source/{valueId:int}/resolve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, int valueId, string? choice, string? note, CancellationToken ct)
    {
        var (h, refusal) = await OpenAsync(id, StaffTab.Source, ct);
        if (h is null) return refusal!;
        var result = await records.ResolveSourceAsync(id, valueId, choice, note, ct);
        if (result.Succeeded) return Saved("Decision recorded.", h.Href(StaffTab.Source));
        AddErrors(result);
        var v = await records.SourceValueAsync(id, valueId, ct);
        if (v is null) return NotFoundResult("This source value is not on this staff member's record.");
        var model = ResolveModel(h, v);
        model.Choice = choice; model.Note = note;
        return FormView("~/Views/StaffProfile/ResolveForm.cshtml", model);
    }

    private StaffSourceResolveForm ResolveModel(StaffProfileHeader h, StaffSourceValue v) => new()
    {
        StaffId = h.Id, StaffName = h.FullName, BaseUrl = h.BaseUrl, Value = v, Choices = records.Choices(v),
        Current = v.Field switch
        {
            StaffSourceField.Phone => h.Phone,
            StaffSourceField.DateOfBirth => h.DateOfBirth is { } d ? StaffProfileText.Day(d) : null,
            StaffSourceField.StartDate => h.ContractStart is { } s ? StaffProfileText.Day(s) : null,
            _ => null,
        },
    };

    private IActionResult Saved(string message, string redirect)
    {
        if (IsAjax) return AjaxSuccess(message, redirect);
        Toast(message);
        return Redirect(redirect);
    }

    private IActionResult Failed(ServiceResult result)
    {
        var message = result.Errors.FirstOrDefault().Value ?? "Nothing was changed.";
        if (IsAjax) return AjaxFailure(message);
        Toast(message, "error");
        var back = Request.Headers.Referer.ToString();
        return Redirect(Uri.TryCreate(back, UriKind.Absolute, out var u) && u.Host == Request.Host.Host && Url.IsLocalUrl(u.PathAndQuery) ? u.PathAndQuery : "/staff");
    }
}

/// <summary>Plain-text helpers shared by the profile pages.</summary>
public static class StaffProfileText
{
    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    public static string Day(DateOnly? d) => d is { } v ? Day(v) : "";

    public static string Probation(int length, ProbationUnit? unit) => unit switch
    {
        ProbationUnit.Weeks => Ui.Plural(length, "week", "weeks"),
        ProbationUnit.Months => Ui.Plural(length, "month", "months"),
        _ => Ui.Plural(length, "day", "days"),
    };
}
