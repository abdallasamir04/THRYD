using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services;

namespace SchoolManagement.Web.ViewModels;

/// <summary>
/// Display totals for a set of classes (a stage, a grade, the whole school), worked out from the class rows already loaded
/// for the page. Places, enrolment and free seats count active classes only (inactive classes take no new students);
/// <see cref="Students"/> counts every class. Free seats follow the reports' rule (capacity − students, never below zero,
/// class by class), and <see cref="Full"/> the one capacity rule (<see cref="ClassCapacity.IsFull"/>).
/// </summary>
public sealed record ClassStats(int Classes, int Active, int Students, int Places, int Enrolled, int Free, int Full)
{
    public int Inactive => Classes - Active;

    /// <summary>Share of the active classes' places taken (0–100, may pass 100 when classes are over capacity).</summary>
    public int Percent => Places == 0 ? 0 : (int)Math.Round(100.0 * Enrolled / Places);

    /// <summary>The meter's width: <see cref="Percent"/> capped at 100.</summary>
    public int Meter => Math.Clamp(Percent, 0, 100);

    public static ClassStats Of(IEnumerable<ClassRow> rows)
    {
        var list = rows as IReadOnlyCollection<ClassRow> ?? rows.ToList();
        var active = list.Where(c => c.IsActive).ToList();
        return new(list.Count, active.Count, list.Sum(c => c.StudentCount), active.Sum(c => c.Capacity), active.Sum(c => c.StudentCount),
            active.Sum(c => Math.Max(0, c.Capacity - c.StudentCount)), active.Count(c => ClassCapacity.IsFull(c.StudentCount, c.Capacity)));
    }

    /// <summary>One class's share of its places (0 when it has no capacity).</summary>
    public static int PercentOf(ClassRow c) => c.Capacity <= 0 ? 0 : (int)Math.Round(100.0 * c.StudentCount / c.Capacity);
}

/// <summary>One stage (or Elementary group) in the stage navigation: tabs on the stage pages.</summary>
public sealed record ClassStageTab(string Title, string Href, int Classes, bool Current);

/// <summary>A navigation card on the Classes landing page (a stage) or the Elementary page (a group).</summary>
/// <param name="Range">Short grade range shown above the title ("Pre-K – KG2", "Grades 1–3").</param>
/// <param name="Grades">The grades inside, with their class counts (shown on the Elementary group cards).</param>
public sealed record ClassStageCard(string Href, string Icon, string Tone, string Title, string Range, string Description, ClassStats Stats,
    IReadOnlyList<(string Label, int Classes)> Grades);

/// <summary>Classes landing page (/classes) and the Elementary stage page: overview totals and navigation cards.</summary>
public sealed class ClassesHubViewModel
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required IReadOnlyList<(string Label, string? Href)> Crumbs { get; init; }
    public required ClassStats Overview { get; init; }
    public required IReadOnlyList<ClassStageCard> Cards { get; init; }

    /// <summary>Landing page only: the toolbar with All classes and the four downloads.</summary>
    public bool IsLanding { get; init; }

    /// <summary>Extra links beside All classes (e.g. classes outside the four stages).</summary>
    public IReadOnlyList<(string Label, string Href, string Icon)> Extra { get; init; } = [];

    public string Tone { get; init; } = "violet";
    public IReadOnlyList<ClassStageTab> Tabs { get; init; } = [];
}
