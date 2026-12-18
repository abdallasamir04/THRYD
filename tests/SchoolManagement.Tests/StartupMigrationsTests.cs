using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SchoolManagement.Web.Data;

namespace SchoolManagement.Tests;

/// <summary>
/// Pending migrations are applied at startup only when Database:MigrateOnStartup is explicitly true. A missing setting must
/// never migrate the live database (StudentAffairsFoundation reached it on 12 Dec 2026 through a normal start).
/// </summary>
public sealed class StartupMigrationsTests
{
    private static IConfiguration Config(Action<IConfigurationBuilder> build)
    {
        var builder = new ConfigurationBuilder();
        build(builder);
        return builder.Build();
    }

    private static IConfiguration Values(params (string Key, string? Value)[] values) =>
        Config(b => b.AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))));

    [Fact]
    public void A_missing_setting_does_not_migrate()
    {
        Assert.False(StartupMigrations.Enabled(Values()));
        Assert.False(StartupMigrations.Enabled(Values(("Database:Other", "true"), ("ConnectionStrings:SchoolDb", "Server=.;Database=x"))));
    }

    [Theory]
    [InlineData("false")]
    [InlineData("False")]
    public void An_explicit_false_does_not_migrate(string value) =>
        Assert.False(StartupMigrations.Enabled(Values((StartupMigrations.SettingKey, value))));

    [Theory]
    [InlineData("")]
    [InlineData("yes")]
    public void A_malformed_value_stops_the_start_instead_of_migrating(string value) =>
        Assert.Throws<InvalidOperationException>(() => StartupMigrations.Enabled(Values((StartupMigrations.SettingKey, value))));

    [Theory]
    [InlineData("true")]
    [InlineData("True")]
    public void An_explicit_true_migrates(string value) =>
        Assert.True(StartupMigrations.Enabled(Values((StartupMigrations.SettingKey, value))));

    [Fact]
    public void A_deliberate_override_still_wins_over_the_settings_file()
    {
        // appsettings.json says false; a command-line or environment override for one controlled start turns it on.
        var fromFile = (StartupMigrations.SettingKey, "false");
        Assert.True(StartupMigrations.Enabled(Config(b => b.AddInMemoryCollection([new(fromFile.Item1, fromFile.Item2)])
            .AddCommandLine(["--Database:MigrateOnStartup=true"]))));

        var name = "THRYD_STARTUP_TEST_" + Guid.NewGuid().ToString("N")[..8] + "_";
        Environment.SetEnvironmentVariable(name + "Database__MigrateOnStartup", "true");
        try
        {
            Assert.True(StartupMigrations.Enabled(Config(b => b.AddInMemoryCollection([new(fromFile.Item1, fromFile.Item2)])
                .AddEnvironmentVariables(name))));
        }
        finally { Environment.SetEnvironmentVariable(name + "Database__MigrateOnStartup", null); }

        // ...and an explicit false on the command line turns it off again.
        Assert.False(StartupMigrations.Enabled(Config(b => b.AddInMemoryCollection([new(StartupMigrations.SettingKey, "true")])
            .AddCommandLine(["--Database:MigrateOnStartup=false"]))));
    }

    private static string WebProject([System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
    {
        var dir = Path.GetDirectoryName(sourceFile);
        while (dir is not null && !File.Exists(Path.Combine(dir, "SchoolManagement.sln"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(dir!, "src", "SchoolManagement.Web");
    }

    [Fact]
    public void Program_decides_through_the_safe_default()
    {
        var program = File.ReadAllText(Path.Combine(WebProject(), "Program.cs"));
        Assert.Contains("StartupMigrations.Enabled(app.Configuration)", program);
        Assert.DoesNotContain("\"Database:MigrateOnStartup\", true", program);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(program, @"MigrateAsync\("));
    }

    [Fact]
    public void The_shipped_settings_keep_automatic_migrations_off()
    {
        foreach (var file in Directory.GetFiles(WebProject(), "appsettings*.json"))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
            if (json.RootElement.TryGetProperty("Database", out var database) && database.TryGetProperty("MigrateOnStartup", out var migrate))
                Assert.True(migrate.ValueKind == JsonValueKind.False, $"{Path.GetFileName(file)} turns automatic migrations on.");
        }
        Assert.False(StartupMigrations.Enabled(new ConfigurationBuilder().SetBasePath(WebProject()).AddJsonFile("appsettings.json").Build()));
    }
}
