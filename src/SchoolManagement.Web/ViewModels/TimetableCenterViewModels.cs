using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Timetables;

namespace SchoolManagement.Web.ViewModels;

/// <summary>Timetables → Create Table: the class to create an empty timetable for.</summary>
public sealed class CreateTableViewModel
{
    public int? ClassId { get; set; }
    public IReadOnlyList<Services.ClassTableOption> Classes { get; set; } = [];

    /// <summary>The replacement plan's fingerprint, sent back by "Replace timetable" (a stale or missing one asks again).</summary>
    public string? Confirmation { get; set; }

    /// <summary>Set when the chosen class already has a timetable: what replacing it would do. Nothing has changed yet.</summary>
    public Services.PeriodPlan? Plan { get; set; }

    /// <summary>Where a class's timetable periods are edited (add / remove slots, names, start and end times).</summary>
    public static string EditorHref(int classId) => $"/timetable/periods?classId={classId}";

    /// <summary>The class's timetable (its lessons by day and period).</summary>
    public static string TimetableHref(int classId) => $"/timetable/classes/{classId}";
}

/// <summary>
/// Academics → Timetables: the categories, the current selection and its timetables. Also the model of the Timetable
/// Categories page (<c>/timetables/categories</c>), which fills <see cref="Counts"/> and leaves the items empty.
/// </summary>
public sealed class TimetableCenterViewModel
{
    public required IReadOnlyList<ITimetableSource> Sources { get; init; }
    public required ITimetableSource Source { get; init; }

    /// <summary>Timetables per category key (the Timetable Categories page only).</summary>
    public IReadOnlyDictionary<string, int> Counts { get; init; } = new Dictionary<string, int>();
    public required TimetableRequest Request { get; init; }
    public required IReadOnlyList<TimetableItem> Items { get; init; }
    public required TimetableFilterOptions Options { get; init; }
    public required IReadOnlyList<YearView> Years { get; init; }
    public YearView? Year { get; init; }
    public string? RangeNote { get; init; }
    public required string From { get; init; }
    public required string To { get; init; }

    public bool Has(TimetableFilters f) => Source.Filters.HasFlag(f);

    public string? DepartmentName => Request.DepartmentId is { } d ? Options.Departments.FirstOrDefault(x => x.Id == d).Name : null;

    /// <summary>The current selection as a query string on <paramref name="path"/>, with changes (null removes a key).</summary>
    public string Query(string path, params (string Key, object? Value)[] changes)
    {
        var r = Request;
        var values = new Dictionary<string, string?>
        {
            ["category"] = Source.Key, ["yearId"] = r.YearId?.ToString(), ["from"] = From, ["to"] = To,
            ["day"] = r.Day?.ToString().ToLowerInvariant(),
            ["departmentId"] = Has(TimetableFilters.Department) ? r.DepartmentId?.ToString() : null,
            ["subject"] = Has(TimetableFilters.Subject) ? r.Subject : null,
            ["teacherId"] = Has(TimetableFilters.Teacher) ? r.TeacherId?.ToString() : null,
            ["classId"] = Has(TimetableFilters.Class) ? r.ClassId?.ToString() : null,
        };
        foreach (var (k, v) in changes) values[k] = v?.ToString();
        var qs = string.Join("&", values.Where(v => !string.IsNullOrEmpty(v.Value)).Select(v => $"{v.Key}={Uri.EscapeDataString(v.Value!)}"));
        return path + (qs.Length == 0 ? "" : "?" + qs);
    }

    public string WeeksLabel => Request.Weeks.Count == 1
        ? $"Week of {SchoolWeek.Label(Request.FirstWeek)}"
        : $"{Request.Weeks.Count} weeks · {SchoolWeek.Label(Request.FirstWeek)} to {SchoolWeek.Label(Request.Weeks[^1])}";

    /// <summary>
    /// True when the page was opened for a category (<c>?category=…</c>). The Timetable Categories page opened from the
    /// landing page has none: its Back link returns to the landing page and no card is marked as open.
    /// </summary>
    public bool HasCategory { get; init; } = true;

    /// <summary>Class Timetables only: the listed classes in the Classes page's stages (empty stages left out).</summary>
    public IReadOnlyList<ClassTimetableStage> Stages { get; init; } = [];
}

/// <summary>One class on the Class Timetables page: its listed timetable plus the class's weekly sessions and students.</summary>
public sealed record ClassTimetableCard(TimetableItem Item, int Sessions, int Students, bool IsActive);

/// <summary>A stage section of the Class Timetables page (KG Stages, Elementary, Middle School, High School, or Other classes).</summary>
public sealed record ClassTimetableStage(string Slug, string Title, string Range, string Icon, string Tone, IReadOnlyList<ClassTimetableCard> Cards);

/// <summary>
/// Groups the listed class timetables by the Classes page's stages (<see cref="ClassStages.Locate"/>, from the class name),
/// in the Classes page's stage order. A class whose name is outside the four stages goes to "Other classes" (as on the
/// Classes page), so every listed class appears exactly once. Stages with no listed class are left out.
/// </summary>
public static class ClassTimetableBoard
{
    public const string OtherSlug = "other";

    public static IReadOnlyList<ClassTimetableStage> Build(IReadOnlyList<TimetableItem> items, IReadOnlyList<ClassTimetableSummary> classes)
    {
        var byId = classes.ToDictionary(c => c.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        ClassTimetableCard Card(TimetableItem i) => byId.TryGetValue(i.Id, out var c)
            ? new(i, c.Sessions, c.Students, c.IsActive)
            : new(i, 0, 0, true);
        var located = items.Select(i => (Item: i, Stage: ClassStages.Locate(i.Name)?.Stage)).ToList();
        var stages = ClassStages.All
            .Select(s => new ClassTimetableStage(s.Slug, s.Title, s.Range, s.Icon, s.Tone, located.Where(x => x.Stage == s).Select(x => Card(x.Item)).ToList()))
            .ToList();
        stages.Add(new ClassTimetableStage(OtherSlug, "Other classes", "Outside the four stages", "info", "cyan",
            located.Where(x => x.Stage is null).Select(x => Card(x.Item)).ToList()));
        return stages.Where(s => s.Cards.Count > 0).ToList();
    }
}

/// <summary>The Timetables landing page (<c>/timetables</c>): Class Timetables and Revision Timetables.</summary>
public sealed class TimetablesHomeViewModel
{
    /// <summary>Class timetables listed on the Class Timetables page this week (active classes, and inactive ones that still have lessons).</summary>
    public required int ClassTimetables { get; init; }

    /// <summary>Stages that have at least one of those classes.</summary>
    public required int Stages { get; init; }

    /// <summary>Their teaching sessions in a week.</summary>
    public required int Sessions { get; init; }

    /// <summary>Revision timetables (the school's revision PDF), their exams and revision days ("14 Dec – 21 Dec 2026").</summary>
    public required int RevisionTimetables { get; init; }
    public required int RevisionExams { get; init; }
    public string? RevisionDates { get; init; }

    public const string ClassHref = "/timetables?category=class";
    public const string RevisionHref = "/timetables/revision";
}

/// <summary>A stage of the Revision Timetables page: the Classes page's stage with its classes' revision timetables.</summary>
public sealed record RevisionTimetableStage(string Slug, string Title, string Range, string Icon, string Tone,
    IReadOnlyList<SchoolManagement.Web.Services.Timetables.Revision.RevisionTimetable> Timetables);

/// <summary>The Revision Timetables page (<c>/timetables/revision</c>): the timetables grouped like the Classes page.</summary>
public sealed class RevisionBoardViewModel
{
    public required IReadOnlyList<RevisionTimetableStage> Stages { get; init; }
    public required int Timetables { get; init; }
    public required int Exams { get; init; }

    /// <summary>The revision days printed in the PDF (first – last date), or null.</summary>
    public string? DateRange { get; init; }

    public static RevisionBoardViewModel Build(IReadOnlyList<SchoolManagement.Web.Services.Timetables.Revision.RevisionTimetable> all)
    {
        var located = all.Select(t => (Timetable: t, Stage: ClassStages.Locate(t.ClassName)?.Stage)).ToList();
        var stages = ClassStages.All
            .Select(s => new RevisionTimetableStage(s.Slug, s.Title, s.Range, s.Icon, s.Tone, located.Where(x => x.Stage == s).Select(x => x.Timetable).ToList()))
            .ToList();
        stages.Add(new RevisionTimetableStage(ClassTimetableBoard.OtherSlug, "Other classes", "Outside the four stages", "info", "cyan",
            located.Where(x => x.Stage is null).Select(x => x.Timetable).ToList()));
        var first = all.Select(t => t.FirstDate).Where(d => d is not null).Min();
        var last = all.Select(t => t.LastDate).Where(d => d is not null).Max();
        var c = System.Globalization.CultureInfo.InvariantCulture;
        return new RevisionBoardViewModel
        {
            Stages = stages.Where(s => s.Timetables.Count > 0).ToList(),
            Timetables = all.Count,
            Exams = all.Sum(t => t.Exams),
            DateRange = first is { } a && last is { } b ? $"{a.ToString("d MMM", c)} – {b.ToString("d MMM yyyy", c)}" : null,
        };
    }
}
