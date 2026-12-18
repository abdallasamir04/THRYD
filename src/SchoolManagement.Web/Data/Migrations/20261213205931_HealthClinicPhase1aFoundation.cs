using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HealthClinicPhase1aFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_GuardianConsents_Purpose",
                table: "GuardianConsents");

            migrationBuilder.AddColumn<byte>(
                name: "Action",
                table: "SensitiveAccessLogs",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BreakGlassSessionId",
                table: "SensitiveAccessLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "SensitiveAccessLogs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SubjectStudentId",
                table: "SensitiveAccessLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "GuardianConsents",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ValidFrom",
                table: "GuardianConsents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ValidUntil",
                table: "GuardianConsents",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HealthBreakGlassSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorUserAccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActorAccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ActorDisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    ActorIsIndividual = table.Column<bool>(type: "bit", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ReasonAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NotificationCreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    ReviewOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthBreakGlassSessions", x => x.Id);
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Acknowledged", "[ReasonAcknowledged] = 1");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Expiry", "[ExpiresAt] > [StartedAt]");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Reason", "LEN([Reason]) >= 20");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Reviewed", "[ReviewStatus] = 1 OR ([ReviewOutcome] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ReviewedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_ReviewOutcome", "[ReviewOutcome] IS NULL OR [ReviewOutcome] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_ReviewStatus", "[ReviewStatus] IN (1, 2)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_BreakGlass",
                table: "SensitiveAccessLogs",
                column: "BreakGlassSessionId",
                filter: "[BreakGlassSessionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "At" })
                .Annotation("SqlServer:Include", new[] { "Action", "Actor" });

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_Subject_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "SubjectStudentId", "At" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SensitiveAccessLogs_Action",
                table: "SensitiveAccessLogs",
                sql: "[Action] IS NULL OR [Action] BETWEEN 1 AND 6");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GuardianConsents_Purpose",
                table: "GuardianConsents",
                sql: "[Purpose] BETWEEN 1 AND 8");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GuardianConsents_Scope",
                table: "GuardianConsents",
                sql: "[Scope] IS NULL OR ([Scope] <> N'' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GuardianConsents_ScopePurpose",
                table: "GuardianConsents",
                sql: "[Scope] IS NULL OR [Purpose] = 6");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GuardianConsents_Validity",
                table: "GuardianConsents",
                sql: "[ValidUntil] IS NULL OR [ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil]");

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_ActorUserAccountId_StudentId_EndedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "ActorUserAccountId", "StudentId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_ReviewStatus_StartedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "ReviewStatus", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_StudentId_StartedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "StudentId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once Phase 1a holds data: dropping the table or columns would destroy break-glass evidence,
            // access-log detail or health consents, and the 1–5 purpose check cannot be restored over purposes 6–8. The whole
            // rollback stops (the migration transaction is rolled back) and nothing is dropped. EXEC: the batch compiles even
            // where the columns do not exist (idempotent scripts).
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (SELECT 1 FROM [HealthBreakGlassSessions])
                   OR EXISTS (SELECT 1 FROM [SensitiveAccessLogs]
                              WHERE [Action] IS NOT NULL OR [SubjectStudentId] IS NOT NULL OR [Reason] IS NOT NULL OR [BreakGlassSessionId] IS NOT NULL)
                   OR EXISTS (SELECT 1 FROM [GuardianConsents]
                              WHERE [Purpose] > 5 OR [Scope] IS NOT NULL OR [ValidFrom] IS NOT NULL OR [ValidUntil] IS NOT NULL)
                    THROW 50001, N''HealthClinicPhase1aFoundation cannot be rolled back: Health & Clinic data exists (break-glass sessions, access-log detail or health consents). Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "HealthBreakGlassSessions");

            migrationBuilder.DropIndex(
                name: "IX_SensitiveAccessLogs_BreakGlass",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_SensitiveAccessLogs_Module_At",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropIndex(
                name: "IX_SensitiveAccessLogs_Module_Subject_At",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SensitiveAccessLogs_Action",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GuardianConsents_Purpose",
                table: "GuardianConsents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GuardianConsents_Scope",
                table: "GuardianConsents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GuardianConsents_ScopePurpose",
                table: "GuardianConsents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GuardianConsents_Validity",
                table: "GuardianConsents");

            migrationBuilder.DropColumn(
                name: "Action",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropColumn(
                name: "BreakGlassSessionId",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropColumn(
                name: "SubjectStudentId",
                table: "SensitiveAccessLogs");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "GuardianConsents");

            migrationBuilder.DropColumn(
                name: "ValidFrom",
                table: "GuardianConsents");

            migrationBuilder.DropColumn(
                name: "ValidUntil",
                table: "GuardianConsents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GuardianConsents_Purpose",
                table: "GuardianConsents",
                sql: "[Purpose] BETWEEN 1 AND 5");
        }
    }
}
