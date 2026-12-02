namespace SchoolManagement.Web.Entities;

// ============================================================ Floor Monitoring Workflow (part of Floor Management)
//
// A floor's supervisor follows one timetable session at a time: every class of the floor (the classes its Matrons cover)
// with its lesson in that period, three checks per lesson (+6, +25 and +40 minutes after the lesson's own start) and the
// students who leave the classroom during it. Nothing of the timetable is copied for display: lessons are read from it.
// A monitored lesson (FloorLessonSession) is recorded only when its first check or exit is saved, with a snapshot of what
// it was (floor, class, period, times, subject, teacher, the floor's supervisor), so later changes to the timetable, the
// teacher, the supervisor or the class's floor never rewrite history. Records are never deleted: a saved check or exit
// can be edited (its earlier values are kept in FloorLessonChange) or cancelled (kept, marked with who, when and why, and
// no longer counted); a cancelled check can then be recorded again.

/// <summary>One class's lesson in one period on one school date, as monitored on a floor (unique per class, date and period).</summary>
public class FloorLessonSession : IAuditable
{
    public const int NameMaxLength = 150;
    public const int LabelMaxLength = 100;

    public int Id { get; set; }

    /// <summary>The floor the lesson was monitored on (kept if the class later belongs to another floor).</summary>
    public int FloorId { get; set; }
    public SchoolFloor Floor { get; set; } = null!;
    public string FloorName { get; set; } = "";
    public int SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;
    public string ClassName { get; set; } = "";
    public DateOnly Date { get; set; }

    /// <summary>The class's period (timetable time slot) and its number and label at the time ("Session 3").</summary>
    public int TimeSlotId { get; set; }
    public TimeSlot TimeSlot { get; set; } = null!;
    public int PeriodNumber { get; set; }
    public string SessionLabel { get; set; } = "";

    /// <summary>The lesson's scheduled start and end (school time) when it was monitored.</summary>
    public TimeOnly Start { get; set; }
    public TimeOnly? End { get; set; }

    /// <summary>The timetable lesson it was (a reference only: the values below are the record).</summary>
    public int? TimetableAssignmentId { get; set; }
    public string Subject { get; set; } = "";
    public string? TeacherName { get; set; }

    /// <summary>The floor's assigned Floor Supervisor at the time (who performed each check is stored on the check).</summary>
    public int? SupervisorStaffId { get; set; }
    public StaffMember? Supervisor { get; set; }
    public string? SupervisorName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<FloorLessonCheck> Checks { get; set; } = new List<FloorLessonCheck>();
    public ICollection<FloorLessonExit> Exits { get; set; } = new List<FloorLessonExit>();
}

/// <summary>First Check: did the teacher arrive on time. Numbers are stored.</summary>
public enum TeacherArrival
{
    OnTime = 1,
    Late = 2,
    Absent = 3,
}

/// <summary>First Check: has the teacher recorded attendance. Numbers are stored.</summary>
public enum LessonAttendanceTaken
{
    Completed = 1,
    NotCompleted = 2,
    NotApplicable = 3,
}

/// <summary>
/// One of a monitored lesson's three checks (1 = +6 min arrival and readiness, 2 = +25 min stability and assistance,
/// 3 = +40 min cleanliness and condition), saved once (unique per lesson and number among the checks not cancelled). Only the answers of its own check
/// are filled in; the others stay null. Completed is the saved submission itself: time passing never completes a check.
/// </summary>
public class FloorLessonCheck
{
    public const int TextMaxLength = 1000;
    public const int PersonMaxLength = 150;

    public int Id { get; set; }
    public int SessionId { get; set; }
    public FloorLessonSession Session { get; set; } = null!;

    /// <summary>1, 2 or 3.</summary>
    public int CheckNumber { get; set; }

    /// <summary>When the check was due (lesson start + 6 / 25 / 40 minutes), school time.</summary>
    public TimeOnly ScheduledTime { get; set; }

    /// <summary>When it was saved (UTC).</summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>Who actually performed it (the person working in the app), whatever the floor's assignments are later.</summary>
    public int? SubmittedByStaffId { get; set; }
    public StaffMember? SubmittedByStaff { get; set; }
    public string? SubmittedBy { get; set; }

    // ---- First Check
    public TeacherArrival? TeacherArrival { get; set; }

    /// <summary>The actual arrival time when the teacher was late (school time), as entered.</summary>
    public TimeOnly? TeacherArrivedAt { get; set; }
    public bool? MaterialsReady { get; set; }
    public LessonAttendanceTaken? AttendanceTaken { get; set; }
    public bool? ClassroomReady { get; set; }
    public string? ReadinessIssue { get; set; }

    // ---- First and Second Check
    public bool? NeedsAssistance { get; set; }
    public string? AssistanceDetails { get; set; }

    // ---- Second Check
    public bool? ClassroomStable { get; set; }
    public bool? TeachingProperly { get; set; }
    public bool? LessonProgressing { get; set; }
    public string? ProgressNotes { get; set; }

    // ---- Third Check
    public bool? ClassroomClean { get; set; }
    public string? CleanlinessIssue { get; set; }
    public bool? EverythingInOrder { get; set; }
    public bool? ProblemsOccurred { get; set; }
    public string? ProblemDetails { get; set; }
    public bool? TeacherPresent { get; set; }

    public string? Notes { get; set; }

    /// <summary>How many answers point to a problem (late or absent teacher, "No" to a readiness question, assistance needed…).</summary>
    public int IssueCount { get; set; }

    // ---- corrections (the original submission above is kept; earlier values are in FloorLessonChange)
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedByStaffId { get; set; }
    public StaffMember? UpdatedByStaff { get; set; }
    public string? UpdatedBy { get; set; }
    public int EditCount { get; set; }

    /// <summary>Cancelled (voided): kept, no longer counted. Null while it counts.</summary>
    public DateTime? VoidedAt { get; set; }
    public int? VoidedByStaffId { get; set; }
    public StaffMember? VoidedByStaff { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
    public bool IsVoided => VoidedAt is not null;
}

/// <summary>Where students went. Numbers are stored: add new values, never reuse one.</summary>
public enum LessonExitDestination
{
    Clinic = 1,
    Toilet = 2,
    Other = 99,
}

/// <summary>
/// Students leaving the classroom during a monitored lesson: how many, where to, when. Each entry is its own record; a
/// lesson can have many. Not attendance: a student who leaves is not marked absent.
/// </summary>
public class FloorLessonExit
{
    public const int DestinationMaxLength = 100;
    public const int NotesMaxLength = 500;
    public const int MaxStudents = 60;

    public int Id { get; set; }
    public int SessionId { get; set; }
    public FloorLessonSession Session { get; set; } = null!;
    public int StudentCount { get; set; }
    public LessonExitDestination Destination { get; set; }

    /// <summary>The destination as recorded: "Doctor / Clinic", "Toilet" or the custom destination typed in.</summary>
    public string DestinationName { get; set; } = "";

    /// <summary>When they left (school time, on the lesson's date).</summary>
    public TimeOnly ExitTime { get; set; }
    public string? Notes { get; set; }
    public int? RecordedByStaffId { get; set; }
    public StaffMember? RecordedByStaff { get; set; }
    public string? RecordedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // ---- corrections (the original submission above is kept; earlier values are in FloorLessonChange)
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedByStaffId { get; set; }
    public StaffMember? UpdatedByStaff { get; set; }
    public string? UpdatedBy { get; set; }
    public int EditCount { get; set; }

    /// <summary>Cancelled (voided): kept, no longer counted. Null while it counts.</summary>
    public DateTime? VoidedAt { get; set; }
    public int? VoidedByStaffId { get; set; }
    public StaffMember? VoidedByStaff { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
    public bool IsVoided => VoidedAt is not null;
}

/// <summary>What happened to a saved check or exit. Numbers are stored.</summary>
public enum FloorLessonChangeAction
{
    Edited = 1,
    Cancelled = 2,
}

/// <summary>
/// The audit trail of a saved check or exit: each edit (values before and after) and its cancellation (values at the time and
/// the reason), with who did it and when. Never changed or deleted.
/// </summary>
public class FloorLessonChange
{
    public const int ReasonMaxLength = 500;

    public int Id { get; set; }
    public int SessionId { get; set; }
    public FloorLessonSession Session { get; set; } = null!;

    /// <summary>Exactly one of the two.</summary>
    public int? CheckId { get; set; }
    public FloorLessonCheck? Check { get; set; }
    public int? ExitId { get; set; }
    public FloorLessonExit? Exit { get; set; }

    public FloorLessonChangeAction Action { get; set; }

    /// <summary>When (UTC) and by whom.</summary>
    public DateTime At { get; set; }
    public int? ByStaffId { get; set; }
    public StaffMember? ByStaff { get; set; }
    public string? By { get; set; }
    public string? Reason { get; set; }

    /// <summary>The record's values before the change and after it (JSON; After is null for a cancellation).</summary>
    public string Before { get; set; } = "";
    public string? After { get; set; }
}
