using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StaffRecordsWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffNotes_Category",
                table: "StaffNotes");

            migrationBuilder.AddColumn<string>(
                name: "ArabicText",
                table: "StaffQualifications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DegreeType",
                table: "StaffQualifications",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentReference",
                table: "StaffQualifications",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Faculty",
                table: "StaffQualifications",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceValueId",
                table: "StaffQualifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SupportingDocumentId",
                table: "StaffQualifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationNote",
                table: "StaffQualifications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VerificationStatus",
                table: "StaffQualifications",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt",
                table: "StaffQualifications",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerifiedBy",
                table: "StaffQualifications",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacedById",
                table: "StaffNotes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TranslatedBy",
                table: "StaffNotes",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Translation",
                table: "StaffNotes",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContractStatus",
                table: "StaffMembers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Entity",
                table: "StaffChangeLogs",
                type: "varchar(30)",
                unicode: false,
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EntityId",
                table: "StaffChangeLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "StaffChangeLogs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffQualifications_SourceValueId",
                table: "StaffQualifications",
                column: "SourceValueId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffQualifications_SupportingDocumentId",
                table: "StaffQualifications",
                column: "SupportingDocumentId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffQualifications_Status",
                table: "StaffQualifications",
                sql: "[VerificationStatus] BETWEEN 1 AND 4");

            migrationBuilder.CreateIndex(
                name: "IX_StaffNotes_ReplacedById",
                table: "StaffNotes",
                column: "ReplacedById");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffNotes_Category",
                table: "StaffNotes",
                sql: "[Category] BETWEEN 1 AND 3");

            migrationBuilder.CreateIndex(
                name: "IX_StaffChangeLogs_StaffMemberId_Field",
                table: "StaffChangeLogs",
                columns: new[] { "StaffMemberId", "Field" });

            migrationBuilder.AddForeignKey(
                name: "FK_StaffNotes_StaffNotes_ReplacedById",
                table: "StaffNotes",
                column: "ReplacedById",
                principalTable: "StaffNotes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StaffQualifications_StaffDocuments_SupportingDocumentId",
                table: "StaffQualifications",
                column: "SupportingDocumentId",
                principalTable: "StaffDocuments",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StaffQualifications_StaffSourceValues_SourceValueId",
                table: "StaffQualifications",
                column: "SourceValueId",
                principalTable: "StaffSourceValues",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StaffNotes_StaffNotes_ReplacedById",
                table: "StaffNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_StaffQualifications_StaffDocuments_SupportingDocumentId",
                table: "StaffQualifications");

            migrationBuilder.DropForeignKey(
                name: "FK_StaffQualifications_StaffSourceValues_SourceValueId",
                table: "StaffQualifications");

            migrationBuilder.DropIndex(
                name: "IX_StaffQualifications_SourceValueId",
                table: "StaffQualifications");

            migrationBuilder.DropIndex(
                name: "IX_StaffQualifications_SupportingDocumentId",
                table: "StaffQualifications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffQualifications_Status",
                table: "StaffQualifications");

            migrationBuilder.DropIndex(
                name: "IX_StaffNotes_ReplacedById",
                table: "StaffNotes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffNotes_Category",
                table: "StaffNotes");

            migrationBuilder.DropIndex(
                name: "IX_StaffChangeLogs_StaffMemberId_Field",
                table: "StaffChangeLogs");

            migrationBuilder.DropColumn(
                name: "ArabicText",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "DegreeType",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "DocumentReference",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "Faculty",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "SourceValueId",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "SupportingDocumentId",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "VerificationNote",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "VerifiedBy",
                table: "StaffQualifications");

            migrationBuilder.DropColumn(
                name: "ReplacedById",
                table: "StaffNotes");

            migrationBuilder.DropColumn(
                name: "TranslatedBy",
                table: "StaffNotes");

            migrationBuilder.DropColumn(
                name: "Translation",
                table: "StaffNotes");

            migrationBuilder.DropColumn(
                name: "ContractStatus",
                table: "StaffMembers");

            migrationBuilder.DropColumn(
                name: "Entity",
                table: "StaffChangeLogs");

            migrationBuilder.DropColumn(
                name: "EntityId",
                table: "StaffChangeLogs");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "StaffChangeLogs");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffNotes_Category",
                table: "StaffNotes",
                sql: "[Category] BETWEEN 1 AND 2");
        }
    }
}
