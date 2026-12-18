using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Excel;

namespace SchoolManagement.Web.Services.Import;

public enum ImportKind
{
    Students,
    Teachers,
    Tasks,
    Classes,
}

public sealed record ImportField(string Key, string Label, bool Required, string Hint, IReadOnlyList<string> Synonyms)
{
    private IReadOnlyList<string>? _keys;
    public IReadOnlyList<string> SynonymKeys => _keys ??= Synonyms.Select(TextNormalizer.HeaderKey).Distinct().ToList();
}

/// <summary>The fields each import fills, and the header names (English and Arabic) recognised for each.</summary>
public static class ImportDefinitions
{
    public const string FullName = "FullName";
    public const string Class = "Class";
    public const string JobTitle = "JobTitle";
    public const string ContactNumber = "ContactNumber";

    public static readonly IReadOnlyList<ImportField> StudentFields =
    [
        new(FullName, "Student Name", true, "The student's full name",
            ["Student Name", "Student Full Name", "Full Name", "Name", "Student", "Pupil", "Pupil Name", "Learner",
             "الاسم", "اسم الطالب", "اسم الطالبة", "الطالب", "الاسم الكامل", "اسم الطالب رباعي"]),
        new(Class, "Class", true, "Must match a class name, e.g. G3A or KG1B",
            ["Class", "Class Name", "Grade", "Grade/Class", "Section", "Homeroom", "Form", "Grade Section",
             "الفصل", "الصف", "الشعبة", "الصف والشعبة", "اسم الفصل"]),
    ];

    public static readonly IReadOnlyList<ImportField> TeacherFields =
    [
        new(FullName, "Teacher Name", true, "The teacher's full name",
            ["Teacher Name", "Teacher Full Name", "Full Name", "Name", "Teacher", "Employee Name", "Staff Name", "Employee",
             "الاسم", "اسم المعلم", "اسم المعلمة", "المعلم", "المعلمة", "اسم الموظف", "الاسم الكامل"]),
        new(JobTitle, "Job Title", false, "Position, e.g. Math Teacher",
            ["Job Title", "Title", "Position", "Job", "Role", "Designation", "Job Position",
             "الوظيفة", "المسمى الوظيفي", "المسمى", "الوظيفه"]),
        new(ContactNumber, "Contact Number", false, "Phone number, kept exactly as written",
            ["Contact Number", "Contact", "Phone", "Phone Number", "Mobile", "Mobile Number", "Tel", "Telephone", "WhatsApp", "Cell",
             "رقم التواصل", "الهاتف", "رقم الهاتف", "الجوال", "رقم الجوال", "الموبايل", "رقم الموبايل", "التليفون", "تليفون", "واتساب"]),
    ];

    // ---------- Tasks: the fields of the Add Task form (ManagementTask / TaskInput); attachments are not imported.
    public const string TaskTitle = "TaskTitle";
    public const string Description = "Description";
    public const string AssignedTo = "AssignedTo";
    public const string Department = "Department";
    public const string Priority = "Priority";
    public const string Status = "Status";
    public const string DueDate = "DueDate";
    public const string DueTime = "DueTime";
    public const string Reviewer = "Reviewer";
    public const string Notes = "Notes";

    public static readonly IReadOnlyList<ImportField> TaskFields =
    [
        new(TaskTitle, "Task Title", true, "What has to be done, up to 200 characters",
            ["Task Title", "Task", "Task Name", "Title", "Subject", "عنوان المهمة", "المهمة", "اسم المهمة", "العنوان"]),
        new(Description, "Description", false, "Instructions; what \"done\" looks like",
            ["Description", "Description / Instructions", "Instructions", "Details", "Task Description", "الوصف", "التفاصيل", "التعليمات", "وصف المهمة"]),
        new(AssignedTo, "Assigned To", true, "A staff member's full name, as on the staff lists (never a student)",
            ["Assigned To", "Assignee", "Assigned", "Assigned Staff Member", "Responsible", "Executor", "Staff Member", "Staff Name", "Employee",
             "مسند إلى", "المسؤول", "المكلف", "الموظف", "اسم الموظف"]),
        new(Department, "Department", false, "Optional; when given, the assignee must belong to this academic department",
            ["Department", "Dept", "Academic Department", "القسم", "القسم الأكاديمي"]),
        new(Priority, "Priority", false, "Low, Medium, High or Critical (empty: Medium)",
            ["Priority", "Importance", "الأولوية", "الاهمية"]),
        new(Status, "Status", false, "To Do, In Progress, Completed or Cancelled (empty: To Do)",
            ["Status", "Task Status", "State", "الحالة", "حالة المهمة"]),
        new(DueDate, "Due Date", false, "An Excel date, YYYY-MM-DD or DD/MM/YYYY; not in the past for open tasks",
            ["Due Date", "Due", "Deadline", "Due On", "Due By", "تاريخ الاستحقاق", "الموعد النهائي", "تاريخ التسليم"]),
        new(DueTime, "Due Time", false, "Optional, with a due date: 2:30 PM (14:30 also works)",
            ["Due Time", "Deadline Time", "Time Due", "وقت الاستحقاق", "وقت التسليم"]),
        new(Reviewer, "Reviewer", false, "Optional: the staff member the finished task is submitted to",
            ["Reviewer", "Submitted To", "Submitted To / Reviewer", "Approver", "Reviewed By", "المراجع", "يسلم إلى", "تسلم إلى"]),
        new(Notes, "Notes", false, "Optional progress notes",
            ["Notes", "Note", "Comments", "Remarks", "ملاحظات", "ملاحظة"]),
    ];

    // ---------- Classes: a class is its name (grade + section, e.g. G3B; Pre-K classes PreK, PreKB), capacity and status.
    // The grade level and section are not stored separately: they are read from the name, as on the Classes pages.
    public const string ClassName = "ClassName";
    public const string GradeLevel = "GradeLevel";
    public const string Section = "Section";
    public const string Capacity = "Capacity";
    public const string ActiveStatus = "ActiveStatus";

    public static readonly IReadOnlyList<ImportField> ClassFields =
    [
        new(ClassName, "Class Name", true, "Grade and section, e.g. PreK, KG1A, G3B (the same rule as Add Class)",
            ["Class Name", "Class", "Name", "Class Code", "Homeroom", "اسم الفصل", "الفصل", "اسم الصف"]),
        new(GradeLevel, "Grade Level", true, "Pre-K, KG1, KG2, Grade 1 … Grade 10 (G3 or 3 also work)",
            ["Grade Level", "Grade", "Level", "Year", "Grade/Level", "Stage", "المرحلة", "الصف", "المستوى", "الصف الدراسي"]),
        new(Section, "Section", false, "1–3 letters (A, B…); must match the class name",
            ["Section", "Sec", "Division", "Letter", "الشعبة", "الفصل الفرعي"]),
        new(Capacity, "Capacity", false, $"1–1,000 students (empty: {Entities.SchoolClass.DefaultCapacity})",
            ["Capacity", "Class Capacity", "Max Students", "Maximum", "Seats", "Size", "السعة", "سعة الفصل", "العدد الأقصى"]),
        new(ActiveStatus, "Active Status", false, "Active or Inactive (empty: Active)",
            ["Active Status", "Status", "Active", "State", "الحالة", "نشط"]),
    ];

    public static IReadOnlyList<ImportField> Fields(ImportKind kind) => kind switch
    {
        ImportKind.Students => StudentFields,
        ImportKind.Tasks => TaskFields,
        ImportKind.Classes => ClassFields,
        _ => TeacherFields,
    };

    public static string Title(ImportKind kind) => kind switch
    {
        ImportKind.Students => "Students",
        ImportKind.Tasks => "Tasks",
        ImportKind.Classes => "Classes",
        _ => "Teachers",
    };

    /// <summary>"student", "teacher", "task" or "class".</summary>
    public static string Noun(ImportKind kind) => kind switch
    {
        ImportKind.Students => "student",
        ImportKind.Tasks => "task",
        ImportKind.Classes => "class",
        _ => "teacher",
    };

    /// <summary>Plural of <see cref="Noun"/> ("classes", "students").</summary>
    public static string Nouns(ImportKind kind) => kind == ImportKind.Classes ? "classes" : Noun(kind) + "s";
}

/// <summary>Uploaded file and the user's choices, kept in server memory between the import steps.</summary>
public sealed class ImportSession
{
    public required Guid Token { get; init; }
    public required ImportKind Kind { get; init; }
    public required string FileName { get; init; }
    public required IReadOnlyList<SheetGrid> Sheets { get; init; }
    public int SheetIndex { get; set; }

    /// <summary>Index into the sheet's row list of the header row; -1 = the file has no header row.</summary>
    public int HeaderIndex { get; set; } = -1;

    /// <summary>Field key → zero-based column index (null = not imported).</summary>
    public Dictionary<string, int?> Mapping { get; set; } = [];

    public bool MappingConfirmed { get; set; }
    public ImportResult? Result { get; set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>Lets only one confirm run at a time for this upload.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    public SheetGrid Sheet => Sheets[Math.Clamp(SheetIndex, 0, Sheets.Count - 1)];
    public IEnumerable<SheetRow> DataRows => Sheet.Rows.Skip(HeaderIndex + 1);
}

public enum RowStatus
{
    Ready,
    Duplicate,
    Invalid,
}

public sealed class PreviewRow
{
    public required int RowNumber { get; init; }
    public required Dictionary<string, string> Values { get; init; }
    public RowStatus Status { get; set; } = RowStatus.Ready;
    public List<string> Errors { get; } = [];
    public List<string> Warnings { get; } = [];

    /// <summary>Students: the matched class.</summary>
    public int? ClassId { get; set; }
    public string? ClassName { get; set; }

    /// <summary>Tasks: the task to create (names matched to staff / department ids), and how the assignee was matched.</summary>
    public TaskInput? Task { get; set; }
    public string? AssigneeNote { get; set; }

    /// <summary>Classes: the class to create (its name follows the Add Class rule: grade + section).</summary>
    public ClassImportInput? NewClass { get; set; }

    public string Value(string key) => Values.GetValueOrDefault(key) ?? "";
}

/// <summary>A class an import row creates: <paramref name="Stage"/> "PreK", "KG" or "G", the grade number (0 for Pre-K), its section and the resulting name.</summary>
public sealed record ClassImportInput(string Stage, int Grade, string Section, string Name, int Capacity, bool IsActive, bool DefaultCapacity);

public sealed class ImportPreview
{
    public required ImportKind Kind { get; init; }
    public required IReadOnlyList<PreviewRow> Rows { get; init; }
    public int Ready => Rows.Count(r => r.Status == RowStatus.Ready);
    public int Duplicates => Rows.Count(r => r.Status == RowStatus.Duplicate);
    public int Invalid => Rows.Count(r => r.Status == RowStatus.Invalid);
    public int WithWarnings => Rows.Count(r => r.Status == RowStatus.Ready && r.Warnings.Count > 0);
}

public sealed class ImportResult
{
    public required int Imported { get; init; }
    public required int SkippedDuplicates { get; init; }
    public required int Failed { get; init; }
    public required int TotalRows { get; init; }
    public required IReadOnlyList<PreviewRow> NotImported { get; init; }
    public DateTime CompletedAtUtc { get; init; } = DateTime.UtcNow;
}
