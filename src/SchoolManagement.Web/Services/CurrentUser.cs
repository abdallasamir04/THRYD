using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;

namespace SchoolManagement.Web.Services;

/// <summary>
/// Who is making a change, for "Created by / Recorded by / Updated by" fields, and whose data a request may see.
/// With a signed-in account (the normal case) this is the account: its person (the staff record linked to the account on
/// the server, from the sign-in cookie's claims) and its role — the "Working as" cookie is ignored. Only when sign-in is
/// switched off (Authentication:Enabled=false: the current setting, and the tests) is it the "Working as" staff member: self-selected,
/// not verified.
/// </summary>
public interface ICurrentUser
{
    /// <summary>The role that will mark a signed-in Super Admin once sign-in exists.</summary>
    public const string SuperAdminRole = "SuperAdmin";

    string? Name { get; }
    int? StaffId { get; }
    bool IsVerified { get; }

    /// <summary>
    /// The Super Admin: full administrative access (Duty Audit, Floor Audit management and every module) without a staff
    /// identity. The application has no sign-in, so this is the Administration mode — a request with no staff member chosen
    /// under "Working as" (it always was the app's administrator view). Choosing a staff member under "Working as" leaves
    /// it, and that person's own permissions apply. Once sign-in exists, a signed-in user in the <see cref="SuperAdminRole"/>
    /// role. Not secure while there is no sign-in: anyone using the app without "Working as" is the Super Admin.
    /// </summary>
    bool IsSuperAdmin => false;

    /// <summary>
    /// The signed-in account's id (its sign-in record), read from the sign-in cookie that the server issued; null without a
    /// signed-in account (sign-in off, "Working as", background work). Never taken from a form, query string or other cookie.
    /// </summary>
    string? AccountId => null;

    /// <summary>The signed-in account's sign-in name (its e-mail address); null without a signed-in account.</summary>
    string? AccountUserName => null;
}

public static class CurrentUserNames
{
    public const string SuperAdmin = "Super Admin";

    /// <summary>
    /// The name recorded for whoever is working now: the signed-in user's name, else the "Working as" staff member, else
    /// "Super Admin" for the Administration mode (no staff record — none is invented). Null only outside a request.
    /// </summary>
    public static string? AccountName(this ICurrentUser user) => user.Name ?? (user.IsSuperAdmin ? SuperAdmin : null);
}

public sealed class HttpCurrentUser(IHttpContextAccessor accessor, SchoolDbContext db) : ICurrentUser
{
    public const string OperatorCookie = "sm.operator";

    private bool _loaded;
    private string? _name;
    private int? _staffId;

    public string? Name { get { Load(); return _name; } }
    public int? StaffId { get { Load(); return _staffId; } }
    public bool IsVerified => accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    public string? AccountId => IsVerified ? accessor.HttpContext!.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value : null;

    /// <inheritdoc />
    public string? AccountUserName => IsVerified ? accessor.HttpContext!.User.Identity!.Name : null;

    /// <inheritdoc />
    public bool IsSuperAdmin
    {
        get
        {
            var http = accessor.HttpContext;
            if (http is null) return false;                                     // background work is never the Super Admin
            if (http.User.Identity?.IsAuthenticated == true) return http.User.IsInRole(ICurrentUser.SuperAdminRole);
            return StaffId is null;                                             // Administration mode: no "Working as" identity
        }
    }

    private void Load()
    {
        if (_loaded) return;
        _loaded = true;
        var http = accessor.HttpContext;
        if (http is null) return;
        if (http.User.Identity is { IsAuthenticated: true } identity)
        {
            // The account's own person, set on the server at sign-in; never a cookie, query string or form value.
            _name = http.User.FindFirst(Accounts.AccountClaims.DisplayName)?.Value ?? identity.Name;
            _staffId = int.TryParse(http.User.FindFirst(Accounts.AccountClaims.StaffId)?.Value, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var claimId) ? claimId : null;
            return;
        }
        if (int.TryParse(http.Request.Cookies[OperatorCookie], out var id))
        {
            var staff = db.StaffMembers.AsNoTracking().Where(s => s.Id == id).Select(s => new { s.Id, s.FullName }).FirstOrDefault();
            if (staff is not null)
            {
                _staffId = staff.Id;
                _name = staff.FullName;
            }
        }
    }
}
