using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed record GuardianRow(int Id, string FullName, string? FullNameAr, string Phone, string? Email, int Students, bool Restricted, bool Archived);

public sealed class GuardianListPage
{
    public string? Search { get; init; }
    public required PagedResult<GuardianRow> Rows { get; init; }
    public required int StudentsWithoutGuardian { get; init; }
    public required bool CanManage { get; init; }
}

public sealed record GuardianStudentRow(int LinkId, int StudentId, string StudentName, string ClassName, StudentStatus Status, GuardianRelationship Relationship,
    string? RelationshipOther, bool IsPrimary, bool CanPickUp, bool PickupRestricted, bool IsEmergencyContact, bool Ended);

public sealed class GuardianDetail
{
    public required Guardian Guardian { get; init; }
    public required IReadOnlyList<GuardianStudentRow> Students { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanSeeRestricted { get; init; }

    /// <summary>The record this one was merged into (null unless merged).</summary>
    public (int Id, string Name)? MergedInto { get; init; }
    public IReadOnlyList<EvidenceRow> Evidence { get; init; } = [];
    public bool CanSeeEvidence { get; init; }
    public bool CanManageEvidence { get; init; }
    public int PendingDuplicates { get; init; }
    public bool CanReviewDuplicates { get; init; }
}

/// <summary>Add / edit a guardian (contact details only; links are separate).</summary>
public sealed class GuardianForm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Enter the guardian's full name."), StringLength(Guardian.NameMaxLength)]
    public string? FullName { get; set; }

    [StringLength(Guardian.NameMaxLength)] public string? FullNameAr { get; set; }

    [Required(ErrorMessage = "Enter a phone number."), StringLength(Guardian.PhoneMaxLength)]
    public string? Phone { get; set; }

    [StringLength(Guardian.PhoneMaxLength)] public string? Phone2 { get; set; }
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address."), StringLength(Guardian.EmailMaxLength)] public string? Email { get; set; }
    [StringLength(Guardian.NationalIdMaxLength)] public string? NationalId { get; set; }
    [StringLength(Guardian.PassportMaxLength)] public string? PassportNumber { get; set; }
    [StringLength(Guardian.OccupationMaxLength)] public string? Occupation { get; set; }
    [StringLength(Guardian.AddressMaxLength)] public string? Address { get; set; }
    [StringLength(Guardian.NotesMaxLength)] public string? Notes { get; set; }

    /// <summary>Saves even though another guardian has the same phone number (after the user checked it is a different person).</summary>
    public bool ConfirmDifferentPerson { get; set; }

    public bool CanEditRestricted { get; set; }
    public IReadOnlyList<GuardianRow> PossibleDuplicates { get; set; } = [];

    /// <summary>The row version the edit started from (a save over someone else's change is refused).</summary>
    public string? Version { get; set; }
}

/// <summary>Link a guardian (existing or new) to a student, with their rights.</summary>
public sealed class GuardianLinkForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public int? LinkId { get; set; }

    /// <summary>An existing guardian; null = create one from the fields below.</summary>
    public int? GuardianId { get; set; }

    [StringLength(Guardian.NameMaxLength)] public string? NewFullName { get; set; }
    [StringLength(Guardian.PhoneMaxLength)] public string? NewPhone { get; set; }
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address."), StringLength(Guardian.EmailMaxLength)] public string? NewEmail { get; set; }

    public GuardianRelationship Relationship { get; set; } = GuardianRelationship.Father;
    [StringLength(StudentGuardian.RelationshipOtherMaxLength)] public string? RelationshipOther { get; set; }
    public bool IsPrimary { get; set; }
    public bool HasLegalCustody { get; set; }
    public bool CanPickUp { get; set; } = true;
    public bool PickupRestricted { get; set; }
    [StringLength(StudentGuardian.RestrictionMaxLength)] public string? PickupRestrictionNote { get; set; }
    public bool IsEmergencyContact { get; set; } = true;
    [Range(1, 9, ErrorMessage = "Use 1 to 9.")] public int? EmergencyOrder { get; set; }
    public bool LivesWithStudent { get; set; } = true;

    /// <summary>"yes", "no" or "" (not recorded). Never derived from the relationship.</summary>
    public string? IsLegalGuardian { get; set; }

    public bool HasEducationalGuardianship { get; set; }
    public DateOnly? EducationalGuardianshipReviewOn { get; set; }

    /// <summary>What supports the educational guardianship: "evidence", "decision" or "" (not recorded: only kept on older links).</summary>
    public string? EducationalBasis { get; set; }

    /// <summary>The legal evidence record behind it (basis "evidence").</summary>
    public int? EducationalEvidenceId { get; set; }

    /// <summary>The school decision's note (basis "decision").</summary>
    [StringLength(StudentGuardian.RestrictionMaxLength)] public string? EducationalNote { get; set; }

    public DateOnly? PickupRestrictionValidUntil { get; set; }
    public string? Version { get; set; }

    /// <summary>Educational guardianship or court-order evidence of this guardian that covers the student (for the basis choice).</summary>
    public IReadOnlyList<(int Id, string Label)> EvidenceOptions { get; set; } = [];
    public bool CanConfirmByDecision { get; set; }

    public string? GuardianName { get; set; }
    public IReadOnlyList<GuardianRow> Suggestions { get; set; } = [];
}

public interface IGuardianService
{
    Task<GuardianListPage> ListAsync(string? search, int page, CancellationToken ct = default);
    Task<GuardianDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<GuardianForm?> EditFormAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(GuardianForm form, CancellationToken ct = default);
    Task<ServiceResult> ArchiveAsync(int id, bool archive, CancellationToken ct = default);
    Task<GuardianLinkForm?> LinkFormAsync(int studentId, int? linkId, CancellationToken ct = default);
    Task<ServiceResult> SaveLinkAsync(GuardianLinkForm form, CancellationToken ct = default);
    Task FillLinkOptionsAsync(GuardianLinkForm form, CancellationToken ct = default);
    Task<ServiceResult> EndLinkAsync(int linkId, string? reason, string? version = null, CancellationToken ct = default);
    Task<ReasonContext?> EndLinkContextAsync(int linkId, CancellationToken ct = default);
    Task<IReadOnlyList<GuardianRow>> SearchAsync(string? term, CancellationToken ct = default);
}

/// <summary>What an "end the link" prompt shows: who and which student, and the version to send back.</summary>
public sealed record ReasonContext(int StudentId, string StudentName, string GuardianName, string Version);

public sealed class GuardianService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ISensitiveAccessLogger sensitive,
    ICurrentUser user, IGuardianDuplicateService? duplicates = null, ILegalEvidenceService? evidence = null) : IGuardianService
{
    public const string RecordType = "Guardian";
    private const int PageSize = 25;

    /// <summary>Guardians the viewer may see: everyone for a whole-school grant, else those linked to students in reach.</summary>
    private async Task<IQueryable<Guardian>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        if (reach.All) return db.Guardians;
        var classes = reach.ClassIds.ToList();
        return db.Guardians.Where(g => g.Students.Any(l => classes.Contains(l.Student.SchoolClassId)));
    }

    private static IQueryable<GuardianRow> Rows(IQueryable<Guardian> q) =>
        q.Select(g => new GuardianRow(g.Id, g.FullName, g.FullNameAr, g.Phone, g.Email, g.Students.Count(l => l.EndedAt == null),
            g.Students.Any(l => l.EndedAt == null && l.PickupRestricted), g.ArchivedAt != null));

    public async Task<GuardianListPage> ListAsync(string? search, int page, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.GuardiansView, ct)).AsNoTracking();
        var term = TextNormalizer.CleanText(search);
        if (!string.IsNullOrEmpty(term))
        {
            var digits = SaText.Digits(term);
            q = q.Where(g => g.FullName.Contains(term) || (g.FullNameAr != null && g.FullNameAr.Contains(term)) || (digits.Length >= 4 && g.NormalizedPhone.Contains(digits))
                || g.Students.Any(l => l.EndedAt == null && l.Student.FullName.Contains(term)));
        }
        var total = await q.CountAsync(ct);
        page = Paging.ClampPage(page, total, PageSize);
        var rows = await Rows(q.OrderBy(g => g.ArchivedAt != null).ThenBy(g => g.FullName)).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.GuardiansView, ct);
        var without = await reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active), s => s.SchoolClassId)
            .CountAsync(s => !db.StudentGuardians.Any(l => l.StudentId == s.Id && l.EndedAt == null), ct);
        return new GuardianListPage
        {
            Search = term, StudentsWithoutGuardian = without,
            Rows = new PagedResult<GuardianRow> { Items = rows, TotalCount = total, Page = page, PageSize = PageSize },
            CanManage = await access.HasAsync(StudentAffairsPermission.GuardiansManage, ct),
        };
    }

    public async Task<IReadOnlyList<GuardianRow>> SearchAsync(string? term, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.GuardiansManage, ct)).AsNoTracking().Where(g => g.ArchivedAt == null);
        var t = TextNormalizer.CleanText(term);
        if (string.IsNullOrEmpty(t)) return [];
        var digits = SaText.Digits(t);
        q = q.Where(g => g.FullName.Contains(t) || (digits.Length >= 4 && g.NormalizedPhone.Contains(digits)));
        return await Rows(q.OrderBy(g => g.FullName)).Take(15).ToListAsync(ct);
    }

    public async Task<GuardianDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var g = await (await ReachableAsync(StudentAffairsPermission.GuardiansView, ct)).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return null;
        var reach = await access.StudentsAsync(StudentAffairsPermission.GuardiansView, ct);
        var links = await db.StudentGuardians.AsNoTracking().Where(l => l.GuardianId == id)
            .OrderBy(l => l.EndedAt != null).ThenBy(l => l.Student.FullName)
            .Select(l => new { Row = new GuardianStudentRow(l.Id, l.StudentId, l.Student.FullName, l.Student.SchoolClass.Name, l.Student.Status, l.Relationship, l.RelationshipOther,
                l.IsPrimary, l.CanPickUp, l.PickupRestricted, l.IsEmergencyContact, l.EndedAt != null), l.Student.SchoolClassId }).ToListAsync(ct);
        var canRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        if (canRestricted && (g.NationalId is not null || g.PassportNumber is not null)) await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, id, "Guardian identity numbers", ct);
        else
        {
            g.NationalId = g.NationalId is null ? null : SaLabels.Masked(g.NationalId);
            g.PassportNumber = g.PassportNumber is null ? null : SaLabels.Masked(g.PassportNumber);
        }
        var canEvidence = evidence is not null && await access.HasAsync(StudentAffairsPermission.EvidenceView, ct);
        var canDuplicates = await access.HasAsync(StudentAffairsPermission.DuplicatesReview, ct);
        return new GuardianDetail
        {
            Guardian = g, Students = links.Where(l => reach.CoversClass(l.SchoolClassId)).Select(l => l.Row).ToList(),
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, id, ct),
            CanManage = await access.HasAsync(StudentAffairsPermission.GuardiansManage, ct), CanSeeRestricted = canRestricted,
            MergedInto = g.MergedIntoGuardianId is { } into
                ? (into, await db.Guardians.AsNoTracking().Where(x => x.Id == into).Select(x => x.FullName).FirstOrDefaultAsync(ct) ?? $"#{into}") : null,
            Evidence = canEvidence ? await evidence!.ForGuardianAsync(id, ct) : [], CanSeeEvidence = canEvidence,
            CanManageEvidence = canEvidence && g.ArchivedAt is null && await access.HasAsync(StudentAffairsPermission.EvidenceManage, ct),
            CanReviewDuplicates = canDuplicates,
            PendingDuplicates = canDuplicates ? await db.GuardianDuplicateProposals.CountAsync(p => p.Status == DuplicateProposalStatus.Pending && (p.GuardianAId == id || p.GuardianBId == id), ct) : 0,
        };
    }

    public async Task<GuardianForm?> EditFormAsync(int id, CancellationToken ct = default)
    {
        var g = await (await ReachableAsync(StudentAffairsPermission.GuardiansManage, ct)).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return null;
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        return new GuardianForm
        {
            Id = g.Id, FullName = g.FullName, FullNameAr = g.FullNameAr, Phone = g.Phone, Phone2 = g.Phone2, Email = g.Email,
            NationalId = restricted ? g.NationalId : null, PassportNumber = restricted ? g.PassportNumber : null, Occupation = g.Occupation, Address = g.Address,
            Notes = g.Notes, CanEditRestricted = restricted, Version = SaVersion.Encode(g.RowVersion),
        };
    }

    public async Task<ServiceResult> SaveAsync(GuardianForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.GuardiansManage, ct);
        form.CanEditRestricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        var result = new ServiceResult();
        var name = SaText.Clean(form.FullName, Guardian.NameMaxLength);
        if (name is null) result.AddError(nameof(form.FullName), "Enter the guardian's full name.");
        var phone = SaText.Clean(form.Phone, Guardian.PhoneMaxLength);
        var digits = SaText.Digits(phone);
        if (digits.Length < 7) result.AddError(nameof(form.Phone), "Enter a phone number with at least 7 digits.");
        if (!result.Succeeded) return result;

        if (!form.ConfirmDifferentPerson)
        {
            var same = await Rows(db.Guardians.AsNoTracking().Where(g => g.NormalizedPhone == digits && g.Id != (form.Id ?? 0))).ToListAsync(ct);
            if (same.Count > 0)
            {
                form.PossibleDuplicates = same;
                return ServiceResult.Fail(nameof(form.Phone), "Another guardian has this phone number. Open that record if it is the same person, or confirm this is a different person.");
            }
        }

        Guardian g;
        if (form.Id is { } id)
        {
            var found = await (await ReachableAsync(StudentAffairsPermission.GuardiansManage, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (found is null) return ServiceResult.Fail("", "This guardian no longer exists.");
            if (found.MergedIntoGuardianId is not null) return ServiceResult.Fail("", "This record was merged into another one. Edit that record instead.");
            // Forms opened before versions existed carry none; they still save (the version check needs one to compare).
            if (form.Version is { Length: > 0 } && !SaVersion.Expect(db, found, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
            g = found;
            g.UpdatedBy = user.AccountName();
        }
        else
        {
            g = new Guardian { CreatedBy = user.AccountName() };
            db.Guardians.Add(g);
        }
        g.FullName = name!;
        g.FullNameAr = SaText.Clean(form.FullNameAr, Guardian.NameMaxLength);
        g.Phone = phone!;
        g.NormalizedPhone = digits;
        g.Phone2 = SaText.Clean(form.Phone2, Guardian.PhoneMaxLength);
        g.Email = SaText.Clean(form.Email, Guardian.EmailMaxLength);
        if (form.CanEditRestricted)
        {
            g.NationalId = SaText.IdNumber(form.NationalId, Guardian.NationalIdMaxLength);
            g.PassportNumber = SaText.IdNumber(form.PassportNumber, Guardian.PassportMaxLength);
        }
        g.Occupation = SaText.Clean(form.Occupation, Guardian.OccupationMaxLength);
        g.Address = SaText.Clean(form.Address, Guardian.AddressMaxLength);
        g.Notes = SaText.Clean(form.Notes, Guardian.NotesMaxLength);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        activity.Add(ErpModule.StudentAffairs, RecordType, g.Id, form.Id is null ? "Guardian added" : "Details edited", g.FullName);
        await db.SaveChangesAsync(ct);
        // Possible duplicates become proposals for a person to review; nothing is merged here.
        if (duplicates is not null) await duplicates.OpenForAsync(g.Id, ct);
        return ServiceResult.Ok(g.Id);
    }

    public async Task<ServiceResult> ArchiveAsync(int id, bool archive, CancellationToken ct = default)
    {
        var g = await (await ReachableAsync(StudentAffairsPermission.GuardiansManage, ct)).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return ServiceResult.Fail("", "This guardian no longer exists.");
        if (archive && await db.StudentGuardians.AnyAsync(l => l.GuardianId == id && l.EndedAt == null && l.Student.Status == StudentStatus.Active, ct))
            return ServiceResult.Fail("", "End this guardian's links to current students first.");
        g.ArchivedAt = archive ? SchoolTime.Current.UtcNow : null;
        g.UpdatedBy = user.AccountName();
        activity.Add(ErpModule.StudentAffairs, RecordType, id, archive ? "Archived" : "Restored", g.FullName);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(id);
    }

    public async Task<GuardianLinkForm?> LinkFormAsync(int studentId, int? linkId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.GuardiansManage, studentId, ct);
        if (student is null) return null;
        var form = new GuardianLinkForm { StudentId = studentId, StudentName = student.FullName };
        if (linkId is { } lid)
        {
            var l = await db.StudentGuardians.AsNoTracking().Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == lid && x.StudentId == studentId && x.EndedAt == null, ct);
            if (l is null) return null;
            form.LinkId = l.Id; form.GuardianId = l.GuardianId; form.GuardianName = l.Guardian.FullName; form.Relationship = l.Relationship;
            form.RelationshipOther = l.RelationshipOther; form.IsPrimary = l.IsPrimary; form.HasLegalCustody = l.HasLegalCustody; form.CanPickUp = l.CanPickUp;
            form.PickupRestricted = l.PickupRestricted; form.PickupRestrictionNote = l.PickupRestrictionNote; form.IsEmergencyContact = l.IsEmergencyContact;
            form.EmergencyOrder = l.EmergencyOrder; form.LivesWithStudent = l.LivesWithStudent;
            form.IsLegalGuardian = l.IsLegalGuardian switch { true => "yes", false => "no", _ => "" };
            form.HasEducationalGuardianship = l.HasEducationalGuardianship; form.EducationalGuardianshipReviewOn = l.EducationalGuardianshipReviewOn;
            form.EducationalBasis = l.EducationalGuardianshipBasis switch { EducationalGuardianshipBasis.Evidence => "evidence", EducationalGuardianshipBasis.SchoolDecision => "decision", _ => "" };
            form.EducationalEvidenceId = l.EducationalGuardianshipEvidenceId; form.EducationalNote = l.EducationalGuardianshipNote;
            form.PickupRestrictionValidUntil = l.PickupRestrictionValidUntil; form.Version = SaVersion.Encode(l.RowVersion);
        }
        else
        {
            form.IsPrimary = !await db.StudentGuardians.AnyAsync(x => x.StudentId == studentId && x.EndedAt == null && x.IsPrimary, ct);
            // Suggestions: guardians already linked to students with the same parent contact number (siblings).
            var phone = await db.Students.Where(s => s.Id == studentId).Select(s => s.ParentContactNumber).FirstOrDefaultAsync(ct);
            var digits = SaText.Digits(phone);
            if (digits.Length >= 7)
                form.Suggestions = await Rows(db.Guardians.AsNoTracking().Where(g => g.ArchivedAt == null && g.NormalizedPhone == digits)).ToListAsync(ct);
        }
        await FillLinkOptionsAsync(form, ct);
        return form;
    }

    /// <summary>The evidence choices of an existing guardian (educational guardianship or court order covering this student) and the decision permission.</summary>
    public async Task FillLinkOptionsAsync(GuardianLinkForm form, CancellationToken ct = default)
    {
        form.CanConfirmByDecision = await access.HasAsync(StudentAffairsPermission.GuardianshipConfirm, ct);
        if (form.GuardianId is not { } gid) return;
        var rows = await EvidenceChoices(gid, form.StudentId)
            .Select(e => new { e.Id, e.Kind, e.CaseNumber, e.IssuedOn, e.Status, e.ExpiresOn }).ToListAsync(ct);
        var today = SchoolTime.Current.Today;
        form.EvidenceOptions = rows.Select(e => (e.Id, $"{SaLabels.EvidenceKind(e.Kind)}{(e.CaseNumber is null ? "" : $" · {e.CaseNumber}")}{(e.IssuedOn is { } d ? $" · {d:d MMM yyyy}" : "")} · {SaLabels.Evidence(LegalEvidenceService.StateOf(e.Status, e.ExpiresOn, today))}")).ToList();
    }

    /// <summary>Evidence that can support an educational guardianship: this guardian's, about this student, of a suitable kind, not rejected or withdrawn.</summary>
    private IQueryable<GuardianLegalEvidence> EvidenceChoices(int guardianId, int studentId) => db.LegalEvidence.AsNoTracking()
        .Where(e => e.GuardianId == guardianId && e.Students.Any(s => s.StudentId == studentId)
            && (e.Kind == LegalEvidenceKind.EducationalGuardianship || e.Kind == LegalEvidenceKind.CourtOrder)
            && e.Status != LegalEvidenceStatus.Rejected && e.Status != LegalEvidenceStatus.Withdrawn);

    public async Task<ServiceResult> SaveLinkAsync(GuardianLinkForm form, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.GuardiansManage, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.Relationship)) result.AddError(nameof(form.Relationship), "Choose the relationship.");
        if (form.Relationship == GuardianRelationship.Other && SaText.Clean(form.RelationshipOther, 50) is null)
            result.AddError(nameof(form.RelationshipOther), "Say what the relationship is.");
        if (form.PickupRestricted && SaText.Clean(form.PickupRestrictionNote, 300) is null)
            result.AddError(nameof(form.PickupRestrictionNote), "Explain the restriction (for example the court order), so the gate knows why.");
        if (form.PickupRestricted && form.CanPickUp) result.AddError(nameof(form.CanPickUp), "A guardian with a pickup restriction cannot also be allowed to pick up.");
        if (form.IsLegalGuardian is { Length: > 0 } lg && lg is not ("yes" or "no")) result.AddError(nameof(form.IsLegalGuardian), "Choose Yes, No or Not recorded.");
        if (form.PickupRestrictionValidUntil is not null && !form.PickupRestricted) result.AddError(nameof(form.PickupRestrictionValidUntil), "An end date only applies to a pickup restriction.");

        // Educational guardianship needs what supports it: reviewed-or-pending evidence about this guardian and student, or a
        // school decision recorded by an authorised person with a note. Never inferred from custody, primary contact or pickup.
        var basis = form.HasEducationalGuardianship ? form.EducationalBasis switch { "evidence" => EducationalGuardianshipBasis.Evidence, "decision" => EducationalGuardianshipBasis.SchoolDecision, _ => (EducationalGuardianshipBasis?)null } : null;
        var educationalNote = SaText.Clean(form.EducationalNote, StudentGuardian.RestrictionMaxLength);
        StudentGuardian? stored = form.LinkId is { } existingId ? await db.StudentGuardians.AsNoTracking().FirstOrDefaultAsync(l => l.Id == existingId, ct) : null;
        var basisUnchanged = stored is not null && stored.HasEducationalGuardianship == form.HasEducationalGuardianship && stored.EducationalGuardianshipBasis == basis
            && stored.EducationalGuardianshipEvidenceId == (basis == EducationalGuardianshipBasis.Evidence ? form.EducationalEvidenceId : null)
            && stored.EducationalGuardianshipNote == (basis == EducationalGuardianshipBasis.SchoolDecision ? educationalNote : null);
        if (form.HasEducationalGuardianship && basis is null && !basisUnchanged)
            result.AddError(nameof(form.EducationalBasis), "Say what supports the educational guardianship: a legal evidence record, or a school decision with a note.");
        if (basis == EducationalGuardianshipBasis.Evidence)
        {
            var guardianForEvidence = form.LinkId is null ? form.GuardianId : stored?.GuardianId;
            if (form.EducationalEvidenceId is not { } evId || guardianForEvidence is not { } evGuardian || !await EvidenceChoices(evGuardian, form.StudentId).AnyAsync(e => e.Id == evId, ct))
                result.AddError(nameof(form.EducationalEvidenceId), "Choose this guardian's educational guardianship or court-order evidence that covers the student (record it on the guardian's page first).");
        }
        if (basis == EducationalGuardianshipBasis.SchoolDecision && !basisUnchanged)
        {
            if (!await access.HasAsync(StudentAffairsPermission.GuardianshipConfirm, ct))
                result.AddError(nameof(form.EducationalBasis), "Only a person allowed to confirm educational guardianship can record it on a school decision. Attach the legal evidence instead.");
            if (educationalNote is null) result.AddError(nameof(form.EducationalNote), "Explain the school's decision (for example: the father; no dispute or court order recorded).");
        }

        Guardian? guardian = null;
        if (form.LinkId is null)
        {
            if (form.GuardianId is { } gid)
            {
                guardian = await db.Guardians.FirstOrDefaultAsync(g => g.Id == gid && g.ArchivedAt == null, ct);
                if (guardian is null) result.AddError(nameof(form.GuardianId), "Choose a current guardian.");
                else if (await db.StudentGuardians.AnyAsync(l => l.StudentId == form.StudentId && l.GuardianId == gid && l.EndedAt == null, ct))
                    result.AddError(nameof(form.GuardianId), "This guardian is already linked to the student.");
            }
            else
            {
                var name = SaText.Clean(form.NewFullName, Guardian.NameMaxLength);
                var phone = SaText.Clean(form.NewPhone, Guardian.PhoneMaxLength);
                if (name is null) result.AddError(nameof(form.NewFullName), "Enter the guardian's full name, or choose an existing guardian.");
                if (SaText.Digits(phone).Length < 7) result.AddError(nameof(form.NewPhone), "Enter a phone number with at least 7 digits.");
                if (name is not null && SaText.Digits(phone).Length >= 7)
                {
                    var digits = SaText.Digits(phone);
                    var same = await Rows(db.Guardians.AsNoTracking().Where(g => g.ArchivedAt == null && g.NormalizedPhone == digits)).ToListAsync(ct);
                    if (same.Count > 0)
                    {
                        form.Suggestions = same;
                        result.AddError(nameof(form.NewPhone), "A guardian with this phone number already exists: choose them below if it is the same person.");
                    }
                    guardian = new Guardian { FullName = name, Phone = phone!, NormalizedPhone = digits, Email = SaText.Clean(form.NewEmail, Guardian.EmailMaxLength), CreatedBy = user.AccountName() };
                }
            }
        }
        if (!result.Succeeded) return result;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Clearing the old primary first (its own save) keeps the "one primary per student" index satisfied.
        if (form.IsPrimary)
        {
            foreach (var other in await db.StudentGuardians.Where(l => l.StudentId == form.StudentId && l.EndedAt == null && l.IsPrimary && l.Id != (form.LinkId ?? 0)).ToListAsync(ct))
                other.IsPrimary = false;
            await db.SaveChangesAsync(ct);
        }
        StudentGuardian link;
        if (form.LinkId is { } lid)
        {
            var found = await db.StudentGuardians.Include(l => l.Guardian).FirstOrDefaultAsync(l => l.Id == lid && l.StudentId == form.StudentId && l.EndedAt == null, ct);
            if (found is null) return ServiceResult.Fail("", "This link was ended. Reload the page.");
            if (form.Version is { Length: > 0 } && !SaVersion.Expect(db, found, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
            link = found;
            link.UpdatedBy = user.AccountName();
        }
        else
        {
            if (guardian!.Id == 0)
            {
                db.Guardians.Add(guardian);
                await db.SaveChangesAsync(ct);
                activity.Add(ErpModule.StudentAffairs, RecordType, guardian.Id, "Guardian added", guardian.FullName);
            }
            link = new StudentGuardian { StudentId = form.StudentId, GuardianId = guardian.Id, Guardian = guardian, CreatedBy = user.AccountName() };
            db.StudentGuardians.Add(link);
        }
        link.Relationship = form.Relationship;
        link.RelationshipOther = form.Relationship == GuardianRelationship.Other ? SaText.Clean(form.RelationshipOther, 50) : null;
        link.IsPrimary = form.IsPrimary;
        link.HasLegalCustody = form.HasLegalCustody;
        link.CanPickUp = form.CanPickUp && !form.PickupRestricted;
        link.PickupRestricted = form.PickupRestricted;
        link.PickupRestrictionNote = form.PickupRestricted ? SaText.Clean(form.PickupRestrictionNote, StudentGuardian.RestrictionMaxLength) : null;
        link.IsEmergencyContact = form.IsEmergencyContact;
        link.EmergencyOrder = form.IsEmergencyContact ? form.EmergencyOrder : null;
        link.LivesWithStudent = form.LivesWithStudent;
        link.IsLegalGuardian = form.IsLegalGuardian switch { "yes" => true, "no" => false, _ => null };
        link.HasEducationalGuardianship = form.HasEducationalGuardianship;
        link.EducationalGuardianshipReviewOn = form.HasEducationalGuardianship ? form.EducationalGuardianshipReviewOn : null;
        string? basisChange = null;
        if (!basisUnchanged)
        {
            link.EducationalGuardianshipBasis = basis;
            link.EducationalGuardianshipEvidenceId = basis == EducationalGuardianshipBasis.Evidence ? form.EducationalEvidenceId : null;
            link.EducationalGuardianshipNote = basis == EducationalGuardianshipBasis.SchoolDecision ? educationalNote : null;
            link.EducationalGuardianshipDecidedBy = basis is null ? null : user.AccountName();
            link.EducationalGuardianshipDecidedAt = basis is null ? null : SchoolTime.Current.UtcNow;
            basisChange = basis switch
            {
                EducationalGuardianshipBasis.Evidence => $"Educational guardianship recorded on legal evidence #{form.EducationalEvidenceId}",
                EducationalGuardianshipBasis.SchoolDecision => $"Educational guardianship recorded on a school decision: {educationalNote}",
                _ when stored?.HasEducationalGuardianship == true && !form.HasEducationalGuardianship => "Educational guardianship removed",
                _ => null,
            };
        }
        link.PickupRestrictionValidUntil = form.PickupRestricted ? form.PickupRestrictionValidUntil : null;
        var summary = $"{link.Guardian.FullName} ({SaLabels.Relationship(link.Relationship, link.RelationshipOther)}){(link.PickupRestricted ? " · pickup restricted" : "")}"
            + $"{(link.HasEducationalGuardianship ? " · educational guardian" : "")}{(link.IsLegalGuardian is { } lgv ? $" · legal guardian: {(lgv ? "yes" : "no")}" : "")}";
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, form.StudentId, form.LinkId is null ? "Guardian linked" : "Guardian rights changed", summary);
        activity.Add(ErpModule.StudentAffairs, RecordType, link.GuardianId, form.LinkId is null ? "Linked to a student" : "Rights changed", student.FullName);
        if (basisChange is not null)
        {
            activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, form.StudentId, "Educational guardianship basis", $"{link.Guardian.FullName}: {basisChange}");
            activity.Add(ErpModule.StudentAffairs, RecordType, link.GuardianId, "Educational guardianship basis", $"{student.FullName}: {basisChange}");
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(link.Id);
    }

    public async Task<ReasonContext?> EndLinkContextAsync(int linkId, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.GuardiansManage, ct);
        var link = await db.StudentGuardians.AsNoTracking().Where(l => l.Id == linkId && l.EndedAt == null)
            .Select(l => new { l.StudentId, Student = l.Student.FullName, l.Student.SchoolClassId, Guardian = l.Guardian.FullName, l.RowVersion }).FirstOrDefaultAsync(ct);
        if (link is null || !(await access.StudentsAsync(StudentAffairsPermission.GuardiansManage, ct)).CoversClass(link.SchoolClassId)) return null;
        return new ReasonContext(link.StudentId, link.Student, link.Guardian, SaVersion.Encode(link.RowVersion));
    }

    public async Task<ServiceResult> EndLinkAsync(int linkId, string? reason, string? version = null, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.GuardiansManage, ct);
        var link = await db.StudentGuardians.Include(l => l.Guardian).Include(l => l.Student).FirstOrDefaultAsync(l => l.Id == linkId && l.EndedAt == null, ct);
        if (link is null) return ServiceResult.Fail("", "This link was already ended.");
        var reach = await access.StudentsAsync(StudentAffairsPermission.GuardiansManage, ct);
        if (!reach.CoversClass(link.Student.SchoolClassId)) return ServiceResult.Fail("", "This link was already ended.");
        reason = SaText.Clean(reason, StudentGuardian.EndedReasonMaxLength);
        if (reason is null) return ServiceResult.Fail("note", "Give the reason (for example: entered by mistake, or a court decision). It stays in the history.");
        if (version is { Length: > 0 } && !SaVersion.Expect(db, link, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        link.EndedAt = SchoolTime.Current.UtcNow;
        link.EndedBy = user.AccountName();
        link.EndedReason = reason;
        link.UpdatedBy = user.AccountName();
        link.IsPrimary = false;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, link.StudentId, "Guardian link ended", $"{link.Guardian.FullName} · {reason}");
        activity.Add(ErpModule.StudentAffairs, RecordType, link.GuardianId, "Link ended", $"{link.Student.FullName} · {reason}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(link.StudentId);
    }
}
