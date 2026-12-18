using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Health &amp; Clinic, Phase 1f (owner control, 15 Dec 2026): the Super Admin's own explicit clinical permissions
    /// (ClinicAccountGrants), the medicine catalogue (ClinicMedicines, linked from orders and standing orders) and the
    /// controlled-dose store check and witness on the administration record. Additive only; Down refuses (THROW 50005) once
    /// any of it holds data.
    /// </summary>
    public partial class HealthClinicPhase1fOwnerControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MedicineId",
                table: "StandingOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MedicineId",
                table: "MedicationAuthorizations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ControlledStoreChecked",
                table: "MedicationAdministrations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WitnessName",
                table: "MedicationAdministrations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WitnessStaffId",
                table: "MedicationAdministrations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicAccountGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAccountGrants", x => x.Id);
                    table.CheckConstraint("CK_ClinicAccountGrants_Permission", "[Permission] BETWEEN 1 AND 99");
                    table.CheckConstraint("CK_ClinicAccountGrants_Revoked", "([RevokedAt] IS NULL AND [RevokedBy] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedBy] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicAccountGrants_AspNetUsers_AccountId",
                        column: x => x.AccountId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsControlled = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_MedicineId",
                table: "StandingOrders",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_MedicineId",
                table: "MedicationAuthorizations",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_WitnessStaffId",
                table: "MedicationAdministrations",
                column: "WitnessStaffId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MedicationAdministrations_Witness",
                table: "MedicationAdministrations",
                sql: "[WitnessStaffId] IS NULL OR [ByStaffId] IS NULL OR [WitnessStaffId] <> [ByStaffId]");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAccountGrants_GrantedAt",
                table: "ClinicAccountGrants",
                column: "GrantedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAccountGrants_OneLive",
                table: "ClinicAccountGrants",
                columns: new[] { "AccountId", "Permission" },
                unique: true,
                filter: "[RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicines_Product",
                table: "ClinicMedicines",
                columns: new[] { "Name", "Strength", "Form" },
                unique: true,
                filter: "[Strength] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicationAdministrations_StaffMembers_WitnessStaffId",
                table: "MedicationAdministrations",
                column: "WitnessStaffId",
                principalTable: "StaffMembers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicationAuthorizations_ClinicMedicines_MedicineId",
                table: "MedicationAuthorizations",
                column: "MedicineId",
                principalTable: "ClinicMedicines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StandingOrders_ClinicMedicines_MedicineId",
                table: "StandingOrders",
                column: "MedicineId",
                principalTable: "ClinicMedicines",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once Phase 1f holds data: dropping these tables and columns would lose the Super Admin's
            // clinical-access history, the medicine catalogue and controlled-dose witness records. The whole rollback stops and
            // nothing is dropped. EXEC: the batch compiles even where the objects do not exist.
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (SELECT 1 FROM [ClinicAccountGrants])
                   OR EXISTS (SELECT 1 FROM [ClinicMedicines])
                   OR EXISTS (SELECT 1 FROM [MedicationAdministrations] WHERE [WitnessStaffId] IS NOT NULL OR [ControlledStoreChecked] = 1)
                    THROW 50005, N''HealthClinicPhase1fOwnerControl cannot be rolled back: Super Admin clinical grants, catalogue medicines or controlled-dose records exist. Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_MedicationAdministrations_StaffMembers_WitnessStaffId",
                table: "MedicationAdministrations");

            migrationBuilder.DropForeignKey(
                name: "FK_MedicationAuthorizations_ClinicMedicines_MedicineId",
                table: "MedicationAuthorizations");

            migrationBuilder.DropForeignKey(
                name: "FK_StandingOrders_ClinicMedicines_MedicineId",
                table: "StandingOrders");

            migrationBuilder.DropTable(
                name: "ClinicAccountGrants");

            migrationBuilder.DropTable(
                name: "ClinicMedicines");

            migrationBuilder.DropIndex(
                name: "IX_StandingOrders_MedicineId",
                table: "StandingOrders");

            migrationBuilder.DropIndex(
                name: "IX_MedicationAuthorizations_MedicineId",
                table: "MedicationAuthorizations");

            migrationBuilder.DropIndex(
                name: "IX_MedicationAdministrations_WitnessStaffId",
                table: "MedicationAdministrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MedicationAdministrations_Witness",
                table: "MedicationAdministrations");

            migrationBuilder.DropColumn(
                name: "MedicineId",
                table: "StandingOrders");

            migrationBuilder.DropColumn(
                name: "MedicineId",
                table: "MedicationAuthorizations");

            migrationBuilder.DropColumn(
                name: "ControlledStoreChecked",
                table: "MedicationAdministrations");

            migrationBuilder.DropColumn(
                name: "WitnessName",
                table: "MedicationAdministrations");

            migrationBuilder.DropColumn(
                name: "WitnessStaffId",
                table: "MedicationAdministrations");
        }
    }
}
