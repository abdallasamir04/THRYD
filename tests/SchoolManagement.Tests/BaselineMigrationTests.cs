using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Data.Migrations;

namespace SchoolManagement.Tests;

/// <summary>
/// The 66 historical migrations were replaced by one Baseline (record docs/erp/MIGRATION_BASELINE_2026-12-18.md). The
/// shared test database is built by it (the fixture creates it from the migrations), so the whole suite runs on a Baseline
/// database. These tests pin what the Baseline must keep beyond the EF model: the two weekly-period triggers byte for byte
/// as on live, the column defaults the old migrations left, the six document types seeded with SQL, and a refused rollback
/// (it replaces the module rollback guards THROW 50001–50008 of the removed migrations).
/// </summary>
[Collection("db")]
public sealed class BaselineMigrationTests(DbFixture fx)
{
    private const string BaselineId = "20261218040517_Baseline";

    [Fact]
    public async Task The_code_has_only_the_Baseline_and_the_test_database_is_at_it_with_nothing_pending()
    {
        await using var db = fx.NewContext();
        Assert.Equal(new[] { BaselineId }, db.Database.GetMigrations().ToArray());
        Assert.Contains(BaselineId, await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Rolling_back_the_Baseline_is_refused_and_drops_nothing()
    {
        var down = new Baseline().DownOperations;
        var guard = Assert.IsType<SqlOperation>(Assert.Single(down));                       // no DropTable at all
        Assert.Contains("THROW 50009", guard.Sql);

        await using var db = fx.NewContext();
        var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(guard.Sql));
        Assert.Equal(50009, ex.Number);
        Assert.Contains(BaselineId, await db.Database.GetAppliedMigrationsAsync());
    }

    [Theory]
    [InlineData(SchoolDbContext.WorkloadLimitTrigger, Baseline.WorkloadLimitTriggerSql)]
    [InlineData(SchoolDbContext.TimetableLimitTrigger, Baseline.TimetableLimitTriggerSql)]
    public async Task The_Baseline_creates_each_weekly_period_trigger_exactly_as_on_live(string trigger, string expected)
    {
        await using var db = fx.NewContext();
        var definition = await db.Database
            .SqlQueryRaw<string>("SELECT OBJECT_DEFINITION(OBJECT_ID(N'dbo." + trigger + "')) AS [Value]").SingleAsync();
        Assert.Equal(expected, definition);                                                    // same bytes as sys.sql_modules on live
        Assert.Contains("THROW 51000", definition);
        Assert.Contains("> 24", definition);
        var enabled = await db.Database
            .SqlQueryRaw<int>("SELECT CAST(1 - is_disabled AS int) AS [Value] FROM sys.triggers WHERE name = {0}", trigger).SingleAsync();
        Assert.Equal(1, enabled);
    }

    [Fact]
    public async Task The_Baseline_keeps_the_column_defaults_the_old_migrations_left()
    {
        var expected = new (string Table, string Column, string Definition)[]
        {
            ("AcademicMaterialRecords", "CreatedAt", "('0001-01-01T00:00:00.0000000')"),
            ("ClinicMedicines", "IsAntibiotic", "(CONVERT([bit],(0)))"),
            ("ClinicVisits", "Stage", "(CONVERT([tinyint],(0)))"),
            ("ClinicVisits", "TeacherNotified", "(CONVERT([bit],(0)))"),
            ("ClinicVisits", "Urgency", "(CONVERT([tinyint],(0)))"),
            ("DutyAssignments", "FollowUpRequired", "(CONVERT([bit],(0)))"),
            ("Incidents", "IsDraft", "(CONVERT([bit],(0)))"),
            ("MedicationAdministrations", "ControlledStoreChecked", "(CONVERT([bit],(0)))"),
            ("PtcEvents", "EndDate", "('0001-01-01')"),
            ("PtcEvents", "StartDate", "('0001-01-01')"),
            ("StudentDocumentTypes", "IsRecommended", "(CONVERT([bit],(0)))"),
            ("StudentDocumentTypes", "RecordsComputerIssued", "(CONVERT([bit],(0)))"),
            ("StudentGuardians", "HasEducationalGuardianship", "(CONVERT([bit],(0)))"),
            ("Classes", "Capacity", "((22))"),                                              // new classes default to 22 (from the model)
        };
        await using var db = fx.NewContext();
        foreach (var (table, column, definition) in expected)
        {
            var actual = await db.Database.SqlQueryRaw<string>(
                "SELECT dc.definition AS [Value] FROM sys.default_constraints dc WHERE dc.parent_object_id = OBJECT_ID({0}) AND COL_NAME(dc.parent_object_id, dc.parent_column_id) = {1}",
                "dbo." + table, column).SingleOrDefaultAsync();
            Assert.True(actual == definition, $"{table}.{column}: expected default {definition}, found {actual ?? "none"}.");
        }
    }

    [Fact]
    public async Task The_Baseline_seeds_the_six_admission_document_types_the_old_migration_added_with_SQL()
    {
        await using var db = fx.NewContext();
        var names = await db.StudentDocumentTypes.Select(t => t.Name).ToListAsync();
        foreach (var name in new[] { "Proof of residence (utility bill)", "Health insurance card", "Educational guardianship order",
                                     "Equivalency or placement decision", "Inclusion committee decision", "Previous school financial clearance" })
            Assert.Equal(1, names.Count(n => n == name));
        Assert.True(names.Count >= 14);
    }
}
