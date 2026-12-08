using System.Globalization;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>
/// The signed-in student, if any: the student id comes only from the sign-in cookie's server-issued claim
/// (<see cref="AccountClaims.StudentId"/>, set from <see cref="AppUser.StudentId"/> at sign-in), and only for an authenticated
/// account in the <see cref="AppRoles.Student"/> role. Never from a route, query string, form field or header: every portal
/// page reads the student from here, so a student can only ever see their own records.
/// </summary>
public interface ICurrentStudent
{
    /// <summary>The signed-in account is a student account (whether or not its claim is usable).</summary>
    bool IsStudent { get; }

    /// <summary>The signed-in student's id, or null.</summary>
    int? StudentId { get; }

    /// <summary>The signed-in account's id (AspNetUsers.Id), for audit.</summary>
    string? UserId { get; }
}

public sealed class HttpCurrentStudent(IHttpContextAccessor accessor) : ICurrentStudent
{
    public bool IsStudent
    {
        get
        {
            var user = accessor.HttpContext?.User;
            return user?.Identity?.IsAuthenticated == true && user.IsInRole(AppRoles.Student);
        }
    }

    public int? StudentId =>
        IsStudent && int.TryParse(accessor.HttpContext!.User.FindFirst(AccountClaims.StudentId)?.Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out var id) ? id : null;

    public string? UserId => IsStudent ? accessor.HttpContext!.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value : null;
}

/// <summary>
/// Marks a controller or action of the Student Portal. While sign-in is required, a student account may open only endpoints
/// with this marker (everything else is refused by <see cref="StaffAccessFilter"/>); a staff account never opens them. The
/// Super Admin passes, as everywhere, but has no student identity, so portal pages show no student data to them.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class StudentPortalAttribute : Attribute;
