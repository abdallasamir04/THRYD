using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentAffairsFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdmissionPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OpensOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosesOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionPeriods", x => x.Id);
                    table.CheckConstraint("CK_AdmissionPeriods_Dates", "[ClosesOn] >= [OpensOn]");
                    table.ForeignKey(
                        name: "FK_AdmissionPeriods_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClearanceDepartments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BlocksApproval = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClearanceDepartments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Guardians",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FullNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NormalizedPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Phone2 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Occupation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guardians", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IssuedCertificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SerialNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AddressedTo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Purpose = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IssuedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReprintCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuedCertificates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ModuleAccessGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    GranteeKind = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    StaffPositionId = table.Column<int>(type: "int", nullable: true),
                    RoleType = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<byte>(type: "tinyint", nullable: false),
                    ScopeValue = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TemplateKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleAccessGrants", x => x.Id);
                    table.CheckConstraint("CK_ModuleAccessGrants_Grantee", "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
                    table.CheckConstraint("CK_ModuleAccessGrants_Module", "[Module] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ModuleAccessGrants_Scope", "([Scope] = 1 AND [ScopeValue] IS NULL) OR ([Scope] IN (2, 3) AND [ScopeValue] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ModuleAccessGrants_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ModuleAccessGrants_StaffPositions_StaffPositionId",
                        column: x => x.StaffPositionId,
                        principalTable: "StaffPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ModuleActivities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleActivities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SensitiveAccessLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Section = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SensitiveAccessLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SerialCounters",
                columns: table => new
                {
                    SeriesKey = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    NextValue = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialCounters", x => new { x.SeriesKey, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "StudentDocumentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    RequiredForAdmission = table.Column<bool>(type: "bit", nullable: false),
                    TracksExpiry = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocumentTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StudentRegistrations",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FullNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PassportNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Gender = table.Column<byte>(type: "tinyint", nullable: true),
                    PlaceOfBirth = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRegistrations", x => x.StudentId);
                    table.CheckConstraint("CK_StudentRegistrations_Gender", "[Gender] IS NULL OR [Gender] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_StudentRegistrations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    AdmissionPeriodId = table.Column<int>(type: "int", nullable: true),
                    TargetGrade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    ApplicantName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ApplicantNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<byte>(type: "tinyint", nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PreviousSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PreviousGrade = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Guardian1Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Guardian1Relationship = table.Column<byte>(type: "tinyint", nullable: false),
                    Guardian1Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Guardian1NormalizedPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Guardian1Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Guardian2Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Guardian2Relationship = table.Column<byte>(type: "tinyint", nullable: true),
                    Guardian2Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Guardian2Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InquiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AppliedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    AssessmentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssessorStaffId = table.Column<int>(type: "int", nullable: true),
                    AssessmentResult = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AssessmentNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DecisionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WaitlistRank = table.Column<int>(type: "int", nullable: true),
                    OfferExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    PlacedClassId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionApplications", x => x.Id);
                    table.CheckConstraint("CK_AdmissionApplications_Enrolled", "[Status] <> 8 OR [StudentId] IS NOT NULL");
                    table.CheckConstraint("CK_AdmissionApplications_Status", "[Status] BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_AdmissionPeriods_AdmissionPeriodId",
                        column: x => x.AdmissionPeriodId,
                        principalTable: "AdmissionPeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Classes_PlacedClassId",
                        column: x => x.PlacedClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_StaffMembers_AssessorStaffId",
                        column: x => x.AssessorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DismissalRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    RequestedTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    RequestedByGuardianId = table.Column<int>(type: "int", nullable: true),
                    RequestedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PickupGuardianId = table.Column<int>(type: "int", nullable: true),
                    PickupName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PickupRelation = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PickupPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PickupIdNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReleasedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReleasedToName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReleasedToRelation = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ReleasedToGuardianId = table.Column<int>(type: "int", nullable: true),
                    IdentityVerified = table.Column<bool>(type: "bit", nullable: false),
                    VerificationMethod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReleasedToIdNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ReleaseNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DismissalRequests", x => x.Id);
                    table.CheckConstraint("CK_DismissalRequests_Release", "[Status] <> 4 OR ([ReleasedAt] IS NOT NULL AND [ReleasedToName] IS NOT NULL)");
                    table.CheckConstraint("CK_DismissalRequests_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Guardians_PickupGuardianId",
                        column: x => x.PickupGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Guardians_RequestedByGuardianId",
                        column: x => x.RequestedByGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentGuardians",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Relationship = table.Column<byte>(type: "tinyint", nullable: false),
                    RelationshipOther = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    HasLegalCustody = table.Column<bool>(type: "bit", nullable: false),
                    CanPickUp = table.Column<bool>(type: "bit", nullable: false),
                    PickupRestricted = table.Column<bool>(type: "bit", nullable: false),
                    PickupRestrictionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsEmergencyContact = table.Column<bool>(type: "bit", nullable: false),
                    EmergencyOrder = table.Column<int>(type: "int", nullable: true),
                    LivesWithStudent = table.Column<bool>(type: "bit", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentGuardians", x => x.Id);
                    table.CheckConstraint("CK_StudentGuardians_Relationship", "[Relationship] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentWithdrawals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DestinationSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RequestedByGuardianId = table.Column<int>(type: "int", nullable: true),
                    RequestedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RequestedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentWithdrawals", x => x.Id);
                    table.CheckConstraint("CK_StudentWithdrawals_Status", "[Status] BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_StudentWithdrawals_Guardians_RequestedByGuardianId",
                        column: x => x.RequestedByGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentWithdrawals_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ApplicationId = table.Column<int>(type: "int", nullable: true),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    OriginalSeen = table.Column<bool>(type: "bit", nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocuments", x => x.Id);
                    table.CheckConstraint("CK_StudentDocuments_Owner", "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentDocuments_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_StudentDocuments_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocuments_StudentDocumentTypes_TypeId",
                        column: x => x.TypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocuments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WithdrawalClearances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WithdrawalId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BlocksApproval = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WithdrawalClearances", x => x.Id);
                    table.CheckConstraint("CK_WithdrawalClearances_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_WithdrawalClearances_ClearanceDepartments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "ClearanceDepartments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WithdrawalClearances_StudentWithdrawals_WithdrawalId",
                        column: x => x.WithdrawalId,
                        principalTable: "StudentWithdrawals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ClearanceDepartments",
                columns: new[] { "Id", "BlocksApproval", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Fees and other amounts owed.", true, "Finance", 10, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "School books, devices and other items issued to the student.", true, "Books & Inventory", 20, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Medication or medical items held by the clinic.", true, "Clinic", 30, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Student file, documents and certificates.", true, "Student Affairs", 40, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Borrowed library books.", false, "Library", 50, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "StudentDocumentTypes",
                columns: new[] { "Id", "CreatedAt", "Description", "IsActive", "IsRequired", "Name", "RequiredForAdmission", "SortOrder", "TracksExpiry", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Official birth certificate (شهادة الميلاد).", true, false, "Birth certificate", false, 10, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "The student's national ID card or passport.", true, false, "National ID or passport copy", false, 20, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Recent passport-size photos.", true, false, "Personal photos", false, 30, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Result or certificate from the previous school.", true, false, "Previous school certificate", false, 40, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Transfer card or file (بطاقة نقل) for a student joining from another school.", true, false, "Transfer file from previous school", false, 50, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Vaccination card or record.", true, false, "Vaccination record", false, 60, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "The guardian's national ID or passport.", true, false, "Guardian ID copy", false, 70, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "A medical report, when the family provides one.", true, false, "Medical report", false, 80, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AcademicYearId_Status",
                table: "AdmissionApplications",
                columns: new[] { "AcademicYearId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AdmissionPeriodId",
                table: "AdmissionApplications",
                column: "AdmissionPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AssessorStaffId",
                table: "AdmissionApplications",
                column: "AssessorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Guardian1NormalizedPhone",
                table: "AdmissionApplications",
                column: "Guardian1NormalizedPhone");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Number",
                table: "AdmissionApplications",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_PlacedClassId",
                table: "AdmissionApplications",
                column: "PlacedClassId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_StudentId",
                table: "AdmissionApplications",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionPeriods_AcademicYearId",
                table: "AdmissionPeriods",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_Date_Status",
                table: "DismissalRequests",
                columns: new[] { "Date", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_Number",
                table: "DismissalRequests",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_PickupGuardianId",
                table: "DismissalRequests",
                column: "PickupGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_RequestedByGuardianId",
                table: "DismissalRequests",
                column: "RequestedByGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_SchoolClassId",
                table: "DismissalRequests",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_StudentId_Date",
                table: "DismissalRequests",
                columns: new[] { "StudentId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_FullName",
                table: "Guardians",
                column: "FullName");

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_NormalizedPhone",
                table: "Guardians",
                column: "NormalizedPhone");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_SerialNumber",
                table: "IssuedCertificates",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_StudentId",
                table: "IssuedCertificates",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_Module_RevokedAt",
                table: "ModuleAccessGrants",
                columns: new[] { "Module", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_StaffMemberId",
                table: "ModuleAccessGrants",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_StaffPositionId",
                table: "ModuleAccessGrants",
                column: "StaffPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleActivities_Module_At",
                table: "ModuleActivities",
                columns: new[] { "Module", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ModuleActivities_Module_RecordType_RecordId_At",
                table: "ModuleActivities",
                columns: new[] { "Module", "RecordType", "RecordId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_RecordType_RecordId_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "RecordType", "RecordId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_ApplicationId_TypeId",
                table: "StudentDocuments",
                columns: new[] { "ApplicationId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_StudentId_TypeId",
                table: "StudentDocuments",
                columns: new[] { "StudentId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_TypeId",
                table: "StudentDocuments",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_GuardianId",
                table: "StudentGuardians",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_OnePrimary",
                table: "StudentGuardians",
                column: "StudentId",
                unique: true,
                filter: "[IsPrimary] = 1 AND [EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_StudentId_GuardianId",
                table: "StudentGuardians",
                columns: new[] { "StudentId", "GuardianId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRegistrations_NationalId",
                table: "StudentRegistrations",
                column: "NationalId",
                unique: true,
                filter: "[NationalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_Number",
                table: "StudentWithdrawals",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_OneOpen",
                table: "StudentWithdrawals",
                column: "StudentId",
                unique: true,
                filter: "[Status] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_RequestedByGuardianId",
                table: "StudentWithdrawals",
                column: "RequestedByGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalClearances_DepartmentId",
                table: "WithdrawalClearances",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalClearances_WithdrawalId_DepartmentId",
                table: "WithdrawalClearances",
                columns: new[] { "WithdrawalId", "DepartmentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DismissalRequests");

            migrationBuilder.DropTable(
                name: "IssuedCertificates");

            migrationBuilder.DropTable(
                name: "ModuleAccessGrants");

            migrationBuilder.DropTable(
                name: "ModuleActivities");

            migrationBuilder.DropTable(
                name: "SensitiveAccessLogs");

            migrationBuilder.DropTable(
                name: "SerialCounters");

            migrationBuilder.DropTable(
                name: "StudentDocuments");

            migrationBuilder.DropTable(
                name: "StudentGuardians");

            migrationBuilder.DropTable(
                name: "StudentRegistrations");

            migrationBuilder.DropTable(
                name: "WithdrawalClearances");

            migrationBuilder.DropTable(
                name: "AdmissionApplications");

            migrationBuilder.DropTable(
                name: "StudentDocumentTypes");

            migrationBuilder.DropTable(
                name: "ClearanceDepartments");

            migrationBuilder.DropTable(
                name: "StudentWithdrawals");

            migrationBuilder.DropTable(
                name: "AdmissionPeriods");

            migrationBuilder.DropTable(
                name: "Guardians");
        }
    }
}
