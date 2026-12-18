using System.ComponentModel.DataAnnotations;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

// ================================================================ settings

public sealed class AdmissionPeriodForm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Choose the academic year.")] public int? AcademicYearId { get; set; }
    [Required(ErrorMessage = "Enter a name."), StringLength(AdmissionPeriod.NameMaxLength)] public string? Name { get; set; }
    [Required(ErrorMessage = "Enter the opening date.")] public DateOnly? OpensOn { get; set; }
    [Required(ErrorMessage = "Enter the closing date.")] public DateOnly? ClosesOn { get; set; }
    public bool IsActive { get; set; } = true;
    [StringLength(AdmissionPeriod.NotesMaxLength)] public string? Notes { get; set; }
    public IReadOnlyList<(int Id, string Name)> Years { get; set; } = [];
}

public sealed class DocumentTypeForm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Enter a name."), StringLength(StudentDocumentType.NameMaxLength)] public string? Name { get; set; }
    [StringLength(StudentDocumentType.DescriptionMaxLength)] public string? Description { get; set; }
    public bool IsRequired { get; set; }
    public bool IsRecommended { get; set; }
    public bool RequiredForAdmission { get; set; }
    public bool TracksExpiry { get; set; }
    [StringLength(StudentDocumentType.DepartmentMaxLength)] public string? ResponsibleDepartment { get; set; }
    [Range(0, 999)] public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DocumentApplicability Applicability { get; set; } = DocumentApplicability.Always;
    [StringLength(StudentDocumentType.ApplicabilityNoteMaxLength)] public string? ApplicabilityNote { get; set; }
    public bool RecordsComputerIssued { get; set; }
}

/// <summary>An admission age rule of one grade, in years and months (inclusive), on the reference date.</summary>
public sealed class AgeRuleForm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Choose the grade.")] public string? Grade { get; set; }
    [Range(0, 30)] public int? MinYears { get; set; }
    [Range(0, 11)] public int? MinMonths { get; set; }
    [Range(0, 30)] public int? MaxYears { get; set; }
    [Range(0, 11)] public int? MaxMonths { get; set; }
    [StringLength(AdmissionAgeRule.SourceMaxLength)] public string? Source { get; set; }
    [StringLength(AdmissionAgeRule.NotesMaxLength)] public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Version { get; set; }
}

/// <summary>
/// Data-quality settings: the level of every completeness item, the legal-evidence warning window and the admission age
/// reference date. Empty = not configured (the pages then say "awaiting policy configuration"; nothing is assumed).
/// </summary>
public sealed class DataQualitySettingsForm
{
    public Dictionary<string, CompletenessLevel> Levels { get; set; } = [];
    [Range(1, 365, ErrorMessage = "Use 1 to 365 days, or leave it empty.")] public int? EvidenceWarningDays { get; set; }

    /// <summary>"MM-dd", e.g. 10-01; empty = not configured.</summary>
    [StringLength(5)] public string? AgeReferenceDate { get; set; }
}

public sealed class ClearanceDepartmentForm
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Enter a name."), StringLength(ClearanceDepartment.NameMaxLength)] public string? Name { get; set; }
    [StringLength(ClearanceDepartment.DescriptionMaxLength)] public string? Description { get; set; }
    public bool BlocksApproval { get; set; }
    [Range(0, 999)] public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StudentAffairsSettingsPage
{
    public required IReadOnlyList<(AdmissionPeriod Period, string Year)> Periods { get; init; }
    public required IReadOnlyList<StudentDocumentType> DocumentTypes { get; init; }
    public required IReadOnlyList<ClearanceDepartment> Departments { get; init; }
    public required OfficialHeader Header { get; init; }
    public required DataQualitySettingsForm DataQuality { get; init; }
    public IReadOnlyList<AdmissionAgeRule> AgeRules { get; init; } = [];

    /// <summary>The register's first number (Settings); editable only while no number has been given.</summary>
    public int RegisterFirstNumber { get; init; } = 1;
    public bool RegisterStarted { get; init; }
}

public interface IStudentAffairsSettingsService
{
    Task<StudentAffairsSettingsPage> PageAsync(CancellationToken ct = default);
    Task<AdmissionPeriodForm?> PeriodFormAsync(int? id, CancellationToken ct = default);
    Task<ServiceResult> SavePeriodAsync(AdmissionPeriodForm form, CancellationToken ct = default);
    Task<DocumentTypeForm?> DocumentTypeFormAsync(int? id, CancellationToken ct = default);
    Task<ServiceResult> SaveDocumentTypeAsync(DocumentTypeForm form, CancellationToken ct = default);
    Task<ClearanceDepartmentForm?> DepartmentFormAsync(int? id, CancellationToken ct = default);
    Task<ServiceResult> SaveDepartmentAsync(ClearanceDepartmentForm form, CancellationToken ct = default);
    Task FillYearsAsync(AdmissionPeriodForm form, CancellationToken ct = default);
    Task<ServiceResult> SaveDataQualityAsync(DataQualitySettingsForm form, CancellationToken ct = default);
    Task<AgeRuleForm?> AgeRuleFormAsync(int? id, CancellationToken ct = default);
    Task<ServiceResult> SaveAgeRuleAsync(AgeRuleForm form, CancellationToken ct = default);
    Task<ServiceResult> SaveRegisterStartAsync(int? firstNumber, CancellationToken ct = default);
}

public sealed class StudentAffairsSettingsService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ICurrentUser? user = null) : IStudentAffairsSettingsService
{
    private const string RecordType = "Settings";

    public async Task<StudentAffairsSettingsPage> PageAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var periods = await db.AdmissionPeriods.AsNoTracking().OrderByDescending(p => p.OpensOn)
            .Select(p => new { Period = p, Year = p.AcademicYear.Name }).ToListAsync(ct);
        return new StudentAffairsSettingsPage
        {
            Periods = periods.Select(p => (p.Period, p.Year)).ToList(),
            DocumentTypes = await db.StudentDocumentTypes.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToListAsync(ct),
            Departments = await db.ClearanceDepartments.AsNoTracking().OrderBy(d => d.SortOrder).ThenBy(d => d.Name).ToListAsync(ct),
            Header = await OfficialHeader.LoadAsync(db, ct),
            AgeRules = await db.AdmissionAgeRules.AsNoTracking().ToListAsync(ct) is var rules
                ? rules.OrderBy(r => GradeOrder(r.Grade)).ToList() : [],
            RegisterFirstNumber = await EnrollmentRegisterService.FirstNumberAsync(db, ct),
            RegisterStarted = await RegisterStartedAsync(ct),
            DataQuality = new DataQualitySettingsForm
            {
                Levels = await StudentCompleteness.LevelsAsync(db, ct),
                EvidenceWarningDays = await LegalEvidenceService.ExpiryWarningDaysAsync(db, ct),
                AgeReferenceDate = await db.Settings.AsNoTracking().Where(x => x.Key == StudentAffairsIndicatorService.AgeReferenceSetting).Select(x => x.Value).FirstOrDefaultAsync(ct),
            },
        };
    }

    public async Task<ServiceResult> SaveDataQualityAsync(DataQualitySettingsForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var reference = SaText.Clean(form.AgeReferenceDate, 5);
        if (reference is not null && SaCalc.ReferenceDate(reference, 2024) is null) return ServiceResult.Fail(nameof(form.AgeReferenceDate), "Use month-day, for example 10-01.");
        if (form.EvidenceWarningDays is { } w && w is < 1 or > 365) return ServiceResult.Fail(nameof(form.EvidenceWarningDays), "Use 1 to 365 days, or leave it empty.");
        var changes = new List<string>();
        var current = await StudentCompleteness.LevelsAsync(db, ct);
        foreach (var rule in StudentCompleteness.Rules)
        {
            if (!form.Levels.TryGetValue(rule.Key, out var level) || !Enum.IsDefined(level) || level == current[rule.Key]) continue;
            await SetAsync(StudentCompleteness.SettingKey(rule.Key), level.ToString());
            changes.Add($"{rule.Label}: {StudentCompleteness.Label(level)}");
        }
        if (form.EvidenceWarningDays != await LegalEvidenceService.ExpiryWarningDaysAsync(db, ct))
        {
            await SetAsync(LegalEvidenceService.ExpiryWarningSetting, form.EvidenceWarningDays?.ToString(System.Globalization.CultureInfo.InvariantCulture));
            changes.Add($"Evidence warning: {(form.EvidenceWarningDays is { } d ? $"{d} days" : "not configured")}");
        }
        var oldReference = await db.Settings.AsNoTracking().Where(x => x.Key == StudentAffairsIndicatorService.AgeReferenceSetting).Select(x => x.Value).FirstOrDefaultAsync(ct);
        if (reference != oldReference)
        {
            await SetAsync(StudentAffairsIndicatorService.AgeReferenceSetting, reference);
            changes.Add($"Age reference date: {reference ?? "not configured"}");
        }
        if (changes.Count == 0) return ServiceResult.Ok();
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, "Data-quality settings changed", string.Join("; ", changes));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();

        async Task SetAsync(string key, string? value)
        {
            var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == key, ct);
            if (value is null) { if (row is not null) db.Settings.Remove(row); return; }
            if (row is null) db.Settings.Add(new AppSetting { Key = key, Value = value });
            else row.Value = value;
        }
    }

    public async Task FillYearsAsync(AdmissionPeriodForm form, CancellationToken ct = default) =>
        form.Years = (await db.AcademicYears.AsNoTracking().OrderByDescending(y => y.Name).Select(y => new { y.Id, y.Name }).ToListAsync(ct))
            .Select(y => (y.Id, y.Name)).ToList();

    public async Task<AdmissionPeriodForm?> PeriodFormAsync(int? id, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var form = new AdmissionPeriodForm();
        if (id is { } pid)
        {
            var p = await db.AdmissionPeriods.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pid, ct);
            if (p is null) return null;
            form = new AdmissionPeriodForm { Id = p.Id, AcademicYearId = p.AcademicYearId, Name = p.Name, OpensOn = p.OpensOn, ClosesOn = p.ClosesOn, IsActive = p.IsActive, Notes = p.Notes };
        }
        await FillYearsAsync(form, ct);
        return form;
    }

    public async Task<ServiceResult> SavePeriodAsync(AdmissionPeriodForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var result = new ServiceResult();
        var name = SaText.Clean(form.Name, AdmissionPeriod.NameMaxLength);
        if (name is null) result.AddError(nameof(form.Name), "Enter a name.");
        if (form.AcademicYearId is not { } yearId || !await db.AcademicYears.AnyAsync(y => y.Id == yearId, ct)) result.AddError(nameof(form.AcademicYearId), "Choose the academic year.");
        if (form.OpensOn is null) result.AddError(nameof(form.OpensOn), "Enter the opening date.");
        if (form.ClosesOn is null) result.AddError(nameof(form.ClosesOn), "Enter the closing date.");
        if (form.OpensOn is { } o && form.ClosesOn is { } c && c < o) result.AddError(nameof(form.ClosesOn), "The closing date must be on or after the opening date.");
        if (!result.Succeeded) return result;
        AdmissionPeriod p;
        if (form.Id is { } id)
        {
            var found = await db.AdmissionPeriods.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This period no longer exists.");
            p = found;
        }
        else db.AdmissionPeriods.Add(p = new AdmissionPeriod());
        p.AcademicYearId = form.AcademicYearId!.Value;
        p.Name = name!;
        p.OpensOn = form.OpensOn!.Value;
        p.ClosesOn = form.ClosesOn!.Value;
        p.IsActive = form.IsActive;
        p.Notes = SaText.Clean(form.Notes, AdmissionPeriod.NotesMaxLength);
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, form.Id is null ? "Admission period added" : "Admission period edited", $"{p.Name}: {p.OpensOn:d MMM yyyy} – {p.ClosesOn:d MMM yyyy}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(p.Id);
    }

    public async Task<DocumentTypeForm?> DocumentTypeFormAsync(int? id, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        if (id is not { } tid) return new DocumentTypeForm { SortOrder = (await db.StudentDocumentTypes.MaxAsync(t => (int?)t.SortOrder, ct) ?? 0) + 10 };
        var t = await db.StudentDocumentTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tid, ct);
        return t is null ? null : new DocumentTypeForm
        {
            Id = t.Id, Name = t.Name, Description = t.Description, IsRequired = t.IsRequired, IsRecommended = t.IsRecommended, RequiredForAdmission = t.RequiredForAdmission,
            TracksExpiry = t.TracksExpiry, ResponsibleDepartment = t.ResponsibleDepartment, SortOrder = t.SortOrder, IsActive = t.IsActive,
            Applicability = t.Applicability, ApplicabilityNote = t.ApplicabilityNote, RecordsComputerIssued = t.RecordsComputerIssued,
        };
    }

    private static int GradeOrder(string grade)
    {
        var options = GradeStage.Options();
        for (var i = 0; i < options.Count; i++) if (options[i].Code == grade) return i;
        return int.MaxValue;
    }

    private async Task<bool> RegisterStartedAsync(CancellationToken ct) =>
        await db.EnrollmentRegister.AnyAsync(ct) || await db.SerialCounters.AnyAsync(c => c.SeriesKey == EnrollmentRegisterService.Series, ct);

    public async Task<AgeRuleForm?> AgeRuleFormAsync(int? id, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        if (id is not { } rid) return new AgeRuleForm();
        var r = await db.AdmissionAgeRules.AsNoTracking().FirstOrDefaultAsync(x => x.Id == rid, ct);
        return r is null ? null : new AgeRuleForm
        {
            Id = r.Id, Grade = r.Grade, MinYears = r.MinAgeMonths / 12, MinMonths = r.MinAgeMonths % 12, MaxYears = r.MaxAgeMonths / 12, MaxMonths = r.MaxAgeMonths % 12,
            Source = r.Source, Notes = r.Notes, IsActive = r.IsActive, Version = SaVersion.Encode(r.RowVersion),
        };
    }

    /// <summary>
    /// Saves a grade's admission age range. The ranges are the school's to enter from the ministerial decision it applies
    /// (research §2; owner decision): THRYD ships none and never assumes one.
    /// </summary>
    public async Task<ServiceResult> SaveAgeRuleAsync(AgeRuleForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var grade = SaText.Clean(form.Grade, AdmissionAgeRule.GradeMaxLength);
        if (grade is null || GradeStage.Options().All(o => o.Code != grade)) return ServiceResult.Fail(nameof(form.Grade), "Choose the grade.");
        int? Months(int? years, int? months) => years is null && months is null ? null : (years ?? 0) * 12 + (months ?? 0);
        if (form.MinMonths is < 0 or > 11 || form.MaxMonths is < 0 or > 11) return ServiceResult.Fail(nameof(form.MinMonths), "Months are 0 to 11.");
        if (form.MinYears is < 0 or > 30 || form.MaxYears is < 0 or > 30) return ServiceResult.Fail(nameof(form.MinYears), "Years are 0 to 30.");
        var min = Months(form.MinYears, form.MinMonths);
        var max = Months(form.MaxYears, form.MaxMonths);
        if (min is null && max is null) return ServiceResult.Fail(nameof(form.MinYears), "Enter a minimum age, a maximum age, or both.");
        if (min is { } a && max is { } b && a > b) return ServiceResult.Fail(nameof(form.MaxYears), "The maximum age must not be below the minimum.");
        var source = SaText.Clean(form.Source, AdmissionAgeRule.SourceMaxLength);
        if (source is null) return ServiceResult.Fail(nameof(form.Source), "Name the decision or circular the range comes from (for example the ministerial decree and year).");
        if (await db.AdmissionAgeRules.AnyAsync(r => r.Grade == grade && r.Id != (form.Id ?? 0), ct)) return ServiceResult.Fail(nameof(form.Grade), "This grade already has an age rule: edit it instead.");
        AdmissionAgeRule rule;
        string? before = null;
        if (form.Id is { } id)
        {
            var found = await db.AdmissionAgeRules.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This age rule no longer exists.");
            if (!SaVersion.Expect(db, found, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
            before = $"{AdmissionAge.Range(new AgeRange(found.MinAgeMonths, found.MaxAgeMonths, found.Source))}{(found.IsActive ? "" : " (inactive)")}";
            rule = found;
        }
        else db.AdmissionAgeRules.Add(rule = new AdmissionAgeRule());
        rule.Grade = grade;
        rule.MinAgeMonths = min;
        rule.MaxAgeMonths = max;
        rule.Source = source;
        rule.Notes = SaText.Clean(form.Notes, AdmissionAgeRule.NotesMaxLength);
        rule.IsActive = form.IsActive;
        rule.UpdatedBy = user?.AccountName();
        var after = $"{AdmissionAge.Range(new AgeRange(min, max, source))}{(rule.IsActive ? "" : " (inactive)")}";
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, form.Id is null ? "Age rule added" : "Age rule changed",
            $"{GradeStage.Label(grade)}: {(before is null ? "" : $"{before} → ")}{after} · source: {source}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", SaVersion.StaleMessage); }
        catch (DbUpdateException) { return ServiceResult.Fail(nameof(form.Grade), "This grade already has an age rule: edit it instead."); }
        return ServiceResult.Ok(rule.Id);
    }

    public async Task<ServiceResult> SaveRegisterStartAsync(int? firstNumber, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        if (await RegisterStartedAsync(ct)) return ServiceResult.Fail("firstNumber", "Register numbers have already been given: the first number can no longer change.");
        if (firstNumber is not { } n || n < 1 || n > 9_999_999) return ServiceResult.Fail("firstNumber", "Enter a whole number from 1.");
        var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == EnrollmentRegisterService.FirstNumberSetting, ct);
        if (row is null) db.Settings.Add(new AppSetting { Key = EnrollmentRegisterService.FirstNumberSetting, Value = n.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        else row.Value = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, "Register first number set", n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SaveDocumentTypeAsync(DocumentTypeForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var name = SaText.Clean(form.Name, StudentDocumentType.NameMaxLength);
        if (name is null) return ServiceResult.Fail(nameof(form.Name), "Enter a name.");
        if (await db.StudentDocumentTypes.AnyAsync(t => t.Name == name && t.Id != (form.Id ?? 0), ct)) return ServiceResult.Fail(nameof(form.Name), "A document type with this name already exists.");
        StudentDocumentType t;
        if (form.Id is { } id)
        {
            var found = await db.StudentDocumentTypes.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This document type no longer exists.");
            t = found;
        }
        else db.StudentDocumentTypes.Add(t = new StudentDocumentType());
        t.Name = name;
        t.Description = SaText.Clean(form.Description, StudentDocumentType.DescriptionMaxLength);
        t.IsRequired = form.IsRequired;
        t.IsRecommended = !form.IsRequired && form.IsRecommended;
        t.ResponsibleDepartment = SaText.Clean(form.ResponsibleDepartment, StudentDocumentType.DepartmentMaxLength);
        t.RequiredForAdmission = form.RequiredForAdmission;
        t.TracksExpiry = form.TracksExpiry;
        t.SortOrder = Math.Clamp(form.SortOrder, 0, 999);
        t.IsActive = form.IsActive;
        if (!Enum.IsDefined(form.Applicability)) return ServiceResult.Fail(nameof(form.Applicability), "Choose when the document applies.");
        t.Applicability = form.Applicability;
        t.ApplicabilityNote = SaText.Clean(form.ApplicabilityNote, StudentDocumentType.ApplicabilityNoteMaxLength);
        t.RecordsComputerIssued = form.RecordsComputerIssued;
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, form.Id is null ? "Document type added" : "Document type edited",
            $"{t.Name}{(t.IsRequired ? " · required" : t.IsRecommended ? " · recommended" : "")} · {StudentCompleteness.ApplicabilityLabel(t.Applicability)}{(t.IsActive ? "" : " · inactive")}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(t.Id);
    }

    public async Task<ClearanceDepartmentForm?> DepartmentFormAsync(int? id, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        if (id is not { } did) return new ClearanceDepartmentForm { SortOrder = (await db.ClearanceDepartments.MaxAsync(d => (int?)d.SortOrder, ct) ?? 0) + 10 };
        var d = await db.ClearanceDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == did, ct);
        return d is null ? null : new ClearanceDepartmentForm { Id = d.Id, Name = d.Name, Description = d.Description, BlocksApproval = d.BlocksApproval, SortOrder = d.SortOrder, IsActive = d.IsActive };
    }

    public async Task<ServiceResult> SaveDepartmentAsync(ClearanceDepartmentForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var name = SaText.Clean(form.Name, ClearanceDepartment.NameMaxLength);
        if (name is null) return ServiceResult.Fail(nameof(form.Name), "Enter a name.");
        if (await db.ClearanceDepartments.AnyAsync(d => d.Name == name && d.Id != (form.Id ?? 0), ct)) return ServiceResult.Fail(nameof(form.Name), "A department with this name already exists.");
        ClearanceDepartment d;
        if (form.Id is { } id)
        {
            var found = await db.ClearanceDepartments.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This department no longer exists.");
            d = found;
        }
        else db.ClearanceDepartments.Add(d = new ClearanceDepartment());
        d.Name = name;
        d.Description = SaText.Clean(form.Description, ClearanceDepartment.DescriptionMaxLength);
        d.BlocksApproval = form.BlocksApproval;
        d.SortOrder = Math.Clamp(form.SortOrder, 0, 999);
        d.IsActive = form.IsActive;
        // Changes apply to withdrawals requested from now on; open withdrawals keep the checklist they started with.
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, form.Id is null ? "Clearance department added" : "Clearance department edited",
            $"{d.Name}{(d.BlocksApproval ? " · blocks approval" : "")}{(d.IsActive ? "" : " · inactive")}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(d.Id);
    }
}

// ================================================================ overview

public sealed record OverviewTile(string Label, int Value, string? Href, string Tone, string? Note = null);

public sealed class StudentAffairsOverview
{
    public required IReadOnlyList<OverviewTile> Tiles { get; init; }
    public required IReadOnlyList<(string Label, int Count, string Href)> Pipeline { get; init; }
    public required IReadOnlyList<DismissalRow> TodayDismissals { get; init; }
    public required IReadOnlyList<WithdrawalRow> OpenWithdrawals { get; init; }
    public required IReadOnlyList<AttendanceFollowUpRow> AttendanceAlerts { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Recent { get; init; }
    public required int ActiveStudents { get; init; }
    public required int CompleteRecords { get; init; }
    public required IReadOnlyList<string> SetupGaps { get; init; }
    public required StudentAffairsAbilities Can { get; init; }

    /// <summary>Data-quality and follow-up figures (each links to its filtered list); empty without Student records access.</summary>
    public IReadOnlyList<Indicator> DataQuality { get; init; } = [];
}

/// <summary>Which module areas the viewer can open (drives the module tab bar and the overview).</summary>
public sealed record StudentAffairsAbilities(bool Overview, bool Admissions, bool Records, bool Guardians, bool Withdrawals, bool Dismissals, bool Documents,
    bool Attendance, bool Reports, bool Settings, bool IsSuperAdmin, bool Register = false, bool Consents = false);

public sealed record AttendanceFollowUpRow(int AlertId, int StudentId, string StudentName, string ClassName, AttendanceAlertType Type, AttendanceAlertStatus Status,
    DateOnly FirstDate, DateOnly LastDate, int DayCount, bool HasReleasedDismissal);

public sealed class AttendanceFollowUpPage
{
    public required IReadOnlyList<AttendanceFollowUpRow> Alerts { get; init; }
    public required IReadOnlyList<(int StudentId, string StudentName, string ClassName, int Absences, int Late)> Frequent { get; init; }
    public required DateOnly From { get; init; }
    public required DateOnly To { get; init; }
}

public interface IStudentAffairsOverviewService
{
    Task<StudentAffairsAbilities> AbilitiesAsync(CancellationToken ct = default);
    Task<StudentAffairsOverview> OverviewAsync(CancellationToken ct = default);
    Task<AttendanceFollowUpPage> AttendanceAsync(CancellationToken ct = default);
}

public sealed class StudentAffairsOverviewService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ICurrentUser user,
    IStudentAffairsIndicatorService? indicators = null) : IStudentAffairsOverviewService
{
    private StudentAffairsAbilities? _can;

    public async Task<StudentAffairsAbilities> AbilitiesAsync(CancellationToken ct = default) => _can ??= new StudentAffairsAbilities(
        await access.HasAsync(StudentAffairsPermission.OverviewView, ct),
        await access.HasAsync(StudentAffairsPermission.AdmissionsView, ct),
        await access.HasAsync(StudentAffairsPermission.RecordsView, ct),
        await access.HasAsync(StudentAffairsPermission.GuardiansView, ct),
        await access.HasAsync(StudentAffairsPermission.WithdrawalsView, ct),
        await access.HasAsync(StudentAffairsPermission.DismissalsView, ct),
        await access.HasAsync(StudentAffairsPermission.DocumentsView, ct),
        await access.HasAsync(StudentAffairsPermission.AttendanceView, ct),
        await access.HasAsync(StudentAffairsPermission.ReportsView, ct),
        await access.HasAsync(StudentAffairsPermission.SettingsManage, ct),
        user.IsSuperAdmin,
        await access.HasAsync(StudentAffairsPermission.RegisterView, ct),
        await access.HasAsync(StudentAffairsPermission.ConsentsView, ct));

    public async Task<StudentAffairsOverview> OverviewAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.OverviewView, ct);
        var can = await AbilitiesAsync(ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.OverviewView, ct);
        var today = SchoolTime.Current.Today;
        var students = reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active), s => s.SchoolClassId);
        var active = await students.CountAsync(ct);
        // The same definition as Student records and Data quality: every mandatory item satisfied (configured levels).
        var complete = (await StudentCompleteness.ComputeAsync(db, await students.Select(s => s.Id).ToListAsync(ct), ct)).Values.Count(c => c.MandatoryComplete);

        var pipelineCounts = can.Admissions
            ? (await db.AdmissionApplications.AsNoTracking().GroupBy(a => new { a.Status, a.TargetGrade }).Select(g => new { g.Key.Status, g.Key.TargetGrade, C = g.Count() }).ToListAsync(ct))
                .Where(c => reach.CoversGrade(c.TargetGrade)).ToList()
            : [];
        int P(params AdmissionStatus[] s) => pipelineCounts.Where(c => s.Contains(c.Status)).Sum(c => c.C);
        var pipeline = new List<(string, int, string)>
        {
            ("Inquiries", P(AdmissionStatus.Inquiry), "/student-affairs/admissions?tab=inquiry"),
            ("Applications", P(AdmissionStatus.Applied, AdmissionStatus.DocumentsPending, AdmissionStatus.UnderReview), "/student-affairs/admissions?tab=review"),
            ("Assessment", P(AdmissionStatus.Assessment), "/student-affairs/admissions?tab=review"),
            ("Decision & offer", P(AdmissionStatus.Approved, AdmissionStatus.Offered, AdmissionStatus.Waitlisted), "/student-affairs/admissions?tab=decided"),
            ("Enrolled", P(AdmissionStatus.Enrolled), "/student-affairs/admissions?tab=enrolled"),
        };

        var dismissals = can.Dismissals
            ? await reach.Filter(db.DismissalRequests.AsNoTracking(), d => d.Student.SchoolClassId)
                .Where(d => d.Kind == DismissalKind.EarlyDismissal && d.Date == today && d.Status != DismissalStatus.Cancelled && d.Status != DismissalStatus.Rejected)
                .OrderBy(d => d.Status).ThenBy(d => d.RequestedTime)
                .Select(d => new DismissalRow(d.Id, d.Number, d.StudentId, d.Student.FullName, d.SchoolClass.Name, d.Kind, d.Date, d.ValidUntil, d.RequestedTime, d.Reason,
                    d.PickupGuardian != null ? d.PickupGuardian.FullName : d.PickupName, d.PickupRelation, d.Status, d.ReleasedAt, d.ReleasedToName)).Take(8).ToListAsync(ct)
            : [];
        var withdrawals = can.Withdrawals
            ? await reach.Filter(db.StudentWithdrawals.AsNoTracking(), w => w.Student.SchoolClassId)
                .Where(w => w.Status == WithdrawalStatus.Requested || w.Status == WithdrawalStatus.InClearance || w.Status == WithdrawalStatus.Approved)
                .OrderBy(w => w.EffectiveDate)
                .Select(w => new WithdrawalRow(w.Id, w.Number, w.StudentId, w.Student.FullName, w.Student.SchoolClass.Name, w.Type, w.Status, w.RequestedOn, w.EffectiveDate,
                    w.Clearances.Count(c => c.Status == ClearanceStatus.Cleared || c.Status == ClearanceStatus.Overridden), w.Clearances.Count)).Take(6).ToListAsync(ct)
            : [];
        var alerts = can.Attendance ? (await AlertsAsync(reach, 6, ct)) : [];
        var withoutGuardian = await students.CountAsync(s => !db.StudentGuardians.Any(l => l.StudentId == s.Id && l.EndedAt == null), ct);
        var docsPending = can.Documents
            ? await db.StudentDocuments.AsNoTracking().CountAsync(d => d.RemovedAt == null && d.Status == StudentDocumentStatus.Submitted
                && (d.StudentId == null || students.Any(s => s.Id == d.StudentId)), ct)
            : 0;

        var tiles = new List<OverviewTile>
        {
            new("Active students", active, can.Records ? "/student-affairs/records" : null, "primary"),
            new("Records complete", complete, can.Records ? "/student-affairs/records?show=all" : null, "success", active == 0 ? null : $"{complete * 100 / active}%"),
            new("Without a guardian", withoutGuardian, can.Guardians ? "/student-affairs/records?show=noguardian" : null, withoutGuardian > 0 ? "warning" : "neutral"),
            new("Early dismissals today", dismissals.Count, can.Dismissals ? "/student-affairs/dismissals" : null, "primary"),
            new("Withdrawals in progress", withdrawals.Count, can.Withdrawals ? "/student-affairs/withdrawals" : null, withdrawals.Count > 0 ? "warning" : "neutral"),
            new("Documents to verify", docsPending, can.Documents ? "/student-affairs/documents" : null, docsPending > 0 ? "warning" : "neutral"),
        };

        var gaps = new List<string>();
        if (can.Settings)
        {
            if (!await db.AdmissionPeriods.AnyAsync(p => p.IsActive && p.ClosesOn >= today, ct)) gaps.Add("No open admission period is configured.");
            if ((await OfficialHeader.LoadAsync(db, ct)).Missing().Count > 0) gaps.Add("The certificate header is not filled in, so certificates cannot be issued yet.");
            if (!await db.StudentDocumentTypes.AnyAsync(t => t.IsRequired && t.IsActive, ct)) gaps.Add("No document type is marked as required.");
        }

        return new StudentAffairsOverview
        {
            Tiles = tiles, Pipeline = can.Admissions ? pipeline : [], TodayDismissals = dismissals, OpenWithdrawals = withdrawals, AttendanceAlerts = alerts,
            // The module-wide feed names students of every stage: only a whole-school viewer sees it.
            Recent = reach.All ? await activity.RecentAsync(ErpModule.StudentAffairs, 10, ct) : [],
            ActiveStudents = active, CompleteRecords = complete, SetupGaps = gaps, Can = can,
            DataQuality = indicators is not null && can.Records ? await indicators.DashboardAsync(ct) : [],
        };
    }

    private async Task<List<AttendanceFollowUpRow>> AlertsAsync(StudentReach reach, int take, CancellationToken ct)
    {
        var rows = await reach.Filter(db.AttendanceAlerts.AsNoTracking(), a => a.SchoolClassId)
            .Where(a => a.Status == AttendanceAlertStatus.Open || a.Status == AttendanceAlertStatus.FollowUp)
            .OrderByDescending(a => a.Type == AttendanceAlertType.ConsecutiveAbsence).ThenByDescending(a => a.LastDate).Take(take)
            .Select(a => new AttendanceFollowUpRow(a.Id, a.StudentId, a.Student.FullName, a.SchoolClass.Name, a.Type, a.Status, a.FirstDate, a.LastDate, a.DayCount,
                // A lesson missed after a recorded early release is explained by that release (shown, never changed here).
                db.DismissalRequests.Any(d => d.StudentId == a.StudentId && d.Date == a.LastDate && d.Status == DismissalStatus.Released)))
            .ToListAsync(ct);
        return rows;
    }

    public async Task<AttendanceFollowUpPage> AttendanceAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.AttendanceView, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.AttendanceView, ct);
        var to = SchoolTime.Current.Today;
        var from = to.AddDays(-30);
        var frequent = await reach.Filter(db.StudentArrivals.AsNoTracking(), a => a.SchoolClassId)
            .Where(a => a.ArrivalDate >= from && a.ArrivalDate <= to)
            .GroupBy(a => new { a.StudentId, a.Student.FullName, Class = a.Student.SchoolClass.Name })
            .Select(g => new
            {
                g.Key.StudentId, g.Key.FullName, g.Key.Class,
                Absences = g.Count(a => a.Status == ArrivalStatus.Absent),
                Late = g.Count(a => a.LateStatus == LateStatus.Late),
            })
            .Where(x => x.Absences >= 3 || x.Late >= 3)
            .OrderByDescending(x => x.Absences).ThenByDescending(x => x.Late).Take(30).ToListAsync(ct);
        return new AttendanceFollowUpPage
        {
            Alerts = await AlertsAsync(reach, 50, ct),
            Frequent = frequent.Select(f => (f.StudentId, f.FullName, f.Class, f.Absences, f.Late)).ToList(),
            From = from, To = to,
        };
    }
}

// ================================================================ reports

public sealed record ReportInfo(string Key, string Title, string Description, StudentAffairsPermission Permission);

public interface IStudentAffairsReportService
{
    IReadOnlyList<ReportInfo> Catalog { get; }
    Task<IReadOnlyList<ReportInfo>> AvailableAsync(CancellationToken ct = default);
    Task<(byte[] Content, string FileName)?> ExcelAsync(string key, CancellationToken ct = default);
}

public sealed class StudentAffairsReportService(SchoolDbContext db, IStudentAffairsAccess access, ICurrentUser user, IModuleActivityLog activity)
    : IStudentAffairsReportService
{
    public IReadOnlyList<ReportInfo> Catalog { get; } =
    [
        new("register", "Student register (extended)", "Every active student with Student Affairs fields; missing values show “Not recorded”.", StudentAffairsPermission.RecordsView),
        new("gaps", "Record completeness", "Which fields and documents are missing for each active student.", StudentAffairsPermission.RecordsView),
        new("guardians", "Guardians and pickup rights", "Each student's guardians, contact details and pickup rights.", StudentAffairsPermission.GuardiansView),
        new("admissions", "Admissions pipeline", "Every application with its status, grade, dates and decision.", StudentAffairsPermission.AdmissionsView),
        new("withdrawals", "Withdrawals and transfers out", "Every withdrawal with its clearance results.", StudentAffairsPermission.WithdrawalsView),
        new("dismissals", "Early dismissals (last 90 days)", "Requests, approvals and recorded releases.", StudentAffairsPermission.DismissalsView),
        new("certificates", "Certificate log", "Every certificate issued, reprinted or voided.", StudentAffairsPermission.DocumentsView),
    ];

    public async Task<IReadOnlyList<ReportInfo>> AvailableAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.ReportsView, ct);
        var list = new List<ReportInfo>();
        foreach (var r in Catalog) if (await access.HasAsync(r.Permission, ct)) list.Add(r);
        return list;
    }

    public async Task<(byte[] Content, string FileName)?> ExcelAsync(string key, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.ReportsExport, ct);
        var info = Catalog.FirstOrDefault(r => r.Key == key);
        if (info is null) return null;
        await access.EnsureAsync(info.Permission, ct);
        var reach = await access.StudentsAsync(info.Permission, ct);
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(info.Title.Length > 31 ? info.Title[..31] : info.Title);
        var rows = new List<object?[]>();
        string[] head;
        var nr = SaLabels.NotRecorded;
        var students = reach.Filter(db.Students.AsNoTracking(), s => s.SchoolClassId);

        switch (key)
        {
            case "register":
            {
                head = ["List no.", "Name", "Arabic name", "Class", "Gender", "Birth date", "Nationality", "National ID / passport", "Place of birth", "Previous school", "Admission date", "Primary guardian", "Guardian phone"];
                var data = await students.Where(s => s.Status == StudentStatus.Active).OrderBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)
                    .Select(s => new
                    {
                        s.ListNumber, s.FullName, Class = s.SchoolClass.Name, s.BirthDate,
                        Reg = db.StudentRegistrations.FirstOrDefault(r => r.StudentId == s.Id),
                        Guardian = db.StudentGuardians.Where(l => l.StudentId == s.Id && l.EndedAt == null && l.IsPrimary).Select(l => new { l.Guardian.FullName, l.Guardian.Phone }).FirstOrDefault(),
                    }).ToListAsync(ct);
                foreach (var s in data)
                    rows.Add([s.ListNumber, s.FullName, s.Reg?.FullNameAr ?? nr, s.Class, SaLabels.Gender(s.Reg?.Gender), s.BirthDate?.ToString("dd/MM/yyyy") ?? nr,
                        s.Reg?.Nationality ?? nr, restricted ? (s.Reg?.NationalId ?? s.Reg?.PassportNumber ?? nr) : SaLabels.Masked(s.Reg?.NationalId ?? s.Reg?.PassportNumber),
                        s.Reg?.PlaceOfBirth ?? nr, s.Reg?.PreviousSchool ?? nr, s.Reg?.AdmissionDate?.ToString("dd/MM/yyyy") ?? nr, s.Guardian?.FullName ?? nr, s.Guardian?.Phone ?? nr]);
                break;
            }
            case "gaps":
            {
                head = ["Name", "Class", "Missing (mandatory)", "Missing (recommended)"];
                // The same definition as the screens: StudentCompleteness with the configured levels.
                var data = await students.Where(s => s.Status == StudentStatus.Active).OrderBy(s => s.SchoolClass.Name).ThenBy(s => s.FullName)
                    .Select(s => new { s.Id, s.FullName, Class = s.SchoolClass.Name }).ToListAsync(ct);
                var completeness = await StudentCompleteness.ComputeAsync(db, data.Select(s => s.Id).ToList(), ct);
                foreach (var s in data)
                {
                    var c = completeness[s.Id];
                    var gaps = StudentRecordService.GapsOf(c);
                    var recommended = c.Missing(CompletenessLevel.Recommended).Select(i => i.Label).ToList();
                    if (gaps.Count > 0 || recommended.Count > 0) rows.Add([s.FullName, s.Class, string.Join(", ", gaps.Labels()), string.Join(", ", recommended)]);
                }
                break;
            }
            case "guardians":
            {
                head = ["Student", "Class", "Guardian", "Relationship", "Phone", "Primary", "Legal guardian", "Educational guardian", "Legal custody", "Can pick up", "Pickup restricted", "Emergency contact"];
                var data = await db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null && students.Any(s => s.Id == l.StudentId && s.Status == StudentStatus.Active))
                    .OrderBy(l => l.Student.SchoolClass.Name).ThenBy(l => l.Student.FullName)
                    .Select(l => new { Student = l.Student.FullName, Class = l.Student.SchoolClass.Name, l.Guardian.FullName, l.Relationship, l.RelationshipOther, l.Guardian.Phone,
                        l.IsPrimary, l.IsLegalGuardian, l.HasEducationalGuardianship, l.HasLegalCustody, l.CanPickUp, l.PickupRestricted, l.IsEmergencyContact }).ToListAsync(ct);
                foreach (var l in data)
                    rows.Add([l.Student, l.Class, l.FullName, SaLabels.Relationship(l.Relationship, l.RelationshipOther), l.Phone, l.IsPrimary ? "Yes" : "No",
                        SaLabels.YesNoNotRecorded(l.IsLegalGuardian), l.HasEducationalGuardianship ? "Yes" : "No", l.HasLegalCustody ? "Yes" : "No",
                        l.CanPickUp ? "Yes" : "No", l.PickupRestricted ? "Yes" : "No", l.IsEmergencyContact ? "Yes" : "No"]);
                break;
            }
            case "admissions":
            {
                head = ["Number", "Applicant", "Grade", "Status", "Source", "Inquiry date", "Applied on", "Decision", "Guardian", "Phone", "Year"];
                var apps = db.AdmissionApplications.AsNoTracking();
                var data = await apps.OrderByDescending(a => a.InquiryDate)
                    .Select(a => new { a.Number, a.ApplicantName, a.TargetGrade, a.Status, a.Source, a.InquiryDate, a.AppliedOn, a.DecisionAt, a.Guardian1Name, a.Guardian1Phone, Year = a.AcademicYear.Name })
                    .ToListAsync(ct);
                foreach (var a in data.Where(a => reach.CoversGrade(a.TargetGrade)))
                    rows.Add([a.Number, a.ApplicantName, GradeStage.Label(a.TargetGrade), SaLabels.Admission(a.Status), SaLabels.Source(a.Source), a.InquiryDate.ToString("dd/MM/yyyy"),
                        a.AppliedOn?.ToString("dd/MM/yyyy") ?? "", a.DecisionAt is { } d ? SchoolTime.Current.ToLocal(d).ToString("dd/MM/yyyy") : "", a.Guardian1Name, a.Guardian1Phone, a.Year]);
                break;
            }
            case "withdrawals":
            {
                head = ["Number", "Student", "Class", "Type", "Status", "Requested", "Last day", "Destination", "Reason", "Clearance"];
                var data = await reach.Filter(db.StudentWithdrawals.AsNoTracking(), w => w.Student.SchoolClassId).OrderByDescending(w => w.RequestedOn)
                    .Select(w => new { w.Number, w.Student.FullName, Class = w.Student.SchoolClass.Name, w.Type, w.Status, w.RequestedOn, w.EffectiveDate, w.DestinationSchool, w.Reason,
                        Clearances = w.Clearances.Select(c => new { c.DepartmentName, c.Status }).ToList() }).ToListAsync(ct);
                foreach (var w in data)
                    rows.Add([w.Number, w.FullName, w.Class, SaLabels.WithdrawalType(w.Type), SaLabels.Withdrawal(w.Status), w.RequestedOn.ToString("dd/MM/yyyy"),
                        w.EffectiveDate.ToString("dd/MM/yyyy"), w.DestinationSchool ?? "", w.Reason, string.Join("; ", w.Clearances.Select(c => $"{c.DepartmentName}: {SaLabels.Clearance(c.Status)}"))]);
                break;
            }
            case "dismissals":
            {
                head = ["Number", "Type", "Date", "Student", "Class", "Reason", "Status", "Released at", "Released to", "Identity checked"];
                var since = SchoolTime.Current.Today.AddDays(-90);
                var data = await reach.Filter(db.DismissalRequests.AsNoTracking(), d => d.Student.SchoolClassId).Where(d => d.Date >= since).OrderByDescending(d => d.Date)
                    .Select(d => new { d.Number, d.Kind, d.Date, d.Student.FullName, Class = d.SchoolClass.Name, d.Reason, d.Status, d.ReleasedAt, d.ReleasedToName, d.ReleasedToRelation, d.IdentityVerified })
                    .ToListAsync(ct);
                foreach (var d in data)
                    rows.Add([d.Number, SaLabels.DismissalKind(d.Kind), d.Date.ToString("dd/MM/yyyy"), d.FullName, d.Class, d.Reason, SaLabels.Dismissal(d.Status),
                        d.ReleasedAt is { } r ? SchoolTime.Current.ToLocal(r).ToString("dd/MM/yyyy " + TimeText.Pattern, System.Globalization.CultureInfo.InvariantCulture) : "", d.ReleasedToName is null ? "" : $"{d.ReleasedToName} ({d.ReleasedToRelation})",
                        d.ReleasedAt is null ? "" : d.IdentityVerified ? "Yes" : "Registered guardian"]);
                break;
            }
            case "certificates":
            {
                head = ["Serial", "Student", "Class", "Issued", "Issued by", "Addressed to", "Printed again", "Voided"];
                var data = await reach.Filter(db.IssuedCertificates.AsNoTracking(), c => c.Student.SchoolClassId).OrderByDescending(c => c.IssuedAt)
                    .Select(c => new { c.SerialNumber, c.Student.FullName, Class = c.Student.SchoolClass.Name, c.IssuedAt, c.IssuedBy, c.AddressedTo, c.ReprintCount, c.VoidedAt, c.VoidReason })
                    .ToListAsync(ct);
                foreach (var c in data)
                    rows.Add([c.SerialNumber, c.FullName, c.Class, SchoolTime.Current.ToLocal(c.IssuedAt).ToString("dd/MM/yyyy " + TimeText.Pattern, System.Globalization.CultureInfo.InvariantCulture), c.IssuedBy ?? "", c.AddressedTo ?? "",
                        c.ReprintCount, c.VoidedAt is null ? "" : $"Yes: {c.VoidReason}"]);
                break;
            }
            default: return null;
        }

        for (var i = 0; i < head.Length; i++) ws.Cell(1, i + 1).Value = head[i];
        var header = ws.Range(1, 1, 1, head.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF1F7");
        for (var r = 0; r < rows.Count; r++)
            for (var c = 0; c < rows[r].Length; c++)
                ws.Cell(r + 2, c + 1).Value = rows[r][c] switch { null => Blank.Value, int n => n, string s => s, var o => o.ToString() };
        ws.SheetView.FreezeRows(1);
        ws.Range(1, 1, Math.Max(1, rows.Count + 1), head.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(1, Math.Min(rows.Count + 1, 300), 8, 60);
        activity.Add(ErpModule.StudentAffairs, "Report", 0, "Report exported", $"{info.Title} · {rows.Count} rows · by {user.AccountName()}");
        await db.SaveChangesAsync(ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return (ms.ToArray(), $"student-affairs-{key}-{SchoolTime.Current.Today:yyyy-MM-dd}.xlsx");
    }
}
