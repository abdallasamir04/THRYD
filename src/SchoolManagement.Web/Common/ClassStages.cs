using SchoolManagement.Web.Services;

namespace SchoolManagement.Web.Common;

/// <summary>A class's grade, read from its name: PreK → ("PREK", 0), KG1A → ("KG", 1), G10B → ("G", 10).</summary>
public readonly record struct ClassGrade(string Code, int Number)
{
    public string Label => Code switch
    {
        ClassStages.PreKCode => "Pre-K",
        _ => $"{Code}{Number}",
    };

    /// <summary>The grade's stored key (<see cref="Entities.SchoolGrade.Code"/>): PREK, KG1, G11.</summary>
    public string Key => Code == ClassStages.PreKCode ? ClassStages.PreKCode : $"{Code}{Number}";

    /// <summary>The grade's address in the Classes pages: prek, kg1, g11 (/classes/grades/g11).</summary>
    public string Slug => Key.ToLowerInvariant();

    /// <summary>Pre-Kindergarten, Kindergarten 1, Grade 11.</summary>
    public string Title => Code switch
    {
        ClassStages.PreKCode => "Pre-Kindergarten",
        "KG" => $"Kindergarten {Number}",
        _ => $"Grade {Number}",
    };
}

public enum StageLayout
{
    /// <summary>The stage page lists each group with its classes (KG Stages: Pre-K, KG1, KG2).</summary>
    Sections,
    /// <summary>The stage page shows a card per group; each card opens that group's classes (Elementary).</summary>
    Cards,
    /// <summary>The stage has one group, so the stage page is its class list (Middle School, High School).</summary>
    Single,
}

/// <summary>
/// The four academic stages of the Classes page. A class's stage is worked out from its name
/// (PreK, KG1A, G7B…), so stages need no table or column of their own: every class keeps its Id,
/// its students and its other records, and renaming a class moves it to the matching stage.
/// High School holds Grades 10–12. Whether a grade is open for classes is stored per grade in
/// <see cref="Entities.SchoolGrade"/> (G11 and G12 start locked until the school activates them; see GradeService).
/// </summary>
public static class ClassStages
{
    public const string PreKCode = "PREK";

    /// <summary>A group of grades inside a stage. <see cref="MaxGrade"/> null = open-ended (High School).</summary>
    public sealed record Group(string Slug, string Title, string Grades, string Code, int MinGrade, int? MaxGrade)
    {
        public bool IsPreK => Code == PreKCode;
        public bool IsOpenEnded => MaxGrade is null;

        /// <summary>Every group has Add Class: KG / G classes are named grade + section (KG1A), Pre-K classes PreK + section (PreKB).</summary>
        public bool CanAdd => true;

        public bool Contains(ClassGrade grade) =>
            grade.Code == Code && grade.Number >= MinGrade && (MaxGrade is null || grade.Number <= MaxGrade);
    }

    public sealed record Stage(string Slug, string Title, string Description, string Icon, string Tone, StageLayout Layout, IReadOnlyList<Group> Groups)
    {
        public string Href => $"/classes/stages/{Slug}";
        public string GroupHref(Group g) => Layout == StageLayout.Single ? Href : $"{Href}/{g.Slug}";

        /// <summary>"Pre-K – KG2", "Grades 1–6", "Grades 7–9", "Grade 10 onward": the stage's grades in a few characters
        /// (the Classes stage cards and the Class Timetables stage sections).</summary>
        public string Range
        {
            get
            {
                var first = Groups[0];
                var last = Groups[^1];
                static string Label(Group g, int n) => new ClassGrade(g.Code, n).Label;
                if (last.MaxGrade is null) return first == last ? first.Grades : $"{Label(first, first.MinGrade)} onward";
                if (first.Code != last.Code) return $"{Label(first, first.MinGrade)} – {Label(last, last.MaxGrade.Value)}";
                return first.Code == "G" ? $"Grades {first.MinGrade}–{last.MaxGrade}" : $"{Label(first, first.MinGrade)} – {Label(last, last.MaxGrade.Value)}";
            }
        }
    }

    public static readonly IReadOnlyList<Stage> All =
    [
        new("kg", "KG Stages", "Pre-Kindergarten and Kindergarten classes: Pre-K, KG1 and KG2.", "sparkles", "violet", StageLayout.Sections,
        [
            new("prek", "Pre-K", "Pre-Kindergarten", PreKCode, 0, 0),
            new("kg1", "KG1", "Kindergarten 1", "KG", 1, 1),
            new("kg2", "KG2", "Kindergarten 2", "KG", 2, 2),
        ]),
        new("elementary", "Elementary", "Lower Elementary (Grades 1–3) and Upper Elementary (Grades 4–6).", "school", "blue", StageLayout.Cards,
        [
            new("lower", "Lower Elementary", "Grades 1–3", "G", 1, 3),
            new("upper", "Upper Elementary", "Grades 4–6", "G", 4, 6),
        ]),
        new("middle", "Middle School", "Grades 7, 8 and 9.", "layers", "teal", StageLayout.Single,
        [
            new("middle", "Middle School", "Grades 7–9", "G", 7, 9),
        ]),
        new("high", "High School", "Grades 10, 11 and 12.", "graduation-cap", "indigo", StageLayout.Single,
        [
            new("high", "High School", "Grades 10–12", "G", 10, 12),
        ]),
    ];

    /// <summary>Every grade of the school structure, in school order (Pre-K, KG1, KG2, G1 … G12), with its stage and group.</summary>
    public static readonly IReadOnlyList<(Stage Stage, Group Group, ClassGrade Grade)> Grades =
        All.SelectMany(s => s.Groups.SelectMany(g => Enumerable.Range(g.MinGrade, (g.MaxGrade ?? g.MinGrade) - g.MinGrade + 1)
            .Select(n => (s, g, new ClassGrade(g.Code, n))))).ToList();

    /// <summary>A grade of the school structure by its slug or key (g11, G11, kg1, prek); null for anything else.</summary>
    public static (Stage Stage, Group Group, ClassGrade Grade)? FindGrade(string? slug)
    {
        var key = (slug ?? "").Trim();
        foreach (var x in Grades)
            if (string.Equals(x.Grade.Key, key, StringComparison.OrdinalIgnoreCase)) return x;
        return null;
    }

    /// <summary>Slug of the KG Stage (Pre-K, KG1, KG2).</summary>
    public const string KgStageSlug = "kg";

    /// <summary>The class belongs to the KG Stage (Pre-K, KG1 or KG2 — any section), by the same rule the Classes pages use.</summary>
    public static bool IsKgStage(string? className) => Locate(className)?.Stage.Slug == KgStageSlug;

    public static Stage? Find(string? slug) =>
        All.FirstOrDefault(s => string.Equals(s.Slug, slug, StringComparison.OrdinalIgnoreCase));

    /// <summary>Finds a group by its slug (unique across stages), with its stage.</summary>
    public static (Stage Stage, Group Group)? FindGroup(string? slug)
    {
        foreach (var s in All)
            foreach (var g in s.Groups)
                if (string.Equals(g.Slug, slug, StringComparison.OrdinalIgnoreCase)) return (s, g);
        return null;
    }

    /// <summary>Reads the grade from a class name; null for names outside the PreK / KG / G formats.</summary>
    public static ClassGrade? GradeOf(string? name)
    {
        var clean = TextNormalizer.CleanText(name).ToUpperInvariant().Replace(" ", "").Replace("-", "");
        // "PreK", "Pre-K", and Pre-K classes with a section letter ("PreK A").
        if (clean.StartsWith(PreKCode, StringComparison.Ordinal) && clean.Length <= PreKCode.Length + 3
            && clean[PreKCode.Length..].All(c => c is >= 'A' and <= 'Z'))
            return new ClassGrade(PreKCode, 0);
        return ClassNumbering.Parse(clean) is { } p ? new ClassGrade(p.Stage, p.Number) : null;
    }

    /// <summary>The stage and group a class belongs to; null when its grade is in no stage (e.g. KG3A).</summary>
    public static (Stage Stage, Group Group)? Locate(string? name)
    {
        if (GradeOf(name) is not { } grade) return null;
        foreach (var s in All)
            foreach (var g in s.Groups)
                if (g.Contains(grade)) return (s, g);
        return null;
    }

    /// <summary>
    /// Grades offered by the group's Add Class form. A bounded group offers its range (G1–G3). High School
    /// offers its existing grades plus the next one (G10 → G10, G11), so a new grade can be started.
    /// </summary>
    public static IReadOnlyList<int> AddableGrades(Group group, IEnumerable<string> existingNames)
    {
        if (!group.CanAdd) return [];
        if (group.MaxGrade is { } max) return Enumerable.Range(group.MinGrade, max - group.MinGrade + 1).ToList();
        var used = existingNames.Select(GradeOf).Where(g => g is { } x && group.Contains(x)).Select(g => g!.Value.Number).ToList();
        var top = used.Count == 0 ? group.MinGrade - 1 : used.Max();
        return Enumerable.Range(group.MinGrade, Math.Min(top + 1, 99) - group.MinGrade + 1).ToList();
    }

    /// <summary>Grades shown as sections on the group page: the whole range, or (open-ended) the grades that have classes.</summary>
    public static IReadOnlyList<int> ShownGrades(Group group, IEnumerable<string> namesInGroup)
    {
        if (group.MaxGrade is { } max) return Enumerable.Range(group.MinGrade, max - group.MinGrade + 1).ToList();
        var used = namesInGroup.Select(GradeOf).Where(g => g is not null).Select(g => g!.Value.Number).Distinct().Order().ToList();
        return used.Count == 0 ? [group.MinGrade] : used;
    }
}
