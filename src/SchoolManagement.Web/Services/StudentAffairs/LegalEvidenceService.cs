using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>The row version of a record, carried by a form so that a change based on an outdated page is refused.</summary>
public static class SaVersion
{
    public static string Encode(byte[]? version) => version is { Length: > 0 } v ? Convert.ToBase64String(v) : "";

    /// <summary>Makes the next save check the version the person saw. False when the form carried none (or a broken one).</summary>
    public static bool Expect<T>(SchoolDbContext db, T entity, Func<T, byte[]> current, string? version) where T : class
    {
        if (string.IsNullOrEmpty(version)) return false;
        byte[] seen;
        try { seen = Convert.FromBase64String(version); }
        catch (FormatException) { return false; }
        if (!seen.AsSpan().SequenceEqual(current(entity))) return false;
        db.Entry(entity).Property("RowVersion").OriginalValue = seen;
        return true;
    }

    public const string StaleMessage = "Someone else changed this record after you opened it. Reload the page and try again.";
}

/// <summary>What a person sees as the state of a piece of evidence (stored status plus expiry).</summary>
public enum EvidenceState
{
    Uploaded,
    PendingReview,
    Reviewed,
    Rejected,
    Expired,
    Withdrawn,
}

public sealed record EvidenceRow(int Id, int GuardianId, string GuardianName, LegalEvidenceKind Kind, string? Description, string? CaseNumber,
    DateOnly? IssuedOn, DateOnly? ExpiresOn, LegalEvidenceStatus Status, EvidenceState State, bool HasCopy, string Students, DateTime UpdatedAt);

public sealed class EvidenceListPage
{
    public required string Show { get; init; }
    public required PagedResult<EvidenceRow> Rows { get; init; }
    public required IReadOnlyDictionary<string, int> Counts { get; init; }
    public required int? ExpiryWarningDays { get; init; }
}

public sealed record EvidenceStudentRow(int StudentId, string Name, string ClassName);

public sealed class EvidenceDetail
{
    public required GuardianLegalEvidence Evidence { get; init; }
    public required EvidenceState State { get; init; }
    public required IReadOnlyList<EvidenceStudentRow> Students { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanReview { get; init; }
    public string Version => SaVersion.Encode(Evidence.RowVersion);
}

public sealed class EvidenceForm
{
    public int? Id { get; set; }
    public int GuardianId { get; set; }
    public string? GuardianName { get; set; }
    public LegalEvidenceKind Kind { get; set; } = LegalEvidenceKind.Custody;
    [StringLength(GuardianLegalEvidence.TextMaxLength)] public string? Description { get; set; }
    [StringLength(GuardianLegalEvidence.TextMaxLength)] public string? IssuingAuthority { get; set; }
    [StringLength(GuardianLegalEvidence.TextMaxLength)] public string? CourtName { get; set; }
    [StringLength(GuardianLegalEvidence.ReferenceMaxLength)] public string? CaseNumber { get; set; }
    public DateOnly? IssuedOn { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    [StringLength(GuardianLegalEvidence.NoteMaxLength)] public string? Notes { get; set; }
    public IFormFile? File { get; set; }
    public List<int> StudentIds { get; set; } = [];
    public string? Version { get; set; }

    public IReadOnlyList<EvidenceStudentRow> Options { get; set; } = [];
    public string? CurrentFileName { get; set; }
    public bool WasReviewed { get; set; }
}

public interface ILegalEvidenceService
{
    Task<EvidenceListPage> ListAsync(string? show, int page, CancellationToken ct = default);
    Task<EvidenceDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<EvidenceRow>> ForGuardianAsync(int guardianId, CancellationToken ct = default);
    Task<IReadOnlyList<EvidenceRow>> ForStudentAsync(int studentId, CancellationToken ct = default);
    Task<EvidenceForm?> FormAsync(int guardianId, int? id, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(EvidenceForm form, CancellationToken ct = default);
    Task<ServiceResult> SendForReviewAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> ReviewAsync(int id, bool accept, string? note, string? version, CancellationToken ct = default);
    Task<ServiceResult> WithdrawAsync(int id, string? reason, string? version, CancellationToken ct = default);
    Task<DocumentFile?> OpenAsync(int id, CancellationToken ct = default);
}

public sealed class LegalEvidenceService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ISensitiveAccessLogger sensitive,
    StudentDocumentFiles files, ICurrentUser user) : ILegalEvidenceService
{
    public const string RecordType = "LegalEvidence";
    public const string ExpiryWarningSetting = "StudentAffairs.Evidence.ExpiryWarningDays";
    private const int PageSize = 25;

    public static EvidenceState StateOf(LegalEvidenceStatus status, DateOnly? expiresOn, DateOnly today) => status switch
    {
        LegalEvidenceStatus.Withdrawn => EvidenceState.Withdrawn,
        LegalEvidenceStatus.Rejected => EvidenceState.Rejected,
        _ when expiresOn is { } e && e < today => EvidenceState.Expired,
        LegalEvidenceStatus.PendingReview => EvidenceState.PendingReview,
        LegalEvidenceStatus.Reviewed => EvidenceState.Reviewed,
        _ => EvidenceState.Uploaded,
    };

    /// <summary>Days before expiry from which evidence is listed as "expiring soon". Null until the school sets it (no default is invented).</summary>
    public static async Task<int?> ExpiryWarningDaysAsync(SchoolDbContext db, CancellationToken ct) =>
        await db.Settings.AsNoTracking().Where(s => s.Key == ExpiryWarningSetting).Select(s => s.Value).FirstOrDefaultAsync(ct) is { } v
            && int.TryParse(v, out var d) && d is > 0 and <= 365 ? d : null;

    /// <summary>Evidence the viewer may see: whole school, or evidence covering at least one student in reach.</summary>
    private async Task<IQueryable<GuardianLegalEvidence>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        if (reach.All) return db.LegalEvidence;
        var classes = reach.ClassIds.ToList();
        return db.LegalEvidence.Where(e => e.Students.Any(s => classes.Contains(s.Student.SchoolClassId)));
    }

    private static IQueryable<RowData> Project(IQueryable<GuardianLegalEvidence> q) => q.Select(e => new RowData
    {
        Id = e.Id, GuardianId = e.GuardianId, GuardianName = e.Guardian.FullName, Kind = e.Kind, Description = e.Description, CaseNumber = e.CaseNumber,
        IssuedOn = e.IssuedOn, ExpiresOn = e.ExpiresOn, Status = e.Status, HasCopy = e.StoredName != null, UpdatedAt = e.UpdatedAt,
        Students = e.Students.OrderBy(s => s.Student.FullName).Select(s => s.Student.FullName).ToList(),
    });

    private sealed class RowData
    {
        public int Id { get; init; }
        public int GuardianId { get; init; }
        public string GuardianName { get; init; } = "";
        public LegalEvidenceKind Kind { get; init; }
        public string? Description { get; init; }
        public string? CaseNumber { get; init; }
        public DateOnly? IssuedOn { get; init; }
        public DateOnly? ExpiresOn { get; init; }
        public LegalEvidenceStatus Status { get; init; }
        public bool HasCopy { get; init; }
        public DateTime UpdatedAt { get; init; }
        public List<string> Students { get; init; } = [];
    }

    private static EvidenceRow ToRow(RowData r, DateOnly today) => new(r.Id, r.GuardianId, r.GuardianName, r.Kind, r.Description, r.CaseNumber, r.IssuedOn,
        r.ExpiresOn, r.Status, StateOf(r.Status, r.ExpiresOn, today), r.HasCopy, string.Join(", ", r.Students), r.UpdatedAt);

    public async Task<EvidenceListPage> ListAsync(string? show, int page, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.EvidenceView, ct)).AsNoTracking();
        var today = SchoolTime.Current.Today;
        var warn = await ExpiryWarningDaysAsync(db, ct);
        var horizon = warn is { } w ? today.AddDays(w) : today;
        var open = q.Where(e => e.Status == LegalEvidenceStatus.Uploaded || e.Status == LegalEvidenceStatus.PendingReview || e.Status == LegalEvidenceStatus.Reviewed);
        var filters = new Dictionary<string, IQueryable<GuardianLegalEvidence>>
        {
            ["open"] = open,
            ["pending"] = open.Where(e => e.Status != LegalEvidenceStatus.Reviewed && (e.ExpiresOn == null || e.ExpiresOn >= today)),
            ["no-copy"] = open.Where(e => e.StoredName == null),
            ["expired"] = open.Where(e => e.ExpiresOn != null && e.ExpiresOn < today),
            ["expiring"] = warn is null ? open.Where(e => false) : open.Where(e => e.ExpiresOn != null && e.ExpiresOn >= today && e.ExpiresOn <= horizon),
            ["reviewed"] = open.Where(e => e.Status == LegalEvidenceStatus.Reviewed && (e.ExpiresOn == null || e.ExpiresOn >= today)),
            ["rejected"] = q.Where(e => e.Status == LegalEvidenceStatus.Rejected),
            ["withdrawn"] = q.Where(e => e.Status == LegalEvidenceStatus.Withdrawn),
            ["all"] = q,
        };
        var counts = new Dictionary<string, int>();
        foreach (var (key, f) in filters) counts[key] = await f.CountAsync(ct);
        show = show is not null && filters.ContainsKey(show) ? show : "open";
        var selected = filters[show];
        var total = counts[show];
        page = Paging.ClampPage(page, total, PageSize);
        var rows = await Project(selected.OrderBy(e => e.ExpiresOn == null).ThenBy(e => e.ExpiresOn).ThenByDescending(e => e.UpdatedAt))
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new EvidenceListPage
        {
            Show = show, Counts = counts, ExpiryWarningDays = warn,
            Rows = new PagedResult<EvidenceRow> { Items = rows.Select(r => ToRow(r, today)).ToList(), TotalCount = total, Page = page, PageSize = PageSize },
        };
    }

    public async Task<IReadOnlyList<EvidenceRow>> ForGuardianAsync(int guardianId, CancellationToken ct = default)
    {
        if (!await access.HasAsync(StudentAffairsPermission.EvidenceView, ct)) return [];
        var q = (await ReachableAsync(StudentAffairsPermission.EvidenceView, ct)).AsNoTracking().Where(e => e.GuardianId == guardianId);
        var today = SchoolTime.Current.Today;
        return (await Project(q.OrderBy(e => e.Status == LegalEvidenceStatus.Withdrawn).ThenByDescending(e => e.UpdatedAt)).ToListAsync(ct)).Select(r => ToRow(r, today)).ToList();
    }

    public async Task<IReadOnlyList<EvidenceRow>> ForStudentAsync(int studentId, CancellationToken ct = default)
    {
        if (!await access.HasAsync(StudentAffairsPermission.EvidenceView, ct)) return [];
        var q = (await ReachableAsync(StudentAffairsPermission.EvidenceView, ct)).AsNoTracking().Where(e => e.Students.Any(s => s.StudentId == studentId));
        var today = SchoolTime.Current.Today;
        return (await Project(q.OrderBy(e => e.Status == LegalEvidenceStatus.Withdrawn).ThenByDescending(e => e.UpdatedAt)).ToListAsync(ct)).Select(r => ToRow(r, today)).ToList();
    }

    public async Task<EvidenceDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var e = await (await ReachableAsync(StudentAffairsPermission.EvidenceView, ct)).AsNoTracking().Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;
        var reach = await access.StudentsAsync(StudentAffairsPermission.EvidenceView, ct);
        var students = await db.GuardianLegalEvidenceStudents.AsNoTracking().Where(s => s.EvidenceId == id).OrderBy(s => s.Student.FullName)
            .Select(s => new { s.StudentId, s.Student.FullName, Class = s.Student.SchoolClass.Name, s.Student.SchoolClassId }).ToListAsync(ct);
        await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, id, "Legal evidence", ct);
        return new EvidenceDetail
        {
            Evidence = e, State = StateOf(e.Status, e.ExpiresOn, SchoolTime.Current.Today),
            Students = students.Where(s => reach.CoversClass(s.SchoolClassId)).Select(s => new EvidenceStudentRow(s.StudentId, s.FullName, s.Class)).ToList(),
            Timeline = await activity.TimelineAsync(ErpModule.StudentAffairs, RecordType, id, ct),
            CanManage = await access.HasAsync(StudentAffairsPermission.EvidenceManage, ct),
            CanReview = await access.HasAsync(StudentAffairsPermission.EvidenceReview, ct),
        };
    }

    /// <summary>The guardian's current students that the permission reaches (the only students evidence may cover).</summary>
    private async Task<List<EvidenceStudentRow>> CoverableAsync(int guardianId, CancellationToken ct)
    {
        var reach = await access.StudentsAsync(StudentAffairsPermission.EvidenceManage, ct);
        var rows = await db.StudentGuardians.AsNoTracking().Where(l => l.GuardianId == guardianId && l.EndedAt == null)
            .OrderBy(l => l.Student.FullName).Select(l => new { l.StudentId, l.Student.FullName, Class = l.Student.SchoolClass.Name, l.Student.SchoolClassId }).ToListAsync(ct);
        return rows.Where(r => reach.CoversClass(r.SchoolClassId)).Select(r => new EvidenceStudentRow(r.StudentId, r.FullName, r.Class)).ToList();
    }

    public async Task<EvidenceForm?> FormAsync(int guardianId, int? id, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.EvidenceManage, ct);
        var guardian = await db.Guardians.AsNoTracking().Where(g => g.Id == guardianId && g.ArchivedAt == null).Select(g => g.FullName).FirstOrDefaultAsync(ct);
        if (guardian is null) return null;
        var options = await CoverableAsync(guardianId, ct);
        if (options.Count == 0 && id is null) return null;
        var form = new EvidenceForm { GuardianId = guardianId, GuardianName = guardian, Options = options };
        if (id is { } eid)
        {
            var e = await (await ReachableAsync(StudentAffairsPermission.EvidenceManage, ct)).AsNoTracking().Include(x => x.Students)
                .FirstOrDefaultAsync(x => x.Id == eid && x.GuardianId == guardianId, ct);
            if (e is null || !e.IsOpen) return null;
            form.Id = e.Id; form.Kind = e.Kind; form.Description = e.Description; form.IssuingAuthority = e.IssuingAuthority; form.CourtName = e.CourtName;
            form.CaseNumber = e.CaseNumber; form.IssuedOn = e.IssuedOn; form.EffectiveFrom = e.EffectiveFrom; form.ExpiresOn = e.ExpiresOn; form.Notes = e.Notes;
            form.StudentIds = e.Students.Select(s => s.StudentId).ToList(); form.Version = SaVersion.Encode(e.RowVersion);
            form.CurrentFileName = e.FileName; form.WasReviewed = e.Status == LegalEvidenceStatus.Reviewed;
        }
        else form.StudentIds = options.Count == 1 ? [options[0].StudentId] : [];
        return form;
    }

    public async Task<ServiceResult> SaveAsync(EvidenceForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.EvidenceManage, ct);
        var guardian = await db.Guardians.AsNoTracking().FirstOrDefaultAsync(g => g.Id == form.GuardianId && g.ArchivedAt == null, ct);
        if (guardian is null) return ServiceResult.Fail("", "This guardian is archived or no longer exists.");
        form.GuardianName = guardian.FullName;
        form.Options = await CoverableAsync(form.GuardianId, ct);
        var result = new ServiceResult();
        if (!Enum.IsDefined(form.Kind)) result.AddError(nameof(form.Kind), "Choose what the document is.");
        var description = SaText.Clean(form.Description, GuardianLegalEvidence.TextMaxLength);
        if (form.Kind == LegalEvidenceKind.Other && description is null) result.AddError(nameof(form.Description), "Say what the document is.");
        var allowed = form.Options.Select(o => o.StudentId).ToHashSet();
        var students = form.StudentIds.Distinct().ToList();
        if (students.Count == 0) result.AddError(nameof(form.StudentIds), "Choose the student or students the document covers.");
        else if (students.Any(s => !allowed.Contains(s))) result.AddError(nameof(form.StudentIds), "Evidence can only cover students currently linked to this guardian.");
        var today = SchoolTime.Current.Today;
        if (form.IssuedOn is { } issued && issued > today) result.AddError(nameof(form.IssuedOn), "The issue date cannot be in the future.");
        if (form.EffectiveFrom is { } from && form.ExpiresOn is { } to && to < from) result.AddError(nameof(form.ExpiresOn), "The expiry date is before the effective date.");
        if (!result.Succeeded) return result;

        GuardianLegalEvidence e;
        var isNew = form.Id is null;
        if (form.Id is { } id)
        {
            var found = await (await ReachableAsync(StudentAffairsPermission.EvidenceManage, ct)).Include(x => x.Students).FirstOrDefaultAsync(x => x.Id == id && x.GuardianId == form.GuardianId, ct);
            if (found is null || !found.IsOpen) return ServiceResult.Fail("", "This evidence was withdrawn, rejected or no longer exists.");
            if (!SaVersion.Expect(db, found, x => x.RowVersion, form.Version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
            // Students already covered but now outside the editor's reach stay covered (the editor cannot see them).
            var reach = await access.StudentsAsync(StudentAffairsPermission.EvidenceManage, ct);
            var hidden = await db.GuardianLegalEvidenceStudents.Where(s => s.EvidenceId == id).Select(s => new { s.StudentId, s.Student.SchoolClassId }).ToListAsync(ct);
            students.AddRange(hidden.Where(h => !reach.CoversClass(h.SchoolClassId)).Select(h => h.StudentId));
            e = found;
            e.UpdatedBy = user.AccountName();
        }
        else
        {
            e = new GuardianLegalEvidence { GuardianId = form.GuardianId, CreatedBy = user.AccountName(), Status = LegalEvidenceStatus.Uploaded };
            db.LegalEvidence.Add(e);
        }

        var changed = new List<string>();
        void Set<T>(string label, T current, T value, Action<T> apply)
        {
            if (EqualityComparer<T>.Default.Equals(current, value)) return;
            apply(value);
            changed.Add(label);
        }
        Set("Kind", e.Kind, form.Kind, v => e.Kind = v);
        Set("Description", e.Description, description, v => e.Description = v);
        Set("Issuing authority", e.IssuingAuthority, SaText.Clean(form.IssuingAuthority, GuardianLegalEvidence.TextMaxLength), v => e.IssuingAuthority = v);
        Set("Court", e.CourtName, SaText.Clean(form.CourtName, GuardianLegalEvidence.TextMaxLength), v => e.CourtName = v);
        Set("Case number", e.CaseNumber, SaText.Clean(form.CaseNumber, GuardianLegalEvidence.ReferenceMaxLength), v => e.CaseNumber = v);
        Set("Issue date", e.IssuedOn, form.IssuedOn, v => e.IssuedOn = v);
        Set("Effective date", e.EffectiveFrom, form.EffectiveFrom, v => e.EffectiveFrom = v);
        Set("Expiry date", e.ExpiresOn, form.ExpiresOn, v => e.ExpiresOn = v);
        Set("Notes", e.Notes, SaText.Clean(form.Notes, GuardianLegalEvidence.NoteMaxLength), v => e.Notes = v);
        var currentStudents = e.Students.Select(s => s.StudentId).ToHashSet();
        if (!currentStudents.SetEquals(students))
        {
            foreach (var s in e.Students.Where(s => !students.Contains(s.StudentId)).ToList()) e.Students.Remove(s);
            foreach (var s in students.Where(s => !currentStudents.Contains(s))) e.Students.Add(new GuardianLegalEvidenceStudent { StudentId = s });
            changed.Add("Students covered");
        }

        string? storedName = null;
        if (form.File is { } file)
        {
            var extension = TaskAttachmentRules.ExtensionOf(file.FileName);
            if (!StudentDocumentFiles.Allowed.Contains(extension)) return ServiceResult.Fail(nameof(form.File), "Upload a PDF, PNG or JPG file.");
            if (file.Length == 0) return ServiceResult.Fail(nameof(form.File), "The file is empty.");
            if (file.Length > StudentDocumentFiles.MaxBytes) return ServiceResult.Fail(nameof(form.File), "The file is larger than 15 MB.");
            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 2048));
            if (TaskAttachmentRules.CheckContent(extension, head, buffer) is { } bad) return ServiceResult.Fail(nameof(form.File), bad);
            storedName = Guid.NewGuid().ToString("N");
            var name = TaskAttachmentRules.CleanName(file.FileName, extension);
            if (name.Length > GuardianLegalEvidence.FileNameMaxLength) name = name[^GuardianLegalEvidence.FileNameMaxLength..];
            // The previous copy's file stays in the store (it is not deleted); the activity log names it.
            if (e.FileName is { } previous) changed.Add($"Copy replaced (was {previous})");
            else changed.Add("Copy attached");
            e.FileName = name; e.Extension = extension; e.SizeBytes = buffer.Length; e.StoredName = storedName; e.Sha256 = TaskAttachmentRules.Sha256Hex(buffer);
            e.UploadedAt = SchoolTime.Current.UtcNow; e.UploadedBy = user.AccountName();
            await files.Store.SaveAsync(storedName, buffer, ct);
        }

        if (!isNew && changed.Count == 0) return ServiceResult.Ok(e.Id);
        // A change to reviewed evidence needs a new review: the earlier review checked the earlier details.
        var reopened = !isNew && e.Status is LegalEvidenceStatus.Reviewed or LegalEvidenceStatus.PendingReview;
        if (reopened)
        {
            e.Status = LegalEvidenceStatus.Uploaded;
            e.ReviewedAt = null; e.ReviewedBy = null; e.ReviewNote = null;
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (storedName is not null) files.Store.Delete(storedName);
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        catch
        {
            if (storedName is not null) files.Store.Delete(storedName);
            throw;
        }
        var summary = $"{SaLabels.EvidenceKind(e.Kind)}{(isNew ? "" : $" · {string.Join(", ", changed)}")}{(reopened ? " · needs a new review" : "")}";
        activity.Add(ErpModule.StudentAffairs, RecordType, e.Id, isNew ? "Evidence recorded" : "Evidence edited", summary);
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, e.GuardianId, isNew ? "Legal evidence recorded" : "Legal evidence edited", summary);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(e.Id);
    }

    private async Task<GuardianLegalEvidence?> FindAsync(int id, StudentAffairsPermission permission, CancellationToken ct)
    {
        var e = await (await ReachableAsync(permission, ct)).Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;
        // Changing evidence needs every covered student in reach (a stage-scoped officer cannot change another stage's file).
        var reach = await access.StudentsAsync(permission, ct);
        if (reach.All) return e;
        var classes = await db.GuardianLegalEvidenceStudents.Where(s => s.EvidenceId == id).Select(s => s.Student.SchoolClassId).ToListAsync(ct);
        return classes.All(reach.CoversClass) ? e : null;
    }

    private async Task<ServiceResult> FinishAsync(GuardianLegalEvidence e, string action, string summary, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        activity.Add(ErpModule.StudentAffairs, RecordType, e.Id, action, summary);
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, e.GuardianId, $"Legal evidence: {action.ToLowerInvariant()}", summary);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(e.Id);
    }

    public async Task<ServiceResult> SendForReviewAsync(int id, string? version, CancellationToken ct = default)
    {
        var e = await FindAsync(id, StudentAffairsPermission.EvidenceManage, ct);
        if (e is null) return ServiceResult.Fail("", "This evidence no longer exists.");
        if (e.Status != LegalEvidenceStatus.Uploaded) return ServiceResult.Fail("", "Only recorded evidence that is not under review can be sent for review.");
        if (!e.HasCopy) return ServiceResult.Fail("", "Attach a copy first: a reviewer checks the copy against the original.");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        e.Status = LegalEvidenceStatus.PendingReview;
        e.UpdatedBy = user.AccountName();
        return await FinishAsync(e, "Sent for review", SaLabels.EvidenceKind(e.Kind), ct);
    }

    public async Task<ServiceResult> ReviewAsync(int id, bool accept, string? note, string? version, CancellationToken ct = default)
    {
        var e = await FindAsync(id, StudentAffairsPermission.EvidenceReview, ct);
        if (e is null) return ServiceResult.Fail("", "This evidence no longer exists.");
        if (e.Status is not (LegalEvidenceStatus.Uploaded or LegalEvidenceStatus.PendingReview)) return ServiceResult.Fail("", "This evidence has already been reviewed, rejected or withdrawn.");
        if (!e.HasCopy) return ServiceResult.Fail("", "There is no copy to review yet.");
        note = SaText.Clean(note, GuardianLegalEvidence.NoteMaxLength);
        if (!accept && note is null) return ServiceResult.Fail("note", "Say why the evidence is rejected (the office needs to know what to ask for).");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        e.Status = accept ? LegalEvidenceStatus.Reviewed : LegalEvidenceStatus.Rejected;
        e.ReviewedAt = SchoolTime.Current.UtcNow;
        e.ReviewedBy = user.AccountName();
        e.ReviewNote = note;
        e.UpdatedBy = user.AccountName();
        return await FinishAsync(e, accept ? "Reviewed" : "Rejected", $"{SaLabels.EvidenceKind(e.Kind)}{(note is null ? "" : $" · {note}")}", ct);
    }

    public async Task<ServiceResult> WithdrawAsync(int id, string? reason, string? version, CancellationToken ct = default)
    {
        var e = await FindAsync(id, StudentAffairsPermission.EvidenceManage, ct);
        if (e is null) return ServiceResult.Fail("", "This evidence no longer exists.");
        if (!e.IsOpen) return ServiceResult.Fail("", "This evidence is already rejected or withdrawn.");
        reason = SaText.Clean(reason, GuardianLegalEvidence.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("note", "Give the reason (for example: replaced by a newer decision).");
        if (!SaVersion.Expect(db, e, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        e.Status = LegalEvidenceStatus.Withdrawn;
        e.Notes = SaText.Clean($"{e.Notes}\nWithdrawn: {reason}".Trim(), GuardianLegalEvidence.NoteMaxLength);
        e.UpdatedBy = user.AccountName();
        return await FinishAsync(e, "Withdrawn", $"{SaLabels.EvidenceKind(e.Kind)} · {reason}", ct);
    }

    public async Task<DocumentFile?> OpenAsync(int id, CancellationToken ct = default)
    {
        var e = await (await ReachableAsync(StudentAffairsPermission.EvidenceView, ct)).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e?.StoredName is null || e.Extension is null) return null;
        var stream = files.Store.Open(e.StoredName);
        if (stream is null) return null;
        await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, id, "Legal evidence copy", ct);
        return new DocumentFile(e.FileName ?? $"evidence.{e.Extension}", TaskAttachmentRules.ContentType(e.Extension), stream);
    }
}
