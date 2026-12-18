using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed class AdmissionQuery
{
    /// <summary>"open" (default), "all", or a status name.</summary>
    public string? Tab { get; set; }
    public int? Year { get; set; }
    public string? Grade { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record AdmissionRow(int Id, string Number, string ApplicantName, string? ApplicantNameAr, string Grade, AdmissionStatus Status,
    string Guardian, string Phone, DateOnly InquiryDate, string Year, int? StudentId);

public sealed record AdmissionTab(string Key, string Label, int Count);

public sealed class AdmissionListPage
{
    public required AdmissionQuery Query { get; init; }
    public required IReadOnlyList<AdmissionTab> Tabs { get; init; }
    public required PagedResult<AdmissionRow> Rows { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Years { get; init; }
    public required IReadOnlyList<(string Code, string Label)> Grades { get; init; }
    public required bool CanManage { get; init; }
}

public sealed record AdmissionSibling(int StudentId, string StudentName, string ClassName, string MatchedOn);
public sealed record AdmissionGuardianMatch(int GuardianId, string FullName, string Phone, int Students);

public sealed record AdmissionDocumentLine(int TypeId, string TypeName, bool RequiredForAdmission, int? DocumentId, StudentDocumentStatus? Status,
    string? FileName, bool HasFile, bool OriginalSeen)
{
    public long? SizeBytes { get; init; }
    public string? Note { get; init; }

    /// <summary>The type's Health &amp; Clinic classification (O11): true health, false not health, null not assessed.</summary>
    public bool? IsHealthDocument { get; init; }

    /// <summary>A health or not-yet-assessed type: the content never opens here (O13); metadata only.</summary>
    public bool ContentProtected => HealthClinic.HealthDocumentLabels.Protected(IsHealthDocument);

    /// <summary>The file is kept in protected clinic storage (no id, path or link here).</summary>
    public bool KeptByClinic { get; init; }
}

public sealed class AdmissionDetail
{
    public required AdmissionApplication App { get; init; }
    public required string YearName { get; init; }
    public string? PeriodName { get; init; }
    public string? AssessorName { get; init; }
    public string? PlacedClassName { get; init; }
    public required IReadOnlyList<AdmissionSibling> Siblings { get; init; }
    public required IReadOnlyList<AdmissionGuardianMatch> Guardian1Matches { get; init; }
    public required IReadOnlyList<AdmissionGuardianMatch> Guardian2Matches { get; init; }
    public required IReadOnlyList<AdmissionDocumentLine> Documents { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required IReadOnlyList<AdmissionStatus> NextSteps { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanDecide { get; init; }
    public required bool CanEnroll { get; init; }
    public required bool CanSeeRestricted { get; init; }
    public required bool CanManageDocuments { get; init; }
    public required IReadOnlyList<(int Id, string Name, int Students, int Capacity)> ClassOptions { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Staff { get; init; }

    /// <summary>The applicant's age on the admission year's reference date (1 October unless Settings say otherwise), or why it is not shown.</summary>
    public (int Years, int Months)? Age { get; init; }
    public DateOnly? AgeReference { get; init; }
    public string? AgeUnavailable { get; init; }

    /// <summary>The check against the grade's age rule (Settings → Admission age rules).</summary>
    public required AgeCheck AgeCheck { get; init; }
    public required bool CanOverrideAge { get; init; }
}

/// <summary>New inquiry / application and its edits.</summary>
public sealed class AdmissionForm
{
    public int? Id { get; set; }
    public bool AsApplication { get; set; } = true;

    [Required(ErrorMessage = "Choose the academic year.")]
    public int? AcademicYearId { get; set; }

    public int? AdmissionPeriodId { get; set; }

    [Required(ErrorMessage = "Choose the grade applied for.")]
    public string? TargetGrade { get; set; }

    public AdmissionSource Source { get; set; } = AdmissionSource.WalkIn;

    [Required(ErrorMessage = "Enter the child's full name."), StringLength(AdmissionApplication.NameMaxLength)]
    public string? ApplicantName { get; set; }

    [StringLength(AdmissionApplication.NameMaxLength)]
    public string? ApplicantNameAr { get; set; }

    public DateOnly? BirthDate { get; set; }
    public Gender? Gender { get; set; }

    [StringLength(StudentRegistration.NationalityMaxLength)]
    public string? Nationality { get; set; }

    [StringLength(StudentRegistration.NationalIdMaxLength)]
    public string? NationalId { get; set; }

    [StringLength(StudentRegistration.SchoolMaxLength)]
    public string? PreviousSchool { get; set; }

    [StringLength(30)]
    public string? PreviousGrade { get; set; }

    [Required(ErrorMessage = "Enter the guardian's name."), StringLength(Guardian.NameMaxLength)]
    public string? Guardian1Name { get; set; }

    public GuardianRelationship Guardian1Relationship { get; set; } = GuardianRelationship.Father;

    [Required(ErrorMessage = "Enter a phone number for the guardian."), StringLength(Guardian.PhoneMaxLength)]
    public string? Guardian1Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid e-mail address."), StringLength(Guardian.EmailMaxLength)]
    public string? Guardian1Email { get; set; }

    [StringLength(Guardian.NameMaxLength)]
    public string? Guardian2Name { get; set; }

    public GuardianRelationship? Guardian2Relationship { get; set; }

    [StringLength(Guardian.PhoneMaxLength)]
    public string? Guardian2Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid e-mail address."), StringLength(Guardian.EmailMaxLength)]
    public string? Guardian2Email { get; set; }

    [StringLength(AdmissionApplication.NoteMaxLength)]
    public string? Notes { get; set; }

    // Options (filled by the service for the form)
    public IReadOnlyList<(int Id, string Name)> Years { get; set; } = [];
    public IReadOnlyList<(int Id, string Name, int YearId)> Periods { get; set; } = [];
    public IReadOnlyList<(string Code, string Label)> Grades { get; set; } = [];
}

public sealed class AdmissionAssessmentForm
{
    public DateTime? AssessmentAt { get; set; }
    public int? AssessorStaffId { get; set; }
    [StringLength(AdmissionApplication.ShortMaxLength)] public string? AssessmentResult { get; set; }
    [StringLength(AdmissionApplication.NoteMaxLength)] public string? AssessmentNotes { get; set; }
}

public sealed class AdmissionEnrollForm
{
    public int? ClassId { get; set; }
    public DateOnly? AdmissionDate { get; set; }

    /// <summary>The existing guardian to link for contact 1/2; 0 or null = add a new guardian with the application's details.</summary>
    public int? Guardian1LinkId { get; set; }
    public int? Guardian2LinkId { get; set; }
}

public interface IAdmissionService
{
    Task<AdmissionListPage> ListAsync(AdmissionQuery query, CancellationToken ct = default);
    Task<AdmissionDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<AdmissionForm> NewFormAsync(bool asApplication, CancellationToken ct = default);
    Task<AdmissionForm?> EditFormAsync(int id, CancellationToken ct = default);
    Task FillOptionsAsync(AdmissionForm form, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(AdmissionForm form, CancellationToken ct = default);
    Task<ServiceResult> MoveAsync(int id, AdmissionStatus to, string? note, int? waitlistRank, DateOnly? offerExpires, CancellationToken ct = default);
    Task<ServiceResult> AssessAsync(int id, AdmissionAssessmentForm form, CancellationToken ct = default);
    Task<ServiceResult> EnrollAsync(int id, AdmissionEnrollForm form, CancellationToken ct = default);

    /// <summary>Records an authorised decision to proceed although the age check did not pass (reason required).</summary>
    Task<ServiceResult> OverrideAgeAsync(int id, string? reason, CancellationToken ct = default);
}

public sealed class AdmissionService(SchoolDbContext db, IStudentAffairsAccess access, ISerialNumberService serials, IModuleActivityLog activity,
    IStudentService students, ICurrentUser user, ISettingsService settings, HealthClinic.IClinicFileTransfer? clinicFiles = null) : IAdmissionService
{
    /// <summary>Moves an application's clinic files at enrolment (Health &amp; Clinic O12); the same internal transfer when not injected.</summary>
    private readonly HealthClinic.IClinicFileTransfer _clinicFiles = clinicFiles ?? new HealthClinic.ClinicFileTransfer(db, activity, user);

    public const string RecordType = "Admission";
    private const int PageSize = 25;

    private static readonly AdmissionStatus[] Closed = [AdmissionStatus.Enrolled, AdmissionStatus.Rejected, AdmissionStatus.Withdrawn, AdmissionStatus.Declined];

    /// <summary>Where an application may go next, and whether the move is a decision (needs Decide).</summary>
    public static IReadOnlyList<AdmissionStatus> NextOf(AdmissionStatus s) => s switch
    {
        AdmissionStatus.Inquiry => [AdmissionStatus.Applied, AdmissionStatus.Withdrawn],
        AdmissionStatus.Applied => [AdmissionStatus.DocumentsPending, AdmissionStatus.UnderReview, AdmissionStatus.Withdrawn],
        AdmissionStatus.DocumentsPending => [AdmissionStatus.UnderReview, AdmissionStatus.Withdrawn],
        AdmissionStatus.UnderReview => [AdmissionStatus.Assessment, AdmissionStatus.Approved, AdmissionStatus.Waitlisted, AdmissionStatus.Rejected, AdmissionStatus.Withdrawn],
        AdmissionStatus.Assessment => [AdmissionStatus.Approved, AdmissionStatus.Waitlisted, AdmissionStatus.Rejected, AdmissionStatus.Withdrawn],
        AdmissionStatus.Waitlisted => [AdmissionStatus.Approved, AdmissionStatus.Rejected, AdmissionStatus.Withdrawn],
        AdmissionStatus.Approved => [AdmissionStatus.Offered, AdmissionStatus.Withdrawn],
        AdmissionStatus.Offered => [AdmissionStatus.Declined, AdmissionStatus.Withdrawn],
        _ => [],
    };

    public static bool IsDecision(AdmissionStatus to) => to is AdmissionStatus.Approved or AdmissionStatus.Waitlisted or AdmissionStatus.Rejected or AdmissionStatus.Offered;

    private async Task<IQueryable<AdmissionApplication>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        var q = db.AdmissionApplications.AsQueryable();
        if (reach.All) return q;
        var grades = GradeStage.Options().Select(o => o.Code).Where(reach.CoversGrade).ToList();
        return q.Where(a => grades.Contains(a.TargetGrade));
    }

    public async Task<AdmissionListPage> ListAsync(AdmissionQuery query, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.AdmissionsView, ct)).AsNoTracking();
        if (query.Year is { } y) q = q.Where(a => a.AcademicYearId == y);
        if (GradeStage.Parse(query.Grade) is not null) q = q.Where(a => a.TargetGrade == query.Grade!.ToUpper());
        var term = TextNormalizer.CleanText(query.Search);
        if (!string.IsNullOrEmpty(term))
        {
            var digits = SaText.Digits(term);
            q = q.Where(a => a.ApplicantName.Contains(term) || (a.ApplicantNameAr != null && a.ApplicantNameAr.Contains(term)) || a.Number.Contains(term)
                || a.Guardian1Name.Contains(term) || (digits.Length >= 4 && a.Guardian1NormalizedPhone.Contains(digits)));
        }

        var counts = await q.GroupBy(a => a.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        int Count(params AdmissionStatus[] s) => counts.Where(c => s.Contains(c.Key)).Sum(c => c.Count);
        var open = Enum.GetValues<AdmissionStatus>().Except(Closed).ToArray();
        var tabs = new List<AdmissionTab>
        {
            new("open", "Open", Count(open)),
            new("inquiry", "Inquiries", Count(AdmissionStatus.Inquiry)),
            new("review", "In review", Count(AdmissionStatus.Applied, AdmissionStatus.DocumentsPending, AdmissionStatus.UnderReview, AdmissionStatus.Assessment)),
            new("decided", "Approved & offered", Count(AdmissionStatus.Approved, AdmissionStatus.Offered)),
            new("waitlisted", "Waitlisted", Count(AdmissionStatus.Waitlisted)),
            new("enrolled", "Enrolled", Count(AdmissionStatus.Enrolled)),
            new("closed", "Closed", Count(AdmissionStatus.Rejected, AdmissionStatus.Withdrawn, AdmissionStatus.Declined)),
            new("all", "All", counts.Sum(c => c.Count)),
        };
        var tab = (query.Tab ?? "open").ToLowerInvariant();
        q = tab switch
        {
            "inquiry" => q.Where(a => a.Status == AdmissionStatus.Inquiry),
            "review" => q.Where(a => a.Status == AdmissionStatus.Applied || a.Status == AdmissionStatus.DocumentsPending || a.Status == AdmissionStatus.UnderReview || a.Status == AdmissionStatus.Assessment),
            "decided" => q.Where(a => a.Status == AdmissionStatus.Approved || a.Status == AdmissionStatus.Offered),
            "waitlisted" => q.Where(a => a.Status == AdmissionStatus.Waitlisted),
            "enrolled" => q.Where(a => a.Status == AdmissionStatus.Enrolled),
            "closed" => q.Where(a => a.Status == AdmissionStatus.Rejected || a.Status == AdmissionStatus.Withdrawn || a.Status == AdmissionStatus.Declined),
            "all" => q,
            _ => q.Where(a => open.Contains(a.Status)),
        };
        query.Tab = tabs.Any(t => t.Key == tab) ? tab : "open";

        var total = await q.CountAsync(ct);
        var page = Paging.ClampPage(query.Page, total, PageSize);
        query.Page = page;
        var rows = await q.OrderByDescending(a => a.InquiryDate).ThenByDescending(a => a.Id).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(a => new AdmissionRow(a.Id, a.Number, a.ApplicantName, a.ApplicantNameAr, a.TargetGrade, a.Status, a.Guardian1Name, a.Guardian1Phone,
                a.InquiryDate, a.AcademicYear.Name, a.StudentId)).ToListAsync(ct);
        return new AdmissionListPage
        {
            Query = query, Tabs = tabs, Rows = new PagedResult<AdmissionRow> { Items = rows, TotalCount = total, Page = page, PageSize = PageSize },
            Years = await YearsAsync(ct), Grades = GradeStage.Options(),
            CanManage = await access.HasAsync(StudentAffairsPermission.AdmissionsManage, ct),
        };
    }

    private async Task<IReadOnlyList<(int Id, string Name)>> YearsAsync(CancellationToken ct) =>
        (await db.AcademicYears.AsNoTracking().OrderByDescending(y => y.Name).Select(y => new { y.Id, y.Name }).ToListAsync(ct)).Select(y => (y.Id, y.Name)).ToList();

    public async Task<AdmissionDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var app = await (await ReachableAsync(StudentAffairsPermission.AdmissionsView, ct)).AsNoTracking()
            .Include(a => a.AcademicYear).Include(a => a.AdmissionPeriod).Include(a => a.Assessor).Include(a => a.PlacedClass)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return null;

        var phones = new[] { app.Guardian1NormalizedPhone, SaText.Digits(app.Guardian2Phone) }.Where(p => p.Length >= 7).Distinct().ToList();
        var docs = await db.StudentDocuments.AsNoTracking().Where(d => d.ApplicationId == id && d.RemovedAt == null).ToListAsync(ct);
        var docIds = docs.Select(d => d.Id).ToList();
        var keptByClinic = (await db.ClinicFiles.AsNoTracking().Where(f => f.StudentDocumentId != null && docIds.Contains(f.StudentDocumentId.Value))
            .Select(f => f.StudentDocumentId!.Value).ToListAsync(ct)).ToHashSet();
        var types = await db.StudentDocumentTypes.AsNoTracking().Where(t => t.IsActive || docs.Select(d => d.TypeId).Contains(t.Id))
            .OrderBy(t => t.SortOrder).ToListAsync(ct);
        var classes = await db.Classes.AsNoTracking().Where(c => c.IsActive)
            .Select(c => new { c.Id, c.Name, c.SortOrder, c.Capacity, Students = c.Students.Count(s => s.Status == StudentStatus.Active) }).ToListAsync(ct);
        var canSeeRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);

        // Age on the reference date (1 October unless Settings say otherwise) of the admission year, checked against the grade's rule.
        var check = await AgeCheckAsync(app, ct);
        var reference = check.Reference;
        var age = reference is { } rd && app.BirthDate is { } born ? SaCalc.AgeOn(born, rd) : null;
        var ageUnavailable = reference is null ? $"Not available: {Lower(check.Explanation)}"
            : app.BirthDate is null ? "Not available: the date of birth is not recorded."
            : age is null ? "Not available: the date of birth is after the reference date." : null;

        return new AdmissionDetail
        {
            Age = age, AgeReference = reference, AgeUnavailable = ageUnavailable, AgeCheck = check,
            CanOverrideAge = await access.HasAsync(StudentAffairsPermission.AdmissionsAgeOverride, ct),
            App = app, YearName = app.AcademicYear.Name, PeriodName = app.AdmissionPeriod?.Name, AssessorName = app.Assessor?.FullName,
            PlacedClassName = app.PlacedClass?.Name,
            Siblings = await SiblingsAsync(phones, ct),
            Guardian1Matches = await GuardianMatchesAsync(app.Guardian1NormalizedPhone, ct),
            Guardian2Matches = await GuardianMatchesAsync(SaText.Digits(app.Guardian2Phone), ct),
            Documents = types.Select(t =>
            {
                var d = docs.Where(x => x.TypeId == t.Id).OrderByDescending(x => x.Id).FirstOrDefault();
                return new AdmissionDocumentLine(t.Id, t.Name, t.RequiredForAdmission, d?.Id, d?.Status, d?.FileName, d?.StoredName is not null, d?.OriginalSeen ?? false)
                {
                    SizeBytes = d?.SizeBytes, Note = d?.Note, IsHealthDocument = t.IsHealthDocument, KeptByClinic = d is not null && keptByClinic.Contains(d.Id),
                };
            }).ToList(),
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, id, ct),
            NextSteps = NextOf(app.Status),
            CanManage = await access.HasAsync(StudentAffairsPermission.AdmissionsManage, ct),
            CanDecide = await access.HasAsync(StudentAffairsPermission.AdmissionsDecide, ct),
            CanEnroll = await access.HasAsync(StudentAffairsPermission.AdmissionsEnroll, ct),
            CanSeeRestricted = canSeeRestricted,
            CanManageDocuments = await access.HasAsync(StudentAffairsPermission.DocumentsManage, ct),
            ClassOptions = classes.Where(c => GradeStage.OfClass(c.Name) == app.TargetGrade)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(c => (c.Id, c.Name, c.Students, c.Capacity)).ToList(),
            Staff = (await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null).OrderBy(s => s.FullName).Select(s => new { s.Id, s.FullName }).ToListAsync(ct))
                .Select(s => (s.Id, s.FullName)).ToList(),
        };
    }

    private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];

    /// <summary>The reference date of the application's admission year and the check against its grade's active rule.</summary>
    private async Task<AgeCheck> AgeCheckAsync(AdmissionApplication app, CancellationToken ct)
    {
        var configured = await db.Settings.AsNoTracking().Where(x => x.Key == StudentAffairsIndicatorService.AgeReferenceSetting).Select(x => x.Value).FirstOrDefaultAsync(ct);
        var quarterStart = await db.AcademicQuarters.AsNoTracking().Where(q => q.AcademicYearId == app.AcademicYearId && q.StartDate != null).MinAsync(q => q.StartDate, ct);
        var yearName = await db.AcademicYears.AsNoTracking().Where(y => y.Id == app.AcademicYearId).Select(y => y.Name).FirstOrDefaultAsync(ct);
        var start = AdmissionAge.YearStart(quarterStart, yearName);
        var reference = SaCalc.ReferenceDateFrom(AdmissionAge.MonthDay(configured), start);
        var problem = start is null ? "The admission year's first day is not known (no quarter dates, and no year in its name)."
            : reference is null ? "The reference date does not exist in this admission year." : null;
        var rule = await db.AdmissionAgeRules.AsNoTracking().Where(r => r.Grade == app.TargetGrade && r.IsActive)
            .Select(r => new AgeRange(r.MinAgeMonths, r.MaxAgeMonths, r.Source)).FirstOrDefaultAsync(ct);
        return AdmissionAge.Check(app.BirthDate, reference, problem, rule, GradeStage.Label(app.TargetGrade));
    }

    /// <summary>Null when the age check passes or an override is recorded; otherwise why the step is refused.</summary>
    private async Task<string?> AgeBlockAsync(AdmissionApplication app, string step, CancellationToken ct)
    {
        if (app.AgeOverrideAt is not null) return null;
        var check = await AgeCheckAsync(app, ct);
        return check.NeedsOverride ? $"Age check: {check.Explanation} An authorised person must record an age override with a reason before the application is {step}." : null;
    }

    public async Task<ServiceResult> OverrideAgeAsync(int id, string? reason, CancellationToken ct = default)
    {
        var app = await (await ReachableAsync(StudentAffairsPermission.AdmissionsAgeOverride, ct)).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return ServiceResult.Fail("", "This application no longer exists.");
        if (Closed.Contains(app.Status)) return ServiceResult.Fail("", "The application is closed.");
        reason = SaText.Clean(reason, AdmissionApplication.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("note", "Give the reason for the override (for example the educational administration's approval).");
        if (app.AgeOverrideAt is not null) return ServiceResult.Fail("", "An age override is already recorded for this application.");
        var check = await AgeCheckAsync(app, ct);
        if (!check.NeedsOverride) return ServiceResult.Fail("", "The age check does not need an override.");
        app.AgeOverrideAt = SchoolTime.Current.UtcNow;
        app.AgeOverrideBy = user.AccountName();
        app.AgeOverrideByStaffId = user.StaffId;
        app.AgeOverrideReason = reason;
        app.AgeOverrideOutcome = ModuleActivityLog.Cut($"{check.Label}: {check.Explanation}", 300);
        activity.Add(ErpModule.StudentAffairs, RecordType, app.Id, "Age override recorded", $"{check.Label}. Reason: {reason}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this application. Reload the page and try again."); }
        return ServiceResult.Ok(app.Id);
    }

    /// <summary>Current students whose family phone matches (last 10 digits): suggested siblings, never linked automatically.</summary>
    private async Task<IReadOnlyList<AdmissionSibling>> SiblingsAsync(IReadOnlyList<string> phones, CancellationToken ct)
    {
        if (phones.Count == 0) return [];
        var keys = phones.Select(Tail).ToHashSet();
        var byGuardian = await db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null && phones.Contains(l.Guardian.NormalizedPhone))
            .Select(l => new { l.StudentId, l.Student.FullName, Class = l.Student.SchoolClass.Name, l.Student.Status }).ToListAsync(ct);
        var withNumbers = await db.Students.AsNoTracking().Where(s => s.ParentContactNumber != null && s.Status == StudentStatus.Active)
            .Select(s => new { s.Id, s.FullName, Class = s.SchoolClass.Name, s.ParentContactNumber }).ToListAsync(ct);
        var result = byGuardian.Where(g => g.Status == StudentStatus.Active).Select(g => new AdmissionSibling(g.StudentId, g.FullName, g.Class, "Guardian phone")).ToList();
        foreach (var s in withNumbers.Where(s => keys.Contains(Tail(SaText.Digits(s.ParentContactNumber)))))
            if (result.All(r => r.StudentId != s.Id)) result.Add(new AdmissionSibling(s.Id, s.FullName, s.Class, "Parent contact number"));
        return result;
    }

    private static string Tail(string digits) => digits.Length <= 10 ? digits : digits[^10..];

    private async Task<IReadOnlyList<AdmissionGuardianMatch>> GuardianMatchesAsync(string phone, CancellationToken ct)
    {
        if (phone.Length < 7) return [];
        return await db.Guardians.AsNoTracking().Where(g => g.ArchivedAt == null && g.NormalizedPhone == phone)
            .Select(g => new AdmissionGuardianMatch(g.Id, g.FullName, g.Phone, g.Students.Count(l => l.EndedAt == null))).ToListAsync(ct);
    }

    public async Task<AdmissionForm> NewFormAsync(bool asApplication, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var form = new AdmissionForm { AsApplication = asApplication };
        await FillOptionsAsync(form, ct);
        var profile = await settings.GetProfileAsync(ct);
        var current = form.Years.FirstOrDefault(y => y.Name == profile.AcademicYear);
        form.AcademicYearId = current.Id > 0 ? current.Id : form.Years.Count > 0 ? form.Years[0].Id : null;
        return form;
    }

    public async Task<AdmissionForm?> EditFormAsync(int id, CancellationToken ct = default)
    {
        var a = await (await ReachableAsync(StudentAffairsPermission.AdmissionsManage, ct)).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return null;
        var form = new AdmissionForm
        {
            Id = a.Id, AsApplication = a.Status != AdmissionStatus.Inquiry, AcademicYearId = a.AcademicYearId, AdmissionPeriodId = a.AdmissionPeriodId,
            TargetGrade = a.TargetGrade, Source = a.Source, ApplicantName = a.ApplicantName, ApplicantNameAr = a.ApplicantNameAr, BirthDate = a.BirthDate,
            Gender = a.Gender, Nationality = a.Nationality,
            NationalId = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct) ? a.NationalId : null,
            PreviousSchool = a.PreviousSchool, PreviousGrade = a.PreviousGrade,
            Guardian1Name = a.Guardian1Name, Guardian1Relationship = a.Guardian1Relationship, Guardian1Phone = a.Guardian1Phone, Guardian1Email = a.Guardian1Email,
            Guardian2Name = a.Guardian2Name, Guardian2Relationship = a.Guardian2Relationship, Guardian2Phone = a.Guardian2Phone, Guardian2Email = a.Guardian2Email,
            Notes = a.Notes,
        };
        await FillOptionsAsync(form, ct);
        return form;
    }

    public async Task FillOptionsAsync(AdmissionForm form, CancellationToken ct = default)
    {
        form.Years = await YearsAsync(ct);
        form.Periods = (await db.AdmissionPeriods.AsNoTracking().Where(p => p.IsActive || p.Id == form.AdmissionPeriodId).OrderByDescending(p => p.OpensOn)
            .Select(p => new { p.Id, p.Name, p.AcademicYearId }).ToListAsync(ct)).Select(p => (p.Id, p.Name, p.AcademicYearId)).ToList();
        var reach = await access.StudentsAsync(StudentAffairsPermission.AdmissionsManage, ct);
        // A grade the school has not activated (G11, G12) takes no new application; an application already for it keeps it.
        var locked = await GradeService.LockedKeysAsync(db, ct);
        form.Grades = GradeStage.Options().Where(o => reach.CoversGrade(o.Code) && (!locked.Contains(o.Code) || (form.Id is not null && o.Code == form.TargetGrade))).ToList();
    }

    /// <summary>Why an application cannot be made for a grade that is not activated.</summary>
    public static string LockedGradeMessage(string code) => GradeStage.Parse(code) is { } g
        ? $"{g.Title} is not activated, so it takes no applications yet. Open {g.Title} under Classes → {ClassStages.FindGrade(g.Key)?.Stage.Title ?? "Classes"} and activate it first."
        : "Choose a grade from the list.";

    public async Task<ServiceResult> SaveAsync(AdmissionForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.AdmissionsManage, ct);
        var result = new ServiceResult();
        var grade = GradeStage.Parse(form.TargetGrade) is { } g ? GradeStage.CodeOf(g) : null;
        if (grade is null || !reach.CoversGrade(grade)) result.AddError(nameof(form.TargetGrade), "Choose a grade from the list.");
        else if ((await GradeService.LockedKeysAsync(db, ct)).Contains(grade)
                 && (form.Id is not { } editing || await db.AdmissionApplications.Where(a => a.Id == editing).Select(a => a.TargetGrade).FirstOrDefaultAsync(ct) != grade))
            result.AddError(nameof(form.TargetGrade), LockedGradeMessage(grade));
        if (form.AcademicYearId is not { } yearId || !await db.AcademicYears.AnyAsync(y => y.Id == yearId, ct)) result.AddError(nameof(form.AcademicYearId), "Choose the academic year.");
        if (form.AdmissionPeriodId is { } pid && !await db.AdmissionPeriods.AnyAsync(p => p.Id == pid && p.AcademicYearId == form.AcademicYearId, ct))
            result.AddError(nameof(form.AdmissionPeriodId), "The admission period belongs to another academic year.");
        var name = SaText.Clean(form.ApplicantName, AdmissionApplication.NameMaxLength);
        if (name is null) result.AddError(nameof(form.ApplicantName), "Enter the child's full name.");
        var g1 = SaText.Clean(form.Guardian1Name, Guardian.NameMaxLength);
        if (g1 is null) result.AddError(nameof(form.Guardian1Name), "Enter the guardian's name.");
        var phone1 = SaText.Clean(form.Guardian1Phone, Guardian.PhoneMaxLength);
        if (phone1 is null || SaText.Digits(phone1).Length < 7) result.AddError(nameof(form.Guardian1Phone), "Enter a phone number with at least 7 digits.");
        var g2 = SaText.Clean(form.Guardian2Name, Guardian.NameMaxLength);
        var phone2 = SaText.Clean(form.Guardian2Phone, Guardian.PhoneMaxLength);
        if (g2 is null && phone2 is not null) result.AddError(nameof(form.Guardian2Name), "Enter the second guardian's name, or clear their phone number.");
        if (g2 is not null && form.Guardian2Relationship is null) result.AddError(nameof(form.Guardian2Relationship), "Choose the second guardian's relationship.");
        var today = SchoolTime.Current.Today;
        if (form.BirthDate is { } b && (b > today || b < today.AddYears(-25))) result.AddError(nameof(form.BirthDate), "Enter a valid date of birth.");
        if (!Enum.IsDefined(form.Source)) result.AddError(nameof(form.Source), "Choose how the family heard about the school.");
        if (!Enum.IsDefined(form.Guardian1Relationship)) result.AddError(nameof(form.Guardian1Relationship), "Choose the relationship.");
        if (form.Gender is { } gender && !Enum.IsDefined(gender)) result.AddError(nameof(form.Gender), "Choose a gender.");
        if (!result.Succeeded) return result;

        AdmissionApplication app;
        var canSeeRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (form.Id is { } id)
        {
            var found = await (await ReachableAsync(StudentAffairsPermission.AdmissionsManage, ct)).FirstOrDefaultAsync(a => a.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This application no longer exists.");
            if (Closed.Contains(found.Status)) return ServiceResult.Fail("", "A closed application cannot be edited.");
            app = found;
        }
        else
        {
            app = new AdmissionApplication
            {
                Number = await serials.NextAsync("ADM", today.Year, ct), InquiryDate = today,
                Status = form.AsApplication ? AdmissionStatus.Applied : AdmissionStatus.Inquiry,
                AppliedOn = form.AsApplication ? today : null, CreatedBy = user.AccountName(),
            };
            db.AdmissionApplications.Add(app);
        }

        app.AcademicYearId = form.AcademicYearId!.Value;
        app.AdmissionPeriodId = form.AdmissionPeriodId;
        app.TargetGrade = grade!;
        app.Source = form.Source;
        app.ApplicantName = name!;
        app.ApplicantNameAr = SaText.Clean(form.ApplicantNameAr, AdmissionApplication.NameMaxLength);
        app.BirthDate = form.BirthDate;
        app.Gender = form.Gender;
        app.Nationality = SaText.Clean(form.Nationality, StudentRegistration.NationalityMaxLength);
        // Someone who cannot see identity numbers sees an empty field: leaving it empty keeps the stored value.
        var nid = SaText.IdNumber(form.NationalId, StudentRegistration.NationalIdMaxLength);
        if (canSeeRestricted || nid is not null) app.NationalId = nid;
        app.PreviousSchool = SaText.Clean(form.PreviousSchool, StudentRegistration.SchoolMaxLength);
        app.PreviousGrade = SaText.Clean(form.PreviousGrade, 30);
        app.Guardian1Name = g1!;
        app.Guardian1Relationship = form.Guardian1Relationship;
        app.Guardian1Phone = phone1!;
        app.Guardian1NormalizedPhone = SaText.Digits(phone1);
        app.Guardian1Email = SaText.Clean(form.Guardian1Email, Guardian.EmailMaxLength);
        app.Guardian2Name = g2;
        app.Guardian2Relationship = g2 is null ? null : form.Guardian2Relationship;
        app.Guardian2Phone = g2 is null ? null : phone2;
        app.Guardian2Email = g2 is null ? null : SaText.Clean(form.Guardian2Email, Guardian.EmailMaxLength);
        app.Notes = SaText.Clean(form.Notes, AdmissionApplication.NoteMaxLength);

        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.StudentAffairs, RecordType, app.Id, form.Id is null ? (form.AsApplication ? "Application added" : "Inquiry added") : "Details edited",
            $"{app.Number} · {app.ApplicantName} · {GradeStage.Label(app.TargetGrade)}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(app.Id);
    }

    public async Task<ServiceResult> MoveAsync(int id, AdmissionStatus to, string? note, int? waitlistRank, DateOnly? offerExpires, CancellationToken ct = default)
    {
        var permission = IsDecision(to) ? StudentAffairsPermission.AdmissionsDecide : StudentAffairsPermission.AdmissionsManage;
        var app = await (await ReachableAsync(permission, ct)).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return ServiceResult.Fail("", "This application no longer exists.");
        if (!NextOf(app.Status).Contains(to))
            return ServiceResult.Fail("", $"An application that is {SaLabels.Admission(app.Status).ToLowerInvariant()} cannot move to {SaLabels.Admission(to).ToLowerInvariant()}.");
        note = SaText.Clean(note, AdmissionApplication.NoteMaxLength);
        if (to is AdmissionStatus.Rejected or AdmissionStatus.Withdrawn or AdmissionStatus.Declined && note is null)
            return ServiceResult.Fail("note", "Give a reason.");
        if (to == AdmissionStatus.Waitlisted && waitlistRank is < 1) return ServiceResult.Fail("waitlistRank", "The waitlist position starts at 1.");
        var today = SchoolTime.Current.Today;
        if (to == AdmissionStatus.Offered && offerExpires is { } exp && exp < today) return ServiceResult.Fail("offerExpires", "The offer cannot expire in the past.");
        if (to is AdmissionStatus.Approved or AdmissionStatus.Offered && await AgeBlockAsync(app, to == AdmissionStatus.Approved ? "approved" : "offered a place", ct) is { } ageBlock)
            return ServiceResult.Fail("", ageBlock);

        var from = app.Status;
        app.Status = to;
        if (to == AdmissionStatus.Applied) app.AppliedOn ??= today;
        if (IsDecision(to) || to is AdmissionStatus.Withdrawn or AdmissionStatus.Declined)
        {
            app.DecisionAt = SchoolTime.Current.UtcNow;
            app.DecidedBy = user.AccountName();
            app.DecisionNote = note ?? app.DecisionNote;
        }
        if (to == AdmissionStatus.Waitlisted) app.WaitlistRank = waitlistRank;
        if (to == AdmissionStatus.Offered) app.OfferExpiresOn = offerExpires;
        activity.Add(ErpModule.StudentAffairs, RecordType, app.Id, SaLabels.Admission(to), $"{SaLabels.Admission(from)} → {SaLabels.Admission(to)}{(note is null ? "" : $": {note}")}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this application. Reload the page and try again."); }
        return ServiceResult.Ok(app.Id);
    }

    public async Task<ServiceResult> AssessAsync(int id, AdmissionAssessmentForm form, CancellationToken ct = default)
    {
        var app = await (await ReachableAsync(StudentAffairsPermission.AdmissionsManage, ct)).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return ServiceResult.Fail("", "This application no longer exists.");
        if (Closed.Contains(app.Status)) return ServiceResult.Fail("", "The application is closed.");
        if (form.AssessorStaffId is { } s && !await db.StaffMembers.AnyAsync(m => m.Id == s, ct)) return ServiceResult.Fail(nameof(form.AssessorStaffId), "Choose a staff member.");
        if (form.AssessmentAt is null && form.AssessmentResult is null) return ServiceResult.Fail(nameof(form.AssessmentAt), "Enter the assessment date or its result.");
        app.AssessmentAt = form.AssessmentAt is { } local ? SchoolTime.Current.ToUtc(local) : null;
        app.AssessorStaffId = form.AssessorStaffId;
        app.AssessmentResult = SaText.Clean(form.AssessmentResult, AdmissionApplication.ShortMaxLength);
        app.AssessmentNotes = SaText.Clean(form.AssessmentNotes, AdmissionApplication.NoteMaxLength);
        if (app.Status is AdmissionStatus.UnderReview or AdmissionStatus.Applied or AdmissionStatus.DocumentsPending) app.Status = AdmissionStatus.Assessment;
        activity.Add(ErpModule.StudentAffairs, RecordType, app.Id, "Assessment recorded",
            app.AssessmentResult is null ? $"Scheduled {TimeText.DateAndTime(form.AssessmentAt!.Value)}" : $"Result: {app.AssessmentResult}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this application. Reload the page and try again."); }
        return ServiceResult.Ok(app.Id);
    }

    public async Task<ServiceResult> EnrollAsync(int id, AdmissionEnrollForm form, CancellationToken ct = default)
    {
        var app = await (await ReachableAsync(StudentAffairsPermission.AdmissionsEnroll, ct)).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return ServiceResult.Fail("", "This application no longer exists.");
        if (app.Status is not (AdmissionStatus.Approved or AdmissionStatus.Offered))
            return ServiceResult.Fail("", "Only an approved or offered application can be enrolled.");
        if (await AgeBlockAsync(app, "enrolled", ct) is { } ageBlock) return ServiceResult.Fail("", ageBlock);
        if (form.ClassId is not { } classId) return ServiceResult.Fail(nameof(form.ClassId), "Choose the class.");
        var cls = await db.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classId && c.IsActive, ct);
        if (cls is null) return ServiceResult.Fail(nameof(form.ClassId), "Choose an active class.");
        if (GradeStage.OfClass(cls.Name) != app.TargetGrade) return ServiceResult.Fail(nameof(form.ClassId), $"Choose a {GradeStage.Label(app.TargetGrade)} class.");
        var reach = await access.StudentsAsync(StudentAffairsPermission.AdmissionsEnroll, ct);
        if (!reach.CoversClass(classId)) return ServiceResult.Fail(nameof(form.ClassId), "This class is outside your permissions.");
        var today = SchoolTime.Current.Today;
        var admissionDate = form.AdmissionDate ?? today;
        if (admissionDate > today.AddYears(1) || admissionDate < today.AddYears(-1)) return ServiceResult.Fail(nameof(form.AdmissionDate), "Enter a valid admission date.");

        var links = new List<(int? LinkId, string Name, GuardianRelationship Rel, string Phone, string? Email, bool Primary)>
        {
            (form.Guardian1LinkId, app.Guardian1Name, app.Guardian1Relationship, app.Guardian1Phone, app.Guardian1Email, true),
        };
        if (app.Guardian2Name is { } n2 && app.Guardian2Relationship is { } r2)
            links.Add((form.Guardian2LinkId, n2, r2, app.Guardian2Phone ?? "", app.Guardian2Email, false));
        foreach (var l in links.Where(l => l.LinkId is > 0))
            if (!await db.Guardians.AnyAsync(g => g.Id == l.LinkId && g.ArchivedAt == null, ct))
                return ServiceResult.Fail("", "A chosen guardian no longer exists. Reload the page.");

        if (app.NationalId is { } nationalId && await db.StudentRegistrations.AnyAsync(r => r.NationalId == nationalId, ct))
            return ServiceResult.Fail("", "Another student already has this national ID. Check the application before enrolling.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var created = await students.CreateAsync(app.ApplicantName, classId, ct, new StudentDetailsInput
        {
            BirthDate = app.BirthDate, AdmissionApplicationDate = app.AppliedOn ?? app.InquiryDate, ParentContactNumber = app.Guardian1Phone,
        });
        if (!created.Succeeded) return created;
        var studentId = created.EntityId!.Value;

        db.StudentRegistrations.Add(new StudentRegistration
        {
            StudentId = studentId, FullNameAr = app.ApplicantNameAr, NationalId = app.NationalId, Nationality = app.Nationality, Gender = app.Gender,
            PreviousSchool = app.PreviousSchool, AdmissionDate = admissionDate, UpdatedBy = user.AccountName(),
        });
        foreach (var l in links)
        {
            Guardian guardian;
            if (l.LinkId is > 0) guardian = await db.Guardians.FirstAsync(g => g.Id == l.LinkId, ct);
            else
            {
                if (SaText.Digits(l.Phone).Length < 7) continue; // a second contact without a usable phone is kept on the application only
                guardian = new Guardian
                {
                    FullName = l.Name, Phone = l.Phone, NormalizedPhone = SaText.Digits(l.Phone), Email = l.Email, CreatedBy = user.AccountName(),
                };
                db.Guardians.Add(guardian);
            }
            db.StudentGuardians.Add(new StudentGuardian
            {
                StudentId = studentId, Guardian = guardian, Relationship = l.Rel, IsPrimary = l.Primary, CanPickUp = true, IsEmergencyContact = true,
                EmergencyOrder = l.Primary ? 1 : 2, CreatedBy = user.AccountName(),
            });
        }

        // The application's documents move to the student's file.
        foreach (var doc in await db.StudentDocuments.Where(d => d.ApplicationId == app.Id).ToListAsync(ct))
        {
            doc.ApplicationId = null;
            doc.StudentId = studentId;
        }
        // Its health documents in clinic storage move with it, in this transaction (Health & Clinic O12): rolled back with it.
        await _clinicFiles.MoveFromApplicationAsync(app.Id, studentId, app.Number, ct);

        app.Status = AdmissionStatus.Enrolled;
        app.StudentId = studentId;
        app.PlacedClassId = classId;
        app.EnrolledAt = SchoolTime.Current.UtcNow;

        // The general enrolment register: the next permanent number, taken in this transaction (rolled back with it).
        var newStudent = await db.Students.FirstAsync(s => s.Id == studentId, ct);
        var entry = await EnrollmentRegisterService.AddForEnrollmentAsync(db, newStudent, app.AcademicYearId, admissionDate,
            GradeStage.OfClass(cls.Name) ?? app.TargetGrade, cls.Name, user, ct);
        activity.Add(ErpModule.StudentAffairs, RecordType, app.Id, "Enrolled", $"Student added to {cls.Name}; admission date {admissionDate:d MMM yyyy}; register number {entry.RegisterNumber}");
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, studentId, "Enrolled from admissions", $"{app.Number} · {cls.Name} · register number {entry.RegisterNumber}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this application. Reload the page and try again."); }
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(studentId);
    }
}
