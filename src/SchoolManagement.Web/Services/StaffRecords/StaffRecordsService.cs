using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.OrgStructure;

namespace SchoolManagement.Web.Services.StaffRecords;

// ============================================================ view data

/// <summary>The profile tabs (each its own page).</summary>
public enum StaffTab { Overview, Personal, Employment, Qualifications, Organization, Documents, Tasks, Duties, Notes, Source }

/// <summary>The employment state computed from the record only (never invented): archived, contract ended, not started, probation, active.</summary>
public sealed record StaffStatus(string Label, string Tone, string? Hint);

public sealed record StaffAccountInfo(string? Email, bool IsDisabled, DateTime? LastLoginAt, DateTime CreatedAt);

/// <summary>Everything the profile header and the tab bar need, for every tab.</summary>
public sealed class StaffProfileHeader
{
    public required int Id { get; init; }
    public required string FullName { get; init; }
    public required bool IsManagement { get; init; }
    public string? JobTitle { get; init; }
    public int? DepartmentId { get; init; }
    public string? Department { get; init; }
    public string? Subcategory { get; init; }
    public string? Subject { get; init; }
    public bool IsHead { get; init; }
    public StaffOrgSummary Org { get; init; } = StaffOrgSummary.Empty;
    public ManagementMemberRow? Member { get; init; }

    public string? Phone { get; init; }
    public string? SecondaryPhone { get; init; }
    public string? Email { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public DateOnly? AppointedOn { get; init; }

    public DateOnly? ContractStart { get; init; }
    public DateOnly? ContractEnd { get; init; }
    public int? ProbationLength { get; init; }
    public ProbationUnit? ProbationUnit { get; init; }
    public DateOnly? ProbationStart { get; init; }
    public DateOnly? ProbationEnd { get; init; }
    public EmploymentType? EmploymentType { get; init; }
    public WorkingHoursType? WorkingHoursType { get; init; }
    public TimeOnly? WorkStart { get; init; }
    public TimeOnly? WorkEnd { get; init; }
    public IReadOnlyList<DayOfWeek> WorkingDays { get; init; } = [];

    public DateTime? ArchivedAt { get; init; }
    public string? ArchiveReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public string? PhotoUrl { get; init; }
    public StaffAccountInfo? Account { get; init; }
    public required TaskCounts Tasks { get; init; }
    public int Qualifications { get; init; }
    public int Notes { get; init; }
    public int SourceValues { get; init; }
    public int OpenSourceIssues { get; init; }
    /// <summary>Of <see cref="OpenSourceIssues"/>: qualification values (hiring report, Staff List column D) awaiting a decision.</summary>
    public int OpenQualificationReviews { get; init; }
    public int Duties { get; init; }
    public bool CanSeeDocuments { get; init; }

    /// <summary>The Super Admin: personal, employment, qualifications, HR notes, history and source data are shown only then.</summary>
    public required bool CanSeeRecord { get; init; }
    /// <summary>/staff/{id} (Super Admin) or /management/members/{id} (Organizational Structure grant, Management Team only).</summary>
    public required string BaseUrl { get; init; }
    public required StaffStatus Status { get; init; }
    public DateOnly Today { get; init; }

    public string? OrgUnit => Org.Primary?.Unit;
    public string PositionTitle => Org.Primary?.DisplayTitle ?? Member?.PositionName ?? JobTitle ?? (IsManagement ? "Management Team" : "Academic staff");
    public string TypeName => IsManagement ? "Management Team" : "Academic staff";
    public string SectionName => Member is { } m ? ManagementTeams.Name(m) : "Academic Staff";
    public string SectionHref => Member is { } m ? ManagementTeams.Href(m) : "/staff/academic";
    public string Href(StaffTab tab) => tab == StaffTab.Overview ? BaseUrl : $"{BaseUrl}/{Slug(tab)}";

    public static string Slug(StaffTab tab) => tab switch
    {
        StaffTab.Personal => "personal",
        StaffTab.Employment => "employment",
        StaffTab.Qualifications => "qualifications",
        StaffTab.Organization => "organization",
        StaffTab.Documents => "documents",
        StaffTab.Tasks => "tasks",
        StaffTab.Duties => "duties",
        StaffTab.Notes => "notes",
        StaffTab.Source => "source",
        _ => "",
    };

    /// <summary>
    /// The profile's navigation, in order. The workbook values (<see cref="StaffTab.Source"/>) are not one of its sections: the
    /// Super Admin reaches them from the data review (Overview alert, Staff › Data review › Staff workbook review), see <see cref="CanOpen"/>.
    /// </summary>
    public IReadOnlyList<StaffTab> Tabs
    {
        get
        {
            if (!CanSeeRecord) return [StaffTab.Overview, StaffTab.Organization, StaffTab.Tasks];
            var tabs = new List<StaffTab> { StaffTab.Overview, StaffTab.Personal, StaffTab.Employment, StaffTab.Qualifications, StaffTab.Organization };
            if (CanSeeDocuments) tabs.Add(StaffTab.Documents);
            tabs.AddRange([StaffTab.Tasks, StaffTab.Duties, StaffTab.Notes]);
            return tabs;
        }
    }

    /// <summary>The pages this viewer may open: the tabs, and the workbook values page for the Super Admin.</summary>
    public bool CanOpen(StaffTab tab) => Tabs.Contains(tab) || (tab == StaffTab.Source && CanSeeRecord);

    public int? Age => DateOfBirth is { } d ? Today.Year - d.Year - (Today < d.AddYears(Today.Year - d.Year) ? 1 : 0) : null;

    /// <summary>Details the record supports that nobody has entered yet (Super Admin only).</summary>
    public IReadOnlyList<string> Missing
    {
        get
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(Phone)) list.Add("Phone number");
            if (DateOfBirth is null) list.Add("Date of birth");
            if (ContractStart is null) list.Add("Contract start date");
            if (EmploymentType is null) list.Add("Employment type");
            if (Qualifications == 0) list.Add("Qualifications");
            return list;
        }
    }
}

public sealed record StaffChangeRow(long Id, string Field, string? OldValue, string? NewValue, DateTime ChangedAt, string? ChangedBy, string? Source);

public sealed record StaffSourceGroup(string Workbook, string Worksheet, int Row, string SourceName, string? Evidence, IReadOnlyList<StaffSourceValue> Values)
{
    public string Key => $"{Workbook}|{Worksheet}|{Row}";
}

/// <summary>A choice offered for a source value awaiting a decision.</summary>
public sealed record SourceChoice(string Value, string Label, string? Hint = null);

public sealed record SourceReviewItem(StaffSourceValue Value, string? StaffName, string? CurrentValue);

public sealed record SourceReview(IReadOnlyList<SourceReviewItem> Conflicts, IReadOnlyList<SourceReviewItem> Verification,
    IReadOnlyList<StaffSourceGroup> Unmatched, IReadOnlyList<SourceReviewItem> Reviewed, int StaffWithValues, int TotalValues);

public sealed class QualificationInput
{
    public int? Id { get; set; }
    public string? Title { get; set; }
    public string? Specialization { get; set; }
    public string? Institution { get; set; }
    public int? GraduationYear { get; set; }
    public string? Grade { get; set; }
    public string? Notes { get; set; }
    public string? OriginalText { get; set; }
    public string? Source { get; set; }
    /// <summary>The source value a new qualification is recorded from: once saved, that value is marked as reviewed.</summary>
    public int? SourceValueId { get; set; }
    /// <summary>Set by the profile's qualification form: the original wording was shown as an editable field (Super Admin only).</summary>
    public bool EditOriginal { get; set; }
}

// ============================================================ service

public interface IStaffRecordsService
{
    Task<StaffProfileHeader?> HeaderAsync(int id, string baseUrl, bool canSeeRecord, CancellationToken ct = default);
    Task<IReadOnlyList<StaffQualification>> QualificationsAsync(int staffId, CancellationToken ct = default);
    Task<IReadOnlyList<StaffNote>> NotesAsync(int staffId, CancellationToken ct = default);
    Task<IReadOnlyList<StaffSourceValue>> SourceValuesAsync(int staffId, CancellationToken ct = default);
    Task<IReadOnlyList<StaffChangeRow>> ChangesAsync(int staffId, int take, CancellationToken ct = default);

    Task<ServiceResult> SavePersonalAsync(int staffId, DateOnly? dateOfBirth, string? secondaryPhone, CancellationToken ct = default);
    Task<ServiceResult> SaveQualificationAsync(int staffId, QualificationInput input, CancellationToken ct = default);
    Task<ServiceResult> RemoveQualificationAsync(int staffId, int qualificationId, CancellationToken ct = default);
    Task<ServiceResult> AddNoteAsync(int staffId, StaffNoteCategory category, string? text, CancellationToken ct = default);
    Task<ServiceResult> RemoveNoteAsync(int staffId, int noteId, CancellationToken ct = default);

    Task<ServiceResult> SaveSecondaryPhoneAsync(int staffId, string? phone, string source, CancellationToken ct = default);
    Task<string?> SecondaryPhoneAsync(int staffId, CancellationToken ct = default);
    Task<StaffSourceValue?> SourceValueAsync(int staffId, int valueId, CancellationToken ct = default);
    IReadOnlyList<SourceChoice> Choices(StaffSourceValue value);
    Task<ServiceResult> ResolveSourceAsync(int staffId, int valueId, string? choice, string? note, CancellationToken ct = default);
    Task<SourceReview> ReviewAsync(CancellationToken ct = default);
}

public sealed partial class StaffRecordsService(SchoolDbContext db, ICurrentUser user, IManagementService management, IManagementTaskService tasks,
    IOrgStructureService org) : IStaffRecordsService
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private const int AvatarTypeId = 3;
    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public async Task<StaffProfileHeader?> HeaderAsync(int id, string baseUrl, bool canSeeRecord, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.AsNoTracking().Include(x => x.Department).Include(x => x.WorkingDays).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return null;
        var today = SchoolWeek.Today;
        var mm = s as ManagementMember;
        var member = mm is null ? null : await management.GetAsync(id, ct);
        var account = await db.Users.AsNoTracking().Where(u => u.StaffMemberId == id)
            .Select(u => new StaffAccountInfo(u.Email, u.IsDisabled, u.LastLoginAt, u.CreatedAt)).FirstOrDefaultAsync(ct);
        var avatar = await db.StaffDocuments.AsNoTracking()
            .Where(d => d.StaffMemberId == id && d.StaffDocumentTypeId == AvatarTypeId && d.ReplacedById == null && d.RemovedAt == null
                        && d.Status != StaffDocumentStatus.Rejected && ImageExtensions.Contains(d.Extension))
            .OrderByDescending(d => d.UploadedAt).Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);

        return new StaffProfileHeader
        {
            Id = s.Id, FullName = s.FullName, IsManagement = mm is not null, JobTitle = s.JobTitle,
            DepartmentId = s.DepartmentId, Department = s.Department?.Name, Subcategory = s.Subcategory, Subject = s.Subject,
            IsHead = await db.DepartmentHeads.AnyAsync(h => h.TeacherId == id && h.IsCurrent, ct),
            Org = await org.StaffAsync(id, ct), Member = member,
            Phone = s.ContactNumber, SecondaryPhone = s.SecondaryContactNumber, Email = mm?.Email, AppointedOn = mm?.AppointedOn,
            DateOfBirth = canSeeRecord ? s.DateOfBirth : null,
            ContractStart = s.ContractStartDate, ContractEnd = s.ContractEndDate, ProbationLength = s.ProbationLength, ProbationUnit = s.ProbationUnit,
            ProbationStart = s.ProbationStartDate, ProbationEnd = s.ProbationEndDate, EmploymentType = s.EmploymentType,
            WorkingHoursType = s.WorkingHoursType, WorkStart = s.WorkStart, WorkEnd = s.WorkEnd,
            WorkingDays = StaffEmploymentService.Week.Where(d => s.WorkingDays.Any(w => w.Day == d)).ToList(),
            ArchivedAt = s.ArchivedAt, ArchiveReason = s.ArchiveReason, CreatedAt = s.CreatedAt, UpdatedAt = s.UpdatedAt,
            PhotoUrl = canSeeRecord && avatar is { } doc ? $"/hr/documents/{doc}/file" : null,
            Account = canSeeRecord ? account : null,
            Tasks = await tasks.CountsAsync(id, ct),
            Qualifications = canSeeRecord ? await db.StaffQualifications.CountAsync(q => q.StaffMemberId == id, ct) : 0,
            Notes = canSeeRecord ? await db.StaffNotes.CountAsync(n => n.StaffMemberId == id && n.RemovedAt == null, ct) : 0,
            SourceValues = canSeeRecord ? await db.StaffSourceValues.CountAsync(v => v.StaffMemberId == id, ct) : 0,
            OpenSourceIssues = canSeeRecord ? await db.StaffSourceValues.CountAsync(v => v.StaffMemberId == id && v.ReviewedAt == null
                && (v.Status == StaffSourceStatus.Conflict || v.Status == StaffSourceStatus.NeedsVerification), ct) : 0,
            OpenQualificationReviews = canSeeRecord ? await db.StaffSourceValues.CountAsync(v => v.StaffMemberId == id && v.ReviewedAt == null
                && (v.Status == StaffSourceStatus.Conflict || v.Status == StaffSourceStatus.NeedsVerification)
                && (v.Field == StaffSourceField.Qualification
                    || (v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == "Sheet1" && v.Column == "D")), ct) : 0,
            Duties = await db.DutyStaffAssignments.CountAsync(a => a.StaffMemberId == id, ct),
            CanSeeDocuments = canSeeRecord,
            CanSeeRecord = canSeeRecord, BaseUrl = baseUrl, Today = today,
            Status = Status(s, today),
        };
    }

    public static StaffStatus Status(StaffMember s, DateOnly today)
    {
        static string D(DateOnly d) => d.ToString("d MMM yyyy", C);
        if (s.ArchivedAt is not null) return new("Archived", "neutral", s.ArchiveReason ?? "No longer current staff");
        if (s.ContractEndDate is { } end && end < today) return new("Contract ended", "error", "Ended " + D(end));
        if (s.ContractStartDate is { } start && start > today) return new("Starts " + D(start), "info", "Contract not started yet");
        if (s.ProbationStartDate is { } ps && s.ProbationEndDate is { } pe && ps <= today && today <= pe) return new("On probation", "warning", "Until " + D(pe));
        // Without contract dates THRYD only knows the person is current staff (not archived): it does not claim more.
        if (s.ContractStartDate is null) return new("Current staff", "success", "No contract dates recorded");
        return new("Active", "success", s.ContractEndDate is { } e ? "Contract until " + D(e) : "Ongoing contract");
    }

    public async Task<IReadOnlyList<StaffQualification>> QualificationsAsync(int staffId, CancellationToken ct = default) =>
        await db.StaffQualifications.AsNoTracking().Where(q => q.StaffMemberId == staffId)
            .OrderBy(q => q.SortOrder).ThenByDescending(q => q.GraduationYear).ThenBy(q => q.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<StaffNote>> NotesAsync(int staffId, CancellationToken ct = default) =>
        await db.StaffNotes.AsNoTracking().Where(n => n.StaffMemberId == staffId).OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<StaffSourceValue>> SourceValuesAsync(int staffId, CancellationToken ct = default) =>
        await db.StaffSourceValues.AsNoTracking().Where(v => v.StaffMemberId == staffId)
            .OrderBy(v => v.Workbook).ThenBy(v => v.Worksheet).ThenBy(v => v.RowNumber).ThenBy(v => v.Column).ToListAsync(ct);

    public async Task<IReadOnlyList<StaffChangeRow>> ChangesAsync(int staffId, int take, CancellationToken ct = default)
    {
        var rows = await db.StaffChangeLogs.AsNoTracking().Where(c => c.StaffMemberId == staffId).OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id)
            .Take(take).ToListAsync(ct);
        var departments = rows.Any(r => r.Field == nameof(StaffMember.DepartmentId))
            ? await db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id.ToString(C), d => d.Name, ct) : [];
        var custom = rows.Any(r => r.Field == nameof(ManagementMember.CustomPositionId))
            ? await db.ManagementCustomPositions.AsNoTracking().ToDictionaryAsync(d => d.Id.ToString(C), d => d.Title, ct) : [];
        string? Show(string field, string? v) => v is null ? null : field switch
        {
            nameof(StaffMember.DepartmentId) => departments.GetValueOrDefault(v, "Department #" + v),
            nameof(ManagementMember.CustomPositionId) => custom.GetValueOrDefault(v, "Position #" + v),
            nameof(ManagementMember.Position) => Enum.TryParse<ManagementPosition>(v, out var p) ? ManagementPositions.Name(p) : v,
            nameof(StaffMember.EmploymentType) => v == nameof(Entities.EmploymentType.PartTime) ? "Part time" : v == nameof(Entities.EmploymentType.FullTime) ? "Full time" : v,
            nameof(StaffMember.ContractStartDate) or nameof(StaffMember.ContractEndDate) or nameof(StaffMember.DateOfBirth) or nameof(StaffMember.ProbationStartDate)
                or nameof(StaffMember.ProbationEndDate) or nameof(ManagementMember.AppointedOn)
                => DateOnly.TryParseExact(v, "yyyy-MM-dd", C, DateTimeStyles.None, out var d) ? d.ToString("d MMM yyyy", C) : v,
            _ => v,
        };
        return rows.Select(r => new StaffChangeRow(r.Id, SchoolDbContext.TrackedStaffFields.GetValueOrDefault(r.Field, r.Field),
            Show(r.Field, r.OldValue), Show(r.Field, r.NewValue), r.ChangedAt, r.ChangedBy, r.Source)).ToList();
    }

    // ------------------------------------------------------------------ edits (each change is recorded by the change history)

    public async Task<ServiceResult> SavePersonalAsync(int staffId, DateOnly? dateOfBirth, string? secondaryPhone, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.FirstOrDefaultAsync(x => x.Id == staffId, ct);
        if (s is null) return ServiceResult.Fail("", "This staff member no longer exists.");
        var today = SchoolWeek.Today;
        if (dateOfBirth is { } dob && (dob > today.AddYears(-14) || dob < today.AddYears(-90)))
            return ServiceResult.Fail("DateOfBirth", "Enter a date of birth between 14 and 90 years ago.");
        if (CheckSecondaryPhone(secondaryPhone, s.ContactNumber, out var phone) is { } error) return ServiceResult.Fail("SecondaryPhone", error);
        s.DateOfBirth = dateOfBirth;
        s.SecondaryContactNumber = phone.Length == 0 ? null : phone;
        using (StaffChangeScope.Begin(null, "Staff profile · Personal details"))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    /// <summary>
    /// The second phone number, checked the same way as the main one (kept as text: leading zeros and +20 stay; Arabic digits
    /// become Latin). Empty clears it. Returns the error, or null with the cleaned value. It may not repeat the main number.
    /// </summary>
    public static string? CheckSecondaryPhone(string? value, string? primary, out string cleaned)
    {
        cleaned = TextNormalizer.CleanPhone(value);
        if (cleaned.Length > StaffMember.ContactMaxLength) return $"Use {StaffMember.ContactMaxLength} characters or fewer.";
        if (!TextNormalizer.IsValidPhone(cleaned)) return "Enter a valid phone number: digits, spaces or dashes, optional + at the start (6–15 digits).";
        if (cleaned.Length > 0 && StaffSourceImporter.PhoneKey(cleaned) == StaffSourceImporter.PhoneKey(primary))
            return "This is already the main phone number.";
        return null;
    }

    public Task<string?> SecondaryPhoneAsync(int staffId, CancellationToken ct = default) =>
        db.StaffMembers.Where(s => s.Id == staffId).Select(s => s.SecondaryContactNumber).FirstOrDefaultAsync(ct);

    public async Task<ServiceResult> SaveSecondaryPhoneAsync(int staffId, string? phone, string source, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.FirstOrDefaultAsync(x => x.Id == staffId, ct);
        if (s is null) return ServiceResult.Fail("", "This staff member no longer exists.");
        if (CheckSecondaryPhone(phone, s.ContactNumber, out var cleaned) is { } error) return ServiceResult.Fail("SecondaryContactNumber", error);
        var value = cleaned.Length == 0 ? null : cleaned;
        if (s.SecondaryContactNumber == value) return ServiceResult.Ok(s.Id);
        s.SecondaryContactNumber = value;          // the main number is never touched here
        using (StaffChangeScope.Begin(null, source))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    public async Task<ServiceResult> SaveQualificationAsync(int staffId, QualificationInput x, CancellationToken ct = default)
    {
        if (!await db.StaffMembers.AnyAsync(s => s.Id == staffId, ct)) return ServiceResult.Fail("", "This staff member no longer exists.");
        var title = TextNormalizer.CleanText(x.Title);
        var result = ServiceResult.Ok();
        if (title.Length == 0) result.AddError(nameof(x.Title), "Enter the qualification or degree.");
        Check(result, nameof(x.Title), title, StaffQualification.TitleMaxLength);
        Check(result, nameof(x.Specialization), x.Specialization, StaffQualification.SpecializationMaxLength);
        Check(result, nameof(x.Institution), x.Institution, StaffQualification.InstitutionMaxLength);
        Check(result, nameof(x.Grade), x.Grade, StaffQualification.GradeMaxLength);
        Check(result, nameof(x.Notes), x.Notes, StaffQualification.NotesMaxLength);
        if (x.GraduationYear is { } y && (y < StaffQualification.MinYear || y > SchoolWeek.Today.Year + 1))
            result.AddError(nameof(x.GraduationYear), $"Enter a year between {StaffQualification.MinYear} and {SchoolWeek.Today.Year + 1}.");
        if (!result.Succeeded) return result;

        StaffQualification q;
        if (x.Id is { } id)
        {
            q = await db.StaffQualifications.FirstOrDefaultAsync(r => r.Id == id && r.StaffMemberId == staffId, ct)
                ?? throw new InvalidOperationException("Qualification not found.");
        }
        else
        {
            var order = await db.StaffQualifications.Where(r => r.StaffMemberId == staffId).Select(r => (int?)r.SortOrder).MaxAsync(ct) ?? 0;
            q = new StaffQualification
            {
                StaffMemberId = staffId, SortOrder = order + 1, CreatedBy = user.AccountName(),
                // A qualification added from a source value keeps that value verbatim and where it came from.
                OriginalText = string.IsNullOrEmpty(x.OriginalText) ? null : Cut(x.OriginalText, StaffQualification.OriginalTextMaxLength),
                Source = string.IsNullOrWhiteSpace(x.Source) ? "Staff profile" : Cut(x.Source, StaffQualification.SourceMaxLength),
            };
            db.StaffQualifications.Add(q);
        }
        q.Title = title;
        q.Specialization = Clean(x.Specialization);
        q.Institution = Clean(x.Institution);
        q.GraduationYear = x.GraduationYear;
        q.Grade = Clean(x.Grade);
        q.Notes = Clean(x.Notes);
        if (x.Id is not null && x.EditOriginal && user.IsSuperAdmin)
            q.OriginalText = string.IsNullOrWhiteSpace(x.OriginalText) ? null : Cut(x.OriginalText.Trim(), StaffQualification.OriginalTextMaxLength);
        q.UpdatedBy = user.AccountName();
        if (x.Id is null && x.SourceValueId is { } sid
            && await db.StaffSourceValues.FirstOrDefaultAsync(v => v.Id == sid && v.StaffMemberId == staffId && v.ReviewedAt == null, ct) is { } from)
        {
            from.ReviewedAt = DateTime.UtcNow;
            from.ReviewedBy = user.AccountName();
            from.Resolution = Cut($"Recorded as a qualification: {title}.", StaffSourceValue.ResolutionMaxLength);
        }
        using (StaffChangeScope.Begin(null, "Staff profile · Qualifications"))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(q.Id);
    }

    public async Task<ServiceResult> RemoveQualificationAsync(int staffId, int qualificationId, CancellationToken ct = default)
    {
        var q = await db.StaffQualifications.FirstOrDefaultAsync(r => r.Id == qualificationId && r.StaffMemberId == staffId, ct);
        if (q is null) return ServiceResult.Fail("", "This qualification no longer exists.");
        db.StaffQualifications.Remove(q);
        using (StaffChangeScope.Begin(null, "Staff profile · Qualifications"))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddNoteAsync(int staffId, StaffNoteCategory category, string? text, CancellationToken ct = default)
    {
        if (!await db.StaffMembers.AnyAsync(s => s.Id == staffId, ct)) return ServiceResult.Fail("", "This staff member no longer exists.");
        var body = (text ?? "").Trim();
        if (body.Length == 0) return ServiceResult.Fail("Text", "Write the note.");
        if (body.Length > StaffNote.TextMaxLength) return ServiceResult.Fail("Text", $"Use {StaffNote.TextMaxLength} characters or fewer.");
        if (!Enum.IsDefined(category)) category = StaffNoteCategory.General;
        db.StaffNotes.Add(new StaffNote { StaffMemberId = staffId, Category = category, Text = body, Source = "Staff profile", CreatedAt = DateTime.UtcNow, CreatedBy = user.AccountName() });
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveNoteAsync(int staffId, int noteId, CancellationToken ct = default)
    {
        var n = await db.StaffNotes.FirstOrDefaultAsync(r => r.Id == noteId && r.StaffMemberId == staffId && r.RemovedAt == null, ct);
        if (n is null) return ServiceResult.Fail("", "This note no longer exists.");
        n.RemovedAt = DateTime.UtcNow;
        n.RemovedBy = user.AccountName();
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    // ------------------------------------------------------------------ source values: decisions

    public Task<StaffSourceValue?> SourceValueAsync(int staffId, int valueId, CancellationToken ct = default) =>
        db.StaffSourceValues.AsNoTracking().FirstOrDefaultAsync(v => v.Id == valueId && v.StaffMemberId == staffId, ct);

    /// <summary>The possible readings of a source date: as stored, and day/month swapped when both are 12 or less.</summary>
    public static IReadOnlyList<DateOnly> DateReadings(string value)
    {
        int day, month, year;
        var typed = false;
        if (ExcelDate().Match(value) is { Success: true } e)
        {
            year = int.Parse(e.Groups[1].Value, C); month = int.Parse(e.Groups[2].Value, C); day = int.Parse(e.Groups[3].Value, C);
        }
        else if (DayFirstDate().Match(value) is { Success: true } t)
        {
            // Typed source dates are dd/MM/yyyy (9/11/2026 = 9 November 2026): one reading, never swapped.
            day = int.Parse(t.Groups[1].Value, C); month = int.Parse(t.Groups[2].Value, C); year = int.Parse(t.Groups[3].Value, C);
            typed = true;
        }
        else return [];
        var list = new List<DateOnly>();
        if (month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)) list.Add(new DateOnly(year, month, day));
        if (!typed && day != month && day is >= 1 and <= 12 && month >= 1 && month <= DateTime.DaysInMonth(year, day)) list.Add(new DateOnly(year, day, month));
        return list;
    }

    [GeneratedRegex(@"^Excel date (\d{4})-(\d{2})-(\d{2})$")]
    private static partial Regex ExcelDate();

    [GeneratedRegex(@"^\s*(\d{1,2})[/|](\d{1,2})[/|](\d{4})\s*$")]
    private static partial Regex DayFirstDate();

    public IReadOnlyList<SourceChoice> Choices(StaffSourceValue v)
    {
        var keep = new SourceChoice("keep", "Keep THRYD as it is", "The source value stays on record as reviewed.");
        switch (v.Field)
        {
            case StaffSourceField.Phone:
                var phone = StaffSourceImporter.PhoneKey(v.Value);
                if (phone.Length < 6) return [keep];
                return [keep, new("phone", $"Use {phone} as the phone number", "Replaces the current number; the change is recorded."),
                    new("phone2", $"Use {phone} as the second phone number")];
            case StaffSourceField.DateOfBirth:
                return [keep, .. DateReadings(v.Value).Select(d => new SourceChoice("date:" + d.ToString("yyyy-MM-dd", C), $"Date of birth is {d.ToString("d MMMM yyyy", C)}"))];
            case StaffSourceField.StartDate:
                return [keep, .. DateReadings(v.Value).Select(d => new SourceChoice("date:" + d.ToString("yyyy-MM-dd", C),
                    $"Contract start date is {d.ToString("d MMMM yyyy", C)}", "Staff attendance expects this person from that day."))];
            case StaffSourceField.Qualification or StaffSourceField.Unlabelled:
                return [new("keep", "Keep it as source information only", "No qualification is recorded from it; use \"Add as qualification\" to record one.")];
            default:
                return [new("keep", "Mark as reviewed")];
        }
    }

    public async Task<ServiceResult> ResolveSourceAsync(int staffId, int valueId, string? choice, string? note, CancellationToken ct = default)
    {
        var v = await db.StaffSourceValues.FirstOrDefaultAsync(x => x.Id == valueId && x.StaffMemberId == staffId, ct);
        if (v is null) return ServiceResult.Fail("", "This source value is not on this staff member's record.");
        var s = await db.StaffMembers.FirstAsync(x => x.Id == staffId, ct);
        var options = Choices(v);
        if (choice is null || options.All(o => o.Value != choice)) return ServiceResult.Fail("choice", "Choose what to do with this value.");
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > 300 }) return ServiceResult.Fail("note", "Use 300 characters or fewer.");

        string resolution;
        switch (choice)
        {
            case "keep":
                resolution = "Reviewed: THRYD kept as it is.";
                break;
            case "phone" or "phone2":
                var phone = StaffSourceImporter.PhoneKey(v.Value);
                var owner = await db.StaffMembers.AsNoTracking().Where(o => o.Id != staffId && o.ArchivedAt == null && (o.NormalizedContact == phone || o.NormalizedContact == "2" + phone))
                    .Select(o => new { o.Id, o.FullName }).FirstOrDefaultAsync(ct);
                if (owner is not null) return ServiceResult.Fail("choice", $"{phone} is the phone number of #{owner.Id} {owner.FullName}. Resolve that first.");
                if (choice == "phone")
                {
                    resolution = $"Applied as the phone number (was {s.ContactNumber ?? "empty"}).";
                    s.ContactNumber = phone;
                    s.NormalizedContact = TextNormalizer.PhoneKey(phone);
                }
                else
                {
                    resolution = $"Applied as the second phone number (was {s.SecondaryContactNumber ?? "empty"}).";
                    s.SecondaryContactNumber = phone;
                }
                break;
            default:
                var date = DateOnly.ParseExact(choice["date:".Length..], "yyyy-MM-dd", C);
                if (v.Field == StaffSourceField.DateOfBirth)
                {
                    resolution = $"Applied as the date of birth: {date.ToString("d MMM yyyy", C)} (was {(s.DateOfBirth is { } was ? was.ToString("d MMM yyyy", C) : "empty")}).";
                    s.DateOfBirth = date;
                }
                else
                {
                    if (s.ContractEndDate is { } end && end < date) return ServiceResult.Fail("choice", "The contract end date is earlier than this date. Change the contract first.");
                    if (s.ProbationStartDate is { } ps && ps < date) return ServiceResult.Fail("choice", "The probation period starts before this date. Change the employment details first.");
                    resolution = $"Applied as the contract start date: {date.ToString("d MMM yyyy", C)} (was {(s.ContractStartDate is { } was ? was.ToString("d MMM yyyy", C) : "empty")}).";
                    s.ContractStartDate = date;
                }
                break;
        }

        var now = DateTime.UtcNow;
        var by = user.AccountName();
        // The other open values of the same field on this record are decided together (one decision per field).
        var siblings = await db.StaffSourceValues.Where(x => x.StaffMemberId == staffId && x.Field == v.Field && x.Id != v.Id && x.ReviewedAt == null
            && (x.Status == StaffSourceStatus.Conflict || x.Status == StaffSourceStatus.NeedsVerification)).ToListAsync(ct);
        v.ReviewedAt = now; v.ReviewedBy = by; v.Resolution = Cut(resolution + (note is null ? "" : " Note: " + note), StaffSourceValue.ResolutionMaxLength);
        foreach (var o in siblings) { o.ReviewedAt = now; o.ReviewedBy = by; o.Resolution = Cut($"Decided with source value #{v.Id}: {resolution}", StaffSourceValue.ResolutionMaxLength); }
        using (StaffChangeScope.Begin(null, $"Staff profile · Source review ({v.Workbook} · {v.Worksheet} · row {v.RowNumber} · column {v.Column})"))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<SourceReview> ReviewAsync(CancellationToken ct = default)
    {
        var values = await db.StaffSourceValues.AsNoTracking().ToListAsync(ct);
        var staff = await db.StaffMembers.AsNoTracking().Select(s => new { s.Id, s.FullName, s.ContactNumber, s.DateOfBirth, s.ContractStartDate })
            .ToDictionaryAsync(s => s.Id, ct);
        SourceReviewItem Item(StaffSourceValue v)
        {
            var s = v.StaffMemberId is { } id && staff.TryGetValue(id, out var row) ? row : null;
            var current = s is null ? null : v.Field switch
            {
                StaffSourceField.Phone => s.ContactNumber,
                StaffSourceField.DateOfBirth => s.DateOfBirth?.ToString("d MMM yyyy", C),
                StaffSourceField.StartDate => s.ContractStartDate?.ToString("d MMM yyyy", C),
                _ => null,
            };
            return new SourceReviewItem(v, s?.FullName, current);
        }
        var open = values.Where(v => v.IsOpen && v.StaffMemberId is not null).OrderBy(v => staff.GetValueOrDefault(v.StaffMemberId!.Value)?.FullName).ThenBy(v => v.Workbook).ThenBy(v => v.RowNumber).ToList();
        var unmatched = values.Where(v => v.StaffMemberId is null)
            .GroupBy(v => (v.Workbook, v.Worksheet, v.RowNumber))
            .Select(g => new StaffSourceGroup(g.Key.Workbook, g.Key.Worksheet, g.Key.RowNumber, g.First().SourceName, g.First().Note ?? g.First().MatchEvidence,
                g.OrderBy(v => v.Column).ToList()))
            .OrderBy(g => g.Workbook).ThenBy(g => g.Worksheet).ThenBy(g => g.Row).ToList();
        return new SourceReview(
            open.Where(v => v.Status == StaffSourceStatus.Conflict).Select(Item).ToList(),
            open.Where(v => v.Status == StaffSourceStatus.NeedsVerification).Select(Item).ToList(),
            unmatched,
            values.Where(v => v.ReviewedAt is not null).OrderByDescending(v => v.ReviewedAt).Select(Item).ToList(),
            values.Where(v => v.StaffMemberId is not null).Select(v => v.StaffMemberId).Distinct().Count(), values.Count);
    }

    /// <summary>A source value's rows grouped per source row (workbook · worksheet · row), in source order.</summary>
    public static IReadOnlyList<StaffSourceGroup> Group(IEnumerable<StaffSourceValue> values) =>
        values.GroupBy(v => (v.Workbook, v.Worksheet, v.RowNumber))
            .Select(g => new StaffSourceGroup(g.Key.Workbook, g.Key.Worksheet, g.Key.RowNumber, g.First().SourceName, g.First().MatchEvidence, g.OrderBy(v => v.Column.Length).ThenBy(v => v.Column).ToList()))
            .OrderBy(g => SourceOrder(g.Workbook, g.Worksheet)).ThenBy(g => g.Row).ToList();

    public static int SourceOrder(string workbook, string worksheet) => (workbook, worksheet) switch
    {
        (StaffSourceImporter.StaffListFile, "Sheet1") => 0,
        (StaffSourceImporter.HiringReportFile, _) => 1,
        (StaffSourceImporter.OlderReportFile, _) => 2,
        _ => 3,
    };

    /// <summary>A short, plain description of a source workbook.</summary>
    public static string SourceDescription(string workbook, string worksheet) => (workbook, worksheet) switch
    {
        (StaffSourceImporter.StaffListFile, "Sheet1") => "Staff list · current employees",
        (StaffSourceImporter.StaffListFile, "Sheet3") => "Staff list · older teacher list (not a roster source)",
        (StaffSourceImporter.HiringReportFile, _) => "Hiring report · new employees",
        (StaffSourceImporter.OlderReportFile, _) => "Older copy of the hiring report",
        _ => "Source workbook",
    };

    private static void Check(ServiceResult r, string field, string? value, int max)
    {
        if (value is not null && value.Trim().Length > max) r.AddError(field, $"Use {max} characters or fewer.");
    }

    private static string? Clean(string? value) => TextNormalizer.CleanText(value) is { Length: > 0 } v ? v : null;
    private static string Cut(string value, int max) => value.Length > max ? value[..max] : value;
}
