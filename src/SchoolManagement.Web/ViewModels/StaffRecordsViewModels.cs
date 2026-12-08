using System.ComponentModel.DataAnnotations;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Hr;
using SchoolManagement.Web.Services.StaffRecords;

namespace SchoolManagement.Web.ViewModels;

/// <summary>
/// One page of the unified staff profile (/staff/{id}/… and /management/members/{id}/…). Every tab shares the header; each
/// fills only the data it shows.
/// </summary>
public sealed class StaffRecordPage
{
    public required StaffProfileHeader Header { get; init; }
    public required StaffTab Tab { get; init; }

    // Overview
    public IReadOnlyList<TaskRow> RecentTasks { get; init; } = [];
    public DutyHistorySummary? DutySummary { get; init; }
    public IReadOnlyList<StaffQualification> Qualifications { get; init; } = [];
    public StaffDocumentsPage? Documents { get; init; }
    public IReadOnlyList<StaffChangeRow> Changes { get; init; } = [];

    // Personal / Employment / Qualifications: the source values of the relevant fields
    public IReadOnlyList<StaffSourceValue> SourceValues { get; init; } = [];
    public StaffEmploymentForm? Employment { get; init; }

    // Organization
    public IReadOnlyList<PositionHistoryRow> Positions { get; init; } = [];
    public bool CanManageOrg { get; init; }
    public Services.TeachingRoster.StaffRosterProfile Roster { get; init; } = Services.TeachingRoster.StaffRosterProfile.Empty;
    public IReadOnlyList<StaffClassAssignmentView> ClassAssignments { get; init; } = [];

    // Tasks
    public TaskIndexViewModel? Tasks { get; init; }
    public IReadOnlyList<TaskHistoryRow> TaskHistory { get; init; } = [];

    // Duties & Performance
    public StaffProfile? Duty { get; init; }
    public WorkloadSummary? Workload { get; init; }

    // HR Notes & History
    public IReadOnlyList<StaffNote> Notes { get; init; } = [];

    // Additional source information
    public IReadOnlyList<StaffSourceGroup> SourceGroups { get; init; } = [];
}

/// <summary>Edit employment on the profile (the same rules as Add Staff Member, see StaffEmploymentService).</summary>
public sealed class StaffEmploymentForm
{
    public int StaffId { get; set; }
    public string StaffName { get; set; } = "";
    public string BaseUrl { get; set; } = "";

    [Display(Name = "Contract start date")]
    public DateOnly? ContractStartDate { get; set; }
    [Display(Name = "Contract end date")]
    public DateOnly? ContractEndDate { get; set; }
    public int? ProbationDays { get; set; }
    public DateOnly? ProbationStartDate { get; set; }
    /// <summary>An earlier probation that is not one of the 30/60/90-day presets (kept unless changed).</summary>
    public string? LegacyProbation { get; set; }
    public EmploymentType? EmploymentType { get; set; }
    public List<DayOfWeek> WorkingDays { get; set; } = [];
    public WorkingHoursType? WorkingHoursType { get; set; }
    public string? WorkStart { get; set; }
    public string? WorkEnd { get; set; }

    public StaffEmploymentInput Input() => new()
    {
        ContractStartDate = ContractStartDate, ContractEndDate = ContractEndDate, ProbationDays = ProbationDays, ProbationStartDate = ProbationStartDate,
        EmploymentType = EmploymentType, WorkingDays = WorkingDays, WorkingHoursType = WorkingHoursType,
        WorkStart = StaffCreateModel.Time(WorkStart), WorkEnd = StaffCreateModel.Time(WorkEnd),
    };
}

public sealed class StaffPersonalForm
{
    public int StaffId { get; set; }
    public string StaffName { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }
    [Display(Name = "Second phone number")]
    public string? SecondaryPhone { get; set; }
}

public sealed class StaffQualificationForm
{
    public int StaffId { get; set; }
    public string StaffName { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    public QualificationInput Input { get; set; } = new();
    /// <summary>The source value a new qualification is made from (its text is kept verbatim).</summary>
    public int? FromSource { get; set; }
}

public sealed class StaffSourceResolveForm
{
    public int StaffId { get; set; }
    public string StaffName { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    public StaffSourceValue Value { get; set; } = null!;
    public string? Current { get; set; }
    public IReadOnlyList<SourceChoice> Choices { get; set; } = [];
    public string? Choice { get; set; }
    public string? Note { get; set; }
}
