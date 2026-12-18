using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed record DuplicateRow(int Id, int AId, string AName, int BId, string BName, int Score, IReadOnlyList<string> Reasons, DuplicateProposalStatus Status,
    DateTime DetectedAt, DateTime? ReviewedAt, string? ReviewedBy, int? SurvivorId);

public sealed class DuplicateListPage
{
    public required DuplicateProposalStatus Status { get; init; }
    public required PagedResult<DuplicateRow> Rows { get; init; }
    public required IReadOnlyDictionary<DuplicateProposalStatus, int> Counts { get; init; }
    public required bool CanDetect { get; init; }
}

/// <summary>One compared field: both values, whether they differ, and whether the reviewer may choose (restricted values need the permission).</summary>
public sealed record CompareField(string Key, string Label, string? A, string? B, bool Differs, bool Restricted, bool CanChoose);

public sealed class DuplicateDetail
{
    public required GuardianDuplicateProposal Proposal { get; init; }
    public required Guardian A { get; init; }
    public required Guardian B { get; init; }
    public required IReadOnlyList<MatchReason> Reasons { get; init; }
    public required IReadOnlyList<MatchConflict> Conflicts { get; init; }
    public required IReadOnlyList<CompareField> Fields { get; init; }
    public required IReadOnlyList<GuardianStudentRow> AStudents { get; init; }
    public required IReadOnlyList<GuardianStudentRow> BStudents { get; init; }
    public required IReadOnlyDictionary<string, (int A, int B)> References { get; init; }

    /// <summary>Why the merge cannot run now (empty = it can).</summary>
    public required IReadOnlyList<string> Blockers { get; init; }
    public required bool CanReview { get; init; }
    public required bool CanMerge { get; init; }
    public string ProposalVersion => SaVersion.Encode(Proposal.RowVersion);
    public string AVersion => SaVersion.Encode(A.RowVersion);
    public string BVersion => SaVersion.Encode(B.RowVersion);
}

public sealed class MergeForm
{
    public int ProposalId { get; set; }
    public int SurvivorId { get; set; }
    public string? Note { get; set; }
    public string? ProposalVersion { get; set; }
    public string? AVersion { get; set; }
    public string? BVersion { get; set; }

    /// <summary>Field key → "A" or "B" (unset = keep the survivor's value, or the other's when the survivor's is empty).</summary>
    public Dictionary<string, string> Choices { get; set; } = [];
}

public interface IGuardianDuplicateService
{
    Task<DuplicateListPage> ListAsync(DuplicateProposalStatus status, int page, CancellationToken ct = default);
    Task<DuplicateDetail?> GetAsync(int id, CancellationToken ct = default);
    Task<(int Matches, int Opened)> DetectAsync(CancellationToken ct = default);
    Task<ServiceResult> RejectAsync(int id, string? note, string? version, CancellationToken ct = default);
    Task<ServiceResult> MergeAsync(MergeForm form, CancellationToken ct = default);
    Task<int> OpenForAsync(int guardianId, CancellationToken ct = default);
}

public sealed class GuardianDuplicateService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ICurrentUser user)
    : IGuardianDuplicateService
{
    public const string RecordType = "GuardianDuplicate";
    private const int PageSize = 25;

    /// <summary>Test hook: runs after each merge step inside the transaction (a throw proves the rollback).</summary>
    public Func<string, Task>? AfterMergeStep { get; set; }

    private static readonly (string Key, string Label, bool Restricted)[] Fields =
    [
        ("FullName", "Full name", false), ("FullNameAr", "Arabic name", false), ("Phone", "Phone", false), ("Phone2", "Second phone", false),
        ("Email", "E-mail", false), ("NationalId", "National ID", true), ("PassportNumber", "Passport", true), ("Occupation", "Occupation", false),
        ("Address", "Address", false),
    ];

    private static string? Get(Guardian g, string key) => key switch
    {
        "FullName" => g.FullName, "FullNameAr" => g.FullNameAr, "Phone" => g.Phone, "Phone2" => g.Phone2, "Email" => g.Email,
        "NationalId" => g.NationalId, "PassportNumber" => g.PassportNumber, "Occupation" => g.Occupation, "Address" => g.Address, _ => null,
    };

    private static void Set(Guardian g, string key, string? v)
    {
        switch (key)
        {
            case "FullName": if (!string.IsNullOrWhiteSpace(v)) g.FullName = v; break;
            case "FullNameAr": g.FullNameAr = v; break;
            case "Phone": if (!string.IsNullOrWhiteSpace(v)) { g.Phone = v; g.NormalizedPhone = SaText.Digits(v); } break;
            case "Phone2": g.Phone2 = v; break;
            case "Email": g.Email = v; break;
            case "NationalId": g.NationalId = v; break;
            case "PassportNumber": g.PassportNumber = v; break;
            case "Occupation": g.Occupation = v; break;
            case "Address": g.Address = v; break;
        }
    }

    private static async Task<List<GuardianMatchInput>> InputsAsync(SchoolDbContext db, IQueryable<Guardian> q, CancellationToken ct) =>
        (await q.AsNoTracking().Where(g => g.ArchivedAt == null && g.MergedIntoGuardianId == null)
            .Select(g => new { g.Id, g.FullName, g.FullNameAr, g.Phone, g.Phone2, g.Email, g.NationalId, g.PassportNumber, g.Address,
                Students = g.Students.Where(l => l.EndedAt == null).Select(l => l.StudentId).ToList() })
            .ToListAsync(ct))
        .Select(g => new GuardianMatchInput(g.Id, g.FullName, g.FullNameAr, g.Phone, g.Phone2, g.Email, g.NationalId, g.PassportNumber, g.Address, g.Students.ToHashSet()))
        .ToList();

    /// <summary>Opens a proposal unless one is pending, or the pair was reviewed and neither record changed since.</summary>
    private async Task<bool> TryOpenAsync(GuardianMatch m, CancellationToken ct)
    {
        if (db.GuardianDuplicateProposals.Local.Any(x => x.GuardianAId == m.AId && x.GuardianBId == m.BId && x.Status == DuplicateProposalStatus.Pending)) return false;
        var history = await db.GuardianDuplicateProposals.AsNoTracking().Where(x => x.GuardianAId == m.AId && x.GuardianBId == m.BId).ToListAsync(ct);
        if (history.Any(h => h.Status == DuplicateProposalStatus.Pending)) return false;
        var lastReview = history.Where(h => h.ReviewedAt is not null).Select(h => h.ReviewedAt!.Value).DefaultIfEmpty().Max();
        if (lastReview != default && !await db.Guardians.AnyAsync(g => (g.Id == m.AId || g.Id == m.BId) && g.UpdatedAt > lastReview, ct)) return false;
        var reasons = m.ReasonCodes;
        db.GuardianDuplicateProposals.Add(new GuardianDuplicateProposal
        {
            GuardianAId = m.AId, GuardianBId = m.BId, Reasons = reasons.Length <= GuardianDuplicateProposal.ReasonsMaxLength ? reasons : reasons[..GuardianDuplicateProposal.ReasonsMaxLength],
            Score = m.Score, Status = DuplicateProposalStatus.Pending, DetectedAt = SchoolTime.Current.UtcNow, DetectedBy = user.AccountName(),
        });
        return true;
    }

    /// <summary>Checks one record against all others (after a guardian is saved). Opens proposals only; never merges.</summary>
    public async Task<int> OpenForAsync(int guardianId, CancellationToken ct = default)
    {
        var all = await InputsAsync(db, db.Guardians, ct);
        var self = all.FirstOrDefault(g => g.Id == guardianId);
        if (self is null) return 0;
        var opened = 0;
        foreach (var other in all.Where(o => o.Id != guardianId))
            if (GuardianMatching.Compare(self, other) is { } m && await TryOpenAsync(m, ct)) opened++;
        if (opened > 0)
        {
            activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, guardianId, "Possible duplicate found", $"{opened} record(s) to review in Duplicate review.");
            await db.SaveChangesAsync(ct);
        }
        return opened;
    }

    public async Task<(int Matches, int Opened)> DetectAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DuplicatesReview, ct);
        var matches = GuardianMatching.FindAll(await InputsAsync(db, db.Guardians, ct));
        var opened = 0;
        foreach (var m in matches)
            if (await TryOpenAsync(m, ct)) opened++;
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, "Detection run", $"{matches.Count} matching pairs; {opened} new proposals opened for review.");
        await db.SaveChangesAsync(ct);
        return (matches.Count, opened);
    }

    /// <summary>Proposals whose two records are both linked (now or before) only to students in reach; whole school sees all.</summary>
    private async Task<IQueryable<GuardianDuplicateProposal>> ReachableAsync(StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        if (reach.All) return db.GuardianDuplicateProposals;
        var classes = reach.ClassIds.ToList();
        return db.GuardianDuplicateProposals.Where(p =>
            !db.StudentGuardians.Any(l => (l.GuardianId == p.GuardianAId || l.GuardianId == p.GuardianBId) && !classes.Contains(l.Student.SchoolClassId))
            && db.StudentGuardians.Any(l => l.GuardianId == p.GuardianAId) && db.StudentGuardians.Any(l => l.GuardianId == p.GuardianBId));
    }

    private static IReadOnlyList<string> ReasonTexts(string codes) =>
        codes.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(c => GuardianMatching.Texts.GetValueOrDefault(c, c)).ToList();

    public async Task<DuplicateListPage> ListAsync(DuplicateProposalStatus status, int page, CancellationToken ct = default)
    {
        var q = (await ReachableAsync(StudentAffairsPermission.DuplicatesReview, ct)).AsNoTracking();
        var counts = (await q.GroupBy(p => p.Status).Select(g => new { g.Key, C = g.Count() }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.C);
        foreach (var s in Enum.GetValues<DuplicateProposalStatus>()) counts.TryAdd(s, 0);
        if (!Enum.IsDefined(status)) status = DuplicateProposalStatus.Pending;
        var filtered = q.Where(p => p.Status == status);
        var total = counts[status];
        page = Paging.ClampPage(page, total, PageSize);
        var rows = await (status == DuplicateProposalStatus.Pending ? filtered.OrderByDescending(p => p.Score).ThenBy(p => p.Id) : filtered.OrderByDescending(p => p.ReviewedAt))
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(p => new { p.Id, p.GuardianAId, A = p.GuardianA.FullName, p.GuardianBId, B = p.GuardianB.FullName, p.Score, p.Reasons, p.Status, p.DetectedAt, p.ReviewedAt, p.ReviewedBy, p.SurvivorGuardianId })
            .ToListAsync(ct);
        return new DuplicateListPage
        {
            Status = status, Counts = counts, CanDetect = true,
            Rows = new PagedResult<DuplicateRow>
            {
                Items = rows.Select(r => new DuplicateRow(r.Id, r.GuardianAId, r.A, r.GuardianBId, r.B, r.Score, ReasonTexts(r.Reasons), r.Status, r.DetectedAt, r.ReviewedAt, r.ReviewedBy, r.SurvivorGuardianId)).ToList(),
                TotalCount = total, Page = page, PageSize = PageSize,
            },
        };
    }

    private async Task<IReadOnlyList<GuardianStudentRow>> StudentsOfAsync(int guardianId, CancellationToken ct) =>
        await db.StudentGuardians.AsNoTracking().Where(l => l.GuardianId == guardianId).OrderBy(l => l.EndedAt != null).ThenBy(l => l.Student.FullName)
            .Select(l => new GuardianStudentRow(l.Id, l.StudentId, l.Student.FullName, l.Student.SchoolClass.Name, l.Student.Status, l.Relationship, l.RelationshipOther,
                l.IsPrimary, l.CanPickUp, l.PickupRestricted, l.IsEmergencyContact, l.EndedAt != null)).ToListAsync(ct);

    /// <summary>Students linked (currently) to both records: merging would give them two links to one person.</summary>
    private async Task<List<string>> SharedActiveStudentsAsync(int aId, int bId, CancellationToken ct) =>
        await db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null && l.GuardianId == aId)
            .Where(l => db.StudentGuardians.Any(o => o.EndedAt == null && o.GuardianId == bId && o.StudentId == l.StudentId))
            .Select(l => l.Student.FullName).ToListAsync(ct);

    private async Task<List<string>> BlockersAsync(GuardianDuplicateProposal p, Guardian a, Guardian b, CancellationToken ct)
    {
        var list = new List<string>();
        if (p.Status != DuplicateProposalStatus.Pending) list.Add("This proposal has already been reviewed.");
        if (a.ArchivedAt is not null || b.ArchivedAt is not null) list.Add("One of the records is archived or already merged.");
        var shared = await SharedActiveStudentsAsync(a.Id, b.Id, ct);
        if (shared.Count > 0) list.Add($"Both records are linked to {string.Join(", ", shared)}. End one of those links first, then merge.");
        var nidA = GuardianMatching.IdClean(a.NationalId);
        var nidB = GuardianMatching.IdClean(b.NationalId);
        if (nidA is not null && nidB is not null && nidA != nidB) list.Add("The records have different national ID numbers. Correct the wrong one first if they are the same person.");
        var ppA = GuardianMatching.IdClean(a.PassportNumber);
        var ppB = GuardianMatching.IdClean(b.PassportNumber);
        if (ppA is not null && ppB is not null && ppA != ppB) list.Add("The records have different passport numbers.");
        return list;
    }

    public async Task<DuplicateDetail?> GetAsync(int id, CancellationToken ct = default)
    {
        var p = await (await ReachableAsync(StudentAffairsPermission.DuplicatesReview, ct)).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;
        var a = await db.Guardians.AsNoTracking().FirstAsync(g => g.Id == p.GuardianAId, ct);
        var b = await db.Guardians.AsNoTracking().FirstAsync(g => g.Id == p.GuardianBId, ct);
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        var inputs = await InputsAsync(db, db.Guardians.IgnoreQueryFilters().Where(g => g.Id == a.Id || g.Id == b.Id), ct);
        // Archived records are not matching inputs any more: the stored reasons are shown then.
        var match = inputs.Count == 2 ? GuardianMatching.Compare(inputs[0], inputs[1]) : null;
        var reasons = match?.Reasons ?? p.Reasons.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(c => new MatchReason(c, GuardianMatching.Texts.GetValueOrDefault(c, c), 0)).ToList();
        var fields = Fields.Select(f =>
        {
            var va = Get(a, f.Key);
            var vb = Get(b, f.Key);
            var differs = !string.Equals((va ?? "").Trim(), (vb ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
            if (f.Restricted && !restricted) { va = va is null ? null : SaLabels.Masked(va); vb = vb is null ? null : SaLabels.Masked(vb); }
            return new CompareField(f.Key, f.Label, va, vb, differs, f.Restricted, differs && (!f.Restricted || restricted));
        }).ToList();
        var refs = await CountReferencesAsync(a.Id, b.Id, ct);
        return new DuplicateDetail
        {
            Proposal = p, A = a, B = b, Reasons = reasons, Conflicts = match?.Conflicts ?? [], Fields = fields,
            AStudents = await StudentsOfAsync(a.Id, ct), BStudents = await StudentsOfAsync(b.Id, ct), References = refs,
            Blockers = await BlockersAsync(p, a, b, ct),
            CanReview = p.Status == DuplicateProposalStatus.Pending,
            CanMerge = p.Status == DuplicateProposalStatus.Pending && await access.HasAsync(StudentAffairsPermission.GuardiansMerge, ct),
        };
    }

    public async Task<ServiceResult> RejectAsync(int id, string? note, string? version, CancellationToken ct = default)
    {
        var p = await (await ReachableAsync(StudentAffairsPermission.DuplicatesReview, ct)).Include(x => x.GuardianA).Include(x => x.GuardianB).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return ServiceResult.Fail("", "This proposal no longer exists.");
        if (p.Status != DuplicateProposalStatus.Pending) return ServiceResult.Fail("", "This proposal has already been reviewed.");
        note = SaText.Clean(note, GuardianDuplicateProposal.NoteMaxLength);
        if (note is null) return ServiceResult.Fail("note", "Say why these are different people (it stays in the history).");
        if (!SaVersion.Expect(db, p, x => x.RowVersion, version)) return ServiceResult.Fail("", SaVersion.StaleMessage);
        p.Status = DuplicateProposalStatus.Rejected;
        p.ReviewedAt = SchoolTime.Current.UtcNow;
        p.ReviewedBy = user.AccountName();
        p.ReviewNote = note;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", SaVersion.StaleMessage); }
        activity.Add(ErpModule.StudentAffairs, RecordType, p.Id, "Rejected", $"#{p.GuardianAId} {p.GuardianA.FullName} and #{p.GuardianBId} {p.GuardianB.FullName} are different people: {note}");
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, p.GuardianAId, "Duplicate proposal rejected", $"Not the same person as #{p.GuardianBId}.");
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, p.GuardianBId, "Duplicate proposal rejected", $"Not the same person as #{p.GuardianAId}.");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(p.Id);
    }

    public async Task<ServiceResult> MergeAsync(MergeForm form, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.GuardiansMerge, ct);
        var restricted = await access.HasAsync(StudentAffairsPermission.RestrictedView, ct);
        var actor = user.AccountName();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var p = await (await ReachableAsync(StudentAffairsPermission.DuplicatesReview, ct)).FirstOrDefaultAsync(x => x.Id == form.ProposalId, ct);
        if (p is null) return ServiceResult.Fail("", "This proposal no longer exists.");
        if (p.Status != DuplicateProposalStatus.Pending) return ServiceResult.Fail("", "This proposal has already been reviewed.");
        if (form.SurvivorId != p.GuardianAId && form.SurvivorId != p.GuardianBId) return ServiceResult.Fail(nameof(form.SurvivorId), "Choose which record to keep.");
        var a = await db.Guardians.FirstAsync(g => g.Id == p.GuardianAId, ct);
        var b = await db.Guardians.FirstAsync(g => g.Id == p.GuardianBId, ct);
        if (!SaVersion.Expect(db, p, x => x.RowVersion, form.ProposalVersion) || !SaVersion.Expect(db, a, x => x.RowVersion, form.AVersion)
            || !SaVersion.Expect(db, b, x => x.RowVersion, form.BVersion))
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        var blockers = await BlockersAsync(p, a, b, ct);
        if (blockers.Count > 0) return ServiceResult.Fail("", blockers[0]);

        var survivor = form.SurvivorId == a.Id ? a : b;
        var absorbed = survivor == a ? b : a;
        var chosen = new Dictionary<string, string>();
        foreach (var (key, _, isRestricted) in Fields)
        {
            var fromSurvivor = Get(survivor, key);
            var fromOther = Get(absorbed, key);
            var pick = isRestricted && !restricted ? null : form.Choices.GetValueOrDefault(key);
            var value = pick switch
            {
                "A" => Get(a, key),
                "B" => Get(b, key),
                _ => string.IsNullOrWhiteSpace(fromSurvivor) ? fromOther : fromSurvivor,
            };
            chosen[key] = value == fromSurvivor ? "kept" : $"from #{absorbed.Id}";
            Set(survivor, key, value);
        }
        if (!string.IsNullOrWhiteSpace(absorbed.Notes))
            survivor.Notes = SaText.Clean($"{survivor.Notes}\n[From merged record #{absorbed.Id}] {absorbed.Notes}".Trim(), Guardian.NotesMaxLength);
        survivor.UpdatedBy = actor;
        var before = await CountReferencesAsync(survivor.Id, absorbed.Id, ct);
        await Step("fields");

        // Every reference moves, ended links and closed requests included, so the history follows the person.
        var links = await db.StudentGuardians.Where(l => l.GuardianId == absorbed.Id).ToListAsync(ct);
        foreach (var l in links) l.GuardianId = survivor.Id;
        await db.SaveChangesAsync(ct);
        await Step("links");
        var evidence = await db.LegalEvidence.Where(e => e.GuardianId == absorbed.Id).ToListAsync(ct);
        foreach (var e in evidence) e.GuardianId = survivor.Id;
        var withdrawals = await db.StudentWithdrawals.Where(w => w.RequestedByGuardianId == absorbed.Id).ToListAsync(ct);
        foreach (var w in withdrawals) w.RequestedByGuardianId = survivor.Id;
        var dismissals = await db.DismissalRequests.Where(d => d.RequestedByGuardianId == absorbed.Id || d.PickupGuardianId == absorbed.Id || d.ReleasedToGuardianId == absorbed.Id).ToListAsync(ct);
        foreach (var d in dismissals)
        {
            if (d.RequestedByGuardianId == absorbed.Id) d.RequestedByGuardianId = survivor.Id;
            if (d.PickupGuardianId == absorbed.Id) d.PickupGuardianId = survivor.Id;
            if (d.ReleasedToGuardianId == absorbed.Id) d.ReleasedToGuardianId = survivor.Id;
        }
        var earlier = await db.Guardians.Where(g => g.MergedIntoGuardianId == absorbed.Id).ToListAsync(ct);
        foreach (var g in earlier) g.MergedIntoGuardianId = survivor.Id;
        await db.SaveChangesAsync(ct);
        await Step("references");

        var now = SchoolTime.Current.UtcNow;
        absorbed.ArchivedAt = now;
        absorbed.MergedIntoGuardianId = survivor.Id;
        absorbed.MergedAt = now;
        absorbed.MergedBy = actor;
        absorbed.UpdatedBy = actor;
        p.Status = DuplicateProposalStatus.Merged;
        p.SurvivorGuardianId = survivor.Id;
        p.ReviewedAt = now;
        p.ReviewedBy = actor;
        p.ReviewNote = SaText.Clean(form.Note, GuardianDuplicateProposal.NoteMaxLength);
        var obsolete = await db.GuardianDuplicateProposals.Where(x => x.Id != p.Id && x.Status == DuplicateProposalStatus.Pending
            && (x.GuardianAId == absorbed.Id || x.GuardianBId == absorbed.Id)).ToListAsync(ct);
        foreach (var o in obsolete)
        {
            o.Status = DuplicateProposalStatus.Obsolete;
            o.ReviewedAt = now;
            o.ReviewedBy = actor;
            o.ReviewNote = $"Record #{absorbed.Id} was merged into #{survivor.Id} (proposal #{p.Id}).";
        }
        p.MergeSummaryJson = JsonSerializer.Serialize(new
        {
            survivor = survivor.Id, absorbed = absorbed.Id, fields = chosen, links = links.Select(l => l.Id), evidence = evidence.Select(e => e.Id),
            withdrawals = withdrawals.Select(w => w.Id), dismissals = dismissals.Select(d => d.Id), earlierMerges = earlier.Select(g => g.Id),
            obsoleteProposals = obsolete.Select(o => o.Id),
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("", SaVersion.StaleMessage);
        }
        await Step("archive");

        // Checked before commit: nothing may still point at the absorbed record and nothing may be lost.
        var after = await CountReferencesAsync(survivor.Id, absorbed.Id, ct);
        foreach (var (table, counts) in after)
        {
            if (counts.B != 0) throw new InvalidOperationException($"Merge check failed: {table} still references record #{absorbed.Id}.");
            if (counts.A != before[table].A + before[table].B) throw new InvalidOperationException($"Merge check failed: {table} count changed.");
        }
        if (await db.StudentGuardians.Where(l => l.EndedAt == null && l.GuardianId == survivor.Id).GroupBy(l => l.StudentId).AnyAsync(g => g.Count() > 1, ct))
            throw new InvalidOperationException("Merge check failed: a student would have two current links to one person.");

        activity.Add(ErpModule.StudentAffairs, RecordType, p.Id, "Merge approved",
            $"#{absorbed.Id} {absorbed.FullName} merged into #{survivor.Id} {survivor.FullName}: {links.Count} links, {evidence.Count} evidence, {withdrawals.Count} withdrawal and {dismissals.Count} dismissal records moved.");
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, survivor.Id, "Merged",
            $"Absorbed record #{absorbed.Id} (proposal #{p.Id}). Fields: {string.Join(", ", chosen.Where(c => c.Value != "kept").Select(c => $"{c.Key} {c.Value}").DefaultIfEmpty("all kept"))}.");
        activity.Add(ErpModule.StudentAffairs, GuardianService.RecordType, absorbed.Id, "Merged into", $"Archived; now part of record #{survivor.Id} (proposal #{p.Id}).");
        foreach (var studentId in links.Select(l => l.StudentId).Distinct())
            activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, studentId, "Guardian records merged", $"#{absorbed.Id} {absorbed.FullName} is now #{survivor.Id} {survivor.FullName}.");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(survivor.Id);

        async Task Step(string name)
        {
            if (AfterMergeStep is { } hook) await hook(name);
        }
    }

    /// <summary>References to each record, per table (A = first id, B = second id).</summary>
    public async Task<Dictionary<string, (int A, int B)>> CountReferencesAsync(int aId, int bId, CancellationToken ct = default)
    {
        async Task<(int, int)> C(IQueryable<int> ids) => (await ids.CountAsync(x => x == aId, ct), await ids.CountAsync(x => x == bId, ct));
        return new()
        {
            ["Student links"] = await C(db.StudentGuardians.Select(l => l.GuardianId)),
            ["Legal evidence"] = await C(db.LegalEvidence.Select(e => e.GuardianId)),
            ["Withdrawal requests"] = await C(db.StudentWithdrawals.Where(w => w.RequestedByGuardianId != null).Select(w => w.RequestedByGuardianId!.Value)),
            ["Dismissal requests"] = await C(db.DismissalRequests.Where(d => d.RequestedByGuardianId != null).Select(d => d.RequestedByGuardianId!.Value)),
            ["Dismissal pickups"] = await C(db.DismissalRequests.Where(d => d.PickupGuardianId != null).Select(d => d.PickupGuardianId!.Value)),
            ["Dismissal releases"] = await C(db.DismissalRequests.Where(d => d.ReleasedToGuardianId != null).Select(d => d.ReleasedToGuardianId!.Value)),
        };
    }
}
