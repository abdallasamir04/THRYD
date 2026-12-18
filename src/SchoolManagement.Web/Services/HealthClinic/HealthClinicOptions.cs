using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// The Health &amp; Clinic switches ("HealthClinic" section). Clinic records are stored in the database like every other module's
/// records and are reached through the clinic permissions, consent and the access log; nothing depends on the server.
/// </summary>
public sealed class HealthClinicOptions
{
    public const string Section = "HealthClinic";

    /// <summary>The module exists for this installation. False (the default): it is invisible and every /clinic address is 404.</summary>
    public bool Enabled { get; set; }

    /// <summary>How long a break-glass session lasts (minutes, 5–120; default 30).</summary>
    public int BreakGlassMinutes { get; set; } = 30;

    public const int MinBreakGlassMinutes = 5;
    public const int MaxBreakGlassMinutes = 120;

    public TimeSpan BreakGlassDuration => TimeSpan.FromMinutes(Math.Clamp(BreakGlassMinutes, MinBreakGlassMinutes, MaxBreakGlassMinutes));
}

/// <summary>
/// Whether a signed-in Super Admin account is an <b>individual</b> one (blueprint O15, gate G15): the account belongs to one real
/// person. THRYD knows this only from the account record itself:
/// <list type="bullet">
/// <item>the account is signed in (verified), active, and holds the Super Admin role;</item>
/// <item>it is linked to exactly one staff record (the database keeps one account per person);</item>
/// <item>it is not the shared Super Admin account (<c>Accounts:SuperAdminEmail</c>, which has no person).</item>
/// </list>
/// The Super Admin creates such an account by giving a staff member's own account the Super Admin role on the Accounts page. A
/// typed name or a password re-entry never makes an account individual. Gate G15 still needs the owner to create the personal
/// accounts and the Accounts security review. Break-glass needs an individual account.
/// </summary>
public sealed class LinkedPersonSuperAdminPolicy(SchoolManagement.Web.Data.SchoolDbContext db,
    IOptionsMonitor<SchoolManagement.Web.Services.Accounts.AccountOptions> accounts) : IIndividualAccountPolicy
{
    public async Task<bool> IsIndividualAsync(ICurrentUser user, CancellationToken ct = default)
    {
        if (!user.IsVerified || !user.IsSuperAdmin || string.IsNullOrEmpty(user.AccountId)) return false;
        var shared = accounts.CurrentValue.SuperAdminEmail.Trim().ToUpperInvariant();
        var account = await db.Users.AsNoTracking().Where(u => u.Id == user.AccountId)
            .Select(u => new { u.StaffMemberId, u.StudentId, u.IsDisabled, u.NormalizedEmail, u.NormalizedUserName }).FirstOrDefaultAsync(ct);
        if (account is null || account.IsDisabled || account.StaffMemberId is null || account.StudentId is not null) return false;
        if (account.NormalizedEmail == shared || account.NormalizedUserName == shared) return false;
        var role = await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id
                          where ur.UserId == user.AccountId && r.Name == SchoolManagement.Web.Entities.AppRoles.SuperAdmin select ur.UserId).AnyAsync(ct);
        if (!role) return false;
        return await db.StaffMembers.AsNoTracking().AnyAsync(s => s.Id == account.StaffMemberId && s.ArchivedAt == null, ct);
    }
}

/// <summary>
/// Whether the signed-in account is a verified <b>individual</b> Super Admin account: one person, their own credentials
/// (blueprint O15, gate G15). The application uses <see cref="LinkedPersonSuperAdminPolicy"/>: the shared Super Admin account is
/// never individual. A typed name or a password re-entry never makes an account individual.
/// </summary>
public interface IIndividualAccountPolicy
{
    Task<bool> IsIndividualAsync(ICurrentUser user, CancellationToken ct = default);
}

/// <summary>No account is individual (tests that need the strictest answer). The application uses <see cref="LinkedPersonSuperAdminPolicy"/>.</summary>
public sealed class NoIndividualAccountsYet : IIndividualAccountPolicy
{
    public Task<bool> IsIndividualAsync(ICurrentUser user, CancellationToken ct = default) => Task.FromResult(false);
}

/// <summary>Checks made once when the application starts.</summary>
public static class HealthClinicStartup
{
    /// <summary>
    /// With the module switched on, refuses to start against a database that is missing migrations (for example a database still
    /// waiting for the approved Health &amp; Clinic rollout): the clinic's pages and services need every one of its tables, and a
    /// half-migrated database would otherwise fail page by page ("Invalid object name …"). Only reads the migration history; never
    /// migrates (migrations are applied only by Database:MigrateOnStartup, which runs before this). Switched off: nothing is read.
    /// </summary>
    public static async Task EnsureSchemaAsync(IServiceProvider services, CancellationToken ct = default)
    {
        if (!services.GetRequiredService<IOptions<HealthClinicOptions>>().Value.Enabled) return;
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolManagement.Web.Data.SchoolDbContext>();
        var pending = (await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.GetPendingMigrationsAsync(db.Database, ct)).ToList();
        if (pending.Count > 0)
            throw new InvalidOperationException(
                $"HealthClinic:Enabled is true, but the database '{db.Database.GetDbConnection().Database}' is missing {pending.Count} " +
                $"migration(s) ({string.Join(", ", pending)}). Switch Health & Clinic off for this database, or apply the migrations " +
                "through the approved rollout first. Nothing was changed.");
    }
}
