using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Import;

namespace SchoolManagement.Web.ViewModels;

// ---------- Dashboard ----------

public sealed class DashboardViewModel
{
    public required DashboardData Data { get; init; }
    public required SchoolProfile Profile { get; init; }
    public OperationsIndicators? Operations { get; init; }
}

// ---------- Students ----------

public sealed class StudentIndexViewModel
{
    public required StudentListQuery Query { get; init; }
    public required PagedResult<StudentRow> Result { get; init; }
    public required IReadOnlyList<ClassOption> Classes { get; init; }
    public required int TotalStudents { get; init; }

    /// <summary>Show the Second Language column: some student in the current results (any page) has one.</summary>
    public bool ShowSecondLanguage { get; init; }

    /// <summary>The list is embedded in one class's page (/classes/{id}): no class filter chip and no export of "all".</summary>
    public bool FixedClass { get; init; }

    /// <summary>The add / edit / transfer / delete actions are shown (StudentRecordsAccess; checked again on the server).</summary>
    public bool CanEdit { get; init; } = true;
}

public sealed class StudentFormModel
{
    public int? Id { get; set; }

    [Display(Name = "Student full name")]
    [Required(ErrorMessage = "Enter the student's full name.")]
    [StringLength(Student.NameMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    [Remote("CheckDuplicate", "Students", AdditionalFields = "SchoolClassId,Id", ErrorMessage = "A student with this name is already in this class.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Class")]
    [Required(ErrorMessage = "Choose a class.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a class.")]
    public int? SchoolClassId { get; set; }

    // ---- Student profile details (all optional: missing information is never invented) ----
    [Display(Name = "Birth date")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Admission application date")]
    public DateOnly? AdmissionApplicationDate { get; set; }

    [Display(Name = "Dismissal method")]
    public DismissalMethod? DismissalMethod { get; set; }

    [Display(Name = "Parent contact number")]
    [StringLength(Student.ParentContactMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    public string? ParentContactNumber { get; set; }

    /// <summary>A new profile photo (Edit only; JPG or PNG, at most 5 MB). Empty = keep the current photo.</summary>
    [Display(Name = "Profile photo")]
    public Microsoft.AspNetCore.Http.IFormFile? Photo { get; set; }

    /// <summary>Remove the current photo (ignored when a new photo is chosen).</summary>
    public bool RemovePhoto { get; set; }

    /// <summary>The student's current photo, shown in the Edit form (null = none).</summary>
    public string? CurrentPhotoUrl { get; set; }

        public Services.StudentDetailsInput Details() => new()
    {
        BirthDate = BirthDate, AdmissionApplicationDate = AdmissionApplicationDate, DismissalMethod = DismissalMethod, ParentContactNumber = ParentContactNumber,
    };

    public IReadOnlyList<ClassOption> ClassOptions { get; set; } = [];
    public bool IsEdit => Id is > 0;

    /// <summary>Set when the form was opened from a class: the class is fixed and no dropdown is shown.</summary>
    public ClassRow? LockedClass { get; set; }
    public bool IsClassLocked => LockedClass is not null && !IsEdit;
}

// ---------- Teachers ----------

public sealed class DepartmentSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Subcategories { get; set; }
    public int MemberCount { get; set; }
}

public sealed class TeacherIndexViewModel
{
    public required TeacherListQuery Query { get; init; }
    public required PagedResult<TeacherRow> Result { get; init; }
    public required IReadOnlyList<JobTitleCount> JobTitles { get; init; }
    public IReadOnlyList<DepartmentSummary> Departments { get; init; } = [];
    public required int TotalTeachers { get; init; }
}

public sealed class TeacherFormModel
{
    public int? Id { get; set; }

    [Display(Name = "Full name")]
    [Required(ErrorMessage = "Enter the staff member's full name.")]
    [StringLength(StaffMember.NameMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    [Remote("CheckDuplicate", "Teachers", AdditionalFields = "ContactNumber,Id", ErrorMessage = "This staff member already exists.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    /// <summary>Only for departments with subcategories (Religion, Second Language, ICT, WSD); checked by the server.</summary>
    [Display(Name = "Subcategory")]
    [StringLength(50)]
    public string? Subcategory { get; set; }

    /// <summary>Religion → Islamic → Religion / Quran; Christian → Christian Religion.</summary>
    [Display(Name = "Subject")]
    [StringLength(50)]
    public string? Subject { get; set; }

    [Display(Name = "Job title / Position")]
    [StringLength(StaffMember.JobTitleMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    public string? JobTitle { get; set; }

    [Display(Name = "Contact number")]
    [StringLength(StaffMember.ContactMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    [RegularExpression(@"^\s*\+?[0-9٠-٩۰-۹][0-9٠-٩۰-۹ ()\-.]*[0-9٠-٩۰-۹]\s*$",
        ErrorMessage = "Use digits, spaces or dashes, with an optional + at the start.")]
    public string? ContactNumber { get; set; }

    /// <summary>The second phone number (Super Admin only: shown and saved only when <see cref="CanEditSecondPhone"/>).</summary>
    [Display(Name = "Second phone number")]
    [StringLength(StaffMember.ContactMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    [RegularExpression(@"^\s*\+?[0-9٠-٩۰-۹][0-9٠-٩۰-۹ ()\-.]*[0-9٠-٩۰-۹]\s*$",
        ErrorMessage = "Use digits, spaces or dashes, with an optional + at the start.")]
    public string? SecondaryContactNumber { get; set; }
    public bool CanEditSecondPhone { get; set; }

    public IReadOnlyList<Department> Departments { get; set; } = [];
    public IReadOnlyList<JobTitleCount> JobTitleSuggestions { get; set; } = [];
    public bool IsEdit => Id is > 0;
}

// ---------- Classes ----------

public sealed class ClassIndexViewModel
{
    public required IReadOnlyList<ClassRow> Classes { get; init; }
    public string? Search { get; init; }
    public string? Status { get; init; }
    public required int TotalClasses { get; init; }
    public required int ActiveClasses { get; init; }
    public required int TotalStudents { get; init; }
    public string View { get; init; } = "grid";
}

public sealed class ClassFormModel
{
    public int? Id { get; set; }

    [Display(Name = "Class name")]
    [StringLength(SchoolClass.NameMaxLength, ErrorMessage = "Use {1} characters or fewer.")]
    public string Name { get; set; } = "";

    [Display(Name = "Grade / Class Level")]
    public string? GradeLevel { get; set; }

    // No Section: Add Class only asks for the grade; the next section letter of that grade is assigned on the server.

    [Display(Name = "Class capacity")]
    [Range(1, 1000, ErrorMessage = "Enter a capacity between 1 and 1,000.")]
    public int Capacity { get; set; } = SchoolClass.DefaultCapacity;

    [Display(Name = "Display order")]
    [Range(0, 1_000_000, ErrorMessage = "Enter a number from 0 to 1,000,000.")]
    public int? SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public int StudentCount { get; set; }
    public bool IsEdit => Id is > 0;

    /// <summary>
    /// Add Class opened without a group (Classes → All classes): one Grade list over every stage group, each option
    /// "group:grade" (e.g. "kg1:1", "prek:0"), with the name the next class of that grade will get.
    /// </summary>
    [Display(Name = "Grade")]
    public string? GradeKey { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public IReadOnlyList<(string Stage, IReadOnlyList<(string Key, string Label)> Grades)> AllGradeOptions { get; set; } = [];

    public static string KeyOf(string group, int grade) => $"{group}:{grade}";

    public static (string Group, int Grade)? ParseKey(string? key) =>
        key?.Split(':') is [var g, var n] && g.Length > 0 && int.TryParse(n, out var grade) ? (g, grade) : null;

    /// <summary>
    /// Set when the form is opened from a stage group (Classes → KG Stages → KG1 → Add class): the grade is
    /// chosen from that group only and the section letter is assigned automatically.
    /// </summary>
    public string? Group { get; set; }

    [Display(Name = "Grade")]
    public int? GradeNumber { get; set; }

    /// <summary>Grades of the group with the name the next class of each will get (e.g. 1 → "KG1C").</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public IReadOnlyList<(int Number, string Label, string? NextName)> GradeOptions { get; set; } = [];

    /// <summary>Breadcrumb / back links of the group (stage title + href, group title + href).</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public (string Title, string Href)? StageLink { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public (string Title, string Href)? GroupLink { get; set; }
    public bool IsGroupMode => !IsEdit && !string.IsNullOrEmpty(Group);

    /// <summary>Add Class over every grade (opened without a group).</summary>
    public bool IsAllGradesMode => !IsEdit && string.IsNullOrEmpty(Group);
}

// ---------- Classes → stages ----------

/// <summary>One titled block of class cards on a stage page (a group such as KG1, or a grade such as G2).</summary>
/// <param name="Locked">The grade is not activated: the block shows its locked state (no figures, no Add class) and opens the grade page.</param>
public sealed record ClassBlock(string Title, string? Subtitle, string? AddHref, string? OpenHref, IReadOnlyList<ClassRow> Classes, bool Locked = false);

/// <summary>A grade page's state: whether the grade is activated, and whether this person may activate it.</summary>
public sealed record ClassGradePanel(GradeState State, bool CanActivate);

/// <summary>Classes → stage (KG Stages) or stage → group (Lower Elementary): blocks of class cards.</summary>
/// <summary>What the class page shows below its header.</summary>
public enum ClassPanel
{
    /// <summary>The class's students (default, every class).</summary>
    Students,

    /// <summary>KG only: the teaching team (current members, year, history) without the edit form.</summary>
    Team,

    /// <summary>KG only: the teaching team with the Homeroom dropdown and Co-Teacher checklist revealed.</summary>
    TeamEdit,
}

/// <summary>
/// Class page (/classes/{id}). <see cref="Team"/> is set only for KG Stage classes (Pre-K, KG1, KG2): other stages have
/// no Class Teaching Team. <see cref="Students"/> is set when the students panel is shown.
/// </summary>
public sealed class ClassDetailsViewModel
{
    public ClassPanel Panel { get; init; }
    public StudentIndexViewModel? Students { get; set; }
    public required ClassRow Class { get; init; }
    public string? StageTitle { get; init; }
    public string? StageHref { get; init; }
    public string? GroupTitle { get; init; }
    public bool IsKg { get; init; }

    public ClassTeamView? Team { get; init; }
    public IReadOnlyList<AcademicYearOption> Years { get; init; } = [];
    public IReadOnlyList<StaffOption> Staff { get; init; } = [];

    /// <summary>The form's values (the saved team, or what was posted when validation failed).</summary>
    public int? HomeroomId { get; set; }
    public int? CoTeacherId { get; set; }
}

public sealed class ClassStagePageViewModel
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required IReadOnlyList<(string Label, string? Href)> Crumbs { get; init; }
    public required IReadOnlyList<ClassBlock> Blocks { get; init; }
    public string? AddHref { get; init; }
    public string? Note { get; init; }

    /// <summary>Set on a grade page (/classes/grades/g11): the grade's state, shown under the title, and the Activate panel when locked.</summary>
    public ClassGradePanel? Grade { get; init; }

    /// <summary>The stage's accent (violet, blue, teal, indigo): meters and grade marks on the page.</summary>
    public string Tone { get; init; } = "violet";

    /// <summary>The four stages as tabs (the current one marked); empty on the Other classes page.</summary>
    public IReadOnlyList<ClassStageTab> Tabs { get; init; } = [];

    /// <summary>Elementary groups as a second row of tabs (Lower / Upper Elementary pages only).</summary>
    public IReadOnlyList<ClassStageTab> SubTabs { get; init; } = [];

    public ClassStats Stats => ClassStats.Of(Blocks.SelectMany(b => b.Classes));
    public int Classes => Blocks.Sum(b => b.Classes.Count);
    public int Students => Blocks.Sum(b => b.Classes.Sum(c => c.StudentCount));
    public int Capacity => Blocks.Sum(b => b.Classes.Where(c => c.IsActive).Sum(c => c.Capacity));
}

public sealed class ClassDeleteModel
{
    public int Id { get; set; }
    public int? ReassignToClassId { get; set; }

    public ClassRow? Class { get; set; }
    public IReadOnlyList<ClassOption> Targets { get; set; } = [];
}

// ---------- Import / Export ----------

public sealed class ImportExportViewModel
{
    public required int Students { get; init; }
    public required int Teachers { get; init; }
    public required int ActiveClasses { get; init; }

    /// <summary>Every task (all statuses), and the open ones, from the Tasks module.</summary>
    public int Tasks { get; init; }
    public int OpenTasks { get; init; }

    /// <summary>Every class (active and inactive), and its grade levels in school order ("Pre-K", "KG1", "Grade 1" …).</summary>
    public IReadOnlyList<ClassRow> Classes { get; init; } = [];
    public IReadOnlyList<string> GradeLevels { get; init; } = [];
    public ImportKind Kind { get; init; } = ImportKind.Students;
    public string? Error { get; init; }
}

public sealed class ImportMapViewModel
{
    public required ImportSession Session { get; init; }
    public required IReadOnlyList<ImportField> Fields { get; init; }
    public required IReadOnlyList<string> ColumnLabels { get; init; }
    public required IReadOnlyList<Services.Excel.SheetRow> Sample { get; init; }
    public required int DataRowCount { get; init; }
}

public sealed class ImportPreviewViewModel
{
    public required ImportSession Session { get; init; }
    public required ImportPreview Preview { get; init; }
    public string Filter { get; init; } = "all";
}

public sealed class ImportResultViewModel
{
    public required ImportSession Session { get; init; }
    public required ImportResult Result { get; init; }
}

// ---------- Settings ----------

public sealed class SchoolProfileForm
{
    [Display(Name = "School name")]
    [Required(ErrorMessage = "Enter the school name.")]
    [StringLength(120, ErrorMessage = "Use {1} characters or fewer.")]
    public string SchoolName { get; set; } = "";

    [Display(Name = "Academic year")]
    [StringLength(20, ErrorMessage = "Use {1} characters or fewer.")]
    public string? AcademicYear { get; set; }
}

public sealed class SettingsViewModel
{
    public required SchoolProfileForm Profile { get; init; }
    public required SystemInfo System { get; init; }
    public TimeOnly? ArrivalDeadline { get; init; }
    public TimeOnly LateCutoff { get; init; } = SettingsService.DefaultLateCutoff;
    public int MaxWeeklyPeriods { get; init; } = 24;
    public IReadOnlyList<StaffOption> Staff { get; init; } = [];
    public int? OperatorStaffId { get; init; }
    public bool OperatorVerified { get; init; }
}
