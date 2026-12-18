using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// The Health &amp; Clinic switches ("HealthClinic" section). Every default is the safe one and lives here, not in appsettings:
/// a missing setting keeps the module switched off and real medical data not approved.
/// </summary>
public sealed class HealthClinicOptions
{
    public const string Section = "HealthClinic";
    public const string DevelopmentBanner = "Development / test data only: real medical records are not authorised.";

    /// <summary>The module exists for this installation. False (the default): it is invisible and every /clinic address is 404.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Real medical records are authorised. False (the default) until the activation gates are closed; while false every clinic
    /// page carries <see cref="DevelopmentBanner"/>. The application refuses to start with it true and a development key.
    /// </summary>
    public bool RealDataApproved { get; set; }

    /// <summary>
    /// The connected database holds synthetic students only (the clinic-dev database, the test databases): clinic records may be
    /// entered there under the development key while <see cref="RealDataApproved"/> is false. False (the default) on every other
    /// database, including the live one. The application refuses to start with it true on a database whose name is not a
    /// synthetic one (<see cref="HealthClinicStartup.IsSyntheticDatabaseName"/>), or together with <see cref="RealDataApproved"/>.
    /// </summary>
    public bool SyntheticDataOnly { get; set; }

    /// <summary>
    /// Clinical records are locked: real medical data is not approved and the database is not synthetic (the live school while gates
    /// G1–G15 are open). The module is switched on and usable for its setup (overview counts, settings, permissions, the access log),
    /// but nothing that records or shows a student's clinic data opens, and no encryption key is loaded or created.
    /// </summary>
    public bool RecordsLocked => !SyntheticDataOnly && (!RealDataApproved || ProductionKeysMissing);

    /// <summary>
    /// Real medical data is approved, but this server has no production key: <c>HealthClinic:KeyRing</c> is not configured, or its
    /// folder holds no <c>clinic-key-v*.json</c> (a new host, 18 Dec 2026). Records then stay locked exactly as when real data is not
    /// approved (<see cref="RecordsLocked"/>): the module and its setup pages work, nothing is encrypted, decrypted or stored, and no
    /// certificate or key is loaded. Set by the application at startup from what is on disk (<see cref="ClinicKeyRingPresence"/>),
    /// never from configuration (the setter is not public, so the configuration binder ignores it). A key folder that holds keys is
    /// still read and checked at startup, and the application still refuses to start when those keys cannot be read.
    /// </summary>
    public bool ProductionKeysMissing { get; internal set; }

    /// <summary>Why records are locked, for the person who meets the lock.</summary>
    public string LockedMessage => RealDataApproved && ProductionKeysMissing ? KeysMissingMessage : RecordsLockedMessage;

    public string LockedBanner => RealDataApproved && ProductionKeysMissing ? KeysMissingBanner : RecordsLockedBanner;

    public const string KeysMissingMessage =
        "Clinical records are locked on this server: the Health & Clinic encryption keys are not installed here yet. Overview, settings, " +
        "permissions and the access log are available; visits, health profiles, medicines, injuries, sick notes and documents open once " +
        "the keys are installed and the application is restarted.";

    public const string KeysMissingBanner =
        "Clinical records are locked on this server until the Health & Clinic encryption keys are installed. Setup only: no clinic record is stored or shown.";

    public const string RecordsLockedMessage =
        "Clinical records are locked: real medical data is not yet approved for this school. Overview, settings, permissions and the " +
        "access log are available; visits, health profiles, medicines, injuries, sick notes and documents open once the approvals are complete.";

    public const string RecordsLockedBanner =
        "Clinical records are locked until real medical data is approved (legal, security and governance gates G1–G15). Setup only.";

    /// <summary>The production clinic key ring (certificate-wrapped AES-256 keys). Not configured: no production key exists.</summary>
    public ClinicKeyRingOptions KeyRing { get; set; } = new();

    /// <summary>How long a break-glass session lasts (minutes, 5–120; default 30).</summary>
    public int BreakGlassMinutes { get; set; } = 30;

    /// <summary>
    /// Where the development encryption key is kept: a folder outside the repository and the web root. Default:
    /// %LOCALAPPDATA%\THRYD\HealthClinic\dev-keys. The key is created there (random) only the first time encryption is used.
    /// </summary>
    public string? DevelopmentKeyDirectory { get; set; }

    public const int MinBreakGlassMinutes = 5;
    public const int MaxBreakGlassMinutes = 120;

    public TimeSpan BreakGlassDuration => TimeSpan.FromMinutes(Math.Clamp(BreakGlassMinutes, MinBreakGlassMinutes, MaxBreakGlassMinutes));

    public static string DefaultDevelopmentKeyDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "THRYD", "HealthClinic", "dev-keys");
}

/// <summary>
/// "HealthClinic:KeyRing": where the production clinic keys are kept and which certificate wraps them (blueprint D14 Part 2).
/// Both values are required together; neither is a secret. The certificate (with its private key) and the key folder are backed
/// up separately from the database under the DPO's custody: losing either loses the records.
/// </summary>
public sealed class ClinicKeyRingOptions
{
    /// <summary>An absolute folder outside the application, its repository, wwwroot and App_Data.</summary>
    public string? Directory { get; set; }

    /// <summary>The SHA-1 thumbprint of the RSA certificate (3072 bits or more) whose public key wraps each data key.</summary>
    public string? CertificateThumbprint { get; set; }

    /// <summary>"CurrentUser" (default) or "LocalMachine": the Windows certificate store holding the certificate (store "My").</summary>
    public string? CertificateStore { get; set; }

    /// <summary>
    /// Optional, for hosts whose application cannot use a Windows certificate store (shared hosting): an absolute path to a
    /// PKCS#12 (.pfx) file holding the certificate and its private key, under the same location rule as <see cref="Directory"/>.
    /// When set, <see cref="CertificateStore"/> is not used; the file's certificate must have <see cref="CertificateThumbprint"/>.
    /// The private key is loaded in memory only (never written to a user profile or store).
    /// </summary>
    public string? CertificateFile { get; set; }

    /// <summary>
    /// The password of <see cref="CertificateFile"/>. Supply it only through the host's environment
    /// (<c>HealthClinic__KeyRing__CertificatePassword</c>), never in a settings file, the repository or a deployment package.
    /// </summary>
    public string? CertificatePassword { get; set; }

    /// <summary>
    /// Opt-in for hosts where the application folder is the only writable place (default false): <see cref="Directory"/> and
    /// <see cref="CertificateFile"/> may then lie inside the application's <c>App_Data</c> folder, which is never served, never
    /// committed (App_Data/.gitignore) and never in the deployment package. Everywhere else in the application stays refused.
    /// With it, both may also be given relative to the application folder (e.g. <c>App_Data/clinic-keyring</c>).
    /// </summary>
    public bool AllowInsideApplicationData { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Directory) || !string.IsNullOrWhiteSpace(CertificateThumbprint);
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
/// accounts and the Accounts security review; until real medical data is approved this answer is recorded, not enforced.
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
    /// Refuses to start when: synthetic and real data are both claimed; records are allowed under the development key on a database
    /// that is not synthetic; or a production key ring that holds keys cannot be read. Real medical data approved on a server with no
    /// production key (<see cref="HealthClinicOptions.ProductionKeysMissing"/>) starts with records locked and a warning in the log.
    /// Never creates key material (the development key is created only at first use, on a synthetic database).
    /// </summary>
    public static void Validate(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<HealthClinicOptions>>().Value;
        if (options.SyntheticDataOnly && options.RealDataApproved)
            throw new InvalidOperationException(
                "HealthClinic:SyntheticDataOnly and HealthClinic:RealDataApproved are both true. A database is either synthetic or real: " +
                "set SyntheticDataOnly to false.");
        if (options.SyntheticDataOnly)
        {
            // Only a database whose name says it is synthetic may take records under the development key (never the live one).
            using var scope = services.CreateScope();
            var name = scope.ServiceProvider.GetRequiredService<SchoolManagement.Web.Data.SchoolDbContext>().Database.GetDbConnection().Database;
            if (!IsSyntheticDatabaseName(name))
                throw new InvalidOperationException(
                    $"HealthClinic:SyntheticDataOnly is true, but the database '{name}' is not a synthetic database " +
                    "(SchoolManagementDb_ClinicDev… or SchoolManagementDb_Test…). Remove the setting: clinical records stay locked on real data.");
            // Synthetic files never share the production folder (default App_Data/clinic-files): a synthetic database names its own.
            var config = services.GetRequiredService<IConfiguration>();
            if (string.IsNullOrWhiteSpace(config["Storage:ClinicFiles"]))
                throw new InvalidOperationException(
                    "HealthClinic:SyntheticDataOnly is true, but Storage:ClinicFiles is not set: synthetic clinic files would be written to the " +
                    "production folder App_Data/clinic-files. Set Storage:ClinicFiles to a separate folder (the clinic-dev profile uses App_Data/clinic-dev/clinic-files).");
        }
        // Real data approved, but no production key on this server: records stay locked (RecordsLocked), the module's setup pages
        // work and nothing is loaded; the rest of THRYD starts. Keys that exist are still checked below.
        if (options.RealDataApproved && options.ProductionKeysMissing && !options.SyntheticDataOnly)
        {
            services.GetService<ILoggerFactory>()?.CreateLogger("SchoolManagement.Web.Services.HealthClinic.HealthClinicStartup").LogWarning(
                "Health & Clinic: real medical data is approved, but no production key ring is installed on this server " +
                "(HealthClinic:KeyRing is not configured or its folder holds no key). Clinical records stay locked; the module's setup " +
                "pages are available. Install the key ring and restart to open records. Never run 'clinic-keyring init' where encrypted values exist.");
            return;
        }
        var keys = services.GetRequiredService<IClinicKeyRing>();
        if (options.RealDataApproved && (keys.IsDevelopmentKey || keys is UnavailableClinicKeyRing))
            throw new InvalidOperationException(
                "HealthClinic:RealDataApproved is true, but the Health & Clinic encryption key is a development key or no key. Real " +
                "medical records need the production key ring (HealthClinic:KeyRing). Set HealthClinic:RealDataApproved to false.");
        // A configured production key ring must unwrap now, not at the first record: a wrong certificate is found at startup.
        if (keys is ProductionClinicKeyRing production)
        {
            try { production.Verify(); }
            catch (ClinicCryptoException e)
            {
                throw new InvalidOperationException("HealthClinic:KeyRing is configured but its keys cannot be read: " + e.Message, e);
            }
        }
    }

    /// <summary>
    /// The databases that hold synthetic students only: the clinic development database and the test databases. Rehearsal copies of
    /// the live database (SchoolManagementDb_Rehearsal…) hold real students and are not synthetic.
    /// </summary>
    public static bool IsSyntheticDatabaseName(string? name) =>
        name is not null && (name.StartsWith("SchoolManagementDb_ClinicDev", StringComparison.OrdinalIgnoreCase)
                             || name.StartsWith("SchoolManagementDb_Test", StringComparison.OrdinalIgnoreCase));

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
