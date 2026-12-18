namespace SchoolManagement.Web.Data;

/// <summary>
/// Whether the app applies pending EF Core migrations when it starts. Off unless <c>Database:MigrateOnStartup</c> is
/// explicitly true (appsettings, an environment variable such as <c>Database__MigrateOnStartup=true</c>, or the command line
/// <c>--Database:MigrateOnStartup=true</c>). A missing setting never migrates: a migration on the live database needs the
/// owner's approval, a verified backup and one deliberate start with the setting turned on.
/// </summary>
public static class StartupMigrations
{
    public const string SettingKey = "Database:MigrateOnStartup";

    public static bool Enabled(IConfiguration configuration) => configuration.GetValue(SettingKey, false);
}
