using Microsoft.Extensions.Options;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services;

/// <summary>
/// Everything the student profile pages share (the identity header and the tabs), read from the existing services: the
/// student, the class, the current academic year, the KG class team, the photo, the transfer and incident counts and whether
/// the viewer may edit. Nothing is stored here.
/// </summary>
public sealed class StudentHeader
{
    public required StudentRow Student { get; init; }
    public ClassRow? CurrentClass { get; init; }

    /// <summary>The current academic year (the one the Classes pages use); null when none is set up.</summary>
    public AcademicYearOption? Year { get; init; }

    /// <summary>The class's KG teaching team for the current year; null for classes outside the KG stage (no class team is kept for them).</summary>
    public ClassTeamView? Team { get; init; }

    public StudentPhoto? Photo { get; init; }
    public int TransferCount { get; init; }

    /// <summary>
    /// The student's incident reports; null when the viewer may not open incident records (sign-in on and not the Super
    /// Admin: Behavioural / Discipline is Super Admin only). The count is then neither shown nor linked.
    /// </summary>
    public int? IncidentCount { get; init; }

    /// <summary>Edit / Transfer / photo actions are shown (StudentRecordsAccess; checked again on the server).</summary>
    public bool CanEdit { get; init; }

    public bool CanSeeIncidents => IncidentCount is not null;
    public string? PhotoUrl => Photo?.Url(Student.Id);

    /// <summary>The class belongs to the KG stage, the only stage with a class team (Homeroom Teacher / Co-Teacher).</summary>
    public bool HasClassTeam => Common.ClassStages.IsKgStage(Student.ClassName);

    /// <summary>
    /// Details that can be completed with Edit student and are still empty. Religion, second language and the list number
    /// come from the official name list and have no edit form, so they are not listed here.
    /// </summary>
    public IReadOnlyList<string> MissingDetails
    {
        get
        {
            var missing = new List<string>();
            if (Photo is null) missing.Add("Profile photo");
            if (Student.BirthDate is null) missing.Add("Date of birth");
            if (Student.AdmissionApplicationDate is null) missing.Add("Admission application date");
            if (string.IsNullOrWhiteSpace(Student.ParentContactNumber)) missing.Add("Parent contact number");
            if (Student.DismissalMethod is null) missing.Add("Dismissal method");
            return missing;
        }
    }

    public const int CompletableDetails = 5;
}

public interface IStudentProfileService
{
    Task<StudentHeader?> HeaderAsync(int studentId, CancellationToken ct = default);
}

public sealed class StudentProfileService(IStudentService students, IClassService classes, IClassTeamService teams, IStudentPhotoStore photos,
    IIncidentService incidents, IStudentRecordsAccess access, IOptionsMonitor<AccountOptions> accounts, ICurrentUser user) : IStudentProfileService
{
    public async Task<StudentHeader?> HeaderAsync(int studentId, CancellationToken ct = default)
    {
        var student = await students.GetAsync(studentId, ct);
        if (student is null) return null;
        var year = await teams.CurrentYearAsync(ct);
        // Incident records follow Behavioural / Discipline's own rule: open to everyone while sign-in is off, otherwise the
        // Super Admin only (that controller has no staff access grant).
        var canSeeIncidents = !accounts.CurrentValue.RequireAuthentication || user.IsSuperAdmin;
        return new StudentHeader
        {
            Student = student,
            CurrentClass = await classes.GetAsync(student.ClassId, ct),
            Year = year,
            Team = year is null ? null : await teams.TeamAsync(student.ClassId, year.Id, ct),
            Photo = photos.Find(studentId),
            TransferCount = (await students.GetTransferHistoryAsync(studentId, ct)).Count,
            IncidentCount = canSeeIncidents ? (await incidents.ListAsync(new IncidentListQuery(StudentId: studentId), ct)).Count : null,
            CanEdit = await access.CanEditAsync(ct),
        };
    }
}
