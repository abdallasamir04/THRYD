using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentAffairsP1Compliance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AuthorityOverrideAt",
                table: "StudentWithdrawals",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorityOverrideBy",
                table: "StudentWithdrawals",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AuthorityOverrideReason",
                table: "StudentWithdrawals",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "RequesterAuthority",
                table: "StudentWithdrawals",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "EducationalGuardianshipBasis",
                table: "StudentGuardians",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EducationalGuardianshipDecidedAt",
                table: "StudentGuardians",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EducationalGuardianshipDecidedBy",
                table: "StudentGuardians",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EducationalGuardianshipEvidenceId",
                table: "StudentGuardians",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EducationalGuardianshipNote",
                table: "StudentGuardians",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Applicability",
                table: "StudentDocumentTypes",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<string>(
                name: "ApplicabilityNote",
                table: "StudentDocumentTypes",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RecordsComputerIssued",
                table: "StudentDocumentTypes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsComputerIssued",
                table: "StudentDocuments",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AgeOverrideAt",
                table: "AdmissionApplications",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeOverrideBy",
                table: "AdmissionApplications",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AgeOverrideByStaffId",
                table: "AdmissionApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeOverrideOutcome",
                table: "AdmissionApplications",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeOverrideReason",
                table: "AdmissionApplications",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AdmissionAgeRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Grade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MinAgeMonths = table.Column<int>(type: "int", nullable: true),
                    MaxAgeMonths = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionAgeRules", x => x.Id);
                    table.CheckConstraint("CK_AdmissionAgeRules_Range", "([MinAgeMonths] IS NOT NULL OR [MaxAgeMonths] IS NOT NULL) AND ([MinAgeMonths] IS NULL OR [MinAgeMonths] >= 0) AND ([MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= 0) AND ([MinAgeMonths] IS NULL OR [MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= [MinAgeMonths])");
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentRegister",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegisterNumber = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    EnrolledOn = table.Column<DateOnly>(type: "date", nullable: true),
                    AcademicYearId = table.Column<int>(type: "int", nullable: true),
                    GradeAtEntry = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ClassAtEntry = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LeftOn = table.Column<DateOnly>(type: "date", nullable: true),
                    LeavingReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    WithdrawalId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AssignedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentRegister", x => x.Id);
                    table.CheckConstraint("CK_EnrollmentRegister_Number", "[RegisterNumber] > 0");
                    table.CheckConstraint("CK_EnrollmentRegister_Source", "[Source] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_StudentWithdrawals_WithdrawalId",
                        column: x => x.WithdrawalId,
                        principalTable: "StudentWithdrawals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianConsents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    WordingVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WordingText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AnsweredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Method = table.Column<byte>(type: "tinyint", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RecordedByStaffId = table.Column<int>(type: "int", nullable: true),
                    RevokedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupersededAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SupersededById = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianConsents", x => x.Id);
                    table.CheckConstraint("CK_GuardianConsents_Answered", "[Status] = 1 OR [AnsweredOn] IS NOT NULL");
                    table.CheckConstraint("CK_GuardianConsents_Method", "[Method] IS NULL OR [Method] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_GuardianConsents_Purpose", "[Purpose] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_GuardianConsents_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.CheckConstraint("CK_GuardianConsents_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_GuardianConsents_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuardianConsents_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, true });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.UpdateData(
                table: "StudentDocumentTypes",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Applicability", "ApplicabilityNote", "RecordsComputerIssued" },
                values: new object[] { (byte)1, null, false });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentWithdrawals_AuthorityOverride",
                table: "StudentWithdrawals",
                sql: "[AuthorityOverrideAt] IS NULL OR [AuthorityOverrideReason] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_EducationalGuardianshipEvidenceId",
                table: "StudentGuardians",
                column: "EducationalGuardianshipEvidenceId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentGuardians_EducationalBasis",
                table: "StudentGuardians",
                sql: "[EducationalGuardianshipBasis] IS NULL OR ([EducationalGuardianshipBasis] = 1 AND [EducationalGuardianshipEvidenceId] IS NOT NULL) OR ([EducationalGuardianshipBasis] = 2 AND [EducationalGuardianshipNote] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentDocumentTypes_Applicability",
                table: "StudentDocumentTypes",
                sql: "[Applicability] BETWEEN 1 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AdmissionApplications_AgeOverride",
                table: "AdmissionApplications",
                sql: "[AgeOverrideAt] IS NULL OR [AgeOverrideReason] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionAgeRules_Grade",
                table: "AdmissionAgeRules",
                column: "Grade",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_AcademicYearId",
                table: "EnrollmentRegister",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_RegisterNumber",
                table: "EnrollmentRegister",
                column: "RegisterNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_StudentId",
                table: "EnrollmentRegister",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_WithdrawalId",
                table: "EnrollmentRegister",
                column: "WithdrawalId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_GuardianId",
                table: "GuardianConsents",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_OneCurrent",
                table: "GuardianConsents",
                columns: new[] { "StudentId", "Purpose" },
                unique: true,
                filter: "[SupersededAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_Purpose_Status",
                table: "GuardianConsents",
                columns: new[] { "Purpose", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_StudentGuardians_GuardianLegalEvidence_EducationalGuardianshipEvidenceId",
                table: "StudentGuardians",
                column: "EducationalGuardianshipEvidenceId",
                principalTable: "GuardianLegalEvidence",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Admission document types the research lists that the school did not have (research §5). Added as optional and
            // active (the school sets which are required); skipped when a type with the same name exists. No document is created.
            // Each runs through EXEC (Deferred) because it names columns added above: a SQL script runs the migration as one
            // batch, and SQL Server compiles a batch before running it (found in the P1 rehearsal: the script failed with
            // "Invalid column name 'Applicability'" while the application's own migration, one command at a time, worked).
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Proof of residence (utility bill)')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Proof of residence (utility bill)', N'A recent utility bill (electricity, water or gas) showing the family''s address (إيصال مرافق).', 0, 0, 0, NULL, 0, 90, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Health insurance card')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Health insurance card', N'The student''s health insurance card (كارت التأمين الصحي), when the school asks for it.', 0, 0, 0, NULL, 0, 100, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Educational guardianship order')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Educational guardianship order', N'Court or official decision giving educational guardianship (قرار الولاية التعليمية), when the educational guardian is not the father.', 0, 0, 0, NULL, 0, 110, 1, 3, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Equivalency or placement decision')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Equivalency or placement decision', N'Equivalency (معادلة) or placement decision for a student coming from another education system.', 0, 0, 0, NULL, 0, 120, 1, 4, N'Students from a foreign or international system.', 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Inclusion committee decision')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Inclusion committee decision', N'Decision of the inclusion (دمج) committee for a student with additional needs.', 0, 0, 0, NULL, 0, 130, 1, 4, N'Students considered for inclusion.', 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Previous school financial clearance')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Previous school financial clearance', N'Clearance (إخلاء طرف مالي) from the previous school, for a student joining from another school.', 0, 0, 0, NULL, 0, 140, 1, 2, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
        }

        /// <summary>The statement run through EXEC, so it is compiled only when it runs (after the columns it names exist).</summary>
        private static string Deferred(string sql) => "EXEC(N'" + sql.Replace("'", "''") + "');";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback: the added document types are removed only when nothing refers to them (documents and follow-ups keep them).
            migrationBuilder.Sql(@"DELETE t FROM [StudentDocumentTypes] t WHERE t.[Name] IN (N'Proof of residence (utility bill)', N'Health insurance card', N'Educational guardianship order', N'Equivalency or placement decision', N'Inclusion committee decision', N'Previous school financial clearance')
    AND NOT EXISTS (SELECT 1 FROM [StudentDocuments] d WHERE d.[TypeId] = t.[Id])
    AND NOT EXISTS (SELECT 1 FROM [StudentDocumentFollowUps] f WHERE f.[TypeId] = t.[Id]);");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentGuardians_GuardianLegalEvidence_EducationalGuardianshipEvidenceId",
                table: "StudentGuardians");

            migrationBuilder.DropTable(
                name: "AdmissionAgeRules");

            migrationBuilder.DropTable(
                name: "EnrollmentRegister");

            migrationBuilder.DropTable(
                name: "GuardianConsents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentWithdrawals_AuthorityOverride",
                table: "StudentWithdrawals");

            migrationBuilder.DropIndex(
                name: "IX_StudentGuardians_EducationalGuardianshipEvidenceId",
                table: "StudentGuardians");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentGuardians_EducationalBasis",
                table: "StudentGuardians");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentDocumentTypes_Applicability",
                table: "StudentDocumentTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AdmissionApplications_AgeOverride",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "AuthorityOverrideAt",
                table: "StudentWithdrawals");

            migrationBuilder.DropColumn(
                name: "AuthorityOverrideBy",
                table: "StudentWithdrawals");

            migrationBuilder.DropColumn(
                name: "AuthorityOverrideReason",
                table: "StudentWithdrawals");

            migrationBuilder.DropColumn(
                name: "RequesterAuthority",
                table: "StudentWithdrawals");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipBasis",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipDecidedAt",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipDecidedBy",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipEvidenceId",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "EducationalGuardianshipNote",
                table: "StudentGuardians");

            migrationBuilder.DropColumn(
                name: "Applicability",
                table: "StudentDocumentTypes");

            migrationBuilder.DropColumn(
                name: "ApplicabilityNote",
                table: "StudentDocumentTypes");

            migrationBuilder.DropColumn(
                name: "RecordsComputerIssued",
                table: "StudentDocumentTypes");

            migrationBuilder.DropColumn(
                name: "IsComputerIssued",
                table: "StudentDocuments");

            migrationBuilder.DropColumn(
                name: "AgeOverrideAt",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "AgeOverrideBy",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "AgeOverrideByStaffId",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "AgeOverrideOutcome",
                table: "AdmissionApplications");

            migrationBuilder.DropColumn(
                name: "AgeOverrideReason",
                table: "AdmissionApplications");
        }
    }
}
