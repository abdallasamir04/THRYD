using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolGradeActivation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // One row per grade of the school structure (Pre-K … G12): Pre-K to G10 active as today, G11 and G12 not activated.
            // No existing row of any other table is read or changed: classes, students and their grades stay exactly as they are.
            migrationBuilder.CreateTable(
                name: "SchoolGrades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActivatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActivatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolGrades", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "SchoolGrades",
                columns: new[] { "Id", "ActivatedAt", "ActivatedBy", "ActivatedByStaffId", "Code", "CreatedAt", "IsActive", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, null, null, null, "PREK", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, null, null, null, "KG1", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, null, null, null, "KG2", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, null, null, null, "G1", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, null, null, null, "G2", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, null, null, null, "G3", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, null, null, null, "G4", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, null, null, null, "G5", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9, null, null, null, "G6", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, null, null, null, "G7", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 11, null, null, null, "G8", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 12, null, null, null, "G9", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 13, null, null, null, "G10", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 14, null, null, null, "G11", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 15, null, null, null, "G12", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolGrades_Code",
                table: "SchoolGrades",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rolling back drops the grade states. Once the school has activated a grade it refuses instead, so the record of who
            // activated it, and when, is never lost by a rollback: restore the pre-migration backup to undo it after use.
            migrationBuilder.Sql("""
                EXEC(N'IF EXISTS (SELECT 1 FROM [SchoolGrades] WHERE [ActivatedAt] IS NOT NULL)
                    THROW 50008, N''SchoolGradeActivation cannot be rolled back: a grade has been activated. Nothing was changed.'', 1;');
                """);

            migrationBuilder.DropTable(
                name: "SchoolGrades");
        }
    }
}
