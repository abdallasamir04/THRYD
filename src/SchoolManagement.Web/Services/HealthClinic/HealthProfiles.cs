using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

public static class HealthLabels
{
    public const string NotRecorded = "Not recorded";

    public static string Blood(BloodGroup? g, RhFactor? rh) => g switch
    {
        null => NotRecorded,
        BloodGroup.Unknown => "Unknown",
        _ => g + (rh switch { RhFactor.Positive => "+", RhFactor.Negative => "−", _ => " (Rh not known)" }),
    };

    public static string Insurance(HealthInsuranceType? t) => t switch
    {
        null => NotRecorded,
        HealthInsuranceType.None => "None",
        HealthInsuranceType.StudentHealthInsurance => "Student health insurance",
        HealthInsuranceType.UniversalHealthInsurance => "Universal health insurance",
        HealthInsuranceType.Private => "Private",
        _ => "Unknown",
    };

    public static string Category(HealthConditionCategory c) => c switch
    {
        HealthConditionCategory.Allergy => "Allergy",
        HealthConditionCategory.Chronic => "Chronic condition",
        HealthConditionCategory.Disability => "Disability",
        HealthConditionCategory.History => "Medical history",
        _ => "Other",
    };

    public static string Allergen(AllergenType? a) => a switch
    {
        null => NotRecorded,
        AllergenType.Food => "Food",
        AllergenType.Drug => "Medicine",
        AllergenType.Insect => "Insect",
        AllergenType.Latex => "Latex",
        AllergenType.Environmental => "Environmental",
        _ => "Other",
    };

    /// <summary>Severity as words (never shown by colour alone).</summary>
    public static string Severity(ConditionSeverity s) => s switch
    {
        ConditionSeverity.Low => "Low",
        ConditionSeverity.Moderate => "Moderate",
        ConditionSeverity.High => "High",
        ConditionSeverity.Critical => "Critical",
        _ => NotRecorded,
    };

    public static string SeverityTone(ConditionSeverity s) => s switch
    {
        ConditionSeverity.Critical or ConditionSeverity.High => "hc-pill--bad",
        ConditionSeverity.Moderate => "hc-pill--warn",
        _ => "",
    };

    public static string Source(ConditionSource s) => s switch
    {
        ConditionSource.Guardian => "Guardian",
        ConditionSource.DoctorLetter => "Doctor's letter",
        ConditionSource.SchoolDoctor => "School doctor",
        _ => "Other",
    };

    public static string Change(HealthRecordChangeKind k) => k switch
    {
        HealthRecordChangeKind.Created => "Recorded",
        HealthRecordChangeKind.Changed => "Changed",
        HealthRecordChangeKind.Ended => "Ended",
        HealthRecordChangeKind.ShareApproved => "Sharing approved",
        HealthRecordChangeKind.ShareWithdrawn => "Sharing withdrawn",
        _ => NotRecorded,
    };
}

/// <summary>Whether a condition's staff notice reaches staff now (re-evaluated at every read).</summary>
public enum NoticeShareState
{
    NotProposed = 1,
    AwaitingApproval = 2,
    Shared = 3,
    NotSharedNoConsent = 4,
    Ended = 5,
}

public sealed record HealthConditionView(int Id, HealthConditionCategory Category, string Name, AllergenType? AllergenType, string? AllergyClass,
    string? Reaction, ConditionSeverity Severity, bool RequiresEpinephrine, string? EpinephrineLocation, string? ClinicalDetail, string? StaffNotice,
    string? StaffAction, bool ShareWithStaff, string? ShareApprovedBy, DateTime? ShareApprovedAt, bool Active, DateOnly? DiagnosedOn, ConditionSource Source,
    DateTime? EndedAt, string? EndedReason, string? UpdatedBy, DateTime UpdatedAt, NoticeShareState Share, string Version);

public sealed record HealthProfileView(BloodGroup? BloodGroup, RhFactor? Rh, string? FamilyDoctorName, string? FamilyDoctorPhone, HealthInsuranceType? InsuranceType,
    string? InsuranceProvider, string? InsuranceNumber, string? DietaryNotes, string? RegularMedicationsNote, string? HistoryNote, DateTime? LastReviewedAt,
    string? LastReviewedBy, string? UpdatedBy, DateTime UpdatedAt);

public sealed record HealthChangeRow(DateTime At, string? By, string RecordType, int RecordId, string Field, HealthRecordChangeKind Kind, string? Before, string? After);

public sealed class HealthRecordPage
{
    public required ClinicStudent Student { get; init; }

    /// <summary>Null until the clinic first records the profile ("Not recorded").</summary>
    public required HealthProfileView? Profile { get; init; }

    /// <summary>Conditions; empty (and <see cref="ClinicalWithheld"/>) without a valid ClinicRecords consent.</summary>
    public required IReadOnlyList<HealthConditionView> Conditions { get; init; }

    public required HealthConsentCheck ClinicRecords { get; init; }
    public required HealthConsentCheck StaffNotices { get; init; }
    public bool ClinicalWithheld => !ClinicRecords.IsValid;
    public required IReadOnlyList<HealthChangeRow> History { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanApproveNotices { get; init; }
    public required bool CanSeeConsents { get; init; }
    public required bool CanSeeDocuments { get; init; }
    public required int ProfileCount { get; init; }
}

public sealed class HealthProfileForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public bool Exists { get; set; }
    public string? Version { get; set; }
    public bool ClinicRecordsConsent { get; set; }

    public BloodGroup? BloodGroup { get; set; }
    public RhFactor? Rh { get; set; }
    [StringLength(StudentHealthProfile.DoctorNameMaxLength)] public string? FamilyDoctorName { get; set; }
    [StringLength(StudentHealthProfile.PhoneMaxLength)] public string? FamilyDoctorPhone { get; set; }
    public HealthInsuranceType? InsuranceType { get; set; }
    [StringLength(StudentHealthProfile.ProviderMaxLength)] public string? InsuranceProvider { get; set; }
    [StringLength(StudentHealthProfile.InsuranceNumberMaxLength)] public string? InsuranceNumber { get; set; }
    [StringLength(StudentHealthProfile.DietaryMaxLength)] public string? DietaryNotes { get; set; }
    [StringLength(StudentHealthProfile.NoteMaxLength)] public string? RegularMedicationsNote { get; set; }
    [StringLength(StudentHealthProfile.NoteMaxLength)] public string? HistoryNote { get; set; }

    /// <summary>The yearly review was done with this save.</summary>
    public bool Reviewed { get; set; }
}

public sealed class HealthConditionForm
{
    public int StudentId { get; set; }
    public int? Id { get; set; }
    public string? StudentName { get; set; }
    public string? Version { get; set; }

    public HealthConditionCategory? Category { get; set; }
    [StringLength(HealthCondition.NameMaxLength)] public string? Name { get; set; }
    public AllergenType? AllergenType { get; set; }
    [StringLength(HealthCondition.AllergyClassMaxLength)] public string? AllergyClass { get; set; }
    [StringLength(HealthCondition.ReactionMaxLength)] public string? Reaction { get; set; }
    public ConditionSeverity? Severity { get; set; }
    public bool RequiresEpinephrine { get; set; }
    [StringLength(HealthCondition.EpinephrineLocationMaxLength)] public string? EpinephrineLocation { get; set; }
    [StringLength(HealthCondition.ClinicalDetailMaxLength)] public string? ClinicalDetail { get; set; }
    [StringLength(HealthCondition.StaffNoticeMaxLength)] public string? StaffNotice { get; set; }
    [StringLength(HealthCondition.StaffActionMaxLength)] public string? StaffAction { get; set; }
    public bool ShareWithStaff { get; set; }
    public DateOnly? DiagnosedOn { get; set; }
    public ConditionSource? Source { get; set; }

    /// <summary>The share was approved before this edit (an edit to the notice clears it).</summary>
    public bool WasApproved { get; set; }
}

public sealed class ClinicStudentQuery
{
    public string? Search { get; set; }
    public int? ClassId { get; set; }

    /// <summary>"alerts" (an active condition), "shared" (a notice shared now), "critical", "noconsent" (no valid ClinicRecords consent).</summary>
    public string? Filter { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record ClinicStudentRow(int Id, string FullName, string? ClassName, bool HasProfile, int ActiveConditions, ConditionSeverity? Highest,
    IReadOnlyList<string> ConditionNames, bool ClinicRecordsConsent);

public sealed class ClinicStudentsPage
{
    public required ClinicStudentQuery Query { get; init; }
    public required PagedResult<ClinicStudentRow> Rows { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
}

public interface IHealthProfileService
{
    Task<ClinicStudentsPage> StudentsAsync(ClinicStudentQuery query, CancellationToken ct = default);
    Task<HealthRecordPage?> RecordAsync(int studentId, CancellationToken ct = default);
    Task<HealthProfileForm?> ProfileFormAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> SaveProfileAsync(HealthProfileForm form, CancellationToken ct = default);
    Task<HealthConditionForm?> ConditionFormAsync(int studentId, int? conditionId, CancellationToken ct = default);
    Task<ServiceResult> SaveConditionAsync(HealthConditionForm form, CancellationToken ct = default);
    Task<ServiceResult> EndConditionAsync(int conditionId, string? reason, string? version, CancellationToken ct = default);
    Task<ServiceResult> ApproveShareAsync(int conditionId, string? version, CancellationToken ct = default);
    Task<ServiceResult> WithdrawShareAsync(int conditionId, string? reason, string? version, CancellationToken ct = default);
}

/// <summary>
/// Health profiles and conditions (blueprint §4.2, §4.3). Clinic only: viewing needs ProfilesView (every view logged),
/// changes need ProfilesManage, approving a staff notice needs StaffNoticesManage. Conditions, clinical detail, history and
/// regular-medication notes are saved and shown only with a valid health-data consent covering clinic records. Clinical text
/// is encrypted; field history keeps encrypted before / after values; the activity timeline never holds a clinical value.
/// Nothing here gives a clinical recommendation.
/// </summary>
public sealed class HealthProfileService(SchoolDbContext db, IClinicAccess clinic, ClinicAccessRecorder recorder, IModuleActivityLog activity,
    ClinicFieldCipher cipher, ICurrentUser user) : IHealthProfileService
{
    public const string ProfileRecordType = "HealthProfile";
    public const string ConditionRecordType = "HealthCondition";
    public const int PageSize = 25;
    public const string StaleMessage = "Someone else changed this record. Reload the page and try again.";
    public const string NoClinicRecordsConsent = "Clinical records cannot be saved: there is no valid health data consent covering clinic records.";

    private const string ProfilesTable = "StudentHealthProfiles";
    private const string ConditionsTable = "HealthConditions";
    private const string ChangesTable = "HealthRecordChanges";

    // ------------------------------------------------------------------ list

    public async Task<ClinicStudentsPage> StudentsAsync(ClinicStudentQuery query, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesView, ct);
        var today = SchoolTime.Current.Today;
        var students = db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active);
        if (query.ClassId is { } cid) students = students.Where(s => s.SchoolClassId == cid);
        var term = TextNormalizer.CleanText(query.Search);
        if (!string.IsNullOrEmpty(term)) students = students.Where(s => s.FullName.Contains(term));
        var records = HealthConsentGate.Covering(db.GuardianConsents, ConsentScopes.ClinicRecords, today);
        var notices = HealthConsentGate.Covering(db.GuardianConsents, ConsentScopes.StaffSafetyNotices, today);
        var active = db.HealthConditions.Where(c => c.Active);
        students = query.Filter switch
        {
            "alerts" => students.Where(s => active.Any(c => c.StudentId == s.Id) && records.Any(g => g.StudentId == s.Id)),
            "critical" => students.Where(s => active.Any(c => c.StudentId == s.Id && c.Severity == ConditionSeverity.Critical) && records.Any(g => g.StudentId == s.Id)),
            "shared" => students.Where(s => active.Any(c => c.StudentId == s.Id && c.ShareWithStaff && c.ShareApprovedAt != null) && notices.Any(g => g.StudentId == s.Id)),
            "noconsent" => students.Where(s => !records.Any(g => g.StudentId == s.Id)),
            _ => students,
        };
        if (query.Filter is not ("alerts" or "critical" or "shared" or "noconsent")) query.Filter = null;
        var total = await students.CountAsync(ct);
        var page = Paging.ClampPage(query.Page, total, PageSize);
        query.Page = page;
        var rows = await students.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(s => new
            {
                s.Id, s.FullName, ClassName = s.SchoolClass.Name,
                HasProfile = db.StudentHealthProfiles.Any(p => p.StudentId == s.Id),
                Consent = records.Any(g => g.StudentId == s.Id),
            }).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var conditions = await db.HealthConditions.AsNoTracking().Where(c => ids.Contains(c.StudentId) && c.Active)
            .Select(c => new { c.StudentId, c.Name, c.Severity }).ToListAsync(ct);
        var classes = (await db.Classes.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new { c.Id, c.Name }).ToListAsync(ct)).Select(c => (c.Id, c.Name)).ToList();
        // Opening the list is an access (names of conditions are shown): one row for the page.
        await recorder.RecordAsync("ClinicStudentList", page, "Clinic students list", SensitiveAccessAction.View, null, ct: ct);
        return new ClinicStudentsPage
        {
            Query = query, Classes = classes,
            Rows = new PagedResult<ClinicStudentRow>
            {
                Items = rows.Select(r =>
                {
                    // Without a ClinicRecords consent no condition is shown, even on this clinic page.
                    var of = r.Consent ? conditions.Where(c => c.StudentId == r.Id).ToList() : [];
                    return new ClinicStudentRow(r.Id, r.FullName, r.ClassName, r.HasProfile, of.Count, of.Count == 0 ? null : of.Max(c => c.Severity),
                        of.OrderByDescending(c => c.Severity).Select(c => c.Name).ToList(), r.Consent);
                }).ToList(),
                TotalCount = total, Page = page, PageSize = PageSize,
            },
        };
    }

    // ------------------------------------------------------------------ record

    public async Task<HealthRecordPage?> RecordAsync(int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesView, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var records = await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct);
        var notices = await HealthConsentGate.StaffNoticesAsync(db, studentId, ct);
        var p = await db.StudentHealthProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.StudentId == studentId, ct);
        HealthProfileView? profile = null;
        if (p is not null)
        {
            profile = new HealthProfileView(p.BloodGroup, p.Rh, p.FamilyDoctorName, p.FamilyDoctorPhone, p.InsuranceType, p.InsuranceProvider, p.InsuranceNumber,
                p.DietaryNotes,
                records.IsValid ? Open(p.RegularMedicationsNote, ProfilesTable, nameof(p.RegularMedicationsNote), Key(studentId)) : null,
                records.IsValid ? Open(p.HistoryNote, ProfilesTable, nameof(p.HistoryNote), Key(studentId)) : null,
                p.LastReviewedAt, p.LastReviewedBy, p.UpdatedBy, p.UpdatedAt);
        }
        var conditions = new List<HealthConditionView>();
        var history = new List<HealthChangeRow>();
        if (records.IsValid)
        {
            foreach (var c in await db.HealthConditions.AsNoTracking().Where(x => x.StudentId == studentId)
                         .OrderByDescending(x => x.Active).ThenByDescending(x => x.Severity).ThenBy(x => x.Name).ToListAsync(ct))
                conditions.Add(View(c, notices));
            foreach (var h in await db.HealthRecordChanges.AsNoTracking().Where(x => x.StudentId == studentId).OrderByDescending(x => x.ChangedAt).ThenByDescending(x => x.Id)
                         .Take(100).ToListAsync(ct))
                history.Add(new HealthChangeRow(h.ChangedAt, h.ChangedBy, h.RecordType, h.RecordId, h.Field, h.Kind,
                    Open(h.BeforeValue, ChangesTable, nameof(h.BeforeValue), h.RecordKey.ToString("N")),
                    Open(h.AfterValue, ChangesTable, nameof(h.AfterValue), h.RecordKey.ToString("N"))));
        }
        await recorder.RecordAsync("Student", studentId, records.IsValid ? "Health record" : "Health record (clinical part withheld)", SensitiveAccessAction.View, studentId, ct: ct);
        return new HealthRecordPage
        {
            Student = student, Profile = profile, Conditions = conditions, ClinicRecords = records, StaffNotices = notices, History = history,
            CanManage = await clinic.HasAsync(ClinicPermission.ProfilesManage, ct),
            CanApproveNotices = await clinic.HasAsync(ClinicPermission.StaffNoticesManage, ct),
            CanSeeConsents = true,
            CanSeeDocuments = await clinic.HasAsync(ClinicPermission.HealthDocumentsOpen, ct),
            ProfileCount = p is null ? 0 : 1,
        };
    }

    private HealthConditionView View(HealthCondition c, HealthConsentCheck notices)
    {
        var key = c.RecordKey.ToString("N");
        var share = !c.Active ? NoticeShareState.Ended
            : !c.ShareWithStaff || c.StaffNotice is null ? NoticeShareState.NotProposed
            : c.ShareApprovedAt is null ? NoticeShareState.AwaitingApproval
            : notices.IsValid ? NoticeShareState.Shared : NoticeShareState.NotSharedNoConsent;
        return new HealthConditionView(c.Id, c.Category, c.Name, c.AllergenType, c.AllergyClass, Open(c.Reaction, ConditionsTable, nameof(c.Reaction), key),
            c.Severity, c.RequiresEpinephrine, c.EpinephrineLocation, Open(c.ClinicalDetail, ConditionsTable, nameof(c.ClinicalDetail), key), c.StaffNotice,
            c.StaffAction, c.ShareWithStaff, c.ShareApprovedBy, c.ShareApprovedAt, c.Active, c.DiagnosedOn, c.Source, c.EndedAt, c.EndedReason, c.UpdatedBy,
            c.UpdatedAt, share, SaVersion.Encode(c.RowVersion));
    }

    // ------------------------------------------------------------------ profile

    public async Task<HealthProfileForm?> ProfileFormAsync(int studentId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesManage, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var records = await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct);
        var form = new HealthProfileForm { StudentId = studentId, StudentName = student.FullName, ClinicRecordsConsent = records.IsValid };
        var p = await db.StudentHealthProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.StudentId == studentId, ct);
        if (p is not null)
        {
            form.Exists = true;
            form.Version = SaVersion.Encode(p.RowVersion);
            form.BloodGroup = p.BloodGroup; form.Rh = p.Rh; form.FamilyDoctorName = p.FamilyDoctorName; form.FamilyDoctorPhone = p.FamilyDoctorPhone;
            form.InsuranceType = p.InsuranceType; form.InsuranceProvider = p.InsuranceProvider; form.InsuranceNumber = p.InsuranceNumber; form.DietaryNotes = p.DietaryNotes;
            if (records.IsValid)
            {
                form.RegularMedicationsNote = Open(p.RegularMedicationsNote, ProfilesTable, nameof(p.RegularMedicationsNote), Key(studentId));
                form.HistoryNote = Open(p.HistoryNote, ProfilesTable, nameof(p.HistoryNote), Key(studentId));
            }
            await recorder.RecordAsync(ProfileRecordType, studentId, "Health profile (edit form)", SensitiveAccessAction.View, studentId, ct: ct);
        }
        return form;
    }

    public async Task<ServiceResult> SaveProfileAsync(HealthProfileForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesManage, ct);
        var student = await ClinicStudents.FindAsync(db, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        form.StudentName = student.FullName;
        var records = await HealthConsentGate.ClinicRecordsAsync(db, form.StudentId, ct);
        form.ClinicRecordsConsent = records.IsValid;
        var result = new ServiceResult();
        if (form.BloodGroup is { } bg && !Enum.IsDefined(bg)) result.AddError(nameof(form.BloodGroup), "Choose a blood group from the list.");
        if (form.Rh is { } rh && !Enum.IsDefined(rh)) result.AddError(nameof(form.Rh), "Choose Rh from the list.");
        if (form.InsuranceType is { } it && !Enum.IsDefined(it)) result.AddError(nameof(form.InsuranceType), "Choose an insurance type from the list.");
        var medications = SaText.Clean(form.RegularMedicationsNote, StudentHealthProfile.NoteMaxLength);
        var historyNote = SaText.Clean(form.HistoryNote, StudentHealthProfile.NoteMaxLength);
        var p = await db.StudentHealthProfiles.FirstOrDefaultAsync(x => x.StudentId == form.StudentId, ct);
        if (!records.IsValid)
        {
            // Without the consent the clinical notes can be neither saved nor shown; existing ones are kept unchanged.
            if (medications is not null || historyNote is not null)
                result.AddError(nameof(form.RegularMedicationsNote), NoClinicRecordsConsent);
        }
        if (!result.Succeeded) return result;

        var isNew = p is null;
        if (p is null)
        {
            p = new StudentHealthProfile { StudentId = form.StudentId, CreatedBy = Actor() };
            db.StudentHealthProfiles.Add(p);
        }
        else if (!SaVersion.Expect(db, p, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);

        var changes = new List<(string Field, string? Before, string? After)>();
        void Set<T>(string field, T current, T next, Action<T> apply, Func<T, string?> show)
        {
            if (EqualityComparer<T>.Default.Equals(current, next)) return;
            changes.Add((field, show(current), show(next)));
            apply(next);
        }
        Set(nameof(p.BloodGroup), p.BloodGroup, form.BloodGroup, v => p.BloodGroup = v, v => v?.ToString());
        Set(nameof(p.Rh), p.Rh, form.Rh, v => p.Rh = v, v => v?.ToString());
        Set(nameof(p.FamilyDoctorName), p.FamilyDoctorName, SaText.Clean(form.FamilyDoctorName, StudentHealthProfile.DoctorNameMaxLength), v => p.FamilyDoctorName = v, v => v);
        Set(nameof(p.FamilyDoctorPhone), p.FamilyDoctorPhone, SaText.Clean(form.FamilyDoctorPhone, StudentHealthProfile.PhoneMaxLength), v => p.FamilyDoctorPhone = v, v => v);
        Set(nameof(p.InsuranceType), p.InsuranceType, form.InsuranceType, v => p.InsuranceType = v, v => v?.ToString());
        Set(nameof(p.InsuranceProvider), p.InsuranceProvider, SaText.Clean(form.InsuranceProvider, StudentHealthProfile.ProviderMaxLength), v => p.InsuranceProvider = v, v => v);
        Set(nameof(p.InsuranceNumber), p.InsuranceNumber, SaText.Clean(form.InsuranceNumber, StudentHealthProfile.InsuranceNumberMaxLength), v => p.InsuranceNumber = v, v => v);
        Set(nameof(p.DietaryNotes), p.DietaryNotes, SaText.Clean(form.DietaryNotes, StudentHealthProfile.DietaryMaxLength), v => p.DietaryNotes = v, v => v);
        if (records.IsValid)
        {
            var key = Key(form.StudentId);
            var oldMeds = Open(p.RegularMedicationsNote, ProfilesTable, nameof(p.RegularMedicationsNote), key);
            if (oldMeds != medications)
            {
                changes.Add((nameof(p.RegularMedicationsNote), oldMeds, medications));
                p.RegularMedicationsNote = Seal(medications, ProfilesTable, nameof(p.RegularMedicationsNote), key);
            }
            var oldHistory = Open(p.HistoryNote, ProfilesTable, nameof(p.HistoryNote), key);
            if (oldHistory != historyNote)
            {
                changes.Add((nameof(p.HistoryNote), oldHistory, historyNote));
                p.HistoryNote = Seal(historyNote, ProfilesTable, nameof(p.HistoryNote), key);
            }
        }
        if (form.Reviewed)
        {
            p.LastReviewedAt = SchoolTime.Current.UtcNow;
            p.LastReviewedByStaffId = user.StaffId;
            p.LastReviewedBy = Actor();
            changes.Add(("Reviewed", null, null));
        }
        if (changes.Count == 0 && !isNew) return ServiceResult.Ok(form.StudentId);
        p.UpdatedBy = Actor();
        foreach (var (field, before, after) in changes)
            AddChange(form.StudentId, ProfileRecordType, form.StudentId, field, isNew ? HealthRecordChangeKind.Created : HealthRecordChangeKind.Changed, before, after);
        activity.Add(ErpModule.HealthClinic, ProfileRecordType, form.StudentId, isNew ? "Profile recorded" : "Profile updated",
            $"{Ui.Plural(changes.Count, "field", "fields")} {(isNew ? "recorded" : "changed")}{(form.Reviewed ? " · yearly review done" : "")}");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        await recorder.RecordAsync(ProfileRecordType, form.StudentId, "Health profile", SensitiveAccessAction.Edit, form.StudentId, ct: ct);
        return ServiceResult.Ok(form.StudentId);
    }

    // ------------------------------------------------------------------ conditions

    public async Task<HealthConditionForm?> ConditionFormAsync(int studentId, int? conditionId, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesManage, ct);
        var student = await ClinicStudents.FindAsync(db, studentId, ct);
        if (student is null) return null;
        var form = new HealthConditionForm { StudentId = studentId, StudentName = student.FullName };
        if (conditionId is not { } id) return form;
        // Opening an existing condition shows clinical detail: it needs the consent and is logged.
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, studentId, ct)).IsValid) return null;
        var c = await db.HealthConditions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.StudentId == studentId && x.Active, ct);
        if (c is null) return null;
        var key = c.RecordKey.ToString("N");
        form.Id = c.Id; form.Version = SaVersion.Encode(c.RowVersion); form.Category = c.Category; form.Name = c.Name; form.AllergenType = c.AllergenType;
        form.AllergyClass = c.AllergyClass; form.Reaction = Open(c.Reaction, ConditionsTable, nameof(c.Reaction), key); form.Severity = c.Severity;
        form.RequiresEpinephrine = c.RequiresEpinephrine; form.EpinephrineLocation = c.EpinephrineLocation;
        form.ClinicalDetail = Open(c.ClinicalDetail, ConditionsTable, nameof(c.ClinicalDetail), key); form.StaffNotice = c.StaffNotice; form.StaffAction = c.StaffAction;
        form.ShareWithStaff = c.ShareWithStaff; form.DiagnosedOn = c.DiagnosedOn; form.Source = c.Source; form.WasApproved = c.ShareApprovedAt is not null;
        await recorder.RecordAsync(ConditionRecordType, c.Id, "Health condition (edit form)", SensitiveAccessAction.View, studentId, ct: ct);
        return form;
    }

    public async Task<ServiceResult> SaveConditionAsync(HealthConditionForm form, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesManage, ct);
        var student = await ClinicStudents.FindAsync(db, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        form.StudentName = student.FullName;
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, form.StudentId, ct)).IsValid) return ServiceResult.Fail("", NoClinicRecordsConsent);

        var result = new ServiceResult();
        if (form.Category is not { } category || !Enum.IsDefined(category)) result.AddError(nameof(form.Category), "Choose the kind of condition.");
        var name = SaText.Clean(form.Name, HealthCondition.NameMaxLength);
        if (name is null) result.AddError(nameof(form.Name), "Enter the condition's name.");
        if (form.Severity is not { } severity || !Enum.IsDefined(severity)) result.AddError(nameof(form.Severity), "Choose the severity.");
        if (form.Source is not { } source || !Enum.IsDefined(source)) result.AddError(nameof(form.Source), "Say where the information comes from.");
        if (form.AllergenType is { } at && !Enum.IsDefined(at)) result.AddError(nameof(form.AllergenType), "Choose the allergen type from the list.");
        if (form.Category != HealthConditionCategory.Allergy && (form.AllergenType is not null || !string.IsNullOrWhiteSpace(form.AllergyClass)))
            result.AddError(nameof(form.AllergenType), "Allergen details apply to allergies only.");
        if (form.DiagnosedOn is { } on && on > SchoolTime.Current.Today) result.AddError(nameof(form.DiagnosedOn), "The date cannot be in the future.");
        var notice = SaText.Clean(form.StaffNotice, HealthCondition.StaffNoticeMaxLength);
        var action = SaText.Clean(form.StaffAction, HealthCondition.StaffActionMaxLength);
        if (form.ShareWithStaff && notice is null) result.AddError(nameof(form.StaffNotice), "Write the short notice staff will see before proposing to share it.");
        // Minimum content: the notice and action never name the condition (staff never receive the diagnosis).
        if (name is not null && name.Length >= 3)
        {
            if (notice?.Contains(name, StringComparison.OrdinalIgnoreCase) == true)
                result.AddError(nameof(form.StaffNotice), "The staff notice must not name the condition. Use plain words, for example “Severe allergy: see clinic”.");
            if (action?.Contains(name, StringComparison.OrdinalIgnoreCase) == true)
                result.AddError(nameof(form.StaffAction), "The staff action must not name the condition.");
        }
        if (!result.Succeeded) return result;

        HealthCondition c;
        var isNew = form.Id is null;
        if (form.Id is { } id)
        {
            var found = await db.HealthConditions.FirstOrDefaultAsync(x => x.Id == id && x.StudentId == form.StudentId, ct);
            if (found is null || !found.Active) return ServiceResult.Fail("", "This condition no longer exists or has ended.");
            if (!SaVersion.Expect(db, found, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", StaleMessage);
            c = found;
        }
        else
        {
            c = new HealthCondition { StudentId = form.StudentId, CreatedBy = Actor() };
            db.HealthConditions.Add(c);
        }
        var key = c.RecordKey.ToString("N");
        var changes = new List<(string Field, string? Before, string? After)>();
        void Set<T>(string field, T current, T next, Action<T> apply, Func<T, string?> show)
        {
            if (!isNew && EqualityComparer<T>.Default.Equals(current, next)) return;
            apply(next);
            if (isNew && show(next) is null) return;            // a new record lists only the fields it was given
            changes.Add((field, isNew ? null : show(current), show(next)));
        }
        void SetSealed(string field, string? current, string? next, Action<string?> apply)
        {
            var old = isNew ? null : Open(current, ConditionsTable, field, key);
            if (old == next) return;
            changes.Add((field, old, next));
            apply(Seal(next, ConditionsTable, field, key));
        }
        var noticeChanged = !isNew && (c.StaffNotice != notice || c.StaffAction != action || c.ShareWithStaff != form.ShareWithStaff || c.Severity != form.Severity);
        Set(nameof(c.Category), c.Category, form.Category!.Value, v => c.Category = v, v => HealthLabels.Category(v));
        Set(nameof(c.Name), c.Name, name!, v => c.Name = v, v => v);
        Set(nameof(c.AllergenType), c.AllergenType, form.AllergenType, v => c.AllergenType = v, v => v is null ? null : HealthLabels.Allergen(v));
        Set(nameof(c.AllergyClass), c.AllergyClass, SaText.Clean(form.AllergyClass, HealthCondition.AllergyClassMaxLength), v => c.AllergyClass = v, v => v);
        SetSealed(nameof(c.Reaction), c.Reaction, SaText.Clean(form.Reaction, HealthCondition.ReactionMaxLength), v => c.Reaction = v);
        Set(nameof(c.Severity), c.Severity, form.Severity!.Value, v => c.Severity = v, v => HealthLabels.Severity(v));
        Set(nameof(c.RequiresEpinephrine), c.RequiresEpinephrine, form.RequiresEpinephrine, v => c.RequiresEpinephrine = v, v => v ? "Yes" : "No");
        Set(nameof(c.EpinephrineLocation), c.EpinephrineLocation, SaText.Clean(form.EpinephrineLocation, HealthCondition.EpinephrineLocationMaxLength), v => c.EpinephrineLocation = v, v => v);
        SetSealed(nameof(c.ClinicalDetail), c.ClinicalDetail, SaText.Clean(form.ClinicalDetail, HealthCondition.ClinicalDetailMaxLength), v => c.ClinicalDetail = v);
        Set(nameof(c.StaffNotice), c.StaffNotice, notice, v => c.StaffNotice = v, v => v);
        Set(nameof(c.StaffAction), c.StaffAction, action, v => c.StaffAction = v, v => v);
        Set(nameof(c.ShareWithStaff), c.ShareWithStaff, form.ShareWithStaff, v => c.ShareWithStaff = v, v => v ? "Yes" : "No");
        Set(nameof(c.DiagnosedOn), c.DiagnosedOn, form.DiagnosedOn, v => c.DiagnosedOn = v, v => v?.ToString("yyyy-MM-dd"));
        Set(nameof(c.Source), c.Source, form.Source!.Value, v => c.Source = v, v => HealthLabels.Source(v));
        // Any change to what staff would see needs a new approval.
        var approvalCleared = noticeChanged && c.ShareApprovedAt is not null;
        if (approvalCleared || !c.ShareWithStaff)
        {
            c.ShareApprovedAt = null; c.ShareApprovedBy = null; c.ShareApprovedByStaffId = null;
        }
        if (changes.Count == 0) return ServiceResult.Ok(c.Id);
        c.UpdatedBy = Actor();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            foreach (var (field, before, after) in changes)
                AddChange(form.StudentId, ConditionRecordType, c.Id, field, isNew ? HealthRecordChangeKind.Created : HealthRecordChangeKind.Changed, before, after);
            activity.Add(ErpModule.HealthClinic, ConditionRecordType, c.Id, isNew ? "Recorded" : "Updated",
                $"{Ui.Plural(changes.Count, "field", "fields")} {(isNew ? "recorded" : "changed")}{(approvalCleared ? " · staff notice needs approval again" : "")}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", StaleMessage);
        }
        await recorder.RecordAsync(ConditionRecordType, c.Id, "Health condition", SensitiveAccessAction.Edit, form.StudentId, ct: ct);
        return ServiceResult.Ok(c.Id);
    }

    public async Task<ServiceResult> EndConditionAsync(int conditionId, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.ProfilesManage, ct);
        var c = await db.HealthConditions.FirstOrDefaultAsync(x => x.Id == conditionId, ct);
        if (c is null || !c.Active) return ServiceResult.Fail("", "This condition no longer exists or has already ended.");
        if (!(await HealthConsentGate.ClinicRecordsAsync(db, c.StudentId, ct)).IsValid) return ServiceResult.Fail("", NoClinicRecordsConsent);
        if (!SaVersion.Expect(db, c, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        reason = SaText.Clean(reason, HealthCondition.EndedReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason the condition is ended (for example: resolved, recorded in error).");
        c.Active = false;
        c.EndedAt = SchoolTime.Current.UtcNow;
        c.EndedReason = reason;
        c.EndedBy = Actor();
        c.UpdatedBy = Actor();
        AddChange(c.StudentId, ConditionRecordType, c.Id, "Active", HealthRecordChangeKind.Ended, "Yes", "No");
        activity.Add(ErpModule.HealthClinic, ConditionRecordType, c.Id, "Ended", "Condition ended (reason recorded in the clinic history)");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        await recorder.RecordAsync(ConditionRecordType, c.Id, "Health condition", SensitiveAccessAction.Edit, c.StudentId, ct: ct);
        return ServiceResult.Ok(c.Id);
    }

    public async Task<ServiceResult> ApproveShareAsync(int conditionId, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.StaffNoticesManage, ct);
        var c = await db.HealthConditions.FirstOrDefaultAsync(x => x.Id == conditionId, ct);
        if (c is null || !c.Active) return ServiceResult.Fail("", "This condition no longer exists or has ended.");
        if (!SaVersion.Expect(db, c, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        if (!c.ShareWithStaff || c.StaffNotice is null) return ServiceResult.Fail("", "Sharing has not been proposed for this condition.");
        if (c.ShareApprovedAt is not null) return ServiceResult.Fail("", "Sharing is already approved.");
        // D8: sharing needs a valid health data consent that covers staff safety notices. No other basis exists.
        var consent = await HealthConsentGate.StaffNoticesAsync(db, c.StudentId, ct);
        if (!consent.IsValid) return ServiceResult.Fail("", $"Not shared: {HealthConsentGate.Describe(consent.State, ConsentScopes.StaffSafetyNotices)}.");
        c.ShareApprovedAt = SchoolTime.Current.UtcNow;
        c.ShareApprovedBy = Actor();
        c.ShareApprovedByStaffId = user.StaffId;
        c.UpdatedBy = Actor();
        AddChange(c.StudentId, ConditionRecordType, c.Id, "ShareWithStaff", HealthRecordChangeKind.ShareApproved, null, null);
        activity.Add(ErpModule.HealthClinic, ConditionRecordType, c.Id, "Staff notice approved", "Sharing with staff approved");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        return ServiceResult.Ok(c.Id);
    }

    public async Task<ServiceResult> WithdrawShareAsync(int conditionId, string? reason, string? version, CancellationToken ct = default)
    {
        await clinic.EnsureAsync(ClinicPermission.StaffNoticesManage, ct);
        var c = await db.HealthConditions.FirstOrDefaultAsync(x => x.Id == conditionId, ct);
        if (c is null || !c.Active) return ServiceResult.Fail("", "This condition no longer exists or has ended.");
        if (!SaVersion.Expect(db, c, x => x.RowVersion, version)) return ServiceResult.Fail("", StaleMessage);
        if (c.ShareApprovedAt is null) return ServiceResult.Fail("", "This notice is not shared.");
        reason = SaText.Clean(reason, HealthCondition.EndedReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason sharing is withdrawn.");
        c.ShareApprovedAt = null; c.ShareApprovedBy = null; c.ShareApprovedByStaffId = null; c.ShareWithStaff = false;
        c.UpdatedBy = Actor();
        AddChange(c.StudentId, ConditionRecordType, c.Id, "ShareWithStaff", HealthRecordChangeKind.ShareWithdrawn, null, reason);
        activity.Add(ErpModule.HealthClinic, ConditionRecordType, c.Id, "Staff notice withdrawn", "Sharing with staff withdrawn");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return ServiceResult.Fail("", StaleMessage); }
        return ServiceResult.Ok(c.Id);
    }

    // ------------------------------------------------------------------ helpers

    private void AddChange(int studentId, string recordType, int recordId, string field, HealthRecordChangeKind kind, string? before, string? after)
    {
        var row = new HealthRecordChange
        {
            StudentId = studentId, RecordType = recordType, RecordId = recordId, Field = field, Kind = kind,
            ChangedAt = SchoolTime.Current.UtcNow, ChangedBy = Actor(), ChangedByStaffId = user.StaffId,
        };
        var key = row.RecordKey.ToString("N");
        row.BeforeValue = Seal(before, ChangesTable, nameof(row.BeforeValue), key);
        row.AfterValue = Seal(after, ChangesTable, nameof(row.AfterValue), key);
        db.HealthRecordChanges.Add(row);
    }

    private string? Seal(string? plain, string table, string column, string key) =>
        plain is null ? null : cipher.Encrypt(plain, new ClinicFieldContext(table, column, key));

    private string? Open(string? stored, string table, string column, string key) =>
        stored is null ? null : cipher.Decrypt(stored, new ClinicFieldContext(table, column, key));

    private static string Key(int studentId) => studentId.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private string? Actor() => ModuleActivityLog.Cut(user.AccountName(), StudentHealthProfile.ActorMaxLength);
}
