using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Hr;

/// <summary>Where staff document files are kept: the same disk store and naming rules as task attachments, in its own folder.</summary>
public interface IStaffDocumentStore : ITaskFileStore;

/// <summary>Staff document files: <c>Storage:StaffDocuments</c>, default <c>App_Data/staff-documents</c> (outside wwwroot).</summary>
public sealed class DiskStaffDocumentStore(IConfiguration config, IWebHostEnvironment env) : IStaffDocumentStore
{
    private readonly DiskTaskFileStore _store = new(DiskTaskFileStore.RootOf(config["Storage:StaffDocuments"], env, "staff-documents"));

    public Task SaveAsync(string storedName, Stream content, CancellationToken ct = default) => _store.SaveAsync(storedName, content, ct);
    public Stream? Open(string storedName) => _store.Open(storedName);
    public void Delete(string storedName) => _store.Delete(storedName);
}

public enum DocumentExpiry { None, Valid, Expiring, Expired }

public static class StaffDocumentRules
{
    /// <summary>"Expiring" on the Documents pages: an expiry date within this many days (reports choose their own window).</summary>
    public const int ExpiringWithinDays = 60;

    public static DocumentExpiry ExpiryOf(DateOnly? expiry, DateOnly today, int window = ExpiringWithinDays) =>
        expiry is not { } e ? DocumentExpiry.None
        : e < today ? DocumentExpiry.Expired
        : e <= today.AddDays(window) ? DocumentExpiry.Expiring
        : DocumentExpiry.Valid;

    public static string StatusName(StaffDocumentStatus s) => s switch
    {
        StaffDocumentStatus.Pending => "Awaiting verification",
        StaffDocumentStatus.Verified => "Verified",
        StaffDocumentStatus.Rejected => "Rejected",
        _ => s.ToString(),
    };

    public static string StatusTone(StaffDocumentStatus s) => s switch
    {
        StaffDocumentStatus.Verified => "success",
        StaffDocumentStatus.Rejected => "danger",
        _ => "warning",
    };

    public static string AudienceName(StaffDocumentAudience a) => a switch
    {
        StaffDocumentAudience.Academic => "Academic staff",
        StaffDocumentAudience.Management => "Management Team",
        StaffDocumentAudience.Support => "Administrative & support",
        _ => "All staff",
    };

    public static bool AppliesTo(StaffDocumentAudience audience, StaffCategory category) => audience switch
    {
        StaffDocumentAudience.AllStaff => true,
        StaffDocumentAudience.Academic => category == StaffCategory.Academic,
        StaffDocumentAudience.Management => category == StaffCategory.Management,
        StaffDocumentAudience.Support => category == StaffCategory.Support,
        _ => false,
    };

    public static string ActionName(StaffDocumentAction a) => a switch
    {
        StaffDocumentAction.Uploaded => "Uploaded",
        StaffDocumentAction.Replaced => "Replaced",
        StaffDocumentAction.DetailsEdited => "Details edited",
        StaffDocumentAction.Verified => "Verified",
        StaffDocumentAction.Rejected => "Rejected",
        StaffDocumentAction.Removed => "Removed",
        _ => a.ToString(),
    };
}

public sealed record StaffDocumentView(int Id, int StaffMemberId, int TypeId, string TypeName, string? Title, string? Number, DateOnly? IssueDate,
    DateOnly? ExpiryDate, string? Notes, StaffDocumentStatus Status, string? StatusNote, DateTime? StatusAt, string? StatusBy, string FileName,
    string Extension, long SizeBytes, DateTime UploadedAt, string? UploadedBy, int? ReplacedById, DateTime? RemovedAt, string? RemovedBy, string? RemoveReason,
    DocumentExpiry Expiry)
{
    public bool IsCurrent => ReplacedById is null && RemovedAt is null;
    public string Kind => TaskAttachmentRules.KindLabel(Extension);
    public string Size => TaskAttachmentRules.SizeLabel(SizeBytes);
    public string Icon => TaskAttachmentRules.Icon(Extension);
    public bool OpensInBrowser => TaskAttachmentRules.OpensInBrowser(Extension);
    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? TypeName : Title!;
}

public sealed record StaffDocumentTypeView(int Id, string Name, string? Description, bool IsRequired, StaffDocumentAudience Audience, bool TracksExpiry,
    int SortOrder, bool IsActive, int CurrentDocuments);

/// <summary>One category on a staff member's page with their current documents of it.</summary>
public sealed record StaffDocumentSlot(StaffDocumentTypeView Type, IReadOnlyList<StaffDocumentView> Current)
{
    /// <summary>A required category without a current document that is not rejected.</summary>
    public bool Missing => Type.IsRequired && !Current.Any(d => d.Status != StaffDocumentStatus.Rejected);
}

public sealed record StaffDocumentEventView(long Id, int DocumentId, string DocumentTitle, StaffDocumentAction Action, string? Note, string? Actor, DateTime At);

/// <summary>What the current person may do with one staff member's documents.</summary>
public sealed record StaffDocumentRights(bool View, bool Upload, bool Manage, bool Verify, bool Remove, bool IsSelf)
{
    public static readonly StaffDocumentRights None = new(false, false, false, false, false, false);

    /// <summary>Replace a document: HR with manage rights; the owner while it is not verified.</summary>
    public bool CanReplace(StaffDocumentView d) => d.IsCurrent && (Manage || (IsSelf && d.Status != StaffDocumentStatus.Verified));
}

public sealed record StaffDocumentsPage(int StaffId, string StaffName, string? JobTitle, string? Department, StaffCategory Category, bool IsArchived,
    StaffDocumentRights Rights, IReadOnlyList<StaffDocumentSlot> Slots, IReadOnlyList<StaffDocumentView> History, IReadOnlyList<StaffDocumentEventView> Events,
    DateOnly Today)
{
    public int CurrentCount => Slots.Sum(s => s.Current.Count);
    public int MissingCount => Slots.Count(s => s.Missing);
    public int PendingCount => Slots.Sum(s => s.Current.Count(d => d.Status == StaffDocumentStatus.Pending));
    public int ExpiredCount => Slots.Sum(s => s.Current.Count(d => d.Expiry == DocumentExpiry.Expired));
    public int ExpiringCount => Slots.Sum(s => s.Current.Count(d => d.Expiry == DocumentExpiry.Expiring));
    public IEnumerable<StaffDocumentTypeView> UploadTypes => Slots.Select(s => s.Type).Where(t => t.IsActive);
}

public sealed class StaffDocumentQuery
{
    public string? Search { get; set; }
    /// <summary>A department id, or "none".</summary>
    public string? Department { get; set; }
    /// <summary>academic, management or support.</summary>
    public string? Category { get; set; }
    /// <summary>missing, pending, rejected, expiring, expired or none (no documents yet).</summary>
    public string? State { get; set; }
    /// <summary>One document category (a folder): the counts and states then concern that category only.</summary>
    public int? Type { get; set; }

    public static readonly string[] States = ["missing", "pending", "rejected", "expiring", "expired", "none"];
}

public sealed record StaffDocumentRow(int StaffId, string Name, string? JobTitle, string? Department, StaffCategory Category, int Current, int Verified,
    int Pending, int Rejected, int Missing, int Expired, int Expiring, DateTime? LastUpload);

public sealed record StaffDocumentTotals(int Staff, int Documents, int Verified, int Pending, int Rejected, int StaffMissing, int Expiring, int Expired, int StaffWithout);

/// <summary>A category folder of the Documents Center: current documents of the staff in view, and how many staff hold one.</summary>
public sealed record StaffDocumentFolder(int Id, string Name, string? Description, bool IsRequired, bool TracksExpiry, int Documents, int Staff, int Pending, int Expired);

public sealed record StaffDocumentIndex(StaffDocumentQuery Query, IReadOnlyList<StaffDocumentRow> Rows, StaffDocumentTotals Totals, int RequiredTypes,
    IReadOnlyList<(int Id, string Name)> Departments, bool CanManageTypes, bool WholeSchool, IReadOnlyList<StaffDocumentFolder> Folders)
{
    public StaffDocumentFolder? Folder => Folders.FirstOrDefault(f => f.Id == Query.Type);
}

/// <summary>One staff member on a category page: their current documents of that category (newest first) and what the person may do.</summary>
public sealed record StaffDocumentCategoryRow(int StaffId, string Name, string? JobTitle, string? Department, StaffCategory Category, bool Applies,
    IReadOnlyList<StaffDocumentView> Documents, StaffDocumentRights Rights)
{
    public StaffDocumentView? Latest => Documents.FirstOrDefault();
    /// <summary>Required for this person and without a current document that is not rejected.</summary>
    public bool Missing(bool required) => required && Applies && !Documents.Any(d => d.Status != StaffDocumentStatus.Rejected);
}

/// <summary>
/// One category of the Documents Center (a folder): every staff member in the person's document scope with their document of
/// it, or the way to upload one.
/// </summary>
public sealed record StaffDocumentCategoryPage(StaffDocumentQuery Query, StaffDocumentFolder Folder, IReadOnlyList<StaffDocumentCategoryRow> Rows,
    int StaffInView, int WithDocument, int Pending, int Verified, int Rejected, int Expired, int Expiring, int Missing,
    IReadOnlyList<(int Id, string Name)> Departments, bool WholeSchool, DateOnly Today)
{
    /// <summary>The states this page filters by.</summary>
    public static readonly string[] States = ["uploaded", "none", "pending", "verified", "rejected", "expiring", "expired", "missing"];
}

public sealed class StaffDocumentForm
{
    public int StaffMemberId { get; set; }
    public int TypeId { get; set; }
    public string? Title { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly? IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Notes { get; set; }
    /// <summary>Mark verified on upload (only for someone who may verify another person's documents).</summary>
    public bool Verified { get; set; }
}

public sealed class StaffDocumentTypeForm
{
    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public bool IsRequired { get; set; }
    public StaffDocumentAudience Audience { get; set; }
    public bool TracksExpiry { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record StaffDocumentFile(string FileName, string ContentType, bool Inline, Stream Content);

public interface IStaffDocumentService
{
    Task<StaffDocumentIndex?> IndexAsync(StaffDocumentQuery query, CancellationToken ct = default);
    Task<StaffDocumentsPage?> StaffAsync(int staffId, CancellationToken ct = default);
    /// <summary>One category folder: null without a document permission or for an unknown category.</summary>
    Task<StaffDocumentCategoryPage?> CategoryAsync(int typeId, StaffDocumentQuery query, CancellationToken ct = default);
    Task<StaffDocumentRights> RightsAsync(int staffId, CancellationToken ct = default);
    Task<StaffDocumentView?> GetAsync(int documentId, CancellationToken ct = default);

    /// <summary>A new document, or (with <paramref name="replaceId"/>) a new file for an existing one.</summary>
    Task<ServiceResult> UploadAsync(StaffDocumentForm form, string? fileName, long length, Stream content, int? replaceId = null, CancellationToken ct = default);
    Task<ServiceResult> EditAsync(int documentId, StaffDocumentForm form, CancellationToken ct = default);
    Task<ServiceResult> SetStatusAsync(int documentId, bool verified, string? note, CancellationToken ct = default);
    Task<ServiceResult> RemoveAsync(int documentId, string? reason, CancellationToken ct = default);
    Task<StaffDocumentFile?> OpenAsync(int documentId, bool download, CancellationToken ct = default);

    Task<IReadOnlyList<StaffDocumentTypeView>> TypesAsync(bool activeOnly = false, CancellationToken ct = default);
    Task<ServiceResult> SaveTypeAsync(StaffDocumentTypeForm form, CancellationToken ct = default);
}

/// <summary>
/// Documents Center: each staff member's employee documents, organized by category, on their own staff record. Who sees
/// and changes what comes from <see cref="IHrAccess"/> (HR permissions with their scope); a staff member always sees their
/// own documents and may upload their own (HR then verifies them). Every change adds a <see cref="StaffDocumentEvent"/>.
/// </summary>
public sealed class StaffDocumentService(SchoolDbContext db, IHrAccess access, ICurrentUser currentUser, IStaffDirectoryService directory,
    IStaffDocumentStore? files = null, ISchoolTimeService? time = null) : IStaffDocumentService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    // ------------------------------------------------------------------ rights

    public async Task<StaffDocumentRights> RightsAsync(int staffId, CancellationToken ct = default)
    {
        var self = access.StaffId == staffId;
        var manage = (await access.ReachAsync(HrPermission.DocumentsManage, ct)).Covers(staffId);
        // Nobody verifies their own documents (the Super Admin's own account has no staff record).
        var verify = !self && (await access.ReachAsync(HrPermission.DocumentsVerify, ct)).Covers(staffId);
        var remove = (await access.ReachAsync(HrPermission.DocumentsRemove, ct)).Covers(staffId);
        var view = self || manage || verify || remove || (await access.ReachAsync(HrPermission.DocumentsView, ct)).Covers(staffId);
        return new StaffDocumentRights(view, self || manage, manage, verify, remove, self);
    }

    // ------------------------------------------------------------------ index

    public async Task<StaffDocumentIndex?> IndexAsync(StaffDocumentQuery q, CancellationToken ct = default)
    {
        var reach = await UnionReachAsync(ct);
        if (reach.IsEmpty && !await access.HasAsync(HrPermission.DocumentsView, ct)) return null;
        var today = _time.Today;
        var (dir, staff) = await StaffInViewAsync(reach, q, ct);

        var ids = staff.Select(s => s.Id).ToList();
        var docs = await db.StaffDocuments.AsNoTracking()
            .Where(d => d.ReplacedById == null && d.RemovedAt == null && ids.Contains(d.StaffMemberId))
            .Select(d => new { d.StaffMemberId, d.StaffDocumentTypeId, d.Status, d.ExpiryDate, d.UploadedAt }).ToListAsync(ct);
        var types = await db.StaffDocumentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new { t.Id, t.Name, t.Description, t.IsRequired, t.TracksExpiry, t.Audience }).ToListAsync(ct);
        var folders = types.Select(t =>
        {
            var of = docs.Where(d => d.StaffDocumentTypeId == t.Id).ToList();
            return new StaffDocumentFolder(t.Id, t.Name, t.Description, t.IsRequired, t.TracksExpiry, of.Count, of.Select(d => d.StaffMemberId).Distinct().Count(),
                of.Count(d => d.Status == StaffDocumentStatus.Pending), of.Count(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today) == DocumentExpiry.Expired));
        }).ToList();
        // A folder narrows the documents (and the required categories) to its own category.
        if (q.Type is { } only && types.Any(t => t.Id == only)) docs = docs.Where(d => d.StaffDocumentTypeId == only).ToList(); else q.Type = null;
        var required = types.Where(t => t.IsRequired && (q.Type is null || t.Id == q.Type)).Select(t => new { t.Id, t.Audience }).ToList();
        var byStaff = docs.ToLookup(d => d.StaffMemberId);

        var rows = staff.Select(s =>
        {
            var mine = byStaff[s.Id].ToList();
            var missing = required.Count(t => StaffDocumentRules.AppliesTo(t.Audience, s.Category)
                && !mine.Any(d => d.StaffDocumentTypeId == t.Id && d.Status != StaffDocumentStatus.Rejected));
            return new StaffDocumentRow(s.Id, s.FullName, s.JobTitle, s.Department, s.Category, mine.Count,
                mine.Count(d => d.Status == StaffDocumentStatus.Verified), mine.Count(d => d.Status == StaffDocumentStatus.Pending),
                mine.Count(d => d.Status == StaffDocumentStatus.Rejected), missing,
                mine.Count(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today) == DocumentExpiry.Expired),
                mine.Count(d => StaffDocumentRules.ExpiryOf(d.ExpiryDate, today) == DocumentExpiry.Expiring),
                mine.Count == 0 ? null : mine.Max(d => d.UploadedAt));
        }).ToList();

        var totals = new StaffDocumentTotals(rows.Count, rows.Sum(r => r.Current), rows.Sum(r => r.Verified), rows.Sum(r => r.Pending), rows.Sum(r => r.Rejected),
            rows.Count(r => r.Missing > 0), rows.Sum(r => r.Expiring), rows.Sum(r => r.Expired), rows.Count(r => r.Current == 0));

        q.State = StaffDocumentQuery.States.Contains(q.State) ? q.State : null;
        IEnumerable<StaffDocumentRow> shown = q.State switch
        {
            "missing" => rows.Where(r => r.Missing > 0),
            "pending" => rows.Where(r => r.Pending > 0),
            "rejected" => rows.Where(r => r.Rejected > 0),
            "expiring" => rows.Where(r => r.Expiring > 0),
            "expired" => rows.Where(r => r.Expired > 0),
            "none" => rows.Where(r => r.Current == 0),
            _ => rows,
        };
        return new StaffDocumentIndex(q, shown.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList(), totals, required.Count,
            dir.Departments, await access.HasAsync(HrPermission.DocumentTypesManage, ct), reach.All, folders);
    }

    /// <summary>The staff in the person's document scope, narrowed by the page filters (unknown filter values are cleared).</summary>
    private async Task<(StaffDirectory Dir, List<StaffDirectoryEntry> Staff)> StaffInViewAsync(HrReach reach, StaffDocumentQuery q, CancellationToken ct)
    {
        var dir = await directory.LoadAsync(new StaffDirectoryQuery(), ct);
        var staff = dir.All.Where(s => reach.Covers(s.Id)).ToList();
        if (StaffCategories.Parse(q.Category) is { } cat) staff = staff.Where(s => s.Category == cat).ToList(); else q.Category = null;
        if (q.Department == "none") staff = staff.Where(s => s.DepartmentId is null).ToList();
        else if (int.TryParse(q.Department, out var dep) && dir.Departments.Any(d => d.Id == dep)) staff = staff.Where(s => s.DepartmentId == dep).ToList();
        else q.Department = null;
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var key = TextNormalizer.NameKey(q.Search);
            staff = staff.Where(s => TextNormalizer.NameKey(s.FullName).Contains(key) || (s.JobTitle ?? "").Contains(q.Search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return (dir, staff);
    }

    // ------------------------------------------------------------------ one category (a folder)

    public async Task<StaffDocumentCategoryPage?> CategoryAsync(int typeId, StaffDocumentQuery q, CancellationToken ct = default)
    {
        var reach = await UnionReachAsync(ct);
        if (reach.IsEmpty && !await access.HasAsync(HrPermission.DocumentsView, ct)) return null;
        var type = await db.StaffDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeId, ct);
        if (type is null) return null;
        var today = _time.Today;
        q.Type = typeId;
        var (dir, staff) = await StaffInViewAsync(reach, q, ct);

        // What the person may do, per staff member: the same rules as RightsAsync, with each permission's reach read once.
        var manage = await access.ReachAsync(HrPermission.DocumentsManage, ct);
        var verify = await access.ReachAsync(HrPermission.DocumentsVerify, ct);
        var remove = await access.ReachAsync(HrPermission.DocumentsRemove, ct);
        StaffDocumentRights RightsOf(int id)
        {
            var self = access.StaffId == id;
            return new StaffDocumentRights(true, self || manage.Covers(id), manage.Covers(id), !self && verify.Covers(id), remove.Covers(id), self);
        }

        var ids = staff.Select(s => s.Id).ToList();
        var docs = (await db.StaffDocuments.AsNoTracking().Include(d => d.Type)
                .Where(d => d.StaffDocumentTypeId == typeId && d.ReplacedById == null && d.RemovedAt == null && ids.Contains(d.StaffMemberId))
                .OrderByDescending(d => d.UploadedAt).ThenByDescending(d => d.Id).ToListAsync(ct))
            .Select(d => View(d, today)).ToLookup(d => d.StaffMemberId);

        var rows = staff.Select(s => new StaffDocumentCategoryRow(s.Id, s.FullName, s.JobTitle, s.Department, s.Category,
                StaffDocumentRules.AppliesTo(type.Audience, s.Category), docs[s.Id].ToList(), RightsOf(s.Id)))
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var all = rows.SelectMany(r => r.Documents).ToList();
        var folder = new StaffDocumentFolder(type.Id, type.Name, type.Description, type.IsRequired, type.TracksExpiry, all.Count,
            rows.Count(r => r.Documents.Count > 0), all.Count(d => d.Status == StaffDocumentStatus.Pending), all.Count(d => d.Expiry == DocumentExpiry.Expired));

        q.State = StaffDocumentCategoryPage.States.Contains(q.State) ? q.State : null;
        if (q.State == "missing" && !type.IsRequired) q.State = null;
        IEnumerable<StaffDocumentCategoryRow> shown = q.State switch
        {
            "uploaded" => rows.Where(r => r.Documents.Count > 0),
            "none" => rows.Where(r => r.Documents.Count == 0),
            "pending" => rows.Where(r => r.Documents.Any(d => d.Status == StaffDocumentStatus.Pending)),
            "verified" => rows.Where(r => r.Documents.Any(d => d.Status == StaffDocumentStatus.Verified)),
            "rejected" => rows.Where(r => r.Documents.Any(d => d.Status == StaffDocumentStatus.Rejected)),
            "expiring" => rows.Where(r => r.Documents.Any(d => d.Expiry == DocumentExpiry.Expiring)),
            "expired" => rows.Where(r => r.Documents.Any(d => d.Expiry == DocumentExpiry.Expired)),
            "missing" => rows.Where(r => r.Missing(true)),
            _ => rows,
        };
        return new StaffDocumentCategoryPage(q, folder, shown.ToList(), rows.Count, folder.Staff,
            all.Count(d => d.Status == StaffDocumentStatus.Pending), all.Count(d => d.Status == StaffDocumentStatus.Verified),
            all.Count(d => d.Status == StaffDocumentStatus.Rejected), all.Count(d => d.Expiry == DocumentExpiry.Expired),
            all.Count(d => d.Expiry == DocumentExpiry.Expiring), rows.Count(r => r.Missing(type.IsRequired)), dir.Departments, reach.All, today);
    }

    /// <summary>Everyone the current person may see documents of through a grant (view, manage, verify or remove).</summary>
    private async Task<HrReach> UnionReachAsync(CancellationToken ct)
    {
        var reaches = new List<HrReach>();
        foreach (var p in new[] { HrPermission.DocumentsView, HrPermission.DocumentsManage, HrPermission.DocumentsVerify, HrPermission.DocumentsRemove })
            reaches.Add(await access.ReachAsync(p, ct));
        if (reaches.Any(r => r.All)) return HrReach.Everyone;
        return new HrReach(false, reaches.SelectMany(r => r.StaffIds).ToHashSet());
    }

    // ------------------------------------------------------------------ one staff member

    public async Task<StaffDocumentsPage?> StaffAsync(int staffId, CancellationToken ct = default)
    {
        var person = await db.StaffMembers.AsNoTracking().Where(s => s.Id == staffId)
            .Select(s => new { s.Id, s.FullName, s.JobTitle, Department = s.Department != null ? s.Department.Name : null, s.ArchivedAt, IsManagement = s is ManagementMember })
            .FirstOrDefaultAsync(ct);
        if (person is null) return null;
        var rights = await RightsAsync(staffId, ct);
        if (!rights.View) return new StaffDocumentsPage(person.Id, person.FullName, person.JobTitle, person.Department, StaffCategory.Academic,
            person.ArchivedAt is not null, rights, [], [], [], _time.Today);

        var category = (await directory.LoadAsync(new StaffDirectoryQuery(), ct)).All.FirstOrDefault(s => s.Id == staffId)?.Category
                       ?? StaffCategories.Of(person.IsManagement, person.JobTitle);
        var today = _time.Today;
        var all = (await db.StaffDocuments.AsNoTracking().Include(d => d.Type).Where(d => d.StaffMemberId == staffId)
            .OrderByDescending(d => d.UploadedAt).ThenByDescending(d => d.Id).ToListAsync(ct)).Select(d => View(d, today)).ToList();
        var types = await TypesAsync(false, ct);
        var current = all.Where(d => d.IsCurrent).ToLookup(d => d.TypeId);
        var slots = types.Where(t => (t.IsActive && StaffDocumentRules.AppliesTo(t.Audience, category)) || current[t.Id].Any())
            .Select(t => new StaffDocumentSlot(t, current[t.Id].ToList())).ToList();

        var ids = all.Select(d => d.Id).ToList();
        var titles = all.ToDictionary(d => d.Id, d => d.DisplayTitle);
        var events = (await db.StaffDocumentEvents.AsNoTracking().Where(e => ids.Contains(e.StaffDocumentId))
                .OrderByDescending(e => e.At).ThenByDescending(e => e.Id).Take(40).ToListAsync(ct))
            .Select(e => new StaffDocumentEventView(e.Id, e.StaffDocumentId, titles[e.StaffDocumentId], e.Action, e.Note, e.Actor, e.At)).ToList();

        return new StaffDocumentsPage(person.Id, person.FullName, person.JobTitle, person.Department, category, person.ArchivedAt is not null, rights, slots,
            all.Where(d => !d.IsCurrent).ToList(), events, today);
    }

    public async Task<StaffDocumentView?> GetAsync(int documentId, CancellationToken ct = default)
    {
        var d = await db.StaffDocuments.AsNoTracking().Include(x => x.Type).FirstOrDefaultAsync(x => x.Id == documentId, ct);
        if (d is null || !(await RightsAsync(d.StaffMemberId, ct)).View) return null;
        return View(d, _time.Today);
    }

    // ------------------------------------------------------------------ changes

    public async Task<ServiceResult> UploadAsync(StaffDocumentForm form, string? fileName, long length, Stream content, int? replaceId = null, CancellationToken ct = default)
    {
        var store = files ?? throw new InvalidOperationException("No staff document store is configured.");
        StaffDocument? old = null;
        if (replaceId is { } rid)
        {
            old = await db.StaffDocuments.Include(d => d.Type).FirstOrDefaultAsync(d => d.Id == rid, ct);
            if (old is null || old.ReplacedById is not null || old.RemovedAt is not null) return ServiceResult.Fail("", "This document is no longer current: open the staff member's documents again.");
            form.StaffMemberId = old.StaffMemberId;
            form.TypeId = old.StaffDocumentTypeId;
        }

        var staff = await db.StaffMembers.AsNoTracking().Where(s => s.Id == form.StaffMemberId).Select(s => new { s.Id, s.ArchivedAt }).FirstOrDefaultAsync(ct);
        if (staff is null) return ServiceResult.Fail("", "Staff member not found.");
        var rights = await RightsAsync(staff.Id, ct);
        if (old is null ? !rights.Upload : !rights.CanReplace(View(old, _time.Today))) throw new HrAccessDeniedException();

        var type = await db.StaffDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == form.TypeId, ct);
        if (type is null || (old is null && !type.IsActive)) return ServiceResult.Fail("TypeId", "Choose a document category.");
        var result = ValidateDetails(form, type);

        var extension = TaskAttachmentRules.ExtensionOf(fileName);
        if (string.IsNullOrWhiteSpace(fileName)) result.AddError("File", "Choose the file to upload.");
        else if (!TaskAttachmentRules.IsAllowed(extension)) result.AddError("File", "Upload PDF, Word, Excel, PowerPoint or PNG / JPG image files only.");
        else if (length <= 0) result.AddError("File", "This file is empty.");
        else if (length > TaskAttachmentRules.MaxBytes) result.AddError("File", $"Files can be at most {TaskAttachmentRules.SizeLabel(TaskAttachmentRules.MaxBytes)}.");
        if (!result.Succeeded) return result;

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

        var now = _time.UtcNow;
        var actor = currentUser.AccountName();
        var verifyNow = form.Verified && rights.Verify;
        var doc = new StaffDocument
        {
            StaffMemberId = staff.Id,
            StaffDocumentTypeId = type.Id,
            // A new file for a document keeps the document's details (title, number, issue date, notes) unless new ones are
            // given; the upload form asks only for the file (and the expiry date where the category carries one).
            Title = Clean(form.Title) ?? old?.Title,
            DocumentNumber = Clean(form.DocumentNumber) ?? old?.DocumentNumber,
            IssueDate = form.IssueDate ?? old?.IssueDate,
            ExpiryDate = type.TracksExpiry ? form.ExpiryDate : null,
            Notes = Clean(form.Notes) ?? old?.Notes,
            Status = verifyNow ? StaffDocumentStatus.Verified : StaffDocumentStatus.Pending,
            StatusAt = verifyNow ? now : null,
            StatusBy = verifyNow ? actor : null,
            FileName = TaskAttachmentRules.CleanName(fileName, extension),
            Extension = extension,
            SizeBytes = buffer.Length,
            StoredName = Guid.NewGuid().ToString("N"),
            Sha256 = TaskAttachmentRules.Sha256Hex(buffer),
            UploadedAt = now,
            UploadedBy = actor,
        };
        await store.SaveAsync(doc.StoredName, buffer, ct);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.StaffDocuments.Add(doc);
            await db.SaveChangesAsync(ct);
            Event(doc.Id, StaffDocumentAction.Uploaded, old is null ? null : $"Replaces the earlier file “{old.FileName}”.", now);
            if (verifyNow) Event(doc.Id, StaffDocumentAction.Verified, "Verified on upload.", now);
            if (old is not null)
            {
                old.ReplacedById = doc.Id;
                Event(old.Id, StaffDocumentAction.Replaced, $"Replaced by “{doc.FileName}”.", now);
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            store.Delete(doc.StoredName);
            throw;
        }
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<ServiceResult> EditAsync(int documentId, StaffDocumentForm form, CancellationToken ct = default)
    {
        var doc = await db.StaffDocuments.Include(d => d.Type).FirstOrDefaultAsync(d => d.Id == documentId, ct);
        if (doc is null || !doc.IsCurrent()) return ServiceResult.Fail("", "This document is no longer current.");
        var rights = await RightsAsync(doc.StaffMemberId, ct);
        if (!rights.Manage && !(rights.IsSelf && doc.Status != StaffDocumentStatus.Verified)) throw new HrAccessDeniedException();
        var result = ValidateDetails(form, doc.Type);
        if (!result.Succeeded) return result;

        doc.Title = Clean(form.Title);
        doc.DocumentNumber = Clean(form.DocumentNumber);
        doc.IssueDate = form.IssueDate;
        doc.ExpiryDate = doc.Type.TracksExpiry ? form.ExpiryDate : null;
        doc.Notes = Clean(form.Notes);
        Event(doc.Id, StaffDocumentAction.DetailsEdited, null, _time.UtcNow);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<ServiceResult> SetStatusAsync(int documentId, bool verified, string? note, CancellationToken ct = default)
    {
        var doc = await db.StaffDocuments.FirstOrDefaultAsync(d => d.Id == documentId, ct);
        if (doc is null || !doc.IsCurrent()) return ServiceResult.Fail("", "This document is no longer current.");
        if (!(await RightsAsync(doc.StaffMemberId, ct)).Verify) throw new HrAccessDeniedException();
        note = Clean(note);
        if (!verified && note is null) return ServiceResult.Fail("Note", "Say why the document is rejected, so the staff member knows what to upload.");
        if (note?.Length > StaffDocument.NotesMaxLength) return ServiceResult.Fail("Note", $"At most {StaffDocument.NotesMaxLength} characters.");
        var status = verified ? StaffDocumentStatus.Verified : StaffDocumentStatus.Rejected;
        if (doc.Status == status) return ServiceResult.Fail("", verified ? "This document is already verified." : "This document is already rejected.");

        var now = _time.UtcNow;
        doc.Status = status;
        doc.StatusNote = note;
        doc.StatusAt = now;
        doc.StatusBy = currentUser.AccountName();
        Event(doc.Id, verified ? StaffDocumentAction.Verified : StaffDocumentAction.Rejected, note, now);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<ServiceResult> RemoveAsync(int documentId, string? reason, CancellationToken ct = default)
    {
        var doc = await db.StaffDocuments.FirstOrDefaultAsync(d => d.Id == documentId, ct);
        if (doc is null || !doc.IsCurrent()) return ServiceResult.Fail("", "This document is no longer current.");
        if (!(await RightsAsync(doc.StaffMemberId, ct)).Remove) throw new HrAccessDeniedException();
        reason = Clean(reason);
        if (reason is null) return ServiceResult.Fail("Reason", "Give the reason for removing the document.");
        if (reason.Length > StaffDocument.NotesMaxLength) return ServiceResult.Fail("Reason", $"At most {StaffDocument.NotesMaxLength} characters.");

        var now = _time.UtcNow;
        doc.RemovedAt = now;
        doc.RemovedBy = currentUser.AccountName();
        doc.RemoveReason = reason;
        Event(doc.Id, StaffDocumentAction.Removed, reason, now);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<StaffDocumentFile?> OpenAsync(int documentId, bool download, CancellationToken ct = default)
    {
        var d = await db.StaffDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == documentId, ct);
        if (d is null || !(await RightsAsync(d.StaffMemberId, ct)).View) return null;
        if (files?.Open(d.StoredName) is not { } stream) return null;
        return new StaffDocumentFile(d.FileName, TaskAttachmentRules.ContentType(d.Extension), !download && TaskAttachmentRules.OpensInBrowser(d.Extension), stream);
    }

    // ------------------------------------------------------------------ categories

    public async Task<IReadOnlyList<StaffDocumentTypeView>> TypesAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        var counts = await db.StaffDocuments.AsNoTracking().Where(d => d.ReplacedById == null && d.RemovedAt == null)
            .GroupBy(d => d.StaffDocumentTypeId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return (await db.StaffDocumentTypes.AsNoTracking().Where(t => !activeOnly || t.IsActive).OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToListAsync(ct))
            .Select(t => new StaffDocumentTypeView(t.Id, t.Name, t.Description, t.IsRequired, t.Audience, t.TracksExpiry, t.SortOrder, t.IsActive,
                counts.GetValueOrDefault(t.Id))).ToList();
    }

    public const string FixedCategoriesMessage = "The document categories are the school's nine approved categories: they can be adjusted but not added to.";

    public async Task<ServiceResult> SaveTypeAsync(StaffDocumentTypeForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(HrPermission.DocumentTypesManage, ct);
        // The categories are the school's nine approved ones: they are adjusted (description, who they apply to, required,
        // expiry), never added, renamed, reordered or retired — every one always appears, in the approved order.
        if (form.Id is not { } typeId) return ServiceResult.Fail("", FixedCategoriesMessage);
        var type = await db.StaffDocumentTypes.FirstOrDefaultAsync(t => t.Id == typeId, ct);
        if (type is null) return ServiceResult.Fail("", "Category not found.");
        var result = new ServiceResult();
        var description = Clean(form.Description);
        if (description?.Length > StaffDocumentType.DescriptionMaxLength) result.AddError("Description", $"At most {StaffDocumentType.DescriptionMaxLength} characters.");
        if (!Enum.IsDefined(form.Audience)) result.AddError("Audience", "Choose who the category is for.");
        if (!result.Succeeded) return result;

        type.Description = description;
        type.IsRequired = form.IsRequired;
        type.Audience = form.Audience;
        type.TracksExpiry = form.TracksExpiry;
        type.SortOrder = StaffDocumentTypeSeed.OrderOf(type.Id);
        type.IsActive = true;
        type.UpdatedBy = currentUser.AccountName();
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(type.Id);
    }

    // ------------------------------------------------------------------ helpers

    private ServiceResult ValidateDetails(StaffDocumentForm form, StaffDocumentType type)
    {
        var r = new ServiceResult();
        if (Clean(form.Title)?.Length > StaffDocument.TitleMaxLength) r.AddError("Title", $"At most {StaffDocument.TitleMaxLength} characters.");
        if (Clean(form.DocumentNumber)?.Length > StaffDocument.NumberMaxLength) r.AddError("DocumentNumber", $"At most {StaffDocument.NumberMaxLength} characters.");
        if (Clean(form.Notes)?.Length > StaffDocument.NotesMaxLength) r.AddError("Notes", $"At most {StaffDocument.NotesMaxLength} characters.");
        if (form.IssueDate is { } issue && issue > _time.Today) r.AddError("IssueDate", "The issue date cannot be in the future.");
        if (type.TracksExpiry && form.ExpiryDate is { } exp && form.IssueDate is { } iss && exp < iss) r.AddError("ExpiryDate", "The expiry date must be on or after the issue date.");
        return r;
    }

    private void Event(int documentId, StaffDocumentAction action, string? note, DateTime at) =>
        db.StaffDocumentEvents.Add(new StaffDocumentEvent
        {
            StaffDocumentId = documentId,
            Action = action,
            Note = note?.Length > StaffDocumentEvent.NoteMaxLength ? note[..StaffDocumentEvent.NoteMaxLength] : note,
            Actor = currentUser.AccountName(),
            ActorStaffId = currentUser.StaffId,
            At = at,
        });

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static StaffDocumentView View(StaffDocument d, DateOnly today) => new(d.Id, d.StaffMemberId, d.StaffDocumentTypeId, d.Type.Name, d.Title,
        d.DocumentNumber, d.IssueDate, d.ExpiryDate, d.Notes, d.Status, d.StatusNote, d.StatusAt, d.StatusBy, d.FileName, d.Extension, d.SizeBytes,
        d.UploadedAt, d.UploadedBy, d.ReplacedById, d.RemovedAt, d.RemovedBy, d.RemoveReason,
        d.ReplacedById is null && d.RemovedAt is null ? StaffDocumentRules.ExpiryOf(d.ExpiryDate, today) : DocumentExpiry.None);
}

internal static class StaffDocumentExtensions
{
    public static bool IsCurrent(this StaffDocument d) => d.ReplacedById is null && d.RemovedAt is null;
}
