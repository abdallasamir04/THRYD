using System.Globalization;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Pdf;

/// <summary>
/// One class of the Student Register: its students exactly as the Students list shows that class (Students → class filter):
/// the same rows (<see cref="StudentRow"/>), in the same order (the official name list's number).
/// </summary>
public sealed record RegisterClass(string Name, IReadOnlyList<StudentRow> Students)
{
    /// <summary>As on the Students list: the Second Language column only when a student of the class has one.</summary>
    public bool ShowSecondLanguage => Students.Any(s => !string.IsNullOrEmpty(s.SecondLanguage));

    /// <summary>Which of the official list's indicators appear in this class (for the page's key).</summary>
    public bool HasStar => Students.Any(s => StudentMarks.IsStar(s.NameMarker));
    public bool HasOtherMark => Students.Any(s => StudentMarks.Symbol(s.NameMarker) is not null && !StudentMarks.IsStar(s.NameMarker));
    public bool HasColours => Students.Any(s => StudentMarks.SafeColor(s.HighlightColor) is not null || StudentMarks.SafeColor(s.NameColor) is not null);
}

/// <summary>
/// Classes page / Students list / Students hub → Download Students PDF / Download Students Excel: the one dataset both formats
/// print, so they always agree with each other and with the website. Every class (active and inactive) in the Classes pages'
/// order; in each, the Students list's rows for that class (<see cref="IStudentService.ListAllAsync"/>, its default order in
/// one class: the official list number). No student ids.
/// </summary>
public sealed record StudentRegister(string? SchoolName, string? AcademicYear, IReadOnlyList<RegisterClass> Classes)
{
    public int TotalStudents => Classes.Sum(c => c.Students.Count);
}

/// <summary>The Student Register's data, wording and visual identity, shared by the PDF and the Excel workbook.</summary>
public static class StudentRegisters
{
    public const string Title = "Student Register";
    public const string EmptyText = "No students are enrolled in this class.";
    public const string Dash = "—";

    /// <summary>The register's column headings (the Students list's columns, in its order; shown upper-case in both formats).</summary>
    public const string NumberHeader = "No.";
    public const string NameHeader = "Student Name";
    public const string ReligionHeader = "REL";
    public const string LanguageHeader = "Second Language";
    public const string ContactHeader = "Dismissal · Parent";
    public const string AddedHeader = "Added";

    /// <summary>The Students list's query for the register: every student, in the list's order inside a class (official number).</summary>
    public static StudentListQuery Query() => new() { Sort = "no", Dir = "asc" };

    /// <summary>
    /// THRYD palette for printed documents: the logo's navy and cyan on white, with light greys for structure.
    /// </summary>
    public static class Palette
    {
        public const string Navy = "#17233B";        // titles, the column-heading band
        public const string NavySoft = "#263D62";    // secondary headings
        public const string Accent = "#14A6E0";      // the logo's cyan, a little deeper so it prints
        public const string AccentInk = "#0B79AB";   // cyan text on the accent tint
        public const string AccentTint = "#E3F4FB";  // student-count indicator
        public const string Muted = "#778397";       // secondary header / footer text
        public const string Rule = "#DCE3EC";        // separators
        public const string HeadText = "#FFFFFF";    // column headings on the navy band
        public const string Band = "#1B2A47";        // the column-heading band (PDF and Excel)
        public const string RowRule = "#DDE3EB";     // hairline between students
        public const string CellInk = "#3A4559";     // REL, Second Language and the other cells
        public const string NumberInk = "#7A869A";   // the list number
        public const string Label = "#6B7A93";       // small upper-case labels (ACADEMIC YEAR, STUDENTS)
        public const string Card = "#F2F6FC";        // the header card (Excel; the PDF's is a gradient around it)
        public const string CardBorder = "#D9E5F3";
    }

    /// <summary>
    /// The Students list's own colours (wwwroot/css/app.css, light theme — the theme the official list's colours are printed
    /// for), so a student looks the same in the website and in the documents.
    /// </summary>
    public static class Site
    {
        public const string Name = "#131829";             // --color-text-strong (.person__name)
        public const string Text = "#20263A";             // --color-text (REL, Second Language)
        public const string Muted = "#5F6A82";            // --color-text-muted (Added, other marks)
        public const string Faint = "#66708A";            // --color-text-faint (the "—" of a missing value)
        public const string Star = "#D97706";             // .student-mark--star
        public const string HighlightText = "#374151";    // tr.student-hl > td
        public const string HighlightName = "#111827";    // tr.student-hl .person__name
    }

    /// <summary>The website's star icon (Views/Shared/_Icons.cshtml), for the PDF.</summary>
    public static class Icons
    {
        public const string Star = "<path d=\"M11.525 2.295a.53.53 0 0 1 .95 0l2.31 4.679a2.123 2.123 0 0 0 1.595 1.16l5.166.756a.53.53 0 0 1 .294.904l-3.736 3.638a2.123 2.123 0 0 0-.611 1.878l.882 5.14a.53.53 0 0 1-.771.56l-4.618-2.428a2.122 2.122 0 0 0-1.973 0L6.396 21.01a.53.53 0 0 1-.77-.56l.881-5.139a2.122 2.122 0 0 0-.611-1.879L2.16 9.795a.53.53 0 0 1 .294-.906l5.165-.755a2.122 2.122 0 0 0 1.597-1.16z\"/>";

        /// <summary>An outline icon (the sprite's stroke style); <paramref name="filled"/> also fills it (the star mark).</summary>
        public static string Svg(string paths, string color, bool filled = false) =>
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"{(filled ? color : "none")}\" stroke=\"{color}\" " +
            $"stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">{paths}</svg>";
    }

    // ---- One student's cells, exactly as the Students list renders them (Views/Students/_Table.cshtml) ----

    /// <summary>"#": the official name list's number in a class, or "—".</summary>
    public static string Number(StudentRow s) => s.ListNumber?.ToString(CultureInfo.InvariantCulture) ?? Dash;

    /// <summary>The official list's row background, or null.</summary>
    public static string? Highlight(StudentRow s) => StudentMarks.SafeColor(s.HighlightColor);

    /// <summary>The official list's name colour, or null.</summary>
    public static string? NameColor(StudentRow s) => StudentMarks.SafeColor(s.NameColor);

    /// <summary>The mark beside the name: "*" / "(*)" → a star; any other mark (such as "#") shown as printed; null without.</summary>
    public static string? Mark(StudentRow s) => StudentMarks.Symbol(s.NameMarker);
    public static bool IsStar(StudentRow s) => StudentMarks.IsStar(s.NameMarker);

    public static string Religion(StudentRow s) => s.Religion ?? Dash;
    public static string Language(StudentRow s) => s.SecondLanguageName ?? Dash;
    public static string? Dismissal(StudentRow s) => s.DismissalMethod is { } m ? StudentProfileRules.Dismissal(m) : null;
    public static string? Parent(StudentRow s) => string.IsNullOrWhiteSpace(s.ParentContactNumber) ? null : s.ParentContactNumber.Trim();

    /// <summary>"Added": the date in school time, as on the list ("3 Dec 2026").</summary>
    public static string Added(StudentRow s) => Ui.Date(s.CreatedAt);

    /// <summary>"Bus  ·  +20 100 000 0000", "—  ·  —": the Dismissal · Parent cell as text.</summary>
    public static string Contact(StudentRow s) => $"{Dismissal(s) ?? Dash}  ·  {Parent(s) ?? Dash}";

    public static StudentRegister From(ClassRoster roster, IReadOnlyList<StudentRow> students, SchoolProfile profile)
    {
        // ListAllAsync keeps the list's order; grouping keeps it inside each class.
        var byClass = students.GroupBy(s => s.ClassId).ToDictionary(g => g.Key, g => (IReadOnlyList<StudentRow>)g.ToList());
        return new(
            // The default name means the school has not set one: the documents then carry the THRYD brand alone.
            string.IsNullOrWhiteSpace(profile.SchoolName) || profile.SchoolName == SettingsService.DefaultSchoolName ? null : profile.SchoolName.Trim(),
            string.IsNullOrWhiteSpace(roster.YearName) ? profile.AcademicYear : roster.YearName,
            ClassRosterReports.Placed(roster).Select(x => new RegisterClass(x.Class.Name, byClass.GetValueOrDefault(x.Class.Id, []))).ToList());
    }

    /// <summary>"15 Students", "1 Student", "No students".</summary>
    public static string Count(int students) => students switch
    {
        0 => "No students",
        1 => "1 Student",
        _ => students.ToString(CultureInfo.InvariantCulture) + " Students",
    };

    /// <summary>"Academic Year 2026–2027" (an en dash between the years), or null without a year.</summary>
    public static string? Year(string? academicYear) =>
        string.IsNullOrWhiteSpace(academicYear) ? null : "Academic Year " + academicYear.Trim().Replace('-', '–');

    /// <summary>"Students_2026-2027.pdf" / ".xlsx" (the year's en dash becomes a hyphen in the file name).</summary>
    public static string FileName(StudentRegister register, string extension) =>
        PdfFileName.From(["Students", register.AcademicYear?.Replace('–', '-').Replace('—', '-')])[..^4] + "." + extension;
}
