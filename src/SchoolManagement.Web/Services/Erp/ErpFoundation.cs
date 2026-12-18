using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Erp;

// ============================================================================ module access (grants)

/// <summary>
/// What a permission reaches: everything (<see cref="All"/>) or the scope values of the grants that give it (stage slugs,
/// department ids).
/// </summary>
public sealed record ModuleReach(bool All, IReadOnlySet<string> Values)
{
    public static readonly ModuleReach None = new(false, new HashSet<string>());
    public static readonly ModuleReach Everyone = new(true, new HashSet<string>());

    public bool IsEmpty => !All && Values.Count == 0;
    public bool Covers(string? value) => All || (value is not null && Values.Contains(value));
}

/// <summary>
/// The current person's permissions in the administration modules. The Super Admin holds every permission everywhere.
/// Anyone else holds what <see cref="ModuleAccessGrant"/>s give them (by name, by a current position, or by its role type),
/// decided once per request. Nothing is granted by default.
/// </summary>
public interface IModuleAccess
{
    int? StaffId { get; }
    bool IsSuperAdmin { get; }
    Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default);
    Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default);

    /// <summary>Any permission in the module: opens the module (each page still checks its own permission).</summary>
    Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default);
}

public sealed class ModuleAccessDeniedException(string message = ModuleAccess.DeniedMessage) : UnauthorizedAccessException(message);

public sealed class ModuleAccess(SchoolDbContext db, ICurrentUser currentUser) : IModuleAccess
{
    public const string DeniedMessage = "You do not have permission for this. Module permissions are given by the Super Admin on the module's Permissions page.";

    private Dictionary<(ErpModule, int), ModuleReach>? _reach;

    public int? StaffId => currentUser.StaffId;
    public bool IsSuperAdmin => currentUser.IsSuperAdmin;

    public async Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) =>
        currentUser.IsSuperAdmin || (await LoadAsync(ct)).ContainsKey((module, permission));

    public async Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default)
    {
        if (currentUser.IsSuperAdmin) return ModuleReach.Everyone;
        return (await LoadAsync(ct)).TryGetValue((module, permission), out var r) ? r : ModuleReach.None;
    }

    public async Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) =>
        currentUser.IsSuperAdmin || (await LoadAsync(ct)).Keys.Any(k => k.Item1 == module);

    private async Task<Dictionary<(ErpModule, int), ModuleReach>> LoadAsync(CancellationToken ct)
    {
        if (_reach is not null) return _reach;
        if (currentUser.StaffId is not { } me) return _reach = [];
        var grants = await ModuleGrantResolver.GrantsOfAsync(db, me, ct);
        return _reach = ModuleGrantResolver.Reach(grants);
    }
}

/// <summary>Turns grants into what a person holds (shared by <see cref="ModuleAccess"/> and the Permissions pages).</summary>
public static class ModuleGrantResolver
{
    /// <summary>Active grants that apply to the staff member: by name, by a current position, or by that position's role type.</summary>
    public static async Task<List<ModuleAccessGrant>> GrantsOfAsync(SchoolDbContext db, int staffId, CancellationToken ct, ErpModule? module = null)
    {
        var positions = await db.StaffPositionAssignments.AsNoTracking()
            .Where(a => a.StaffMemberId == staffId && a.IsCurrent)
            .Select(a => new { a.StaffPositionId, a.Position.RoleType }).ToListAsync(ct);
        var positionIds = positions.Select(p => p.StaffPositionId).Distinct().ToList();
        var roleTypes = positions.Select(p => (LeadershipRoleType?)p.RoleType).Distinct().ToList();
        var query = db.ModuleAccessGrants.AsNoTracking().Where(g => g.RevokedAt == null && (
            (g.GranteeKind == HrGranteeKind.StaffMember && g.StaffMemberId == staffId)
            || (g.GranteeKind == HrGranteeKind.Position && g.StaffPositionId != null && positionIds.Contains(g.StaffPositionId.Value))
            || (g.GranteeKind == HrGranteeKind.RoleType && roleTypes.Contains(g.RoleType))));
        if (module is { } m) query = query.Where(g => g.Module == m);
        return await query.ToListAsync(ct);
    }

    public static Dictionary<(ErpModule, int), ModuleReach> Reach(IEnumerable<ModuleAccessGrant> grants)
    {
        var result = new Dictionary<(ErpModule, int), ModuleReach>();
        foreach (var byPermission in grants.GroupBy(g => (g.Module, g.Permission)))
        {
            result[byPermission.Key] = byPermission.Any(g => g.Scope == ModuleGrantScope.WholeSchool)
                ? ModuleReach.Everyone
                : new ModuleReach(false, byPermission.Where(g => g.ScopeValue is not null).Select(g => g.ScopeValue!).ToHashSet());
        }
        return result;
    }
}

/// <summary>Every permission, for trusted code outside a user's request (direct service calls in the test suite).</summary>
public sealed class TrustedModuleAccess(int? staffId = null) : IModuleAccess
{
    public static readonly TrustedModuleAccess Instance = new();
    public int? StaffId => staffId;
    public bool IsSuperAdmin => true;
    public Task<bool> HasAsync(ErpModule module, int permission, CancellationToken ct = default) => Task.FromResult(true);
    public Task<ModuleReach> ReachAsync(ErpModule module, int permission, CancellationToken ct = default) => Task.FromResult(ModuleReach.Everyone);
    public Task<bool> AnyAsync(ErpModule module, CancellationToken ct = default) => Task.FromResult(true);
}

// ============================================================================ students in reach (stage scope)

/// <summary>
/// The classes a student-related permission reaches: all, or the classes of the granted school stages (read from the class
/// name by <see cref="ClassStages"/>, like the Classes pages).
/// </summary>
public sealed record StudentReach(bool All, IReadOnlySet<int> ClassIds, IReadOnlySet<string> Stages)
{
    public static readonly StudentReach Everyone = new(true, new HashSet<int>(), new HashSet<string>());
    public static readonly StudentReach None = new(false, new HashSet<int>(), new HashSet<string>());

    public bool IsEmpty => !All && ClassIds.Count == 0 && Stages.Count == 0;
    public bool CoversClass(int classId) => All || ClassIds.Contains(classId);
    public bool CoversGrade(string? gradeCode) => All || (GradeStage.Of(gradeCode) is { } s && Stages.Contains(s));

    /// <summary>Applies the reach to a query by class id (no filter for the whole school).</summary>
    public IQueryable<T> Filter<T>(IQueryable<T> query, Expression<Func<T, int>> classId)
    {
        if (All) return query;
        var ids = ClassIds.ToList();
        var p = classId.Parameters[0];
        var contains = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(int)], Expression.Constant(ids), classId.Body);
        return query.Where(Expression.Lambda<Func<T, bool>>(contains, p));
    }

    public static async Task<StudentReach> FromAsync(SchoolDbContext db, ModuleReach reach, CancellationToken ct)
    {
        if (reach.All) return Everyone;
        if (reach.IsEmpty) return None;
        var classes = await db.Classes.AsNoTracking().Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        var ids = classes.Where(c => ClassStages.Locate(c.Name) is { } loc && reach.Values.Contains(loc.Stage.Slug)).Select(c => c.Id).ToHashSet();
        return new StudentReach(false, ids, reach.Values);
    }
}

/// <summary>Grade codes ("PREK", "KG1", "G7") used by admissions and their school stage.</summary>
public static class GradeStage
{
    /// <summary>Every grade code a family can apply for, in school order, with its label.</summary>
    public static IReadOnlyList<(string Code, string Label)> Options()
    {
        var list = new List<(string, string)>();
        foreach (var stage in ClassStages.All)
            foreach (var group in stage.Groups)
            {
                var max = group.MaxGrade ?? 12;
                for (var n = group.MinGrade; n <= max; n++)
                {
                    var grade = new ClassGrade(group.Code, n);
                    list.Add((CodeOf(grade), grade.Label));
                }
            }
        return list;
    }

    public static string CodeOf(ClassGrade grade) => grade.Code == ClassStages.PreKCode ? ClassStages.PreKCode : $"{grade.Code}{grade.Number}";

    public static ClassGrade? Parse(string? code)
    {
        var c = (code ?? "").Trim().ToUpperInvariant();
        if (c == ClassStages.PreKCode) return new ClassGrade(ClassStages.PreKCode, 0);
        if (c.StartsWith("KG", StringComparison.Ordinal) && int.TryParse(c[2..], out var kg)) return new ClassGrade("KG", kg);
        if (c.StartsWith('G') && int.TryParse(c[1..], out var g)) return new ClassGrade("G", g);
        return null;
    }

    public static string Label(string? code) => Parse(code) is { } g ? g.Label : code ?? "";

    /// <summary>The stage slug (kg, elementary, middle, high) of a grade code; null when no stage holds it.</summary>
    public static string? Of(string? code)
    {
        if (Parse(code) is not { } grade) return null;
        foreach (var s in ClassStages.All)
            foreach (var g in s.Groups)
                if (g.Contains(grade)) return s.Slug;
        return null;
    }

    /// <summary>The grade code of a class ("G7A" → "G7"); null for names outside the class formats.</summary>
    public static string? OfClass(string? className) => ClassStages.GradeOf(className) is { } g ? CodeOf(g) : null;
}

// ============================================================================ serial numbers

/// <summary>Gap-free document numbers ("ADM-2026-0001"). Call inside the transaction that saves the document.</summary>
public interface ISerialNumberService
{
    Task<string> NextAsync(string series, int year, CancellationToken ct = default);
}

public sealed class SerialNumberService(SchoolDbContext db) : ISerialNumberService
{
    public async Task<string> NextAsync(string series, int year, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(series) || series.Length > SerialCounter.SeriesMaxLength) throw new ArgumentException("Invalid series.", nameof(series));
        // MERGE under HOLDLOCK: one counter row per series and year, incremented atomically; rolled back with the caller.
        var value = (await db.Database.SqlQueryRaw<int>(
            """
            MERGE [SerialCounters] WITH (HOLDLOCK) AS t
            USING (SELECT {0} AS [SeriesKey], {1} AS [Year]) AS s ON t.[SeriesKey] = s.[SeriesKey] AND t.[Year] = s.[Year]
            WHEN MATCHED THEN UPDATE SET [NextValue] = t.[NextValue] + 1
            WHEN NOT MATCHED THEN INSERT ([SeriesKey], [Year], [NextValue]) VALUES ({0}, {1}, 2)
            OUTPUT ISNULL(deleted.[NextValue], 1) AS [Value];
            """, series, year).ToListAsync(ct)).Single();
        return $"{series}-{year}-{value:0000}";
    }
}

// ============================================================================ activity timeline

public sealed record ModuleActivityRow(long Id, string RecordType, int RecordId, string Action, string? Summary, string? Actor, DateTime At)
{
    /// <summary>School-local time of the event.</summary>
    public DateTime LocalAt => SchoolTime.Current.ToLocal(At);
}

/// <summary>Writes and reads module record timelines (the module audit trail). Append-only.</summary>
public interface IModuleActivityLog
{
    /// <summary>Adds an event to the context; it is saved with the caller's next SaveChanges.</summary>
    void Add(ErpModule module, string recordType, int recordId, string action, string? summary = null);

    Task<IReadOnlyList<ModuleActivityRow>> TimelineAsync(ErpModule module, string recordType, int recordId, CancellationToken ct = default);
    Task<IReadOnlyList<ModuleActivityRow>> RecentAsync(ErpModule module, int take, CancellationToken ct = default);
}

public sealed class ModuleActivityLog(SchoolDbContext db, ICurrentUser user) : IModuleActivityLog
{
    public void Add(ErpModule module, string recordType, int recordId, string action, string? summary = null) =>
        db.ModuleActivities.Add(new ModuleActivity
        {
            Module = module, RecordType = recordType, RecordId = recordId,
            Action = Cut(action, ModuleActivity.ActionMaxLength)!, Summary = Cut(summary, ModuleActivity.SummaryMaxLength),
            Actor = Cut(user.AccountName(), ModuleActivity.ActorMaxLength), ActorStaffId = user.StaffId, At = SchoolTime.Current.UtcNow,
        });

    public async Task<IReadOnlyList<ModuleActivityRow>> TimelineAsync(ErpModule module, string recordType, int recordId, CancellationToken ct = default) =>
        await db.ModuleActivities.AsNoTracking()
            .Where(a => a.Module == module && a.RecordType == recordType && a.RecordId == recordId)
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id)
            .Select(a => new ModuleActivityRow(a.Id, a.RecordType, a.RecordId, a.Action, a.Summary, a.Actor, a.At)).ToListAsync(ct);

    public async Task<IReadOnlyList<ModuleActivityRow>> RecentAsync(ErpModule module, int take, CancellationToken ct = default) =>
        await db.ModuleActivities.AsNoTracking().Where(a => a.Module == module)
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Take(take)
            .Select(a => new ModuleActivityRow(a.Id, a.RecordType, a.RecordId, a.Action, a.Summary, a.Actor, a.At)).ToListAsync(ct);

    internal static string? Cut(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}

// ============================================================================ sensitive access log

/// <summary>Records who viewed restricted information. Saved immediately (a view has no other write to join).</summary>
public interface ISensitiveAccessLogger
{
    Task RecordAsync(ErpModule module, string recordType, int recordId, string section, CancellationToken ct = default);

    /// <summary>
    /// The same record with what was done, whose information it was, why, and the break-glass session it happened under
    /// (Health &amp; Clinic). Saved immediately like the four-argument form: a caller with its own pending changes saves them
    /// first, or wraps both in one explicit transaction, so recording a view never commits someone else's write.
    /// </summary>
    Task RecordAsync(ErpModule module, string recordType, int recordId, string section, SensitiveAccessAction action,
        int? subjectStudentId, string? reason, int? breakGlassSessionId, CancellationToken ct = default);
}

/// <summary>
/// Batch recording, kept apart from <see cref="ISensitiveAccessLogger"/> so that interface stays exactly as Student Affairs
/// and Phase 1a use it. The same logger implements both.
/// </summary>
public interface ISensitiveAccessBatchLogger
{
    /// <summary>
    /// Several accesses of one rendered view, saved together in one round trip (Health &amp; Clinic staff notices, blueprint
    /// §6.3 rule 8). Refused when the context already holds other unsaved changes, so nothing unrelated is committed (O1). If
    /// the save fails, the rows are taken out of the context again and the exception is rethrown (the caller then shows
    /// nothing that depended on them).
    /// </summary>
    Task RecordManyAsync(ErpModule module, IReadOnlyList<SensitiveAccessEntry> entries, CancellationToken ct = default);
}

/// <summary>One access for <see cref="ISensitiveAccessBatchLogger.RecordManyAsync"/>.</summary>
public sealed record SensitiveAccessEntry(string RecordType, int RecordId, string Section, SensitiveAccessAction Action, int? SubjectStudentId);

/// <summary>The context already holds unsaved changes: recording accesses now would commit them too (O1).</summary>
public sealed class PendingChangesException() : InvalidOperationException("Unsaved changes are pending: the accesses were not recorded.");

public sealed class SensitiveAccessLogger(SchoolDbContext db, ICurrentUser user, IHttpContextAccessor http) : ISensitiveAccessLogger, ISensitiveAccessBatchLogger
{
    public async Task RecordAsync(ErpModule module, string recordType, int recordId, string section, CancellationToken ct = default)
    {
        db.SensitiveAccessLogs.Add(new SensitiveAccessLog
        {
            Module = module, RecordType = recordType, RecordId = recordId,
            Section = ModuleActivityLog.Cut(section, SensitiveAccessLog.SectionMaxLength)!,
            Actor = ModuleActivityLog.Cut(user.AccountName(), SensitiveAccessLog.ActorMaxLength), ActorStaffId = user.StaffId,
            IpAddress = ModuleActivityLog.Cut(http.HttpContext?.Connection.RemoteIpAddress?.ToString(), SensitiveAccessLog.IpMaxLength),
            At = SchoolTime.Current.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task RecordAsync(ErpModule module, string recordType, int recordId, string section, SensitiveAccessAction action,
        int? subjectStudentId, string? reason, int? breakGlassSessionId, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));
        db.SensitiveAccessLogs.Add(new SensitiveAccessLog
        {
            Module = module, RecordType = recordType, RecordId = recordId,
            Section = ModuleActivityLog.Cut(section, SensitiveAccessLog.SectionMaxLength)!,
            Actor = ModuleActivityLog.Cut(user.AccountName(), SensitiveAccessLog.ActorMaxLength), ActorStaffId = user.StaffId,
            IpAddress = ModuleActivityLog.Cut(http.HttpContext?.Connection.RemoteIpAddress?.ToString(), SensitiveAccessLog.IpMaxLength),
            At = SchoolTime.Current.UtcNow,
            Action = action, SubjectStudentId = subjectStudentId,
            Reason = ModuleActivityLog.Cut(string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), SensitiveAccessLog.ReasonMaxLength),
            BreakGlassSessionId = breakGlassSessionId,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task RecordManyAsync(ErpModule module, IReadOnlyList<SensitiveAccessEntry> entries, CancellationToken ct = default)
    {
        if (entries.Count == 0) return;
        if (db.ChangeTracker.HasChanges()) throw new PendingChangesException();
        foreach (var e in entries) if (!Enum.IsDefined(e.Action)) throw new ArgumentOutOfRangeException(nameof(entries));
        var actor = ModuleActivityLog.Cut(user.AccountName(), SensitiveAccessLog.ActorMaxLength);
        var ip = ModuleActivityLog.Cut(http.HttpContext?.Connection.RemoteIpAddress?.ToString(), SensitiveAccessLog.IpMaxLength);
        var at = SchoolTime.Current.UtcNow;
        var rows = entries.Select(e => new SensitiveAccessLog
        {
            Module = module, RecordType = e.RecordType, RecordId = e.RecordId,
            Section = ModuleActivityLog.Cut(e.Section, SensitiveAccessLog.SectionMaxLength)!,
            Actor = actor, ActorStaffId = user.StaffId, IpAddress = ip, At = at, Action = e.Action, SubjectStudentId = e.SubjectStudentId,
        }).ToList();
        db.SensitiveAccessLogs.AddRange(rows);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var row in rows) db.Entry(row).State = EntityState.Detached;
            throw;
        }
    }
}
