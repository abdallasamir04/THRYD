using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AcademicHomework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Homework",
                table: "AcademicMaterialRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomeworkNote",
                table: "AcademicMaterialRecords",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "HomeworkSubmittedAt",
                table: "AcademicMaterialRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AcademicMaterials_Homework",
                table: "AcademicMaterialRecords",
                sql: "[Homework] IS NULL OR [Homework] IN (2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AcademicMaterials_HomeworkNote",
                table: "AcademicMaterialRecords",
                sql: "[HomeworkNote] IS NULL OR [Homework] IN (2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AcademicMaterials_HomeworkSubmittedAt",
                table: "AcademicMaterialRecords",
                sql: "([Homework] = 2 AND [HomeworkSubmittedAt] IS NOT NULL) OR (([Homework] IS NULL OR [Homework] <> 2) AND [HomeworkSubmittedAt] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AcademicMaterials_Homework",
                table: "AcademicMaterialRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AcademicMaterials_HomeworkNote",
                table: "AcademicMaterialRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AcademicMaterials_HomeworkSubmittedAt",
                table: "AcademicMaterialRecords");

            migrationBuilder.DropColumn(
                name: "Homework",
                table: "AcademicMaterialRecords");

            migrationBuilder.DropColumn(
                name: "HomeworkNote",
                table: "AcademicMaterialRecords");

            migrationBuilder.DropColumn(
                name: "HomeworkSubmittedAt",
                table: "AcademicMaterialRecords");
        }
    }
}
