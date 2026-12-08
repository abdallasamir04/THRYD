using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.StudentPortal;

namespace SchoolManagement.Web.ViewModels;

public sealed record LookupItem(int Id, string Name);

/// <summary>Students → Student accounts.</summary>
public sealed class StudentAccountsModel
{
    public IReadOnlyList<StudentAccountRow> Rows { get; init; } = [];
    public IReadOnlyList<LookupItem> Classes { get; init; } = [];
    public IReadOnlyList<CredentialExportRow> Exports { get; init; } = [];
    public ProvisioningRun? Run { get; init; }
    public bool CanManage { get; init; }
    public int PendingReviews { get; init; }
    public int? ClassId { get; init; }
    public string? State { get; init; }
    public string? Query { get; init; }

    public IEnumerable<StudentAccountRow> Filtered => Rows
        .Where(r => ClassId is null || r.ClassId == ClassId)
        .Where(r => State switch
        {
            "account" => r.UserId is not null && !r.Disabled,
            "none" => r.UserId is null && r.Status == StudentStatus.Active,
            "disabled" => r.UserId is not null && r.Disabled,
            "inactive" => r.Status != StudentStatus.Active,
            "locked" => r.LockedOut,
            _ => true,
        })
        .Where(r => string.IsNullOrWhiteSpace(Query) || r.FullName.Contains(Query.Trim(), StringComparison.OrdinalIgnoreCase)
            || (r.Email ?? "").Contains(Query.Trim(), StringComparison.OrdinalIgnoreCase));
}

public sealed class StudentAccountDetailsModel
{
    public StudentAccountRow Row { get; init; } = null!;
    public IReadOnlyList<StudentStatusRow> StatusHistory { get; init; } = [];
    public IReadOnlyList<StudentProfileChange> Changes { get; init; } = [];
    public IReadOnlyList<AccountAuditEvent> Audit { get; init; } = [];
    public bool CanManage { get; init; }
    public DateOnly Today { get; init; }
}

public sealed record ProfileChangeRow(int Id, int StudentId, string StudentName, string ClassName, StudentProfileField Field, string? OldValue, string? NewValue,
    StudentChangeSource Source, DateTime ChangedAt, string? ActorName, DateTime? ReviewedAt, string? ReviewedBy);

public sealed class ProfileChangesModel
{
    public IReadOnlyList<ProfileChangeRow> Rows { get; init; } = [];
    public bool All { get; init; }
}

public static class StudentProfileFields
{
    public static string Label(StudentProfileField f) => f switch
    {
        StudentProfileField.Photo => "Photo",
        StudentProfileField.BirthDate => "Date of birth",
        _ => "Unknown",
    };
}

public sealed class StudentPortalProfileModel
{
    public PortalStudent Student { get; init; } = null!;
    public bool HasPhoto { get; init; }
    public string? YearName { get; init; }
    public string? QuarterName { get; init; }
}

public sealed class StudentPortalCalendarModel
{
    public string? YearName { get; init; }
    public IReadOnlyList<StudentCalendarEvent> Events { get; init; } = [];
    public DateOnly Today { get; init; }
}
