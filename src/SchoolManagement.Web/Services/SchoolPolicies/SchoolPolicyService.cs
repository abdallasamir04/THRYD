using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.SchoolPolicies;

// ============================================================================ files

/// <summary>
/// Where policy attachments are kept: <c>Storage:PolicyFiles</c> (default App_Data/policy-files), outside wwwroot, named by a
/// GUID, with the type checked against the file's own bytes (the task attachment rules). These files are not inside database backups.
/// </summary>
public sealed class SchoolPolicyFiles(IConfiguration config, IWebHostEnvironment env)
{
    private readonly Lazy<DiskTaskFileStore> _store = new(() => new DiskTaskFileStore(DiskTaskFileStore.RootOf(config["Storage:PolicyFiles"], env, "policy-files")));
    public ITaskFileStore Store => _store.Value;

    public const int MaxPerPolicy = 10;
}

// ============================================================================ views and forms

public enum PolicySort
{
    Updated,
    Title,
    Review,
}

/// <summary>The list's search and filters (query string).</summary>
public sealed class PolicyQuery
{
    public string? Search { get; set; }
    public int? Category { get; set; }
    public SchoolPolicyStatus? Status { get; set; }

    /// <summary>"due": a review date within the next 30 days or already past (policies not archived).</summary>
    public string? Review { get; set; }

    public PolicySort Sort { get; set; } = PolicySort.Updated;

    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || Category is not null || Status is not null || Review is not null;
}

public sealed record PolicyRow(int Id, string Reference, string Title, string Summary, string Category, SchoolPolicyStatus Status,
    DateOnly? EffectiveDate, DateOnly? ReviewDate, string? Responsible, DateTime UpdatedAt, int Attachments)
{
    public bool ReviewDue(DateOnly today) => Status != SchoolPolicyStatus.Archived && ReviewDate is { } r && r <= today.AddDays(SchoolPolicyService.ReviewSoonDays);
}

public sealed record PolicyCategoryCount(int Id, string Name, int Count);

public sealed class PolicyListPage
{
    public required PolicyQuery Query { get; init; }
    public required IReadOnlyList<PolicyRow> Rows { get; init; }
    public required IReadOnlyList<PolicyCategoryCount> Categories { get; init; }
    public required SchoolPolicyRights Rights { get; init; }
    public required DateOnly Today { get; init; }
    public int Total { get; init; }
    public int Published { get; init; }
    public int Drafts { get; init; }
    public int Archived { get; init; }
    public int ReviewDue { get; init; }
}

public sealed record PolicyAttachmentView(int Id, string FileName, string Extension, long SizeBytes, DateTime UploadedAt, string? UploadedBy)
{
    public string Kind => TaskAttachmentRules.KindLabel(Extension);
    public string Size => TaskAttachmentRules.SizeLabel(SizeBytes);
    public string Icon => TaskAttachmentRules.Icon(Extension);
    public bool OpensInBrowser => TaskAttachmentRules.OpensInBrowser(Extension);
}

public sealed class PolicyDetailsPage
{
    public required SchoolPolicy Policy { get; init; }
    public required string Version { get; init; }
    public required string Category { get; init; }
    public string? Responsible { get; init; }
    public required IReadOnlyList<PolicyAttachmentView> Attachments { get; init; }
    public required IReadOnlyList<ModuleActivityRow> Timeline { get; init; }
    public required SchoolPolicyRights Rights { get; init; }
    public required DateOnly Today { get; init; }
}

public sealed record PolicyFile(string FileName, string ContentType, bool Inline, Stream Content);

/// <summary>The add / edit form.</summary>
public sealed class PolicyForm
{
    public int? Id { get; set; }
    public string? Version { get; set; }

    [Required(ErrorMessage = "Give the policy a title.")]
    [StringLength(SchoolPolicy.TitleMaxLength)]
    public string? Title { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>A new category typed in the form (used instead of <see cref="CategoryId"/>).</summary>
    [StringLength(SchoolPolicyCategory.NameMaxLength)]
    public string? NewCategory { get; set; }

    [Required(ErrorMessage = "Write a short summary of the policy.")]
    [StringLength(SchoolPolicy.SummaryMaxLength)]
    public string? Summary { get; set; }

    [Required(ErrorMessage = "Write the policy text.")]
    [StringLength(SchoolPolicy.ContentMaxLength)]
    public string? Content { get; set; }

    public DateOnly? EffectiveDate { get; set; }
    public DateOnly? ReviewDate { get; set; }
    public int? ResponsibleStaffId { get; set; }

    // Choices for the form (not posted).
    public IReadOnlyList<(int Id, string Name)> Categories { get; set; } = [];
    public IReadOnlyList<(int Id, string Name)> Staff { get; set; } = [];
    public string? Reference { get; set; }
    public SchoolPolicyStatus? Status { get; set; }
}

public sealed record PolicyCategoryRow(int Id, string Name, int Policies, int Published);

// ============================================================================ service

public interface ISchoolPolicyService
{
    Task<PolicyListPage> ListAsync(PolicyQuery query, CancellationToken ct = default);
    Task<PolicyDetailsPage?> DetailsAsync(int id, CancellationToken ct = default);
    Task<PolicyForm> NewFormAsync(CancellationToken ct = default);
    Task<PolicyForm?> EditFormAsync(int id, CancellationToken ct = default);
    Task FillChoicesAsync(PolicyForm form, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(PolicyForm form, CancellationToken ct = default);
    Task<ServiceResult> PublishAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> UnpublishAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> ArchiveAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> RestoreAsync(int id, string? version, CancellationToken ct = default);
    Task<ServiceResult> AttachAsync(int id, string? fileName, long length, Stream content, CancellationToken ct = default);
    Task<ServiceResult> RemoveAttachmentAsync(int id, int attachmentId, CancellationToken ct = default);
    Task<PolicyFile?> OpenAttachmentAsync(int id, int attachmentId, bool download, CancellationToken ct = default);
    Task<IReadOnlyList<PolicyCategoryRow>> CategoriesAsync(CancellationToken ct = default);
    Task<ServiceResult> AddCategoryAsync(string? name, CancellationToken ct = default);
    Task<ServiceResult> RenameCategoryAsync(int id, string? name, CancellationToken ct = default);
    Task<ServiceResult> RemoveCategoryAsync(int id, CancellationToken ct = default);
}

public sealed class SchoolPolicyService(SchoolDbContext db, ISchoolPolicyAccess access, ISerialNumberService serials, IModuleActivityLog activity,
    ICurrentUser user, SchoolPolicyFiles files) : ISchoolPolicyService
{
    public const string RecordType = "Policy";
    public const string CategoryRecordType = "Category";
    public const int ReviewSoonDays = 30;
    private const string Stale = "Someone else changed this policy after you opened it. Reload the page and try again.";

    // ------------------------------------------------------------------ reading

    /// <summary>Policies the person may see: every status for people who manage policies, published ones for everyone else.</summary>
    private IQueryable<SchoolPolicy> Visible(SchoolPolicyRights rights)
    {
        var q = db.SchoolPolicies.AsNoTracking();
        return rights.Manager ? q : q.Where(p => p.Status == SchoolPolicyStatus.Published);
    }

    public async Task<PolicyListPage> ListAsync(PolicyQuery query, CancellationToken ct = default)
    {
        var rights = await SchoolPolicyRights.OfAsync(access, ct);
        var today = SchoolTime.Current.Today;
        var visible = Visible(rights);
        if (!rights.Manager) { query.Status = null; query.Review = null; }

        var q = visible;
        if (Clean(query.Search, 100) is { } search)
            q = q.Where(p => p.Title.Contains(search) || p.Summary.Contains(search) || p.Reference.Contains(search) || p.Content.Contains(search));
        if (query.Category is { } category) q = q.Where(p => p.CategoryId == category);
        if (query.Status is { } status && Enum.IsDefined(status)) q = q.Where(p => p.Status == status);
        else query.Status = null;
        var soon = today.AddDays(ReviewSoonDays);
        if (query.Review == "due") q = q.Where(p => p.Status != SchoolPolicyStatus.Archived && p.ReviewDate != null && p.ReviewDate <= soon);
        else query.Review = null;
        q = query.Sort switch
        {
            PolicySort.Title => q.OrderBy(p => p.Title).ThenBy(p => p.Id),
            PolicySort.Review => q.OrderBy(p => p.ReviewDate == null).ThenBy(p => p.ReviewDate).ThenBy(p => p.Title),
            _ => q.OrderByDescending(p => p.UpdatedAt).ThenByDescending(p => p.Id),
        };
        var rows = await q.Select(p => new PolicyRow(p.Id, p.Reference, p.Title, p.Summary, p.Category.Name, p.Status, p.EffectiveDate, p.ReviewDate,
            p.ResponsibleStaff == null ? null : p.ResponsibleStaff.FullName, p.UpdatedAt, p.Attachments.Count(a => a.RemovedAt == null))).ToListAsync(ct);

        var counts = await visible.GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        int Of(SchoolPolicyStatus s) => counts.FirstOrDefault(c => c.Key == s)?.Count ?? 0;
        var byCategory = await visible.GroupBy(p => p.CategoryId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var categories = await db.SchoolPolicyCategories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        return new PolicyListPage
        {
            Query = query,
            Rows = rows,
            Categories = categories.Select(c => new PolicyCategoryCount(c.Id, c.Name, byCategory.FirstOrDefault(x => x.Key == c.Id)?.Count ?? 0))
                .Where(c => rights.Manager || c.Count > 0).ToList(),
            Rights = rights,
            Today = today,
            Total = counts.Sum(c => c.Count),
            Published = Of(SchoolPolicyStatus.Published),
            Drafts = Of(SchoolPolicyStatus.Draft),
            Archived = Of(SchoolPolicyStatus.Archived),
            ReviewDue = await visible.CountAsync(p => p.Status != SchoolPolicyStatus.Archived && p.ReviewDate != null && p.ReviewDate <= soon, ct),
        };
    }

    public async Task<PolicyDetailsPage?> DetailsAsync(int id, CancellationToken ct = default)
    {
        var rights = await SchoolPolicyRights.OfAsync(access, ct);
        var policy = await Visible(rights).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (policy is null) return null;
        var category = await db.SchoolPolicyCategories.AsNoTracking().Where(c => c.Id == policy.CategoryId).Select(c => c.Name).FirstAsync(ct);
        var responsible = policy.ResponsibleStaffId is { } rid
            ? await db.StaffMembers.AsNoTracking().Where(s => s.Id == rid).Select(s => s.FullName).FirstOrDefaultAsync(ct)
            : null;
        var attachments = await db.SchoolPolicyAttachments.AsNoTracking().Where(a => a.PolicyId == id && a.RemovedAt == null)
            .OrderBy(a => a.UploadedAt).ThenBy(a => a.Id)
            .Select(a => new PolicyAttachmentView(a.Id, a.FileName, a.Extension, a.SizeBytes, a.UploadedAt, a.UploadedBy)).ToListAsync(ct);
        return new PolicyDetailsPage
        {
            Policy = policy,
            Version = Convert.ToBase64String(policy.RowVersion),
            Category = category,
            Responsible = responsible,
            Attachments = attachments,
            Timeline = rights.Manager ? await activity.TimelineAsync(ErpModule.SchoolPolicies, RecordType, id, ct) : [],
            Rights = rights,
            Today = SchoolTime.Current.Today,
        };
    }

    // ------------------------------------------------------------------ add and edit

    public async Task<PolicyForm> NewFormAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var form = new PolicyForm();
        await FillChoicesAsync(form, ct);
        return form;
    }

    public async Task<PolicyForm?> EditFormAsync(int id, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var p = await db.SchoolPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;
        var form = new PolicyForm
        {
            Id = p.Id, Version = Convert.ToBase64String(p.RowVersion), Title = p.Title, CategoryId = p.CategoryId, Summary = p.Summary, Content = p.Content,
            EffectiveDate = p.EffectiveDate, ReviewDate = p.ReviewDate, ResponsibleStaffId = p.ResponsibleStaffId, Reference = p.Reference, Status = p.Status,
        };
        await FillChoicesAsync(form, ct);
        return form;
    }

    public async Task FillChoicesAsync(PolicyForm form, CancellationToken ct = default)
    {
        form.Categories = (await db.SchoolPolicyCategories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(ct))
            .Select(c => (c.Id, c.Name)).ToList();
        // Current staff, plus the responsible person already recorded on the policy even if they have since left.
        var keep = form.ResponsibleStaffId;
        form.Staff = (await db.StaffMembers.AsNoTracking().Where(s => s.ArchivedAt == null || s.Id == keep).OrderBy(s => s.FullName)
            .Select(s => new { s.Id, s.FullName }).ToListAsync(ct)).Select(s => (s.Id, s.FullName)).ToList();
        if (form.Id is { } id && form.Reference is null)
        {
            var p = await db.SchoolPolicies.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Reference, x.Status }).FirstOrDefaultAsync(ct);
            form.Reference = p?.Reference;
            form.Status = p?.Status;
        }
    }

    public async Task<ServiceResult> SaveAsync(PolicyForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var result = new ServiceResult();
        var title = Clean(form.Title, SchoolPolicy.TitleMaxLength + 1);
        var summary = Clean(form.Summary, SchoolPolicy.SummaryMaxLength + 1);
        var content = CleanBlock(form.Content);
        var newCategory = Clean(form.NewCategory, SchoolPolicyCategory.NameMaxLength + 1);
        if (title is null) result.AddError(nameof(form.Title), "Give the policy a title.");
        else if (title.Length > SchoolPolicy.TitleMaxLength) result.AddError(nameof(form.Title), $"The title can be at most {SchoolPolicy.TitleMaxLength} characters.");
        if (summary is null) result.AddError(nameof(form.Summary), "Write a short summary of the policy.");
        else if (summary.Length > SchoolPolicy.SummaryMaxLength) result.AddError(nameof(form.Summary), $"The summary can be at most {SchoolPolicy.SummaryMaxLength} characters.");
        if (content is null) result.AddError(nameof(form.Content), "Write the policy text.");
        else if (content.Length > SchoolPolicy.ContentMaxLength) result.AddError(nameof(form.Content), $"The policy text can be at most {SchoolPolicy.ContentMaxLength:N0} characters.");
        if (newCategory is not null && newCategory.Length > SchoolPolicyCategory.NameMaxLength)
            result.AddError(nameof(form.NewCategory), $"A category name can be at most {SchoolPolicyCategory.NameMaxLength} characters.");
        if (newCategory is null && (form.CategoryId is not { } cid || !await db.SchoolPolicyCategories.AnyAsync(c => c.Id == cid, ct)))
            result.AddError(nameof(form.CategoryId), "Choose a category, or type a new one.");
        if (form.EffectiveDate is { } eff && form.ReviewDate is { } rev && rev < eff)
            result.AddError(nameof(form.ReviewDate), "The review date cannot be before the effective date.");
        if (form.ResponsibleStaffId is { } staffId)
        {
            var current = form.Id is { } pid ? await db.SchoolPolicies.Where(p => p.Id == pid).Select(p => p.ResponsibleStaffId).FirstOrDefaultAsync(ct) : null;
            if (staffId != current && !await db.StaffMembers.AnyAsync(s => s.Id == staffId && s.ArchivedAt == null, ct))
                result.AddError(nameof(form.ResponsibleStaffId), "Choose a current staff member.");
        }
        if (!result.Succeeded) return result;

        SchoolPolicy? policy = null;
        if (form.Id is { } id)
        {
            policy = await db.SchoolPolicies.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (policy is null) return ServiceResult.Fail("", "This policy no longer exists.");
            if (policy.Status == SchoolPolicyStatus.Archived) return ServiceResult.Fail("", "An archived policy cannot be edited. Restore it to draft first.");
            if (!Expect(policy, form.Version)) return ServiceResult.Fail("", Stale);
            if (policy.Status == SchoolPolicyStatus.Published && form.EffectiveDate is null)
                return ServiceResult.Fail(nameof(form.EffectiveDate), "A published policy needs its effective date.");
        }

        var actor = Actor();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        int categoryId;
        if (newCategory is not null)
        {
            var existing = await db.SchoolPolicyCategories.FirstOrDefaultAsync(c => c.Name == newCategory, ct);
            if (existing is null)
            {
                existing = new SchoolPolicyCategory { Name = newCategory };
                db.SchoolPolicyCategories.Add(existing);
                await db.SaveChangesAsync(ct);
                activity.Add(ErpModule.SchoolPolicies, CategoryRecordType, existing.Id, "Category added", existing.Name);
            }
            categoryId = existing.Id;
        }
        else categoryId = form.CategoryId!.Value;

        if (policy is null)
        {
            policy = new SchoolPolicy
            {
                Reference = await serials.NextAsync("POL", SchoolTime.Current.Today.Year, ct),
                Status = SchoolPolicyStatus.Draft,
                CreatedBy = actor,
            };
            db.SchoolPolicies.Add(policy);
        }
        else policy.Revision++;
        var wasPublished = policy.Status == SchoolPolicyStatus.Published;
        policy.Title = title!;
        policy.CategoryId = categoryId;
        policy.Summary = summary!;
        policy.Content = content!;
        policy.EffectiveDate = form.EffectiveDate;
        policy.ReviewDate = form.ReviewDate;
        policy.ResponsibleStaffId = form.ResponsibleStaffId;
        policy.UpdatedBy = actor;
        try
        {
            await db.SaveChangesAsync(ct);
            activity.Add(ErpModule.SchoolPolicies, RecordType, policy.Id, form.Id is null ? "Created" : "Edited",
                form.Id is null ? $"{policy.Reference} added as a draft." : $"Revision {policy.Revision}{(wasPublished ? " (published policy)" : "")}.");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", Stale); }
        return ServiceResult.Ok(policy.Id);
    }

    // ------------------------------------------------------------------ status

    public async Task<ServiceResult> PublishAsync(int id, string? version, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Publish, ct);
        var p = await db.SchoolPolicies.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ServiceResult.Fail("", "This policy no longer exists.");
        if (p.Status != SchoolPolicyStatus.Draft) return ServiceResult.Fail("", p.Status == SchoolPolicyStatus.Published ? "This policy is already published." : "An archived policy is restored to draft before it is published again.");
        if (p.EffectiveDate is null) return ServiceResult.Fail("", "Add the effective date before publishing (Edit the policy).");
        if (string.IsNullOrWhiteSpace(p.Content) || string.IsNullOrWhiteSpace(p.Summary)) return ServiceResult.Fail("", "Add the summary and the policy text before publishing.");
        if (!Expect(p, version)) return ServiceResult.Fail("", Stale);
        p.Status = SchoolPolicyStatus.Published;
        p.PublishedAt = SchoolTime.Current.UtcNow;
        p.PublishedBy = Actor();
        p.UpdatedBy = p.PublishedBy;
        activity.Add(ErpModule.SchoolPolicies, RecordType, p.Id, "Published", $"Effective {p.EffectiveDate!.Value.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}.");
        return await SaveAsync(p, ct);
    }

    public async Task<ServiceResult> UnpublishAsync(int id, string? version, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Publish, ct);
        var p = await db.SchoolPolicies.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ServiceResult.Fail("", "This policy no longer exists.");
        if (p.Status != SchoolPolicyStatus.Published) return ServiceResult.Fail("", "Only a published policy can be unpublished.");
        if (!Expect(p, version)) return ServiceResult.Fail("", Stale);
        p.Status = SchoolPolicyStatus.Draft;
        p.UpdatedBy = Actor();
        activity.Add(ErpModule.SchoolPolicies, RecordType, p.Id, "Unpublished", "Back to draft: staff no longer see it.");
        return await SaveAsync(p, ct);
    }

    public async Task<ServiceResult> ArchiveAsync(int id, string? version, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Archive, ct);
        var p = await db.SchoolPolicies.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ServiceResult.Fail("", "This policy no longer exists.");
        if (p.Status == SchoolPolicyStatus.Archived) return ServiceResult.Fail("", "This policy is already archived.");
        if (!Expect(p, version)) return ServiceResult.Fail("", Stale);
        var was = p.Status;
        p.Status = SchoolPolicyStatus.Archived;
        p.ArchivedAt = SchoolTime.Current.UtcNow;
        p.ArchivedBy = Actor();
        p.UpdatedBy = p.ArchivedBy;
        activity.Add(ErpModule.SchoolPolicies, RecordType, p.Id, "Archived", was == SchoolPolicyStatus.Published ? "Was published: staff no longer see it." : "Was a draft.");
        return await SaveAsync(p, ct);
    }

    public async Task<ServiceResult> RestoreAsync(int id, string? version, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Archive, ct);
        var p = await db.SchoolPolicies.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ServiceResult.Fail("", "This policy no longer exists.");
        if (p.Status != SchoolPolicyStatus.Archived) return ServiceResult.Fail("", "Only an archived policy can be restored.");
        if (!Expect(p, version)) return ServiceResult.Fail("", Stale);
        p.Status = SchoolPolicyStatus.Draft;
        p.UpdatedBy = Actor();
        activity.Add(ErpModule.SchoolPolicies, RecordType, p.Id, "Restored", "Restored to draft.");
        return await SaveAsync(p, ct);
    }

    private async Task<ServiceResult> SaveAsync(SchoolPolicy p, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", Stale); }
        return ServiceResult.Ok(p.Id);
    }

    // ------------------------------------------------------------------ attachments

    public async Task<ServiceResult> AttachAsync(int id, string? fileName, long length, Stream content, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var p = await db.SchoolPolicies.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Id, x.Status }).FirstOrDefaultAsync(ct);
        if (p is null) return ServiceResult.Fail("", "This policy no longer exists.");
        if (p.Status == SchoolPolicyStatus.Archived) return ServiceResult.Fail("File", "An archived policy cannot be changed. Restore it to draft first.");
        if (await db.SchoolPolicyAttachments.CountAsync(a => a.PolicyId == id && a.RemovedAt == null, ct) >= SchoolPolicyFiles.MaxPerPolicy)
            return ServiceResult.Fail("File", $"A policy can have at most {SchoolPolicyFiles.MaxPerPolicy} attachments. Remove one first.");
        var extension = TaskAttachmentRules.ExtensionOf(fileName);
        if (string.IsNullOrWhiteSpace(fileName)) return ServiceResult.Fail("File", "Choose the file to attach.");
        if (!TaskAttachmentRules.IsAllowed(extension)) return ServiceResult.Fail("File", "Attach PDF, Word, Excel, PowerPoint or PNG / JPG image files only.");
        if (length <= 0) return ServiceResult.Fail("File", "This file is empty.");
        if (length > TaskAttachmentRules.MaxBytes) return ServiceResult.Fail("File", $"Files can be at most {TaskAttachmentRules.SizeLabel(TaskAttachmentRules.MaxBytes)}.");

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > TaskAttachmentRules.MaxBytes)
                return ServiceResult.Fail("File", $"Files can be at most {TaskAttachmentRules.SizeLabel(TaskAttachmentRules.MaxBytes)}.");
        }
        if (buffer.Length == 0) return ServiceResult.Fail("File", "This file is empty.");
        var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 4096));
        if (TaskAttachmentRules.CheckContent(extension, head, buffer) is { } invalid) return ServiceResult.Fail("File", invalid);

        var row = new SchoolPolicyAttachment
        {
            PolicyId = id,
            FileName = TaskAttachmentRules.CleanName(fileName, extension),
            Extension = extension,
            SizeBytes = buffer.Length,
            StoredName = Guid.NewGuid().ToString("N"),
            Sha256 = TaskAttachmentRules.Sha256Hex(buffer),
            UploadedAt = SchoolTime.Current.UtcNow,
            UploadedBy = Actor(),
        };
        if (row.FileName.Length > SchoolPolicyAttachment.FileNameMaxLength) row.FileName = row.FileName[^SchoolPolicyAttachment.FileNameMaxLength..];
        await files.Store.SaveAsync(row.StoredName, buffer, ct);
        try
        {
            db.SchoolPolicyAttachments.Add(row);
            activity.Add(ErpModule.SchoolPolicies, RecordType, id, "Attachment added", row.FileName);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            files.Store.Delete(row.StoredName);
            throw;
        }
        return ServiceResult.Ok(row.Id);
    }

    public async Task<ServiceResult> RemoveAttachmentAsync(int id, int attachmentId, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var a = await db.SchoolPolicyAttachments.Include(x => x.Policy).FirstOrDefaultAsync(x => x.Id == attachmentId && x.PolicyId == id && x.RemovedAt == null, ct);
        if (a is null) return ServiceResult.Fail("", "This attachment was already removed.");
        if (a.Policy.Status == SchoolPolicyStatus.Archived) return ServiceResult.Fail("", "An archived policy cannot be changed. Restore it to draft first.");
        a.RemovedAt = SchoolTime.Current.UtcNow;
        a.RemovedBy = Actor();
        activity.Add(ErpModule.SchoolPolicies, RecordType, id, "Attachment removed", a.FileName);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(a.Id);
    }

    public async Task<PolicyFile?> OpenAttachmentAsync(int id, int attachmentId, bool download, CancellationToken ct = default)
    {
        var rights = await SchoolPolicyRights.OfAsync(access, ct);
        if (!await Visible(rights).AnyAsync(p => p.Id == id, ct)) return null;
        var a = await db.SchoolPolicyAttachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == attachmentId && x.PolicyId == id && x.RemovedAt == null, ct);
        if (a is null || files.Store.Open(a.StoredName) is not { } stream) return null;
        return new PolicyFile(a.FileName, TaskAttachmentRules.ContentType(a.Extension), !download && TaskAttachmentRules.OpensInBrowser(a.Extension), stream);
    }

    // ------------------------------------------------------------------ categories

    public async Task<IReadOnlyList<PolicyCategoryRow>> CategoriesAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        return await db.SchoolPolicyCategories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new PolicyCategoryRow(c.Id, c.Name, db.SchoolPolicies.Count(p => p.CategoryId == c.Id),
                db.SchoolPolicies.Count(p => p.CategoryId == c.Id && p.Status == SchoolPolicyStatus.Published))).ToListAsync(ct);
    }

    public async Task<ServiceResult> AddCategoryAsync(string? name, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var clean = Clean(name, SchoolPolicyCategory.NameMaxLength + 1);
        if (clean is null) return ServiceResult.Fail("name", "Type the category name.");
        if (clean.Length > SchoolPolicyCategory.NameMaxLength) return ServiceResult.Fail("name", $"A category name can be at most {SchoolPolicyCategory.NameMaxLength} characters.");
        if (await db.SchoolPolicyCategories.AnyAsync(c => c.Name == clean, ct)) return ServiceResult.Fail("name", "This category already exists.");
        var category = new SchoolPolicyCategory { Name = clean };
        db.SchoolPolicyCategories.Add(category);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.SchoolPolicies, CategoryRecordType, category.Id, "Category added", clean);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(category.Id);
    }

    public async Task<ServiceResult> RenameCategoryAsync(int id, string? name, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var category = await db.SchoolPolicyCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return ServiceResult.Fail("", "This category no longer exists.");
        var clean = Clean(name, SchoolPolicyCategory.NameMaxLength + 1);
        if (clean is null) return ServiceResult.Fail("name", "Type the category name.");
        if (clean.Length > SchoolPolicyCategory.NameMaxLength) return ServiceResult.Fail("name", $"A category name can be at most {SchoolPolicyCategory.NameMaxLength} characters.");
        if (clean == category.Name) return ServiceResult.Ok(category.Id);
        if (await db.SchoolPolicyCategories.AnyAsync(c => c.Id != id && c.Name == clean, ct)) return ServiceResult.Fail("name", "Another category already has this name.");
        activity.Add(ErpModule.SchoolPolicies, CategoryRecordType, category.Id, "Category renamed", $"{category.Name} → {clean}");
        category.Name = clean;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(category.Id);
    }

    public async Task<ServiceResult> RemoveCategoryAsync(int id, CancellationToken ct = default)
    {
        await access.EnsureAsync(SchoolPolicyPermission.Manage, ct);
        var category = await db.SchoolPolicyCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return ServiceResult.Fail("", "This category was already removed.");
        if (await db.SchoolPolicies.AnyAsync(p => p.CategoryId == id, ct))
            return ServiceResult.Fail("", "This category is used by policies (archived ones included). Move them to another category first.");
        db.SchoolPolicyCategories.Remove(category);
        activity.Add(ErpModule.SchoolPolicies, CategoryRecordType, category.Id, "Category removed", category.Name);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(id);
    }

    // ------------------------------------------------------------------ helpers

    private string? Actor() => ModuleActivityLog.Cut(user.AccountName(), SchoolPolicy.ActorMaxLength);

    /// <summary>Makes the next save check the version the person saw (false when the form carried none or a different one).</summary>
    private bool Expect(SchoolPolicy policy, string? version)
    {
        if (string.IsNullOrEmpty(version)) return false;
        byte[] seen;
        try { seen = Convert.FromBase64String(version); }
        catch (FormatException) { return false; }
        if (!seen.AsSpan().SequenceEqual(policy.RowVersion)) return false;
        db.Entry(policy).Property(x => x.RowVersion).OriginalValue = seen;
        return true;
    }

    /// <summary>One line: trimmed, inner whitespace collapsed, control characters dropped; null when empty. Cut at <paramref name="max"/>.</summary>
    private static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var s = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        s = new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (s.Length == 0) return null;
        return s.Length > max ? s[..max] : s;
    }

    /// <summary>Multi-line text: line breaks kept (as \n), trailing spaces and control characters other than tabs dropped; null when empty.</summary>
    private static string? CleanBlock(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var lines = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(l => new string(l.Where(c => !char.IsControl(c) || c == '\t').ToArray()).TrimEnd());
        var s = string.Join('\n', lines).Trim('\n');
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }
}
