using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HealthClinicPhase1cVisits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicVisits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    StudentMovementId = table.Column<int>(type: "int", nullable: true),
                    FloorLessonExitId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Location = table.Column<byte>(type: "tinyint", nullable: false),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecordedWithoutConsent = table.Column<bool>(type: "bit", nullable: false),
                    ComplaintCategory = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ComplaintText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Assessment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Treatment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConfidentialNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HeadInjury = table.Column<bool>(type: "bit", nullable: false),
                    Disposition = table.Column<byte>(type: "tinyint", nullable: true),
                    ReferralTarget = table.Column<byte>(type: "tinyint", nullable: true),
                    ReferralNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EscortStaffId = table.Column<int>(type: "int", nullable: true),
                    GuardianContacted = table.Column<bool>(type: "bit", nullable: false),
                    ContactedGuardianId = table.Column<int>(type: "int", nullable: true),
                    ContactChannel = table.Column<byte>(type: "tinyint", nullable: true),
                    ContactOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    ContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContactedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ContactedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DismissalRequestId = table.Column<int>(type: "int", nullable: true),
                    PickupIssue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReturnConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReturnConfirmedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReturnConfirmedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AttendedByStaffId = table.Column<int>(type: "int", nullable: true),
                    AttendedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisits", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisits_AwaitingPickup", "[Status] <> 4 OR [DismissalRequestId] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicVisits_Channel", "[ContactChannel] IS NULL OR [ContactChannel] IN (1, 2, 3, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Closed", "[Status] <> 5 OR ([Disposition] IS NOT NULL AND [LeftAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicVisits_Disposition", "[Disposition] IS NULL OR [Disposition] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicVisits_LeftAfterArrival", "[LeftAt] IS NULL OR [LeftAt] >= [ArrivedAt]");
                    table.CheckConstraint("CK_ClinicVisits_Location", "[Location] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicVisits_OperationalOnly", "[RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0)");
                    table.CheckConstraint("CK_ClinicVisits_Outcome", "[ContactOutcome] IS NULL OR [ContactOutcome] IN (1, 2, 3, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Referral", "[ReferralTarget] IS NULL OR [ReferralTarget] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Source", "[Source] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_ClinicVisits_Status", "[Status] IN (1, 2, 3, 4, 5, 9)");
                    table.CheckConstraint("CK_ClinicVisits_Voided", "([Status] = 9 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL) OR ([Status] <> 9 AND [VoidedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_DismissalRequests_DismissalRequestId",
                        column: x => x.DismissalRequestId,
                        principalTable: "DismissalRequests",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_FloorLessonExits_FloorLessonExitId",
                        column: x => x.FloorLessonExitId,
                        principalTable: "FloorLessonExits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Guardians_ContactedGuardianId",
                        column: x => x.ContactedGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_StudentMovements_StudentMovementId",
                        column: x => x.StudentMovementId,
                        principalTable: "StudentMovements",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVisitEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BeforeValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisitEvents", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisitEvents_Kind", "[Kind] BETWEEN 1 AND 14");
                    table.ForeignKey(
                        name: "FK_ClinicVisitEvents_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVitalSigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TemperatureC = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                    Systolic = table.Column<int>(type: "int", nullable: true),
                    Diastolic = table.Column<int>(type: "int", nullable: true),
                    Pulse = table.Column<int>(type: "int", nullable: true),
                    RespiratoryRate = table.Column<int>(type: "int", nullable: true),
                    SpO2 = table.Column<int>(type: "int", nullable: true),
                    GlucoseMgDl = table.Column<int>(type: "int", nullable: true),
                    PainScore = table.Column<int>(type: "int", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StruckAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StruckBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StruckReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVitalSigns", x => x.Id);
                    table.CheckConstraint("CK_ClinicVitalSigns_AnyValue", "COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore]) IS NOT NULL");
                    table.CheckConstraint("CK_ClinicVitalSigns_Diastolic", "[Diastolic] IS NULL OR [Diastolic] BETWEEN 20 AND 180");
                    table.CheckConstraint("CK_ClinicVitalSigns_Glucose", "[GlucoseMgDl] IS NULL OR [GlucoseMgDl] BETWEEN 10 AND 1000");
                    table.CheckConstraint("CK_ClinicVitalSigns_Pain", "[PainScore] IS NULL OR [PainScore] BETWEEN 0 AND 10");
                    table.CheckConstraint("CK_ClinicVitalSigns_Pulse", "[Pulse] IS NULL OR [Pulse] BETWEEN 20 AND 250");
                    table.CheckConstraint("CK_ClinicVitalSigns_Respiratory", "[RespiratoryRate] IS NULL OR [RespiratoryRate] BETWEEN 4 AND 80");
                    table.CheckConstraint("CK_ClinicVitalSigns_SpO2", "[SpO2] IS NULL OR [SpO2] BETWEEN 50 AND 100");
                    table.CheckConstraint("CK_ClinicVitalSigns_Struck", "([StruckAt] IS NULL AND [StruckReason] IS NULL) OR ([StruckAt] IS NOT NULL AND [StruckReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicVitalSigns_Systolic", "[Systolic] IS NULL OR [Systolic] BETWEEN 40 AND 260");
                    table.CheckConstraint("CK_ClinicVitalSigns_Temperature", "[TemperatureC] IS NULL OR [TemperatureC] BETWEEN 25.0 AND 45.0");
                    table.ForeignKey(
                        name: "FK_ClinicVitalSigns_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_At",
                table: "ClinicVisitEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_RecordKey",
                table: "ClinicVisitEvents",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_VisitId_At",
                table: "ClinicVisitEvents",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ArrivedAt",
                table: "ClinicVisits",
                column: "ArrivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ContactedGuardianId",
                table: "ClinicVisits",
                column: "ContactedGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_DismissalRequestId",
                table: "ClinicVisits",
                column: "DismissalRequestId",
                unique: true,
                filter: "[DismissalRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_FloorLessonExitId",
                table: "ClinicVisits",
                column: "FloorLessonExitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Number",
                table: "ClinicVisits",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_OneOpenPerStudent",
                table: "ClinicVisits",
                column: "StudentId",
                unique: true,
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Open",
                table: "ClinicVisits",
                column: "Status",
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_RecordKey",
                table: "ClinicVisits",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_SchoolClassId",
                table: "ClinicVisits",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_StudentId_ArrivedAt",
                table: "ClinicVisits",
                columns: new[] { "StudentId", "ArrivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_StudentMovementId",
                table: "ClinicVisits",
                column: "StudentMovementId",
                unique: true,
                filter: "[StudentMovementId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVitalSigns_VisitId_RecordedAt",
                table: "ClinicVitalSigns",
                columns: new[] { "VisitId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to roll back once Phase 1c holds data: dropping these tables would destroy clinic visits, their vital signs
            // and their encrypted history. The whole rollback stops and nothing is dropped. EXEC: the batch compiles even where
            // the tables do not exist (idempotent scripts).
            migrationBuilder.Sql("""
                EXEC(N'
                IF EXISTS (SELECT 1 FROM [ClinicVisits])
                   OR EXISTS (SELECT 1 FROM [ClinicVitalSigns])
                   OR EXISTS (SELECT 1 FROM [ClinicVisitEvents])
                    THROW 50003, N''HealthClinicPhase1cVisits cannot be rolled back: Health & Clinic visits exist. Nothing was changed.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "ClinicVisitEvents");

            migrationBuilder.DropTable(
                name: "ClinicVitalSigns");

            migrationBuilder.DropTable(
                name: "ClinicVisits");
        }
    }
}
