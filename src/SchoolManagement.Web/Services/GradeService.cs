using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services;

/// <summary>
/// A grade of the school structure with its stored state. <see cref="IsActive"/> comes from <see cref="SchoolGrade"/>; a
/// grade without a stored row is active (the structure grades all have rows; G11 and G12 are seeded inactive).
/// </summary>
public sealed record GradeState(ClassStages.Stage Stage, ClassStages.Group Group, ClassGrade Grade, bool IsActive, DateTime? ActivatedAt, string? ActivatedBy)
{
    public string Key => Grade.Key;
    public string Title => Grade.Title;
    public string Href => $"/classes/grades/{Grade.Slug}";
    public string ActivateHref => $"{Href}/activate";

    /// <summary>
    /// Opened by the school rather than present from the start: locked now, or activated by someone. These grades show on
    /// the dashboard chart even without classes, and their stage page links each grade to its own page.
    /// </summary>
    public bool IsManaged => !IsActive || ActivatedAt is not null;
}

public enum GradeActivation
{
    Activated,
    AlreadyActive,
    NotFound,
}

public interface IGradeService
{
    /// <summary>Every grade of the school structure, in school order, with its state.</summary>
    Task<IReadOnlyList<GradeState>> ListAsync(CancellationToken ct = default);

    /// <summary>A grade by its slug or key (g11, G11); null when it is not a grade of the school structure.</summary>
    Task<GradeState?> FindAsync(string? slug, CancellationToken ct = default);

    /// <summary>
    /// Opens a grade for classes. One conditional UPDATE, so a repeated or concurrent request activates it once and records
    /// one activation; an active grade is left as it is. No class is created. The caller checks the permission.
    /// </summary>
    Task<GradeActivation> ActivateAsync(string? slug, CancellationToken ct = default);
}

public sealed class GradeService(SchoolDbContext db, ICurrentUser user, ILogger<GradeService> logger) : IGradeService
{
    public async Task<IReadOnlyList<GradeState>> ListAsync(CancellationToken ct = default)
    {
        var rows = await db.SchoolGrades.AsNoTracking().ToDictionaryAsync(g => g.Code, StringComparer.OrdinalIgnoreCase, ct);
        return ClassStages.Grades.Select(x => rows.TryGetValue(x.Grade.Key, out var r)
            ? new GradeState(x.Stage, x.Group, x.Grade, r.IsActive, r.ActivatedAt, r.ActivatedBy)
            : new GradeState(x.Stage, x.Group, x.Grade, true, null, null)).ToList();
    }

    public async Task<GradeState?> FindAsync(string? slug, CancellationToken ct = default)
    {
        if (ClassStages.FindGrade(slug) is not { } found) return null;
        return (await ListAsync(ct)).First(g => g.Grade == found.Grade);
    }

    public async Task<GradeActivation> ActivateAsync(string? slug, CancellationToken ct = default)
    {
        if (ClassStages.FindGrade(slug) is not { } found) return GradeActivation.NotFound;
        var key = found.Grade.Key;
        var now = DateTime.UtcNow;
        var actor = Actor();
        var staffId = user.StaffId;
        var changed = await db.SchoolGrades
            .Where(g => g.Code == key && !g.IsActive)
            .ExecuteUpdateAsync(u => u
                .SetProperty(g => g.IsActive, true)
                .SetProperty(g => g.ActivatedAt, now)
                .SetProperty(g => g.ActivatedBy, actor)
                .SetProperty(g => g.ActivatedByStaffId, staffId)
                .SetProperty(g => g.UpdatedAt, now), ct);
        if (changed == 0) return GradeActivation.AlreadyActive;
        logger.LogInformation("Grade {Grade} was activated by {Actor} (staff {StaffId}).", key, actor, staffId);
        return GradeActivation.Activated;
    }

    private string Actor()
    {
        var name = user.Name ?? user.AccountUserName ?? (user.IsSuperAdmin ? "Super Admin" : "Unknown");
        return name.Length > SchoolGrade.ActorMaxLength ? name[..SchoolGrade.ActorMaxLength] : name;
    }

    /// <summary>The grade of a class name when that grade is not active (no class may be created or renamed into it); else null.</summary>
    public static async Task<ClassGrade?> LockedGradeOfAsync(SchoolDbContext db, string? className, CancellationToken ct)
    {
        if (ClassStages.GradeOf(className) is not { } grade || ClassStages.FindGrade(grade.Key) is null) return null;
        var key = grade.Key;
        return await db.SchoolGrades.AsNoTracking().AnyAsync(g => g.Code == key && !g.IsActive, ct) ? grade : null;
    }

    /// <summary>The keys of the grades that are not active (G11, G12 until activated).</summary>
    public static async Task<IReadOnlySet<string>> LockedKeysAsync(SchoolDbContext db, CancellationToken ct) =>
        (await db.SchoolGrades.AsNoTracking().Where(g => !g.IsActive).Select(g => g.Code).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Why a class cannot be created in (or renamed into) a locked grade.</summary>
    public static string LockedMessage(ClassGrade grade) =>
        $"{grade.Title} is not activated. Open {grade.Title} under Classes → {ClassStages.FindGrade(grade.Key)?.Stage.Title ?? "Classes"} and activate it before adding classes.";
}
