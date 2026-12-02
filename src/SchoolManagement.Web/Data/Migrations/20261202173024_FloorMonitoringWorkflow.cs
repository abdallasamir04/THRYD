using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class FloorMonitoringWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FloorLessonSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    FloorName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    SessionLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: true),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TeacherName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SupervisorStaffId = table.Column<int>(type: "int", nullable: true),
                    SupervisorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_StaffMembers_SupervisorStaffId",
                        column: x => x.SupervisorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonChecks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CheckNumber = table.Column<int>(type: "int", nullable: false),
                    ScheduledTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedByStaffId = table.Column<int>(type: "int", nullable: true),
                    SubmittedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TeacherArrival = table.Column<int>(type: "int", nullable: true),
                    TeacherArrivedAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    MaterialsReady = table.Column<bool>(type: "bit", nullable: true),
                    AttendanceTaken = table.Column<int>(type: "int", nullable: true),
                    ClassroomReady = table.Column<bool>(type: "bit", nullable: true),
                    ReadinessIssue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NeedsAssistance = table.Column<bool>(type: "bit", nullable: true),
                    AssistanceDetails = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClassroomStable = table.Column<bool>(type: "bit", nullable: true),
                    TeachingProperly = table.Column<bool>(type: "bit", nullable: true),
                    LessonProgressing = table.Column<bool>(type: "bit", nullable: true),
                    ProgressNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClassroomClean = table.Column<bool>(type: "bit", nullable: true),
                    CleanlinessIssue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EverythingInOrder = table.Column<bool>(type: "bit", nullable: true),
                    ProblemsOccurred = table.Column<bool>(type: "bit", nullable: true),
                    ProblemDetails = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TeacherPresent = table.Column<bool>(type: "bit", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IssueCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EditCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonChecks", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonChecks_LateHasTime", "[TeacherArrivedAt] IS NULL OR [TeacherArrival] = 2");
                    table.CheckConstraint("CK_FloorLessonChecks_Number", "[CheckNumber] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_FloorLessonChecks_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_SubmittedByStaffId",
                        column: x => x.SubmittedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_UpdatedByStaffId",
                        column: x => x.UpdatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_VoidedByStaffId",
                        column: x => x.VoidedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonExits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    StudentCount = table.Column<int>(type: "int", nullable: false),
                    Destination = table.Column<int>(type: "int", nullable: false),
                    DestinationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExitTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByStaffId = table.Column<int>(type: "int", nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EditCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonExits", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonExits_Count", "[StudentCount] BETWEEN 1 AND 60");
                    table.CheckConstraint("CK_FloorLessonExits_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_RecordedByStaffId",
                        column: x => x.RecordedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_UpdatedByStaffId",
                        column: x => x.UpdatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_VoidedByStaffId",
                        column: x => x.VoidedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CheckId = table.Column<int>(type: "int", nullable: true),
                    ExitId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Before = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    After = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonChanges", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonChanges_Action", "[Action] IN (1, 2)");
                    table.CheckConstraint("CK_FloorLessonChanges_OneRecord", "([CheckId] IS NULL AND [ExitId] IS NOT NULL) OR ([CheckId] IS NOT NULL AND [ExitId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonChecks_CheckId",
                        column: x => x.CheckId,
                        principalTable: "FloorLessonChecks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonExits_ExitId",
                        column: x => x.ExitId,
                        principalTable: "FloorLessonExits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_StaffMembers_ByStaffId",
                        column: x => x.ByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_ByStaffId",
                table: "FloorLessonChanges",
                column: "ByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_CheckId",
                table: "FloorLessonChanges",
                column: "CheckId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_ExitId",
                table: "FloorLessonChanges",
                column: "ExitId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_SessionId_At",
                table: "FloorLessonChanges",
                columns: new[] { "SessionId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_SessionId_CheckNumber",
                table: "FloorLessonChecks",
                columns: new[] { "SessionId", "CheckNumber" },
                unique: true,
                filter: "[VoidedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_SubmittedByStaffId",
                table: "FloorLessonChecks",
                column: "SubmittedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_UpdatedByStaffId",
                table: "FloorLessonChecks",
                column: "UpdatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_VoidedByStaffId",
                table: "FloorLessonChecks",
                column: "VoidedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_RecordedByStaffId",
                table: "FloorLessonExits",
                column: "RecordedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_SessionId_ExitTime",
                table: "FloorLessonExits",
                columns: new[] { "SessionId", "ExitTime" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_UpdatedByStaffId",
                table: "FloorLessonExits",
                column: "UpdatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_VoidedByStaffId",
                table: "FloorLessonExits",
                column: "VoidedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_FloorId_Date",
                table: "FloorLessonSessions",
                columns: new[] { "FloorId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_SchoolClassId_Date_PeriodNumber",
                table: "FloorLessonSessions",
                columns: new[] { "SchoolClassId", "Date", "PeriodNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_SupervisorStaffId",
                table: "FloorLessonSessions",
                column: "SupervisorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_TimeSlotId",
                table: "FloorLessonSessions",
                column: "TimeSlotId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FloorLessonChanges");

            migrationBuilder.DropTable(
                name: "FloorLessonChecks");

            migrationBuilder.DropTable(
                name: "FloorLessonExits");

            migrationBuilder.DropTable(
                name: "FloorLessonSessions");
        }
    }
}
