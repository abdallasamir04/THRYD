namespace SchoolManagement.Web.Services.Timetables.Official;

/// <summary>
/// The four day structures of the official timetable. Every class has eight lesson periods (P1 08:00–09:00 is 60 minutes,
/// the others 45), Breakfast 07:30–07:50 and one Break of 30 minutes, whose place differs by stage.
/// </summary>
public enum DayStructure
{
    /// <summary>Pre-K and KG1: Break 09:45–10:15 after P2.</summary>
    A = 1,

    /// <summary>KG2 and Grades 1–3: Break 10:30–11:00 after P3.</summary>
    B = 2,

    /// <summary>Grades 4–6: Break 11:15–11:45 after P4.</summary>
    C = 3,

    /// <summary>Grades 7–10: Break 12:00–12:30 after P5.</summary>
    D = 4,
}

/// <summary>One class's weekly timetable as printed: <see cref="Days"/> are Sunday … Thursday, each "P1|P2|…|P8" (empty = no lesson).</summary>
public sealed record OfficialClassTimetable(string ClassName, int Page, DayStructure Structure, IReadOnlyList<string> Days)
{
    public string? Cell(int dayIndex, int period) => Days[dayIndex].Split('|')[period - 1] is { Length: > 0 } s ? s : null;
}

/// <summary>A day structure: the eight lesson periods' times, and the Break (after <see cref="BreakAfter"/>).</summary>
public sealed record OfficialDayStructure(DayStructure Key, IReadOnlyList<(TimeOnly Start, TimeOnly End)> Periods, TimeOnly BreakStart, TimeOnly BreakEnd, int BreakAfter);

/// <summary>How a code printed in the PDF maps to the school's department and subject. <see cref="Note"/> keeps a code the subject does not show.</summary>
public sealed record OfficialSubjectCode(string Department, string Subject, string? Note = null);

/// <summary>
/// The official class timetables, transcribed from <c>E:\noo\جدول المدرسة-٢.pdf</c> (13 pages: Pre-K on page 1, then two
/// classes a page) by reading each page's text with its coordinates. It is the 2026-12-02 revision of <c>جدول المدرسة.pdf</c>:
/// the same periods, times, Breakfast and Breaks, with lessons rearranged in 17 classes. The PDF defines the
/// class timetable structure only — subjects, days, periods, times and breaks — and names no teachers: teachers have not
/// been distributed to classes yet, so every lesson is imported without a teacher. Times printed as 1:15 / 2:00 / 2:45 are
/// afternoon times (13:15 / 14:00 / 14:45). Period 8 (14:00–14:45) is empty for every class in the PDF.
/// </summary>
public static class SchoolTimetablePdf
{
    public const string SourceFile = "جدول المدرسة-٢.pdf";
    public const int PdfPages = 13;
    public const int Periods = 8;
    public const string BreakName = "Break";
    public const string BreakfastName = "Breakfast";
    public static readonly TimeOnly BreakfastStart = new(7, 30);
    public static readonly TimeOnly BreakfastEnd = new(7, 50);

    private static (TimeOnly, TimeOnly) T(int h1, int m1, int h2, int m2) => (new TimeOnly(h1, m1), new TimeOnly(h2, m2));

    public static readonly IReadOnlyDictionary<DayStructure, OfficialDayStructure> Structures = new Dictionary<DayStructure, OfficialDayStructure>
    {
        [DayStructure.A] = new(DayStructure.A,
            [T(8, 0, 9, 0), T(9, 0, 9, 45), T(10, 15, 11, 0), T(11, 0, 11, 45), T(11, 45, 12, 30), T(12, 30, 13, 15), T(13, 15, 14, 0), T(14, 0, 14, 45)],
            new(9, 45), new(10, 15), 2),
        [DayStructure.B] = new(DayStructure.B,
            [T(8, 0, 9, 0), T(9, 0, 9, 45), T(9, 45, 10, 30), T(11, 0, 11, 45), T(11, 45, 12, 30), T(12, 30, 13, 15), T(13, 15, 14, 0), T(14, 0, 14, 45)],
            new(10, 30), new(11, 0), 3),
        [DayStructure.C] = new(DayStructure.C,
            [T(8, 0, 9, 0), T(9, 0, 9, 45), T(9, 45, 10, 30), T(10, 30, 11, 15), T(11, 45, 12, 30), T(12, 30, 13, 15), T(13, 15, 14, 0), T(14, 0, 14, 45)],
            new(11, 15), new(11, 45), 4),
        [DayStructure.D] = new(DayStructure.D,
            [T(8, 0, 9, 0), T(9, 0, 9, 45), T(9, 45, 10, 30), T(10, 30, 11, 15), T(11, 15, 12, 0), T(12, 30, 13, 15), T(13, 15, 14, 0), T(14, 0, 14, 45)],
            new(12, 0), new(12, 30), 5),
    };

    /// <summary>
    /// The school-wide periods: for each period the time most classes share (P3 9:45 for 22 classes, P4 10:30 for 14, P5 11:45
    /// for 17). A class whose period differs gets its own version of that period (Pre-K / KG1: P3 and P4; KG2 – G3: P4;
    /// G7 – G10: P5); Breakfast is school-wide, each class's Break is its own.
    /// </summary>
    public static readonly IReadOnlyList<(TimeOnly Start, TimeOnly End)> SchoolWide =
        [T(8, 0, 9, 0), T(9, 0, 9, 45), T(9, 45, 10, 30), T(10, 30, 11, 15), T(11, 45, 12, 30), T(12, 30, 13, 15), T(13, 15, 14, 0), T(14, 0, 14, 45)];

    /// <summary>
    /// Every code printed in the PDF. Interpretations (see the import report): Rel = Religion; CB = Character Building (WSD);
    /// Reading = Library / Reading; AI = ICT · AI; F = French; G = German (Deutsch); F/G = a Second Language period with French
    /// and German groups at the same time (the department as a whole). Letters after a subject (Math H, Math M, Science S /
    /// A / M, Arabic KH) are not explained in the PDF: the lesson is that department's subject and keeps the printed code in
    /// its notes for the school to confirm. "cience" was a typo for Science in the first PDF (G6A, Wednesday P7; corrected in the second).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, OfficialSubjectCode> Codes = new Dictionary<string, OfficialSubjectCode>(StringComparer.Ordinal)
    {
        ["English"] = new("English", "English"),
        ["Arabic"] = new("Arabic", "Arabic"),
        ["Arabic KH"] = new("Arabic", "Arabic", "PDF: Arabic KH"),
        ["Math"] = new("Math", "Math"),
        ["Math H"] = new("Math", "Math", "PDF: Math H"),
        ["Math M"] = new("Math", "Math", "PDF: Math M"),
        ["Science"] = new("Science", "Science"),
        ["Science S"] = new("Science", "Science", "PDF: Science S"),
        ["Science A"] = new("Science", "Science", "PDF: Science A"),
        ["Science M"] = new("Science", "Science", "PDF: Science M"),
        ["cience"] = new("Science", "Science", "PDF: “cience” (typo for Science)"),
        ["ASS"] = new("ASS", "ASS"),
        ["ESS"] = new("ESS", "ESS"),
        ["Rel"] = new("Religion", "Religion"),
        ["PE"] = new("PE", "PE"),
        ["Art"] = new("Art", "Art"),
        ["Music"] = new("Music", "Music"),
        ["AI"] = new("ICT", "AI"),
        ["Ai"] = new("ICT", "AI"),
        ["CB"] = new("WSD", "Character Building"),
        ["Reading"] = new("Library / Reading", "Library / Reading"),
        ["F"] = new("Second Language", "French"),
        ["G"] = new("Second Language", "Deutsch"),
        ["F/G"] = new("Second Language", "Second Language", "PDF: F/G (French / German groups)"),
    };

    /// <summary>The 25 class timetables in PDF order (page 1: Pre-K; then two classes a page).</summary>
    public static readonly IReadOnlyList<OfficialClassTimetable> Classes =
    [
        new("PreK", 1, DayStructure.A,
        [
            "English|English|Arabic|Arabic|Music|Math|CB|",
            "English|English|Art|Math|Reading|Arabic|Rel|",
            "English|English|Science|PE|Math|F|Arabic|",
            "English|English|Art|F|Arabic|Math|CB|",
            "English|English|Music|Arabic|Math|Science|PE|",
        ]),
        new("KG1A", 2, DayStructure.A,
        [
            "English|English|Arabic|PE|Math|CB|Music|",
            "English|English|G|Math|Science|Arabic|PE|",
            "English|English|Art|Math|Arabic|Arabic|CB|",
            "English|English|Music|Math|Science|Arabic|Arabic|",
            "English|English|Reading|Arabic|Rel|Art|Math|",
        ]),
        new("KG1B", 2, DayStructure.A,
        [
            "English|English|Art|Math|Reading|Arabic|Arabic|",
            "English|English|Arabic|Music|Math|G|CB|",
            "English|English|Music|Arabic|PE|Science|Math|",
            "English|English|Arabic|Arabic|Math|Art|CB|",
            "English|English|Arabic|PE|Science|Math|Rel|",
        ]),
        new("KG2A", 3, DayStructure.B,
        [
            "English|English|Arabic|Music|Math|G|CB|",
            "English|English|Arabic|Reading|Math|PE|Music|",
            "English|English|Rel|Arabic|Arabic|Math|Science|",
            "Arabic|English|English|Math|PE|Science|Art|",
            "English|English|Art|Arabic|Arabic|Math|CB|",
        ]),
        new("KG2B", 3, DayStructure.B,
        [
            "English|English|Music|CB|Math|Arabic|G|",
            "English|English|Arabic|Rel|PE|Math|CB|",
            "English|English|Arabic|Arabic|Science|Math|Art|",
            "Arabic|Arabic|Reading|English|English|PE|Math|",
            "English|English|Arabic|Music|Math|Science|Art|",
        ]),
        new("G1A", 4, DayStructure.B,
        [
            "English|English|Math|Rel|ESS|Art|PE|",
            "Math|Music|Arabic|AI|Science|English|English|",
            "Arabic|Science|Math|English|English|Math H|G|",
            "Arabic|F|ESS|English|Math|Rel|CB|",
            "English|Science|Arabic|Art|Math H|PE|CB|",
        ]),
        new("G1B", 4, DayStructure.B,
        [
            "Math|F|Arabic|English|English|PE|Art|",
            "English|English|Rel|Science|Math|Arabic|ESS|",
            "English|Math|Science|Arabic|G|Art|CB|",
            "English|English|Math|ESS|AI|Math H|Music|",
            "Arabic|English|Science|Math H|PE|CB|Rel|",
        ]),
        new("G2A", 5, DayStructure.B,
        [
            "English|English|F/G|Arabic|Math|Science|PE|",
            "Arabic|Science|Math H|ESS|English|English|Art|",
            "ESS|Arabic|F/G|Music|Math|English|English|",
            "English|Art|Rel|Arabic|Science|Math|CB|",
            "Math|PE|Rel|English|AI|CB|Math H|",
        ]),
        new("G2B", 5, DayStructure.B,
        [
            "Arabic|ESS|F/G|Science|English|Math|CB|",
            "Science|English|English|Math|Arabic|Art|Math H|",
            "English|English|F/G|Art|ESS|Math|PE|",
            "Math|Arabic|Rel|English|English|Music|Science|",
            "English|Math H|Rel|AI|Arabic|PE|CB|",
        ]),
        new("G3A", 6, DayStructure.B,
        [
            "ESS|English|English|F/G|Art|Math|Rel|",
            "Science|Arabic|Math|English|F/G|Math H|PE|",
            "Arabic|English|Science|F/G|English|Music|Rel|",
            "CB|English|English|Math H|Science|Arabic|ESS|",
            "Arabic|AI|Science|Math|English|English|PE|",
        ]),
        new("G3B", 6, DayStructure.B,
        [
            "Science|Arabic|Math|F/G|AI|English|English|",
            "ESS|Math|English|Art|F/G|Rel|PE|",
            "English|English|Math|F/G|Arabic|Science|Math H|",
            "Arabic|Science|Math H|Music|English|English|Rel|",
            "ESS|English|Arabic|Science|CB|Math|PE|",
        ]),
        new("G4A", 7, DayStructure.C,
        [
            "English|ASS|Rel|Math|Science|F/G|CB|",
            "Science|English|ESS|Music|Arabic|Math|AI|",
            "Arabic|Rel|English|PE|Science|Math|F/G|",
            "F/G|English|Science S|ASS|Math|Arabic|PE|",
            "English|ESS|Math M|Science|Arabic|F/G|Art|",
        ]),
        new("G4B", 7, DayStructure.C,
        [
            "Arabic|Science|ASS|English|Math|F/G|Music|",
            "English|ESS|PE|Arabic|Math|Science|CB|",
            "Science|English|Arabic|Art|Math|AI|F/G|",
            "F/G|Math|Rel|PE|ASS|English|Science S|",
            "ESS|Math M|Arabic|English|Science|F/G|Rel|",
        ]),
        new("G5A", 8, DayStructure.C,
        [
            "English|Math|ESS|Arabic|F/G|Rel|Science|",
            "Math|Arabic|Science|ASS|Rel|AI|English|",
            "PE|Music|English|Math|Arabic|Science|AI|",
            "Science|Math M|Arabic|English|F/G|ESS|Art|",
            "F/G|Science S|Math|PE|ASS|English|CB|",
        ]),
        new("G5B", 8, DayStructure.C,
        [
            "Science|Music|Arabic|Math|F/G|English|ESS|",
            "ASS|Math|PE|Science|Art|English|Rel|",
            "Math|Science|PE|English|AI|Arabic|Rel|",
            "Arabic|English|ESS|Math M|F/G|AI|Science|",
            "F/G|ASS|English|Math|CB|Arabic|Science S|",
        ]),
        new("G6A", 9, DayStructure.C,
        [
            "ESS|English|Arabic|Science|Math|Music|Rel|",
            "Arabic|Art|Math|English|Science|PE|F/G|",
            "ASS|F/G|PE|Arabic|English|CB|Math M|",
            "English|AI|Math|Rel|ESS|Arabic|Science|",
            "English|Math|PE|Science|F/G|Art|ASS|",
        ]),
        new("G6B", 9, DayStructure.C,
        [
            "Arabic|Math|Science|English|Music|ASS|Rel|",
            "Math|English|ESS|Science|Arabic|PE|F/G|",
            "English|F/G|PE|ASS|Arabic|Math|Art|",
            "AI|Arabic|Science|Rel|Math|English|CB|",
            "Science|Art|PE|English|F/G|Math|ESS|",
        ]),
        new("G7A", 10, DayStructure.D,
        [
            "Math|F/G|Art|English|Science|Arabic|PE|",
            "Music|ESS|ASS|Arabic KH|English|Math|CB|",
            "Arabic|ASS|Science|English|Math|PE|Rel|",
            "Arabic|Math M|F/G|ESS|English|Science|Science|",
            "PE|Rel|English|Arabic|Math|Science M|Ai|",
        ]),
        new("G7B", 10, DayStructure.D,
        [
            "Science|F/G|English|Math|Arabic|ESS|PE|",
            "Art|Science|English|Math|Arabic KH|ASS|Rel|",
            "Math|ESS|Arabic|Science|English|PE|Music|",
            "Rel|Science|F/G|English|Arabic|Arabic|CB|",
            "PE|Arabic|ASS|Math M|English|AI|Science|",
        ]),
        new("G8A", 11, DayStructure.D,
        [
            "Arabic|Science|Science|English|ASS|Math|CB|",
            "PE|Rel|Science|English|F/G|Math|Music|",
            "English|Arabic|ESS|Math|Science|AI|Rel|",
            "Math M|F/G|Arabic|Science A|English|ESS|PE|",
            "Art|Math|Arabic|English|ASS|PE|Arabic KH|",
        ]),
        new("G8B", 11, DayStructure.D,
        [
            "Music|Math|ESS|Arabic|English|Rel|AI|",
            "PE|Science|CB|Math|F/G|English|Arabic|",
            "Arabic|Art|Math|ASS|English|Science|Science|",
            "ASS|F/G|Science|English|Arabic KH|Math M|PE|",
            "Rel|English|Math|ESS|Arabic|PE|Science A|",
        ]),
        new("G9A", 12, DayStructure.D,
        [
            "PE|English|F/G|Arabic|Math|Science|Science|",
            "Math|ASS|Arabic|English|Science|Music|ESS|",
            "English|Science A|ASS|Arabic KH|F/G|Math|AI|",
            "English|Science|Arabic|Math|Art|PE|Rel|",
            "Arabic|English|CB|Art|ESS|Rel|Math M|",
        ]),
        new("G9B", 12, DayStructure.D,
        [
            "PE|AI|F/G|ASS|English|Arabic|Math|",
            "English|Arabic KH|Music|Rel|Math|Science|Science|",
            "ESS|Science|English|Arabic|F/G|Art|Math|",
            "Math|English|Art|Arabic|Science|PE|ASS|",
            "English|ESS|Arabic|Science A|Rel|Math M|CB|",
        ]),
        new("G10A", 13, DayStructure.D,
        [
            "Math|ASS|Rel|PE|Arabic|Art|AI|",
            "English|English|Science|Science|Math|Arabic|PE|",
            "Arabic|English|Science|F/G|Math|Rel|PE|",
            "Math|ESS|ASS|English|English|Arabic KH|Science|",
            "Science|Math|F/G|Arabic KH|English|ESS|PE|",
        ]),
        new("G10B", 13, DayStructure.D,
        [
            "ASS|Arabic|Math|ESS|Rel|PE|Art|",
            "Science|Science|Math|English|English|PE|Arabic|",
            "Math|Arabic|Rel|F/G|Science|PE|English|",
            "English|English|Arabic KH|ASS|Math|Science|ESS|",
            "PE|Science|F/G|Math|Arabic KH|English|AI|",
        ]),
    ];
}
