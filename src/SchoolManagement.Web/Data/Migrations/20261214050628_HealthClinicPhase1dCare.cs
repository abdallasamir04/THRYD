using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HealthClinicPhase1dCare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceExcuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReasonCategory = table.Column<byte>(type: "tinyint", nullable: false),
                    SupportingReferenceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SupportingReferenceId = table.Column<int>(type: "int", nullable: false),
                    SupportingReferenceNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceExcuses", x => x.Id);
                    table.CheckConstraint("CK_AttendanceExcuses_Dates", "[ToDate] >= [FromDate]");
                    table.CheckConstraint("CK_AttendanceExcuses_Reason", "[ReasonCategory] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_AttendanceExcuses_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.CheckConstraint("CK_AttendanceExcuses_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_AttendanceExcuses_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InjuryReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FloorAreaId = table.Column<int>(type: "int", nullable: true),
                    LocationKind = table.Column<byte>(type: "tinyint", nullable: false),
                    LocationText = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Activity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InjuryType = table.Column<byte>(type: "tinyint", nullable: true),
                    Severity = table.Column<byte>(type: "tinyint", nullable: true),
                    BodyParts = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    HowItHappened = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    FirstAid = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    HospitalReferral = table.Column<bool>(type: "bit", nullable: false),
                    HeadInjury = table.Column<bool>(type: "bit", nullable: false),
                    SupervisingStaffId = table.Column<int>(type: "int", nullable: true),
                    IncidentId = table.Column<int>(type: "int", nullable: true),
                    IncidentLinkedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IncidentLinkedByStaffId = table.Column<int>(type: "int", nullable: true),
                    IncidentLinkedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    LastPrintedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InjuryReports", x => x.Id);
                    table.CheckConstraint("CK_InjuryReports_Incident", "([IncidentId] IS NULL AND [IncidentLinkedAt] IS NULL) OR ([IncidentId] IS NOT NULL AND [IncidentLinkedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_InjuryReports_Location", "[LocationKind] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                    table.CheckConstraint("CK_InjuryReports_Severity", "[Severity] IS NULL OR [Severity] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_InjuryReports_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_InjuryReports_Type", "[InjuryType] IS NULL OR [InjuryType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 99)");
                    table.ForeignKey(
                        name: "FK_InjuryReports_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_FloorAreas_FloorAreaId",
                        column: x => x.FloorAreaId,
                        principalTable: "FloorAreas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_StaffMembers_SupervisingStaffId",
                        column: x => x.SupervisingStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MedicationAuthorizations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    DrugName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ScheduleTimes = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsPrn = table.Column<bool>(type: "bit", nullable: false),
                    PrnIndication = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    MinIntervalMinutes = table.Column<int>(type: "int", nullable: true),
                    MaxDosesPerDay = table.Column<int>(type: "int", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PrescriberName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PrescriptionFileId = table.Column<int>(type: "int", nullable: true),
                    ConsentGuardianId = table.Column<int>(type: "int", nullable: true),
                    ConsentOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ConsentFileId = table.Column<int>(type: "int", nullable: true),
                    OriginalPackageVerified = table.Column<bool>(type: "bit", nullable: false),
                    LabelCheckedByStaffId = table.Column<int>(type: "int", nullable: true),
                    LabelCheckedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LabelCheckedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabelExpiry = table.Column<DateOnly>(type: "date", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SelfCarry = table.Column<bool>(type: "bit", nullable: false),
                    BackupInClinic = table.Column<bool>(type: "bit", nullable: false),
                    Storage = table.Column<byte>(type: "tinyint", nullable: true),
                    IsControlled = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    AuthorizedByStaffId = table.Column<int>(type: "int", nullable: true),
                    AuthorizedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AuthorizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationAuthorizations", x => x.Id);
                    table.CheckConstraint("CK_MedicationAuthorizations_Active", "[Status] <> 2 OR ([PrescriberName] IS NOT NULL AND [ConsentGuardianId] IS NOT NULL AND [ConsentOn] IS NOT NULL AND [OriginalPackageVerified] = 1 AND [LabelCheckedAt] IS NOT NULL AND [AuthorizedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_MedicationAuthorizations_Limits", "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxDosesPerDay] IS NULL OR [MaxDosesPerDay] BETWEEN 1 AND 24)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Schedule", "([IsPrn] = 1) OR ([ScheduleTimes] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_MedicationAuthorizations_Storage", "[Storage] IS NULL OR [Storage] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_ClinicFiles_ConsentFileId",
                        column: x => x.ConsentFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_ClinicFiles_PrescriptionFileId",
                        column: x => x.PrescriptionFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_Guardians_ConsentGuardianId",
                        column: x => x.ConsentGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SickLeaveCertificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IssuerType = table.Column<byte>(type: "tinyint", nullable: false),
                    IssuerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CertificateNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FileId = table.Column<int>(type: "int", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReceivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedChannel = table.Column<byte>(type: "tinyint", nullable: false),
                    LateSubmission = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecisionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SickLeaveCertificates", x => x.Id);
                    table.CheckConstraint("CK_SickLeaveCertificates_Channel", "[ReceivedChannel] IN (1, 2, 99)");
                    table.CheckConstraint("CK_SickLeaveCertificates_Dates", "[ToDate] >= [FromDate]");
                    table.CheckConstraint("CK_SickLeaveCertificates_Decision", "[Status] IN (1, 2) OR [DecisionReason] IS NOT NULL");
                    table.CheckConstraint("CK_SickLeaveCertificates_Issuer", "[IssuerType] IN (1, 2, 3, 4, 5, 99)");
                    table.CheckConstraint("CK_SickLeaveCertificates_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_ClinicFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StandingOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DrugName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Indication = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    MinIntervalMinutes = table.Column<int>(type: "int", nullable: true),
                    MaxPerDay = table.Column<int>(type: "int", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ApprovedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ApprovedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StandingOrders", x => x.Id);
                    table.CheckConstraint("CK_StandingOrders_Limits", "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxPerDay] IS NULL OR [MaxPerDay] BETWEEN 1 AND 24)");
                    table.CheckConstraint("CK_StandingOrders_Revoked", "([RevokedAt] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.CheckConstraint("CK_StandingOrders_Validity", "[ValidUntil] >= [ValidFrom]");
                });

            migrationBuilder.CreateTable(
                name: "InjuryWitnesses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InjuryReportId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InjuryWitnesses", x => x.Id);
                    table.CheckConstraint("CK_InjuryWitnesses_Who", "[StaffMemberId] IS NOT NULL OR [Name] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_InjuryWitnesses_InjuryReports_InjuryReportId",
                        column: x => x.InjuryReportId,
                        principalTable: "InjuryReports",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryWitnesses_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MedicationAdministrations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    ScheduledFor = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GivenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DoseGiven = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Outcome = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RightsConfirmed = table.Column<byte>(type: "tinyint", nullable: false),
                    LabelRechecked = table.Column<bool>(type: "bit", nullable: false),
                    PhotoShown = table.Column<bool>(type: "bit", nullable: false),
                    Overrides = table.Column<byte>(type: "tinyint", nullable: false),
                    OverrideReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OverrideByStaffId = table.Column<int>(type: "int", nullable: true),
                    OverrideBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    GuardianNotified = table.Column<bool>(type: "bit", nullable: false),
                    CorrectsId = table.Column<long>(type: "bigint", nullable: true),
                    CorrectionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationAdministrations", x => x.Id);
                    table.CheckConstraint("CK_MedicationAdministrations_Correction", "([CorrectsId] IS NULL AND [CorrectionReason] IS NULL) OR ([CorrectsId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAdministrations_Given", "[Outcome] NOT IN (1, 8) OR [RightsConfirmed] = 31");
                    table.CheckConstraint("CK_MedicationAdministrations_OneBasis", "([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAdministrations_Outcome", "[Outcome] BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_MedicationAdministrations_Override", "[Overrides] = 0 OR [OverrideReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_MedicationAdministrations_CorrectsId",
                        column: x => x.CorrectsId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MedicationErrorReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReportedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ErrorType = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    ImmediateResponse = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    DoctorInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoctorInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PrincipalInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PrincipalInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GuardianInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FollowUp = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    FollowUpDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    FollowUpDoneAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationErrorReports", x => x.Id);
                    table.CheckConstraint("CK_MedicationErrorReports_Reported", "[ReportedAt] >= [OccurredAt]");
                    table.CheckConstraint("CK_MedicationErrorReports_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_MedicationErrorReports_Type", "[ErrorType] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceExcuses_OneLivePerReference",
                table: "AttendanceExcuses",
                columns: new[] { "SupportingReferenceType", "SupportingReferenceId" },
                unique: true,
                filter: "[Status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceExcuses_StudentId_FromDate_ToDate",
                table: "AttendanceExcuses",
                columns: new[] { "StudentId", "FromDate", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_ClinicVisitId",
                table: "InjuryReports",
                column: "ClinicVisitId",
                unique: true,
                filter: "[ClinicVisitId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_FloorAreaId",
                table: "InjuryReports",
                column: "FloorAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_IncidentId",
                table: "InjuryReports",
                column: "IncidentId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_Number",
                table: "InjuryReports",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_OccurredAt",
                table: "InjuryReports",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_RecordKey",
                table: "InjuryReports",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_StudentId",
                table: "InjuryReports",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_SupervisingStaffId",
                table: "InjuryReports",
                column: "SupervisingStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryWitnesses_InjuryReportId",
                table: "InjuryWitnesses",
                column: "InjuryReportId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryWitnesses_StaffMemberId",
                table: "InjuryWitnesses",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_ClinicVisitId",
                table: "MedicationAdministrations",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_CorrectsId",
                table: "MedicationAdministrations",
                column: "CorrectsId",
                unique: true,
                filter: "[CorrectsId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_GivenAt",
                table: "MedicationAdministrations",
                column: "GivenAt");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_OnePerScheduledDose",
                table: "MedicationAdministrations",
                columns: new[] { "AuthorizationId", "ScheduledFor" },
                unique: true,
                filter: "[AuthorizationId] IS NOT NULL AND [ScheduledFor] IS NOT NULL AND [CorrectsId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_RecordKey",
                table: "MedicationAdministrations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_StandingOrderId",
                table: "MedicationAdministrations",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_StudentId_GivenAt",
                table: "MedicationAdministrations",
                columns: new[] { "StudentId", "GivenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_SubmissionKey",
                table: "MedicationAdministrations",
                column: "SubmissionKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_ConsentFileId",
                table: "MedicationAuthorizations",
                column: "ConsentFileId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_ConsentGuardianId",
                table: "MedicationAuthorizations",
                column: "ConsentGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_PrescriptionFileId",
                table: "MedicationAuthorizations",
                column: "PrescriptionFileId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_RecordKey",
                table: "MedicationAuthorizations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_StudentId_Status",
                table: "MedicationAuthorizations",
                columns: new[] { "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_AdministrationId",
                table: "MedicationErrorReports",
                column: "AdministrationId",
                unique: true,
                filter: "[AdministrationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_AuthorizationId",
                table: "MedicationErrorReports",
                column: "AuthorizationId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_ClinicVisitId",
                table: "MedicationErrorReports",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_Number",
                table: "MedicationErrorReports",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_OccurredAt",
                table: "MedicationErrorReports",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_RecordKey",
                table: "MedicationErrorReports",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_StandingOrderId",
                table: "MedicationErrorReports",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_StudentId",
                table: "MedicationErrorReports",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_ClinicVisitId",
                table: "SickLeaveCertificates",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_FileId",
                table: "SickLeaveCertificates",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_Number",
                table: "SickLeaveCertificates",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_OneLivePerNumber",
                table: "SickLeaveCertificates",
                columns: new[] { "StudentId", "CertificateNumber" },
                unique: true,
                filter: "[CertificateNumber] IS NOT NULL AND [Status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_RecordKey",
                table: "SickLeaveCertificates",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_StudentId_FromDate",
                table: "SickLeaveCertificates",
                columns: new[] { "StudentId", "FromDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_ValidFrom_ValidUntil",
                table: "StandingOrders",
                columns: new[] { "ValidFrom", "ValidUntil" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once Phase 1d holds data: dropping these tables would destroy medication orders, the
            // administration record, error reports, injury reports, sick-leave certificates and attendance excuses. The whole
            // rollback stops and nothing is dropped. EXEC: the batch compiles even where the tables do not exist.
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (SELECT 1 FROM [MedicationAuthorizations])
                   OR EXISTS (SELECT 1 FROM [StandingOrders])
                   OR EXISTS (SELECT 1 FROM [MedicationAdministrations])
                   OR EXISTS (SELECT 1 FROM [MedicationErrorReports])
                   OR EXISTS (SELECT 1 FROM [InjuryReports])
                   OR EXISTS (SELECT 1 FROM [InjuryWitnesses])
                   OR EXISTS (SELECT 1 FROM [SickLeaveCertificates])
                   OR EXISTS (SELECT 1 FROM [AttendanceExcuses])
                    THROW 50004, N''HealthClinicPhase1dCare cannot be rolled back: Health & Clinic medication, injury, sick-leave or attendance-excuse records exist. Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "AttendanceExcuses");

            migrationBuilder.DropTable(
                name: "InjuryWitnesses");

            migrationBuilder.DropTable(
                name: "MedicationErrorReports");

            migrationBuilder.DropTable(
                name: "SickLeaveCertificates");

            migrationBuilder.DropTable(
                name: "InjuryReports");

            migrationBuilder.DropTable(
                name: "MedicationAdministrations");

            migrationBuilder.DropTable(
                name: "MedicationAuthorizations");

            migrationBuilder.DropTable(
                name: "StandingOrders");
        }
    }
}
