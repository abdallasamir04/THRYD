using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HealthClinicPhase2ClinicDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MedicationAdministrations_OneBasis",
                table: "MedicationAdministrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVitalSigns_AnyValue",
                table: "ClinicVitalSigns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_OperationalOnly",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisitEvents_Kind",
                table: "ClinicVisitEvents");

            migrationBuilder.AddColumn<int>(
                name: "ClinicOrderId",
                table: "MedicationAdministrations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentityCheck",
                table: "MedicationAdministrations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "ClinicVitalSigns",
                type: "decimal(5,1)",
                precision: 5,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedDoctorName",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedDoctorStaffId",
                table: "ClinicVisits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedNurseName",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedNurseStaffId",
                table: "ClinicVisits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DischargeInstructions",
                table: "ClinicVisits",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DischargedAt",
                table: "ClinicVisits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DischargedBy",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmergencyBasisAt",
                table: "ClinicVisits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyBasisBy",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyBasisReason",
                table: "ClinicVisits",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmergencyClosedAt",
                table: "ClinicVisits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyClosedBy",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmergencyDeclaredAt",
                table: "ClinicVisits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyDeclaredBy",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyResponsibleName",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EmergencyResponsibleStaffId",
                table: "ClinicVisits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyReview",
                table: "ClinicVisits",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Escorted",
                table: "ClinicVisits",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Origin",
                table: "ClinicVisits",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reasons",
                table: "ClinicVisits",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceptionNote",
                table: "ClinicVisits",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferringName",
                table: "ClinicVisits",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReferringStaffId",
                table: "ClinicVisits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnClassId",
                table: "ClinicVisits",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "SentBy",
                table: "ClinicVisits",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Stage",
                table: "ClinicVisits",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<DateTime>(
                name: "StageChangedAt",
                table: "ClinicVisits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TeacherNotified",
                table: "ClinicVisits",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<byte>(
                name: "Urgency",
                table: "ClinicVisits",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<string>(
                name: "ActiveIngredient",
                table: "ClinicMedicines",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BrandName",
                table: "ClinicMedicines",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Category",
                table: "ClinicMedicines",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DoseUnit",
                table: "ClinicMedicines",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAntibiotic",
                table: "ClinicMedicines",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxDailyDose",
                table: "ClinicMedicines",
                type: "decimal(10,3)",
                precision: 10,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxSingleDose",
                table: "ClinicMedicines",
                type: "decimal(10,3)",
                precision: 10,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinIntervalMinutes",
                table: "ClinicMedicines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumStock",
                table: "ClinicMedicines",
                type: "decimal(12,3)",
                precision: 12,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Storage",
                table: "ClinicMedicines",
                type: "tinyint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    InjuryReportId = table.Column<int>(type: "int", nullable: true),
                    FileId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyBasis = table.Column<bool>(type: "bit", nullable: false),
                    EmergencyReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RetainUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    LegalHold = table.Column<bool>(type: "bit", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DestroyedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAttachments", x => x.Id);
                    table.CheckConstraint("CK_ClinicAttachments_Category", "[Category] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_ClinicAttachments_Emergency", "[EmergencyBasis] = 0 OR [EmergencyReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicAttachments_Removed", "[RemovedAt] IS NULL OR ([RemovedBy] IS NOT NULL AND [RemovedReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_ClinicFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_InjuryReports_InjuryReportId",
                        column: x => x.InjuryReportId,
                        principalTable: "InjuryReports",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicBeds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Label = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    LastCleanedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastCleanedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicBeds", x => x.Id);
                    table.CheckConstraint("CK_ClinicBeds_Status", "[Status] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "ClinicEmergencyActions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicEmergencyActions", x => x.Id);
                    table.CheckConstraint("CK_ClinicEmergencyActions_Kind", "[Kind] BETWEEN 1 AND 7 OR [Kind] = 99");
                    table.ForeignKey(
                        name: "FK_ClinicEmergencyActions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicEmergencyActions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicFacilities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Condition = table.Column<byte>(type: "tinyint", nullable: false),
                    IsEssential = table.Column<bool>(type: "bit", nullable: false),
                    LastCheckedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    NextCheckDue = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ClinicFacilities", x => x.Id);
                    table.CheckConstraint("CK_ClinicFacilities_Condition", "[Condition] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicFacilities_Kind", "[Kind] BETWEEN 1 AND 16 OR [Kind] = 99");
                    table.CheckConstraint("CK_ClinicFacilities_Quantity", "[Quantity] BETWEEN 0 AND 10000");
                });

            migrationBuilder.CreateTable(
                name: "ClinicFollowUps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    What = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DoneAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoneBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicFollowUps", x => x.Id);
                    table.CheckConstraint("CK_ClinicFollowUps_Done", "[Status] = 1 OR ([DoneAt] IS NOT NULL AND [DoneBy] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicFollowUps_Source", "[Source] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_ClinicFollowUps_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicFollowUps_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFollowUps_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicGuardianCollections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: true),
                    ContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpectedArrivalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArrivedPersonName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicGuardianCollections", x => x.Id);
                    table.CheckConstraint("CK_ClinicGuardianCollections_Arrival", "[ArrivedAt] IS NULL OR [ArrivedPersonName] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicHospitalReferrals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Destination = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DestinationPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ReferredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClinicianStaffId = table.Column<int>(type: "int", nullable: true),
                    ClinicianName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Transport = table.Column<byte>(type: "tinyint", nullable: false),
                    EscortStaffId = table.Column<int>(type: "int", nullable: true),
                    EscortName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AmbulanceCalledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianResponse = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyActions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClinicalSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DepartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartedConfirmedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CancelledReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicHospitalReferrals", x => x.Id);
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Cancelled", "[Status] <> 3 OR [CancelledReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Departed", "([Status] = 2 AND [DepartedAt] IS NOT NULL AND [DepartedConfirmedBy] IS NOT NULL) OR ([Status] <> 2 AND [DepartedAt] IS NULL)");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Status", "[Status] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Transport", "[Transport] IN (1, 2, 3, 99)");
                    table.ForeignKey(
                        name: "FK_ClinicHospitalReferrals_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicHospitalReferrals_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicationOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    DoseAmount = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    DoseUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Frequency = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Duration = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Basis = table.Column<byte>(type: "tinyint", nullable: false),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    PrescriptionFileId = table.Column<int>(type: "int", nullable: true),
                    PrescriberStaffId = table.Column<int>(type: "int", nullable: true),
                    PrescriberName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OrderedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    AllergyOverridden = table.Column<bool>(type: "bit", nullable: false),
                    OverrideReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DuplicateAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicationOrders", x => x.Id);
                    table.CheckConstraint("CK_ClinicMedicationOrders_Basis", "[Basis] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicMedicationOrders_BasisLink", "([Basis] = 1 AND [StandingOrderId] IS NULL AND [AuthorizationId] IS NULL AND [PrescriberStaffId] IS NOT NULL) OR ([Basis] = 2 AND [StandingOrderId] IS NOT NULL AND [AuthorizationId] IS NULL) OR ([Basis] = 3 AND [AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL)");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Dose", "[DoseAmount] > 0");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Ended", "[Status] = 1 OR [EndedAt] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Override", "[AllergyOverridden] = 0 OR [OverrideReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicFiles_PrescriptionFileId",
                        column: x => x.PrescriptionFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicineInteractions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IngredientA = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IngredientB = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicineInteractions", x => x.Id);
                    table.CheckConstraint("CK_ClinicMedicineInteractions_Order", "[IngredientA] < [IngredientB]");
                });

            migrationBuilder.CreateTable(
                name: "ClinicNotificationTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicNotificationTemplates", x => x.Id);
                    table.CheckConstraint("CK_ClinicNotificationTemplates_Event", "[Event] BETWEEN 1 AND 13");
                    table.CheckConstraint("CK_ClinicNotificationTemplates_Language", "[Language] IN ('ar', 'en')");
                });

            migrationBuilder.CreateTable(
                name: "ClinicProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RoomNote = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    WorkingDays = table.Column<int>(type: "int", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    ClosesAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    EmergencyContactName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    AmbulanceNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NearestHospital = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NearestHospitalPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EmergencyProcedure = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    WaitingPlaces = table.Column<int>(type: "int", nullable: true),
                    StatusOverride = table.Column<byte>(type: "tinyint", nullable: true),
                    StatusNote = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ObservationIntervalMinutes = table.Column<int>(type: "int", nullable: false),
                    WaitingAlertMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicProfiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicProfiles_Days", "[WorkingDays] BETWEEN 0 AND 127");
                    table.CheckConstraint("CK_ClinicProfiles_Hours", "[OpensAt] IS NULL OR [ClosesAt] IS NULL OR [ClosesAt] > [OpensAt]");
                    table.CheckConstraint("CK_ClinicProfiles_Interval", "[ObservationIntervalMinutes] BETWEEN 1 AND 240");
                    table.CheckConstraint("CK_ClinicProfiles_Places", "[WaitingPlaces] IS NULL OR [WaitingPlaces] BETWEEN 0 AND 500");
                    table.CheckConstraint("CK_ClinicProfiles_Single", "[Id] = 1");
                    table.CheckConstraint("CK_ClinicProfiles_Status", "[StatusOverride] IS NULL OR [StatusOverride] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicProfiles_WaitAlert", "[WaitingAlertMinutes] BETWEEN 1 AND 480");
                });

            migrationBuilder.CreateTable(
                name: "ClinicStaffProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    Qualification = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Specialty = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LicenseNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    LicenseIssuer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LicenseExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Verification = table.Column<byte>(type: "tinyint", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VerifiedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VerificationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStaffProfiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicStaffProfiles_Role", "[Role] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicStaffProfiles_Verification", "[Verification] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicStaffProfiles_Verified", "[Verification] = 1 OR ([VerifiedAt] IS NOT NULL AND [VerifiedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicStaffProfiles_VerifiedHasLicence", "[Verification] <> 2 OR [LicenseNumber] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ClinicStaffProfiles_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicStockBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Supplier = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StorageLocation = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReceivedQuantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStockBatches", x => x.Id);
                    table.CheckConstraint("CK_ClinicStockBatches_Balance", "[Balance] >= 0");
                    table.CheckConstraint("CK_ClinicStockBatches_Received", "[ReceivedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_ClinicStockBatches_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVisitStepLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    FromValue = table.Column<int>(type: "int", nullable: true),
                    ToValue = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisitStepLogs", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisitStepLogs_Kind", "[Kind] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_ClinicVisitStepLogs_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisitStepLogs_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DoctorConsultations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    DoctorStaffId = table.Column<int>(type: "int", nullable: true),
                    DoctorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Findings = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreliminaryAssessment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Diagnosis = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Plan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Recommendations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FollowUp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FollowUpOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Referral = table.Column<byte>(type: "tinyint", nullable: true),
                    CanReturnToClass = table.Column<bool>(type: "bit", nullable: true),
                    GuardianCollectionRequired = table.Column<bool>(type: "bit", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorConsultations", x => x.Id);
                    table.CheckConstraint("CK_DoctorConsultations_Final", "([Status] = 1 AND [FinalizedAt] IS NULL AND [Revision] = 0) OR ([Status] = 2 AND [FinalizedAt] IS NOT NULL AND [Revision] >= 1)");
                    table.CheckConstraint("CK_DoctorConsultations_Referral", "[Referral] IS NULL OR [Referral] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_DoctorConsultations_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_DoctorConsultations_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DoctorConsultations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GuardianNotifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: true),
                    Recipient = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequiresResponse = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ManualContactAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ManualContactBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ManualChannel = table.Column<byte>(type: "tinyint", nullable: true),
                    ManualOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    GuardianResponded = table.Column<bool>(type: "bit", nullable: true),
                    ResponseNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianNotifications", x => x.Id);
                    table.CheckConstraint("CK_GuardianNotifications_Attempts", "[Attempts] BETWEEN 0 AND 20");
                    table.CheckConstraint("CK_GuardianNotifications_Channel", "[Channel] IS NULL OR [Channel] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_GuardianNotifications_Delivered", "([Status] = 4 AND [DeliveredAt] IS NOT NULL) OR ([Status] <> 4 AND [DeliveredAt] IS NULL)");
                    table.CheckConstraint("CK_GuardianNotifications_Event", "[Event] BETWEEN 1 AND 13");
                    table.CheckConstraint("CK_GuardianNotifications_Language", "[Language] IN ('ar', 'en')");
                    table.CheckConstraint("CK_GuardianNotifications_Manual", "[ManualContactAt] IS NULL OR ([ManualContactBy] IS NOT NULL AND [ManualOutcome] IS NOT NULL)");
                    table.CheckConstraint("CK_GuardianNotifications_Status", "[Status] BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NurseAssessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AssessedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MainComplaint = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Symptoms = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Onset = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Avpu = table.Column<byte>(type: "tinyint", nullable: true),
                    VisibleInjury = table.Column<bool>(type: "bit", nullable: false),
                    InjuryDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Urgency = table.Column<byte>(type: "tinyint", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: false),
                    VitalSignId = table.Column<int>(type: "int", nullable: true),
                    OutOfRangeConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NurseAssessments", x => x.Id);
                    table.CheckConstraint("CK_NurseAssessments_Avpu", "[Avpu] IS NULL OR [Avpu] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_NurseAssessments_Decision", "[Decision] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_NurseAssessments_Urgency", "[Urgency] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_ClinicVitalSigns_VitalSignId",
                        column: x => x.VitalSignId,
                        principalTable: "ClinicVitalSigns",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicObservationSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    BedId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    ResponsibleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IntervalMinutes = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: true),
                    EndNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicObservationSessions", x => x.Id);
                    table.CheckConstraint("CK_ClinicObservationSessions_Decision", "[Decision] IS NULL OR [Decision] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicObservationSessions_Ended", "([EndedAt] IS NULL AND [Decision] IS NULL) OR ([EndedAt] IS NOT NULL AND [Decision] IS NOT NULL AND [EndedAt] >= [StartedAt])");
                    table.CheckConstraint("CK_ClinicObservationSessions_Interval", "[IntervalMinutes] BETWEEN 1 AND 240");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_ClinicBeds_BedId",
                        column: x => x.BedId,
                        principalTable: "ClinicBeds",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicAdverseReactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    ObservedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Severity = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionTaken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DoctorInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoctorInformedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FollowUpId = table.Column<int>(type: "int", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAdverseReactions", x => x.Id);
                    table.CheckConstraint("CK_ClinicAdverseReactions_Severity", "[Severity] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicFollowUps_FollowUpId",
                        column: x => x.FollowUpId,
                        principalTable: "ClinicFollowUps",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicMedicationOrders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "ClinicMedicationOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicDutyShifts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffProfileId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartsAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndsAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Unplanned = table.Column<bool>(type: "bit", nullable: false),
                    AbsenceReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReplacesShiftId = table.Column<int>(type: "int", nullable: true),
                    CheckedInAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CheckedInBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CheckedOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CheckedOutBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicDutyShifts", x => x.Id);
                    table.CheckConstraint("CK_ClinicDutyShifts_Absent", "[Status] <> 2 OR ([AbsenceReason] IS NOT NULL AND [CheckedInAt] IS NULL)");
                    table.CheckConstraint("CK_ClinicDutyShifts_NotSelf", "[ReplacesShiftId] IS NULL OR [ReplacesShiftId] <> [Id]");
                    table.CheckConstraint("CK_ClinicDutyShifts_Out", "[CheckedOutAt] IS NULL OR ([CheckedInAt] IS NOT NULL AND [CheckedOutAt] >= [CheckedInAt])");
                    table.CheckConstraint("CK_ClinicDutyShifts_Status", "[Status] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicDutyShifts_Times", "[EndsAt] > [StartsAt]");
                    table.ForeignKey(
                        name: "FK_ClinicDutyShifts_ClinicDutyShifts_ReplacesShiftId",
                        column: x => x.ReplacesShiftId,
                        principalTable: "ClinicDutyShifts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicDutyShifts_ClinicStaffProfiles_StaffProfileId",
                        column: x => x.StaffProfileId,
                        principalTable: "ClinicStaffProfiles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicStockTransactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    ReversesId = table.Column<long>(type: "bigint", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStockTransactions", x => x.Id);
                    table.CheckConstraint("CK_ClinicStockTransactions_BalanceAfter", "[BalanceAfter] >= 0");
                    table.CheckConstraint("CK_ClinicStockTransactions_Kind", "[Kind] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_ClinicStockTransactions_NonZero", "[Quantity] <> 0");
                    table.CheckConstraint("CK_ClinicStockTransactions_Reason", "[Kind] IN (1, 2) OR [Reason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicStockTransactions_Reversal", "([Kind] = 6 AND [ReversesId] IS NOT NULL) OR ([Kind] <> 6 AND [ReversesId] IS NULL)");
                    table.CheckConstraint("CK_ClinicStockTransactions_Sign", "([Kind] = 1 AND [Quantity] > 0) OR ([Kind] IN (2, 4, 5) AND [Quantity] < 0) OR [Kind] IN (3, 6, 7)");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicStockBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "ClinicStockBatches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicStockTransactions_ReversesId",
                        column: x => x.ReversesId,
                        principalTable: "ClinicStockTransactions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ConsultationRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsultationId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Snapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ChangedFields = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultationRevisions", x => x.Id);
                    table.CheckConstraint("CK_ConsultationRevisions_Reason", "[Revision] = 1 OR [Reason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ConsultationRevisions_DoctorConsultations_ConsultationId",
                        column: x => x.ConsultationId,
                        principalTable: "DoctorConsultations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationDeliveryAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationId = table.Column<int>(type: "int", nullable: false),
                    Attempt = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: true),
                    Result = table.Column<byte>(type: "tinyint", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDeliveryAttempts", x => x.Id);
                    table.CheckConstraint("CK_NotificationDeliveryAttempts_Result", "[Result] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_NotificationDeliveryAttempts_GuardianNotifications_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "GuardianNotifications",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicObservationReadings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VitalSignId = table.Column<int>(type: "int", nullable: true),
                    Trend = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicObservationReadings", x => x.Id);
                    table.CheckConstraint("CK_ClinicObservationReadings_Trend", "[Trend] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicObservationSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ClinicObservationSessions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicVitalSigns_VitalSignId",
                        column: x => x.VitalSignId,
                        principalTable: "ClinicVitalSigns",
                        principalColumn: "Id");
                });

            // Existing visits get a queue stage from their status and "Routine" urgency before the stage/urgency check
            // constraints are added (the new columns default to 0). Closed/voided visits become Completed, with
            // DischargedAt = LeftAt. Wrapped in EXEC so the idempotent script compiles before the columns exist.
            migrationBuilder.Sql(@"EXEC(N'UPDATE [ClinicVisits] SET [Urgency] = 1 WHERE [Urgency] = 0;
UPDATE [ClinicVisits] SET [Stage] = CASE [Status] WHEN 3 THEN 6 WHEN 4 THEN 7 WHEN 5 THEN 10 WHEN 9 THEN 10 ELSE 1 END WHERE [Stage] = 0;
UPDATE [ClinicVisits] SET [DischargedAt] = [LeftAt] WHERE [Status] = 5 AND [DischargedAt] IS NULL AND [LeftAt] IS NOT NULL;')");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_ClinicOrderId_GivenAt",
                table: "MedicationAdministrations",
                columns: new[] { "ClinicOrderId", "GivenAt" },
                filter: "[ClinicOrderId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MedicationAdministrations_OneBasis",
                table: "MedicationAdministrations",
                sql: "([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NULL AND [ClinicOrderId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVitalSigns_AnyValue",
                table: "ClinicVitalSigns",
                sql: "COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore], [WeightKg]) IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVitalSigns_Weight",
                table: "ClinicVitalSigns",
                sql: "[WeightKg] IS NULL OR [WeightKg] BETWEEN 2.0 AND 250.0");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Queue",
                table: "ClinicVisits",
                columns: new[] { "Stage", "Urgency" },
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ReturnClassId",
                table: "ClinicVisits",
                column: "ReturnClassId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_EmergencyBasis",
                table: "ClinicVisits",
                sql: "[EmergencyBasisAt] IS NULL OR ([EmergencyBasisBy] IS NOT NULL AND [EmergencyBasisReason] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_EmergencyClosed",
                table: "ClinicVisits",
                sql: "[EmergencyClosedAt] IS NULL OR [EmergencyDeclaredAt] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_OperationalOnly",
                table: "ClinicVisits",
                sql: "[RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0 AND [Reasons] IS NULL AND [ReceptionNote] IS NULL AND [DischargeInstructions] IS NULL AND [EmergencyReview] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_SentBy",
                table: "ClinicVisits",
                sql: "[SentBy] IS NULL OR [SentBy] IN (1, 2, 3, 99)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_Stage",
                table: "ClinicVisits",
                sql: "[Stage] BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_Urgency",
                table: "ClinicVisits",
                sql: "[Urgency] BETWEEN 1 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisitEvents_Kind",
                table: "ClinicVisitEvents",
                sql: "[Kind] BETWEEN 1 AND 29");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicines_ActiveIngredient",
                table: "ClinicMedicines",
                column: "ActiveIngredient");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicMedicines_Category",
                table: "ClinicMedicines",
                sql: "[Category] IS NULL OR [Category] BETWEEN 1 AND 9 OR [Category] = 99");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicMedicines_Interval",
                table: "ClinicMedicines",
                sql: "[MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 10080");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicMedicines_Limits",
                table: "ClinicMedicines",
                sql: "([MaxSingleDose] IS NULL OR [MaxSingleDose] > 0) AND ([MaxDailyDose] IS NULL OR [MaxDailyDose] > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicMedicines_LimitUnit",
                table: "ClinicMedicines",
                sql: "([MaxSingleDose] IS NULL AND [MaxDailyDose] IS NULL) OR [DoseUnit] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicMedicines_MinStock",
                table: "ClinicMedicines",
                sql: "[MinimumStock] IS NULL OR [MinimumStock] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_AdministrationId",
                table: "ClinicAdverseReactions",
                column: "AdministrationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_FollowUpId",
                table: "ClinicAdverseReactions",
                column: "FollowUpId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_OrderId",
                table: "ClinicAdverseReactions",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_RecordKey",
                table: "ClinicAdverseReactions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_StudentId_ObservedAt",
                table: "ClinicAdverseReactions",
                columns: new[] { "StudentId", "ObservedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_VisitId",
                table: "ClinicAdverseReactions",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_FileId",
                table: "ClinicAttachments",
                column: "FileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_InjuryReportId",
                table: "ClinicAttachments",
                column: "InjuryReportId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_RecordKey",
                table: "ClinicAttachments",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_RetainUntil",
                table: "ClinicAttachments",
                column: "RetainUntil");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_StudentId",
                table: "ClinicAttachments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_VisitId_CapturedAt",
                table: "ClinicAttachments",
                columns: new[] { "VisitId", "CapturedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicBeds_LiveLabel",
                table: "ClinicBeds",
                column: "Label",
                unique: true,
                filter: "[ArchivedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_Date_StaffProfileId",
                table: "ClinicDutyShifts",
                columns: new[] { "Date", "StaffProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_OneOpenCheckIn",
                table: "ClinicDutyShifts",
                column: "StaffProfileId",
                unique: true,
                filter: "[CheckedInAt] IS NOT NULL AND [CheckedOutAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_OneReplacement",
                table: "ClinicDutyShifts",
                column: "ReplacesShiftId",
                unique: true,
                filter: "[ReplacesShiftId] IS NOT NULL AND [Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_RecordKey",
                table: "ClinicEmergencyActions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_StudentId",
                table: "ClinicEmergencyActions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_VisitId_At",
                table: "ClinicEmergencyActions",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFacilities_LiveName",
                table: "ClinicFacilities",
                column: "Name",
                unique: true,
                filter: "[ArchivedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_RecordKey",
                table: "ClinicFollowUps",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_Status_DueOn",
                table: "ClinicFollowUps",
                columns: new[] { "Status", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_StudentId_DueOn",
                table: "ClinicFollowUps",
                columns: new[] { "StudentId", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_VisitId",
                table: "ClinicFollowUps",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_GuardianId",
                table: "ClinicGuardianCollections",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_StudentId",
                table: "ClinicGuardianCollections",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_VisitId",
                table: "ClinicGuardianCollections",
                column: "VisitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_OneLivePerVisit",
                table: "ClinicHospitalReferrals",
                column: "VisitId",
                unique: true,
                filter: "[Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_RecordKey",
                table: "ClinicHospitalReferrals",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_ReferredAt",
                table: "ClinicHospitalReferrals",
                column: "ReferredAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_StudentId",
                table: "ClinicHospitalReferrals",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_AuthorizationId",
                table: "ClinicMedicationOrders",
                column: "AuthorizationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_MedicineId",
                table: "ClinicMedicationOrders",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_PrescriptionFileId",
                table: "ClinicMedicationOrders",
                column: "PrescriptionFileId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_RecordKey",
                table: "ClinicMedicationOrders",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_StandingOrderId",
                table: "ClinicMedicationOrders",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_StudentId_OrderedAt",
                table: "ClinicMedicationOrders",
                columns: new[] { "StudentId", "OrderedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_VisitId_Status",
                table: "ClinicMedicationOrders",
                columns: new[] { "VisitId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicineInteractions_IngredientA_IngredientB",
                table: "ClinicMedicineInteractions",
                columns: new[] { "IngredientA", "IngredientB" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicNotificationTemplates_Event_Language",
                table: "ClinicNotificationTemplates",
                columns: new[] { "Event", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_RecordKey",
                table: "ClinicObservationReadings",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_SessionId_At",
                table: "ClinicObservationReadings",
                columns: new[] { "SessionId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_VisitId",
                table: "ClinicObservationReadings",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_VitalSignId",
                table: "ClinicObservationReadings",
                column: "VitalSignId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_OneOpenPerBed",
                table: "ClinicObservationSessions",
                column: "BedId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_OneOpenPerVisit",
                table: "ClinicObservationSessions",
                column: "VisitId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_RecordKey",
                table: "ClinicObservationSessions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_StartedAt",
                table: "ClinicObservationSessions",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_StudentId",
                table: "ClinicObservationSessions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStaffProfiles_StaffMemberId",
                table: "ClinicStaffProfiles",
                column: "StaffMemberId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockBatches_MedicineId_BatchNumber",
                table: "ClinicStockBatches",
                columns: new[] { "MedicineId", "BatchNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockBatches_MedicineId_ExpiresOn",
                table: "ClinicStockBatches",
                columns: new[] { "MedicineId", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_BatchId_At",
                table: "ClinicStockTransactions",
                columns: new[] { "BatchId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_MedicineId_At",
                table: "ClinicStockTransactions",
                columns: new[] { "MedicineId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_OneIssuePerDose",
                table: "ClinicStockTransactions",
                column: "AdministrationId",
                unique: true,
                filter: "[AdministrationId] IS NOT NULL AND [Kind] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_ReversesId",
                table: "ClinicStockTransactions",
                column: "ReversesId",
                unique: true,
                filter: "[ReversesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_At",
                table: "ClinicVisitStepLogs",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_StudentId",
                table: "ClinicVisitStepLogs",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_VisitId_At",
                table: "ClinicVisitStepLogs",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultationRevisions_ConsultationId_Revision",
                table: "ConsultationRevisions",
                columns: new[] { "ConsultationId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsultationRevisions_RecordKey",
                table: "ConsultationRevisions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_RecordKey",
                table: "DoctorConsultations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_StudentId_StartedAt",
                table: "DoctorConsultations",
                columns: new[] { "StudentId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_VisitId",
                table: "DoctorConsultations",
                column: "VisitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_CreatedAt",
                table: "GuardianNotifications",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_GuardianId",
                table: "GuardianNotifications",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_RecordKey",
                table: "GuardianNotifications",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_Status_NextAttemptAt",
                table: "GuardianNotifications",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_StudentId",
                table: "GuardianNotifications",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_VisitId_Event",
                table: "GuardianNotifications",
                columns: new[] { "VisitId", "Event" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDeliveryAttempts_NotificationId_At",
                table: "NotificationDeliveryAttempts",
                columns: new[] { "NotificationId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_RecordKey",
                table: "NurseAssessments",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_StudentId_AssessedAt",
                table: "NurseAssessments",
                columns: new[] { "StudentId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_VisitId_AssessedAt",
                table: "NurseAssessments",
                columns: new[] { "VisitId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_VitalSignId",
                table: "NurseAssessments",
                column: "VitalSignId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicVisits_Classes_ReturnClassId",
                table: "ClinicVisits",
                column: "ReturnClassId",
                principalTable: "Classes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId",
                table: "MedicationAdministrations",
                column: "ClinicOrderId",
                principalTable: "ClinicMedicationOrders",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once the clinic day holds any data: dropping these tables and columns would lose clinic setup,
            // staff credentials and duty, assessments, consultations, orders, stock movements, photos, observation, discharge and
            // guardian-message history. The whole rollback stops and nothing is dropped (restore the pre-migration backup instead).
            // EXEC: the batch compiles even where the objects do not exist.
            migrationBuilder.Sql("""
                EXEC(N'
                IF (
                   EXISTS (SELECT 1 FROM [ClinicAttachments])
                   OR EXISTS (SELECT 1 FROM [ClinicBeds])
                   OR EXISTS (SELECT 1 FROM [ClinicEmergencyActions])
                   OR EXISTS (SELECT 1 FROM [ClinicFacilities])
                   OR EXISTS (SELECT 1 FROM [ClinicFollowUps])
                   OR EXISTS (SELECT 1 FROM [ClinicGuardianCollections])
                   OR EXISTS (SELECT 1 FROM [ClinicHospitalReferrals])
                   OR EXISTS (SELECT 1 FROM [ClinicMedicationOrders])
                   OR EXISTS (SELECT 1 FROM [ClinicMedicineInteractions])
                   OR EXISTS (SELECT 1 FROM [ClinicNotificationTemplates])
                   OR EXISTS (SELECT 1 FROM [ClinicProfiles])
                   OR EXISTS (SELECT 1 FROM [ClinicStaffProfiles])
                   OR EXISTS (SELECT 1 FROM [ClinicStockBatches])
                   OR EXISTS (SELECT 1 FROM [ClinicVisitStepLogs])
                   OR EXISTS (SELECT 1 FROM [DoctorConsultations])
                   OR EXISTS (SELECT 1 FROM [GuardianNotifications])
                   OR EXISTS (SELECT 1 FROM [NurseAssessments])
                   OR EXISTS (SELECT 1 FROM [ClinicObservationSessions])
                   OR EXISTS (SELECT 1 FROM [ClinicAdverseReactions])
                   OR EXISTS (SELECT 1 FROM [ClinicDutyShifts])
                   OR EXISTS (SELECT 1 FROM [ClinicStockTransactions])
                   OR EXISTS (SELECT 1 FROM [ConsultationRevisions])
                   OR EXISTS (SELECT 1 FROM [NotificationDeliveryAttempts])
                   OR EXISTS (SELECT 1 FROM [ClinicObservationReadings])
                   OR EXISTS (SELECT 1 FROM [MedicationAdministrations] WHERE [ClinicOrderId] IS NOT NULL OR [IdentityCheck] IS NOT NULL)
                   OR EXISTS (SELECT 1 FROM [ClinicVitalSigns] WHERE [WeightKg] IS NOT NULL)
                   OR EXISTS (SELECT 1 FROM [ClinicMedicines] WHERE [ActiveIngredient] IS NOT NULL OR [BrandName] IS NOT NULL OR [MaxSingleDose] IS NOT NULL OR [MaxDailyDose] IS NOT NULL OR [MinIntervalMinutes] IS NOT NULL OR [IsAntibiotic] = 1)
                   OR EXISTS (SELECT 1 FROM [ClinicVisits] WHERE [Reasons] IS NOT NULL OR [StageChangedAt] IS NOT NULL OR [DischargedBy] IS NOT NULL OR [EmergencyDeclaredAt] IS NOT NULL OR [AssignedNurseStaffId] IS NOT NULL OR [AssignedDoctorStaffId] IS NOT NULL))
                    THROW 50006, N''HealthClinicPhase2ClinicDay cannot be rolled back: clinic-day records or configuration exist. Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_ClinicVisits_Classes_ReturnClassId",
                table: "ClinicVisits");

            migrationBuilder.DropForeignKey(
                name: "FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId",
                table: "MedicationAdministrations");

            migrationBuilder.DropTable(
                name: "ClinicAdverseReactions");

            migrationBuilder.DropTable(
                name: "ClinicAttachments");

            migrationBuilder.DropTable(
                name: "ClinicDutyShifts");

            migrationBuilder.DropTable(
                name: "ClinicEmergencyActions");

            migrationBuilder.DropTable(
                name: "ClinicFacilities");

            migrationBuilder.DropTable(
                name: "ClinicGuardianCollections");

            migrationBuilder.DropTable(
                name: "ClinicHospitalReferrals");

            migrationBuilder.DropTable(
                name: "ClinicMedicineInteractions");

            migrationBuilder.DropTable(
                name: "ClinicNotificationTemplates");

            migrationBuilder.DropTable(
                name: "ClinicObservationReadings");

            migrationBuilder.DropTable(
                name: "ClinicProfiles");

            migrationBuilder.DropTable(
                name: "ClinicStockTransactions");

            migrationBuilder.DropTable(
                name: "ClinicVisitStepLogs");

            migrationBuilder.DropTable(
                name: "ConsultationRevisions");

            migrationBuilder.DropTable(
                name: "NotificationDeliveryAttempts");

            migrationBuilder.DropTable(
                name: "NurseAssessments");

            migrationBuilder.DropTable(
                name: "ClinicFollowUps");

            migrationBuilder.DropTable(
                name: "ClinicMedicationOrders");

            migrationBuilder.DropTable(
                name: "ClinicStaffProfiles");

            migrationBuilder.DropTable(
                name: "ClinicObservationSessions");

            migrationBuilder.DropTable(
                name: "ClinicStockBatches");

            migrationBuilder.DropTable(
                name: "DoctorConsultations");

            migrationBuilder.DropTable(
                name: "GuardianNotifications");

            migrationBuilder.DropTable(
                name: "ClinicBeds");

            migrationBuilder.DropIndex(
                name: "IX_MedicationAdministrations_ClinicOrderId_GivenAt",
                table: "MedicationAdministrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MedicationAdministrations_OneBasis",
                table: "MedicationAdministrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVitalSigns_AnyValue",
                table: "ClinicVitalSigns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVitalSigns_Weight",
                table: "ClinicVitalSigns");

            migrationBuilder.DropIndex(
                name: "IX_ClinicVisits_Queue",
                table: "ClinicVisits");

            migrationBuilder.DropIndex(
                name: "IX_ClinicVisits_ReturnClassId",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_EmergencyBasis",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_EmergencyClosed",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_OperationalOnly",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_SentBy",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_Stage",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisits_Urgency",
                table: "ClinicVisits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicVisitEvents_Kind",
                table: "ClinicVisitEvents");

            migrationBuilder.DropIndex(
                name: "IX_ClinicMedicines_ActiveIngredient",
                table: "ClinicMedicines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicMedicines_Category",
                table: "ClinicMedicines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicMedicines_Interval",
                table: "ClinicMedicines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicMedicines_Limits",
                table: "ClinicMedicines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicMedicines_LimitUnit",
                table: "ClinicMedicines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicMedicines_MinStock",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "ClinicOrderId",
                table: "MedicationAdministrations");

            migrationBuilder.DropColumn(
                name: "IdentityCheck",
                table: "MedicationAdministrations");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "ClinicVitalSigns");

            migrationBuilder.DropColumn(
                name: "AssignedDoctorName",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "AssignedDoctorStaffId",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "AssignedNurseName",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "AssignedNurseStaffId",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "DischargeInstructions",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "DischargedAt",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "DischargedBy",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyBasisAt",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyBasisBy",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyBasisReason",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyClosedAt",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyClosedBy",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyDeclaredAt",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyDeclaredBy",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyResponsibleName",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyResponsibleStaffId",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "EmergencyReview",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "Escorted",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "Origin",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "Reasons",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "ReceptionNote",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "ReferringName",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "ReferringStaffId",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "ReturnClassId",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "SentBy",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "StageChangedAt",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "TeacherNotified",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "Urgency",
                table: "ClinicVisits");

            migrationBuilder.DropColumn(
                name: "ActiveIngredient",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "BrandName",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "DoseUnit",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "IsAntibiotic",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "MaxDailyDose",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "MaxSingleDose",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "MinIntervalMinutes",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "MinimumStock",
                table: "ClinicMedicines");

            migrationBuilder.DropColumn(
                name: "Storage",
                table: "ClinicMedicines");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MedicationAdministrations_OneBasis",
                table: "MedicationAdministrations",
                sql: "([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVitalSigns_AnyValue",
                table: "ClinicVitalSigns",
                sql: "COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore]) IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisits_OperationalOnly",
                table: "ClinicVisits",
                sql: "[RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicVisitEvents_Kind",
                table: "ClinicVisitEvents",
                sql: "[Kind] BETWEEN 1 AND 14");
        }
    }
}
