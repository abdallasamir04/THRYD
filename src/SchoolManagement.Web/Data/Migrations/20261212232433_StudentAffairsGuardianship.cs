using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentAffairsGuardianship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "EducationalGuardianshipReviewOn",
                table: "StudentGuardians",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EndedReason",
                table: "StudentGuardians",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasEducationalGuardianship",
                table: "StudentGuardians",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsLegalGuardian",
                table: "StudentGuardians",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PickupRestrictionValidUntil",
                table: "StudentGuardians",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "StudentGuardians",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "StudentGuardians",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRecommended",
                table: "StudentDocumentTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ResponsibleDepartment",
                table: "StudentDocumentTypes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MergedAt",
                table: "Guardians",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MergedBy",
                table: "Guardians",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MergedIntoGuardianId",
                table: "Guardians",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassportNumber",
                table: "Guardians",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Guardians",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "GuardianDuplicateProposals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuardianAId = table.Column<int>(type: "int", nullable: false),
                    GuardianBId = table.Column<int>(type: "int", nullable: false),
                    Reasons = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DetectedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SurvivorGuardianId = table.Column<int>(type: "int", nullable: true),
                    MergeSummaryJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianDuplicateProposals", x => x.Id);
                    table.CheckConstraint("CK_GuardianDuplicateProposals_Order", "[GuardianAId] < [GuardianBId]");
                    table.CheckConstraint("CK_GuardianDuplicateProposals_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_GuardianDuplicateProposals_Guardians_GuardianAId",
                        column: x => x.GuardianAId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuardianDuplicateProposals_Guardians_GuardianBId",
                        column: x => x.GuardianBId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianLegalEvidence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IssuingAuthority = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CourtName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CaseNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IssuedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianLegalEvidence", x => x.Id);
                    table.CheckConstraint("CK_GuardianLegalEvidence_Dates", "[ExpiresOn] IS NULL OR [EffectiveFrom] IS NULL OR [ExpiresOn] >= [EffectiveFrom]");
                    table.CheckConstraint("CK_GuardianLegalEvidence_Kind", "[Kind] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_GuardianLegalEvidence_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidence_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentDocumentFollowUps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    State = table.Column<byte>(type: "tinyint", nullable: false),
                    MissingReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ResponsibleDepartment = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    FollowUpStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    LastContactOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocumentFollowUps", x => x.Id);
                    table.CheckConstraint("CK_StudentDocumentFollowUps_State", "[State] BETWEEN 1 AND 2");
                    table.CheckConstraint("CK_StudentDocumentFollowUps_Status", "[FollowUpStatus] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_StaffMembers_ResponsibleStaffId",
                        column: x => x.ResponsibleStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_StudentDocumentTypes_TypeId",
                        column: x => x.TypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianLegalEvidenceStudents",
                columns: table => new
                {
                    EvidenceId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianLegalEvidenceStudents", x => new { x.EvidenceId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidenceStudents_GuardianLegalEvidence_EvidenceId",
                        column: x => x.EvidenceId,
                        principalTable: "GuardianLegalEvidence",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidenceStudents_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "IsRecommended", "ResponsibleDepartment" },
                values: new object[] { false, null });

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_MergedIntoGuardianId",
                table: "Guardians",
                column: "MergedIntoGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_GuardianAId_GuardianBId",
                table: "GuardianDuplicateProposals",
                columns: new[] { "GuardianAId", "GuardianBId" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_GuardianBId",
                table: "GuardianDuplicateProposals",
                column: "GuardianBId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_Status",
                table: "GuardianDuplicateProposals",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidence_ExpiresOn",
                table: "GuardianLegalEvidence",
                column: "ExpiresOn");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidence_GuardianId_Status",
                table: "GuardianLegalEvidence",
                columns: new[] { "GuardianId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidenceStudents_StudentId",
                table: "GuardianLegalEvidenceStudents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_FollowUpStatus_DueOn",
                table: "StudentDocumentFollowUps",
                columns: new[] { "FollowUpStatus", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_ResponsibleStaffId",
                table: "StudentDocumentFollowUps",
                column: "ResponsibleStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_StudentId_TypeId",
                table: "StudentDocumentFollowUps",
                columns: new[] { "StudentId", "TypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_TypeId",
                table: "StudentDocumentFollowUps",
                column: "TypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Guardians_Guardians_MergedIntoGuardianId",
                table: "Guardians",
                column: "MergedIntoGuardianId",
                principalTable: "Guardians",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Guardians_Guardians_MergedIntoGuardianId",
                table: "Guardians");

            migrationBuilder.DropTable(
                name: "GuardianDuplicateProposals");

            migrationBuilder.DropTable(
                name: "GuardianLegalEvidenceStudents");

            migrationBuilder.DropTable(
                name: "StudentDocumentFollowUps");

            migrationBuilder.DropTable(
                name: "GuardianLegalEvidence");

            migrationBuilder.DropIndex(
                name: "IX_Guardians_MergedIntoGuardianId",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipReviewOn",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "EndedReason",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "HasEducationalGuardianship",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "IsLegalGuardian",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "PickupRestrictionValidUntil",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "IsRecommended",
                table: "StudentDocumentTypes");

            migrationBuilder.DropColumn(
                name: "ResponsibleDepartment",
                table: "StudentDocumentTypes");

            migrationBuilder.DropColumn(
                name: "MergedAt",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "MergedBy",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "MergedIntoGuardianId",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "PassportNumber",
                table: "Guardians");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Guardians");
        }
    }
}
