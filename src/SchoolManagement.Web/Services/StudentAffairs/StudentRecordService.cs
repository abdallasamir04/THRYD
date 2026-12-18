using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed class RecordQuery
{
    public int? ClassId { get; set; }
    public string? Search { get; set; }

    /// <summary>
    /// "incomplete" lists only students with a missing mandatory item. Other filters (dashboard links): noguardian, noprimary,
    /// noeducational, noemergency, missingdocs, pendingdocs, expireddocs, followup, restrictionended, all.
    /// </summary>
    public string? Show { get; set; }

    public int Page { get; set; } = 1;
}

/// <summary>
/// The mandatory items missing from a student's record (nothing is invented to fill it). Derived from
/// <see cref="StudentCompleteness"/>: an item only counts here while its level is Mandatory (the default for these six).
/// </summary>
public sealed record RecordGaps(bool ArabicName, bool IdentityNumber, bool Nationality, bool Gender, bool BirthDate, bool Guardian, int MissingDocuments)
{
    public int Count => (ArabicName ? 1 : 0) + (IdentityNumber ? 1 : 0) + (Nationality ? 1 : 0) + (Gender ? 1 : 0) + (BirthDate ? 1 : 0) + (Guardian ? 1 : 0) + MissingDocuments;

    public IEnumerable<string> Labels()
    {
        if (ArabicName) yield return "Arabic name";
        if (IdentityNumber) yield return "National ID / passport";
        if (Nationality) yield return "Nationality";
        if (Gender) yield return "Gender";
        if (BirthDate) yield return "Date of birth";
        if (Guardian) yield return "Guardian";
        if (MissingDocuments > 0) yield return MissingDocuments == 1 ? "1 required document" : $"{MissingDocuments} required documents";
    }
}

public sealed record RecordRow(int Id, string FullName, string? FullNameAr, string ClassName, int? ListNumber, StudentStatus Status, RecordGaps Gaps);

public sealed class RecordListPage
{
    public required RecordQuery Query { get; init; }
    public required PagedResult<RecordRow> Rows { get; init; }
    public required int IncompleteCount { get; init; }
    public required int TotalCount { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
}

public sealed record GuardianLinkRow(int LinkId, int GuardianId, string FullName, string? FullNameAr, string Phone, string? Phone2, string? Email,
    GuardianRelationship Relationship, string? RelationshipOther, bool IsPrimary, bool HasLegalCustody, bool CanPickUp, bool PickupRestricted,
    string? RestrictionNote, bool IsEmergencyContact, int? EmergencyOrder, bool LivesWithStudent, bool? IsLegalGuardian = null,
    bool HasEducationalGuardianship = false, DateOnly? EducationalGuardianshipReviewOn = null, DateOnly? PickupRestrictionValidUntil = null,
    EducationalGuardianshipBasis? EducationalBasis = null, LegalEvidenceStatus? EvidenceStatus = null, DateOnly? EvidenceFrom = null, DateOnly? EvidenceExpires = null)
{
    public string RelationshipLabel => SaLabels.Relationship(Relationship, RelationshipOther);

    /// <summary>Whether this guardian may take educational decisions (withdrawal, transfer) today, and why.</summary>
    public (EducationalAuthorityState State, string Explanation) Authority(DateOnly today) => EducationalAuthority.Evaluate(
        new AuthorityLink(FullName, HasEducationalGuardianship, EducationalBasis, EducationalGuardianshipReviewOn),
        EvidenceStatus is { } st ? new AuthorityEvidence(st, EvidenceFrom, EvidenceExpires) : null, today);
}

public sealed class StudentRecordPage
{
    public required SaStudentRow Student { get; init; }
    public DateOnly? BirthDate { get; init; }
    public DateOnly? ApplicationDate { get; init; }
    public string? ParentContactNumber { get; init; }
    public string? StudentNumber { get; init; }
    public StudentRegistration? Registration { get; init; }
    public required bool HasIdentityNumber { get; init; }
    public required IReadOnlyList<GuardianLinkRow> Guardians { get; init; }
    public required RecordGaps Gaps { get; init; }
    public required CompletenessResult Completeness { get; init; }
    public required StudentFinanceStatus Finance { get; init; }
    public required IReadOnlyList<EvidenceRow> Evidence { get; init; }
    public required bool CanSeeEvidence { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required int DocumentCount { get; init; }
    public required int TransferCount { get; init; }
    public int? OpenWithdrawalId { get; init; }
    public int? AdmissionId { get; init; }
    public required bool CanEdit { get; init; }
    public required bool CanSeeRestricted { get; init; }
    public required bool CanManageGuardians { get; init; }
    public required bool CanSeeDocuments { get; init; }
    public required bool CanRequestWithdrawal { get; init; }
    public required bool CanRequestDismissal { get; init; }
    public required bool CanIssueCertificate { get; init; }

    /// <summary>The general enrolment register number; null when none is given (or the viewer cannot see the register).</summary>
    public int? RegisterNumber { get; init; }
    public bool CanSeeRegister { get; init; }
    public bool CanAssignRegister { get; init; }
    public bool CanSeeConsents { get; init; }
}

public sealed class RegistrationForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    [StringLength(StudentRegistration.NameArMaxLength)] public string? FullNameAr { get; set; }
    [StringLength(StudentRegistration.NationalIdMaxLength)] public string? NationalId { get; set; }
    [StringLength(StudentRegistration.PassportMaxLength)] public string? PassportNumber { get; set; }
    [StringLength(StudentRegistration.NationalityMaxLength)] public string? Nationality { get; set; }
    public Gender? Gender { get; set; }
    [StringLength(StudentRegistration.PlaceMaxLength)] public string? PlaceOfBirth { get; set; }
    [StringLength(StudentRegistration.SchoolMaxLength)] public string? PreviousSchool { get; set; }
    public DateOnly? AdmissionDate { get; set; }
    [StringLength(StudentRegistration.NotesMaxLength)] public string? Notes { get; set; }

    /// <summary>Whether the identity fields are shown (Restricted details permission).</summary>
    public bool CanEditRestricted { get; set; }
}

public interface IStudentRecordService
{
    Task<RecordListPage> ListAsync(RecordQuery query, CancellationToken ct = default);
    Task<StudentRecordPage?> GetAsync(int studentId, CancellationToken ct = default);
    Task<RegistrationForm?> EditFormAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(RegistrationForm form, CancellationToken ct = default);

    /// <summary>The student's identity numbers, for a viewer with Restricted details; the view is logged.</summary>
    Task<(string? NationalId, string? Passport)?> RevealAsync(int studentId, CancellationToken ct = default);

    /// <summary>Record gaps for many students at once (lists and the dashboard).</summary>
    Task<Dictionary<int, RecordGaps>> GapsAsync(IReadOnlyCollection<int> studentIds, CancellationToken ct = default);
}

public sealed class StudentRecordService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ISensitiveAccessLogger sensitive,
    ICurrentUser user, ILegalEvidenceService? evidence = null, IStudentFinanceStatusSource? finance = null) : IStudentRecordService
{
    public const string RecordType = "Student";
    private const int PageSize = 25;

    public async Task<RecordListPage> ListAsync(RecordQuery query, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.RecordsView, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.RecordsView, ct);
        var q = reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active), s => s.SchoolClassId);
        if (query.ClassId is { } c) q = q.Where(s => s.SchoolClassId == c);
        var term = TextNormalizer.CleanText(query.Search);
        if (!string.IsNullOrEmpty(term)) q = q.Where(s => s.FullName.Contains(term) || db.StudentRegistrations.Any(r => r.StudentId == s.Id && r.FullNameAr != null && r.FullNameAr.Contains(term)));

        // Completeness is computed for the filtered set (a school has hundreds of students, not millions).
        var all = await q.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)
            .Select(s => new { s.Id, s.FullName, Class = s.SchoolClass.Name, s.ListNumber, s.Status }).ToListAsync(ct);
        var ids = all.Select(s => s.Id).ToList();
        var completeness = await StudentCompleteness.ComputeAsync(db, ids, ct);
        var gaps = ids.ToDictionary(id => id, id => GapsOf(completeness[id]));
        var arabic = await db.StudentRegistrations.AsNoTracking().Where(r => r.FullNameAr != null).Select(r => new { r.StudentId, r.FullNameAr }).ToDictionaryAsync(r => r.StudentId, r => r.FullNameAr, ct);
        var rows = all.Select(s => new RecordRow(s.Id, s.FullName, arabic.GetValueOrDefault(s.Id), s.Class, s.ListNumber, s.Status, gaps[s.Id])).ToList();
        var incomplete = rows.Count(r => r.Gaps.Count > 0);
        if (query.Show == "incomplete") rows = rows.Where(r => r.Gaps.Count > 0).ToList();
        else if (query.Show == "noguardian") rows = rows.Where(r => !completeness[r.Id].Items.Any(i => i.Key == "guardian" && i.Satisfied)).ToList();
        else if (query.Show is "noprimary" or "noeducational" or "noemergency")
        {
            var key = query.Show switch { "noprimary" => "primary-guardian", "noeducational" => "educational-guardian", _ => "emergency-contact" };
            // Students with no guardian at all are listed under "noguardian", not here (the same rule as the figures).
            rows = rows.Where(r => completeness[r.Id].Items.Any(i => i.Key == key && i.State == ItemState.NotRecorded)).ToList();
        }
        else if (query.Show == "missingdocs")
            rows = rows.Where(r => completeness[r.Id].Missing(CompletenessLevel.Mandatory).Any(i => i.Area == StudentCompleteness.DocumentArea)).ToList();
        else if (query.Show is "pendingdocs" or "expireddocs" or "followup" or "restrictionended")
        {
            var today = SchoolTime.Current.Today;
            var matching = (query.Show switch
            {
                "pendingdocs" => await db.StudentDocuments.AsNoTracking().Where(d => d.StudentId != null && d.RemovedAt == null && d.Status == StudentDocumentStatus.Submitted)
                    .Select(d => d.StudentId!.Value).Distinct().ToListAsync(ct),
                "expireddocs" => await db.StudentDocuments.AsNoTracking().Where(d => d.StudentId != null && d.RemovedAt == null && d.ExpiryDate != null && d.ExpiryDate < today
                    && (d.Status == StudentDocumentStatus.Verified || d.Status == StudentDocumentStatus.Submitted)).Select(d => d.StudentId!.Value).Distinct().ToListAsync(ct),
                "followup" => await db.StudentDocumentFollowUps.AsNoTracking().Where(f => f.FollowUpStatus != DocumentFollowUpStatus.Closed).Select(f => f.StudentId).Distinct().ToListAsync(ct),
                _ => await db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null && l.PickupRestricted && l.PickupRestrictionValidUntil != null && l.PickupRestrictionValidUntil < today)
                    .Select(l => l.StudentId).Distinct().ToListAsync(ct),
            }).ToHashSet();
            rows = rows.Where(r => matching.Contains(r.Id)).ToList();
        }
        var page = Paging.ClampPage(query.Page, rows.Count, PageSize);
        query.Page = page;
        return new RecordListPage
        {
            Query = query, IncompleteCount = incomplete, TotalCount = all.Count,
            Rows = new PagedResult<RecordRow> { Items = rows.Skip((page - 1) * PageSize).Take(PageSize).ToList(), TotalCount = rows.Count, Page = page, PageSize = PageSize },
            Classes = (await reach.Filter(db.Classes.AsNoTracking().Where(c => c.IsActive), c => c.Id).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => new { c.Id, c.Name }).ToListAsync(ct)).Select(c => (c.Id, c.Name)).ToList(),
        };
    }

    public async Task<Dictionary<int, RecordGaps>> GapsAsync(IReadOnlyCollection<int> studentIds, CancellationToken ct = default) =>
        (await StudentCompleteness.ComputeAsync(db, studentIds, ct)).ToDictionary(c => c.Key, c => GapsOf(c.Value));

    /// <summary>The mandatory items still missing, in the shape the lists and the overview already use.</summary>
    public static RecordGaps GapsOf(CompletenessResult c)
    {
        bool Missing(string key) => c.Items.Any(i => i.Key == key && i.Counts && i.Level == CompletenessLevel.Mandatory && !i.Satisfied);
        return new RecordGaps(Missing("arabic-name"), Missing("identity"), Missing("nationality"), Missing("gender"), Missing("birth-date"), Missing("guardian"),
            c.Missing(CompletenessLevel.Mandatory).Count(i => i.Area == StudentCompleteness.DocumentArea));
    }

    public async Task<StudentRecordPage?> GetAsync(int studentId, CancellationToken ct = default)
    {
        var row = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RecordsView, studentId, ct);
        if (row is null) return null;
        var s = await db.Students.AsNoTracking().Where(x => x.Id == studentId)
            .Select(x => new { x.BirthDate, x.AdmissionApplicationDate, x.ParentContactNumber, x.StudentNumber }).FirstAsync(ct);
        var reg = await db.StudentRegistrations.AsNoTracking().FirstOrDefaultAsync(r => r.StudentId == studentId, ct);
        var canGuardians = await access.HasAsync(StudentAffairsPermission.GuardiansView, ct);
        var completeness = (await StudentCompleteness.ComputeAsync(db, [studentId], ct))[studentId];
        var canEvidence = evidence is not null && await access.HasAsync(StudentAffairsPermission.EvidenceView, ct);
        return new StudentRecordPage
        {
            Student = row, BirthDate = s.BirthDate, ApplicationDate = s.AdmissionApplicationDate, ParentContactNumber = s.ParentContactNumber,
            StudentNumber = s.StudentNumber, Registration = reg, HasIdentityNumber = reg?.NationalId is not null || reg?.PassportNumber is not null,
            Guardians = canGuardians ? await GuardianLinksAsync(db, studentId, ct) : [],
            Gaps = GapsOf(completeness), Completeness = completeness,
            Finance = await (finance ?? new NotConfiguredFinanceStatusSource()).StatusAsync(studentId, ct),
            Evidence = canEvidence ? await evidence!.ForStudentAsync(studentId, ct) : [], CanSeeEvidence = canEvidence,
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, studentId, ct),
            DocumentCount = await db.StudentDocuments.CountAsync(d => d.StudentId == studentId && d.RemovedAt == null, ct),
            TransferCount = await db.StudentTransfers.CountAsync(t => t.StudentId == studentId, ct),
            OpenWithdrawalId = await db.StudentWithdrawals.Where(w => w.StudentId == studentId && (w.Status == WithdrawalStatus.Requested || w.Status == WithdrawalStatus.InClearance || w.Status == WithdrawalStatus.Approved))
                .Select(w => (int?)w.Id).FirstOrDefaultAsync(ct),
            AdmissionId = await db.AdmissionApplications.Where(a => a.StudentId == studentId).Select(a => (int?)a.Id).FirstOrDefaultAsync(ct),
            CanEdit = await access.HasAsync(StudentAffairsPermission.RecordsManage, ct),
            CanSeeRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct),
            CanManageGuardians = await access.HasAsync(StudentAffairsPermission.GuardiansManage, ct),
            CanSeeRegister = await access.HasAsync(StudentAffairsPermission.RegisterView, ct) is var seeRegister && seeRegister,
            RegisterNumber = seeRegister ? await db.EnrollmentRegister.AsNoTracking().Where(e => e.StudentId == studentId).Select(e => (int?)e.RegisterNumber).FirstOrDefaultAsync(ct) : null,
            CanAssignRegister = await access.HasAsync(StudentAffairsPermission.RegisterManage, ct),
            CanSeeConsents = await access.HasAsync(StudentAffairsPermission.ConsentsView, ct),
            CanSeeDocuments = await access.HasAsync(StudentAffairsPermission.DocumentsView, ct),
            CanRequestWithdrawal = await access.HasAsync(StudentAffairsPermission.WithdrawalsManage, ct),
            CanRequestDismissal = await access.HasAsync(StudentAffairsPermission.DismissalsRequest, ct),
            CanIssueCertificate = await access.HasAsync(StudentAffairsPermission.CertificatesIssue, ct),
        };
    }

    /// <summary>The student's current guardian links (primary first).</summary>
    public static async Task<IReadOnlyList<GuardianLinkRow>> GuardianLinksAsync(SchoolDbContext db, int studentId, CancellationToken ct) =>
        await db.StudentGuardians.AsNoTracking().Where(l => l.StudentId == studentId && l.EndedAt == null)
            .OrderByDescending(l => l.IsPrimary).ThenBy(l => l.EmergencyOrder ?? 99).ThenBy(l => l.Guardian.FullName)
            .Select(l => new GuardianLinkRow(l.Id, l.GuardianId, l.Guardian.FullName, l.Guardian.FullNameAr, l.Guardian.Phone, l.Guardian.Phone2, l.Guardian.Email,
                l.Relationship, l.RelationshipOther, l.IsPrimary, l.HasLegalCustody, l.CanPickUp, l.PickupRestricted, l.PickupRestrictionNote,
                l.IsEmergencyContact, l.EmergencyOrder, l.LivesWithStudent, l.IsLegalGuardian, l.HasEducationalGuardianship, l.EducationalGuardianshipReviewOn,
                l.PickupRestrictionValidUntil, l.EducationalGuardianshipBasis,
                l.EducationalGuardianshipEvidence != null ? l.EducationalGuardianshipEvidence.Status : null,
                l.EducationalGuardianshipEvidence != null ? l.EducationalGuardianshipEvidence.EffectiveFrom : null,
                l.EducationalGuardianshipEvidence != null ? l.EducationalGuardianshipEvidence.ExpiresOn : null)).ToListAsync(ct);

    public async Task<RegistrationForm?> EditFormAsync(int studentId, CancellationToken ct = default)
    {
        var row = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RecordsManage, studentId, ct);
        if (row is null) return null;
        var reg = await db.StudentRegistrations.AsNoTracking().FirstOrDefaultAsync(r => r.StudentId == studentId, ct);
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        if (restricted && (reg?.NationalId is not null || reg?.PassportNumber is not null))
            await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, studentId, "Identity numbers (edit form)", ct);
        return new RegistrationForm
        {
            StudentId = studentId, StudentName = row.FullName, FullNameAr = reg?.FullNameAr,
            NationalId = restricted ? reg?.NationalId : null, PassportNumber = restricted ? reg?.PassportNumber : null,
            Nationality = reg?.Nationality, Gender = reg?.Gender, PlaceOfBirth = reg?.PlaceOfBirth, PreviousSchool = reg?.PreviousSchool,
            AdmissionDate = reg?.AdmissionDate, Notes = reg?.Notes, CanEditRestricted = restricted,
        };
    }

    public async Task<ServiceResult> SaveAsync(RegistrationForm form, CancellationToken ct = default)
    {
        var row = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RecordsManage, form.StudentId, ct);
        if (row is null) return ServiceResult.Fail("", "This student no longer exists.");
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        var result = new ServiceResult();
        if (form.Gender is { } g && !Enum.IsDefined(g)) result.AddError(nameof(form.Gender), "Choose a gender.");
        var today = SchoolTime.Current.Today;
        if (form.AdmissionDate is { } ad && (ad > today.AddYears(1) || ad.Year < 1990)) result.AddError(nameof(form.AdmissionDate), "Enter a valid admission date.");
        var nationalId = SaText.IdNumber(form.NationalId, StudentRegistration.NationalIdMaxLength);
        // Egyptian national IDs have 14 digits; other countries' numbers are kept as entered (letters and digits).
        if (restricted && nationalId is { } n && n.All(char.IsDigit) && n.Length != 14 && n.Length is > 10)
            result.AddError(nameof(form.NationalId), "An Egyptian national ID has 14 digits.");
        if (restricted && nationalId is not null && await db.StudentRegistrations.AnyAsync(r => r.NationalId == nationalId && r.StudentId != form.StudentId, ct))
            result.AddError(nameof(form.NationalId), "Another student already has this national ID.");
        if (!result.Succeeded) return result;

        var reg = await db.StudentRegistrations.FirstOrDefaultAsync(r => r.StudentId == form.StudentId, ct);
        var isNew = reg is null;
        reg ??= db.StudentRegistrations.Add(new StudentRegistration { StudentId = form.StudentId }).Entity;
        var changes = new List<string>();
        void Set<T>(string label, T current, T value, Action<T> apply)
        {
            if (EqualityComparer<T>.Default.Equals(current, value)) return;
            apply(value);
            changes.Add(label);
        }
        Set("Arabic name", reg.FullNameAr, SaText.Clean(form.FullNameAr, StudentRegistration.NameArMaxLength), v => reg.FullNameAr = v);
        if (restricted)
        {
            Set("National ID", reg.NationalId, nationalId, v => reg.NationalId = v);
            Set("Passport", reg.PassportNumber, SaText.IdNumber(form.PassportNumber, StudentRegistration.PassportMaxLength), v => reg.PassportNumber = v);
        }
        Set("Nationality", reg.Nationality, SaText.Clean(form.Nationality, StudentRegistration.NationalityMaxLength), v => reg.Nationality = v);
        Set("Gender", reg.Gender, form.Gender, v => reg.Gender = v);
        Set("Place of birth", reg.PlaceOfBirth, SaText.Clean(form.PlaceOfBirth, StudentRegistration.PlaceMaxLength), v => reg.PlaceOfBirth = v);
        Set("Previous school", reg.PreviousSchool, SaText.Clean(form.PreviousSchool, StudentRegistration.SchoolMaxLength), v => reg.PreviousSchool = v);
        Set("Admission date", reg.AdmissionDate, form.AdmissionDate, v => reg.AdmissionDate = v);
        Set("Notes", reg.Notes, SaText.Clean(form.Notes, StudentRegistration.NotesMaxLength), v => reg.Notes = v);
        if (changes.Count == 0 && !isNew) return ServiceResult.Ok(form.StudentId);
        reg.UpdatedBy = user.AccountName();
        // Identity numbers are never written into the timeline: only that they changed.
        activity.Add(ErpModule.StudentAffairs, RecordType, form.StudentId, "Registration details updated", changes.Count == 0 ? "Record created" : string.Join(", ", changes));
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(form.StudentId);
    }

    public async Task<(string? NationalId, string? Passport)?> RevealAsync(int studentId, CancellationToken ct = default)
    {
        var row = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RestrictedView, studentId, ct);
        if (row is null) return null;
        var reg = await db.StudentRegistrations.AsNoTracking().Where(r => r.StudentId == studentId).Select(r => new { r.NationalId, r.PassportNumber }).FirstOrDefaultAsync(ct);
        await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, studentId, "Identity numbers", ct);
        return (reg?.NationalId, reg?.PassportNumber);
    }
}
