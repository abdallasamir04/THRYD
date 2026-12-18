using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HealthClinicPhase1bRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHealthDocument",
                table: "StudentDocumentTypes",
                type: "bit",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerType = table.Column<byte>(type: "tinyint", nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ApplicationId = table.Column<int>(type: "int", nullable: true),
                    DocumentTypeId = table.Column<int>(type: "int", nullable: true),
                    StudentDocumentId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    KeyVersion = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UploadedByStaffId = table.Column<int>(type: "int", nullable: true),
                    TransferredFromApplicationId = table.Column<int>(type: "int", nullable: true),
                    TransferredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TransferredBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicFiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicFiles_HealthDocument", "[OwnerType] <> 6 OR [DocumentTypeId] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicFiles_KeyVersion", "[KeyVersion] >= 1");
                    table.CheckConstraint("CK_ClinicFiles_Owner", "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicFiles_OwnerType", "[OwnerType] IN (1, 2, 3, 4, 5, 6, 99)");
                    table.CheckConstraint("CK_ClinicFiles_Size", "[SizeBytes] > 0");
                    table.CheckConstraint("CK_ClinicFiles_StoredName", "LEN([StoredName]) = 32 AND [StoredName] NOT LIKE '%[^0-9a-f]%'");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_StudentDocumentTypes_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_StudentDocuments_StudentDocumentId",
                        column: x => x.StudentDocumentId,
                        principalTable: "StudentDocuments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "HealthConditions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AllergenType = table.Column<byte>(type: "tinyint", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Reaction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Severity = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiresEpinephrine = table.Column<bool>(type: "bit", nullable: false),
                    EpinephrineLocation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClinicalDetail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StaffNotice = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    StaffAction = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ShareWithStaff = table.Column<bool>(type: "bit", nullable: false),
                    ShareApprovedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ShareApprovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ShareApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    DiagnosedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthConditions", x => x.Id);
                    table.CheckConstraint("CK_HealthConditions_AllergenType", "[AllergenType] IS NULL OR [AllergenType] IN (1, 2, 3, 4, 5, 99)");
                    table.CheckConstraint("CK_HealthConditions_Category", "[Category] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_HealthConditions_Ended", "([Active] = 1 AND [EndedAt] IS NULL) OR ([Active] = 0 AND [EndedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthConditions_Severity", "[Severity] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_HealthConditions_ShareApproved", "[ShareApprovedAt] IS NULL OR ([ShareWithStaff] = 1 AND [StaffNotice] IS NOT NULL AND [ShareApprovedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthConditions_Source", "[Source] IN (1, 2, 3, 99)");
                    table.ForeignKey(
                        name: "FK_HealthConditions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "HealthRecordChanges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    BeforeValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ChangedByStaffId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthRecordChanges", x => x.Id);
                    table.CheckConstraint("CK_HealthRecordChanges_Kind", "[Kind] BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "StudentHealthProfiles",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    BloodGroup = table.Column<byte>(type: "tinyint", nullable: true),
                    Rh = table.Column<byte>(type: "tinyint", nullable: true),
                    FamilyDoctorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FamilyDoctorPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InsuranceType = table.Column<byte>(type: "tinyint", nullable: true),
                    InsuranceProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    InsuranceNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    DietaryNotes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RegularMedicationsNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HistoryNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    LastReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentHealthProfiles", x => x.StudentId);
                    table.CheckConstraint("CK_StudentHealthProfiles_BloodGroup", "[BloodGroup] IS NULL OR [BloodGroup] IN (1, 2, 3, 4, 9)");
                    table.CheckConstraint("CK_StudentHealthProfiles_Insurance", "[InsuranceType] IS NULL OR [InsuranceType] IN (1, 2, 3, 4, 9)");
                    table.CheckConstraint("CK_StudentHealthProfiles_Rh", "[Rh] IS NULL OR [Rh] IN (1, 2, 9)");
                    table.ForeignKey(
                        name: "FK_StudentHealthProfiles_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_ApplicationId",
                table: "ClinicFiles",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_DocumentTypeId",
                table: "ClinicFiles",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_OwnerType_OwnerId",
                table: "ClinicFiles",
                columns: new[] { "OwnerType", "OwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StoredName",
                table: "ClinicFiles",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StudentDocumentId",
                table: "ClinicFiles",
                column: "StudentDocumentId",
                unique: true,
                filter: "[StudentDocumentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StudentId",
                table: "ClinicFiles",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_RecordKey",
                table: "HealthConditions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_SharedNotices",
                table: "HealthConditions",
                columns: new[] { "StudentId", "Severity" },
                filter: "[Active] = 1 AND [ShareWithStaff] = 1 AND [ShareApprovedAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_StudentId_Active",
                table: "HealthConditions",
                columns: new[] { "StudentId", "Active" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_RecordKey",
                table: "HealthRecordChanges",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_RecordType_RecordId_ChangedAt",
                table: "HealthRecordChanges",
                columns: new[] { "RecordType", "RecordId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_StudentId_ChangedAt",
                table: "HealthRecordChanges",
                columns: new[] { "StudentId", "ChangedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once Phase 1b holds data: dropping these tables or the classification column would destroy
            // health records, their history, clinic files (whose encrypted content would be orphaned) or the explicit health
            // document classifications. The whole rollback stops (the migration transaction is rolled back) and nothing is
            // dropped. EXEC: the batch compiles even where the tables or the column do not exist (idempotent scripts).
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (SELECT 1 FROM [StudentHealthProfiles])
                   OR EXISTS (SELECT 1 FROM [HealthConditions])
                   OR EXISTS (SELECT 1 FROM [HealthRecordChanges])
                   OR EXISTS (SELECT 1 FROM [ClinicFiles])
                   OR EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [IsHealthDocument] IS NOT NULL)
                    THROW 50002, N''HealthClinicPhase1bRecords cannot be rolled back: Health & Clinic Phase 1b data exists (health profiles, conditions, their history, clinic files or document classifications). Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "ClinicFiles");

            migrationBuilder.DropTable(
                name: "HealthConditions");

            migrationBuilder.DropTable(
                name: "HealthRecordChanges");

            migrationBuilder.DropTable(
                name: "StudentHealthProfiles");

            migrationBuilder.DropColumn(
                name: "IsHealthDocument",
                table: "StudentDocumentTypes");
        }
    }
}
