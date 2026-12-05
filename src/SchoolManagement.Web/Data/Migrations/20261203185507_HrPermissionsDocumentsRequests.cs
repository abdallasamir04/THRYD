using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HrPermissionsDocumentsRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrPermissionGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    GranteeKind = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    StaffPositionId = table.Column<int>(type: "int", nullable: true),
                    RoleType = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrPermissionGrants", x => x.Id);
                    table.CheckConstraint("CK_HrPermissionGrants_Grantee", "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
                    table.CheckConstraint("CK_HrPermissionGrants_Scope", "[Scope] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_HrPermissionGrants_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrPermissionGrants_StaffPositions_StaffPositionId",
                        column: x => x.StaffPositionId,
                        principalTable: "StaffPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocumentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    Audience = table.Column<int>(type: "int", nullable: false),
                    TracksExpiry = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocumentTypes", x => x.Id);
                    table.CheckConstraint("CK_StaffDocumentTypes_Audience", "[Audience] BETWEEN 0 AND 3");
                });

            migrationBuilder.CreateTable(
                name: "HrRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StaffDocumentTypeId = table.Column<int>(type: "int", nullable: true),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrRequests", x => x.Id);
                    table.CheckConstraint("CK_HrRequests_Status", "[Status] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_HrRequests_Type", "[Type] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_HrRequests_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrRequests_StaffDocumentTypes_StaffDocumentTypeId",
                        column: x => x.StaffDocumentTypeId,
                        principalTable: "StaffDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrRequests_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    StaffDocumentTypeId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DocumentNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatusNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReplacedById = table.Column<int>(type: "int", nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemoveReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocuments", x => x.Id);
                    table.CheckConstraint("CK_StaffDocuments_Dates", "[ExpiryDate] IS NULL OR [IssueDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                    table.CheckConstraint("CK_StaffDocuments_Size", "[SizeBytes] > 0");
                    table.CheckConstraint("CK_StaffDocuments_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffDocumentTypes_StaffDocumentTypeId",
                        column: x => x.StaffDocumentTypeId,
                        principalTable: "StaffDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffDocuments_ReplacedById",
                        column: x => x.ReplacedById,
                        principalTable: "StaffDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrRequestEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HrRequestId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: true),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrRequestEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrRequestEvents_HrRequests_HrRequestId",
                        column: x => x.HrRequestId,
                        principalTable: "HrRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocumentEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffDocumentId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocumentEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffDocumentEvents_StaffDocuments_StaffDocumentId",
                        column: x => x.StaffDocumentId,
                        principalTable: "StaffDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "StaffDocumentTypes",
                columns: new[] { "Id", "Audience", "CreatedAt", "Description", "IsActive", "IsRequired", "Name", "SortOrder", "TracksExpiry", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "National ID card or passport.", true, false, "Personal Identification", 10, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Signed employment contract and its renewals. Contract dates stay on the staff record.", true, false, "Employment Contract", 20, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 3, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "School and other educational certificates.", true, false, "Educational Certificate", 30, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 4, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "University degree or graduation certificate.", true, false, "Graduation Certificate", 40, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 5, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Teaching licences and professional qualifications.", true, false, "Professional Certificate", 50, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 6, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Certificates of previous employment.", true, false, "Experience Certificate", 60, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 7, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Military service status, where applicable.", true, false, "Military Service Document", 70, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 8, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Criminal record (good conduct) certificate.", true, false, "Criminal Record Certificate", 80, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 9, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Medical fitness or health certificate.", true, false, "Medical / Health Certificate", 90, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 10, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Social insurance registration and forms.", true, false, "Social Insurance Document", 100, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 11, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Labor office registration and permits.", true, false, "Labor Office Document", 110, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 12, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Any other employment document.", true, false, "Other Employment Document", 120, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_Permission_RevokedAt",
                table: "HrPermissionGrants",
                columns: new[] { "Permission", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_StaffMemberId",
                table: "HrPermissionGrants",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_StaffPositionId",
                table: "HrPermissionGrants",
                column: "StaffPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequestEvents_At",
                table: "HrRequestEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequestEvents_HrRequestId_At",
                table: "HrRequestEvents",
                columns: new[] { "HrRequestId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_DutyAssignmentId",
                table: "HrRequests",
                column: "DutyAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_StaffDocumentTypeId",
                table: "HrRequests",
                column: "StaffDocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_StaffMemberId_Status",
                table: "HrRequests",
                columns: new[] { "StaffMemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_Status_LastSubmittedAt",
                table: "HrRequests",
                columns: new[] { "Status", "LastSubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentEvents_At",
                table: "StaffDocumentEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentEvents_StaffDocumentId_At",
                table: "StaffDocumentEvents",
                columns: new[] { "StaffDocumentId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_ExpiryDate",
                table: "StaffDocuments",
                column: "ExpiryDate",
                filter: "[ExpiryDate] IS NOT NULL AND [ReplacedById] IS NULL AND [RemovedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_ReplacedById",
                table: "StaffDocuments",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StaffDocumentTypeId",
                table: "StaffDocuments",
                column: "StaffDocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StaffMemberId_StaffDocumentTypeId",
                table: "StaffDocuments",
                columns: new[] { "StaffMemberId", "StaffDocumentTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StoredName",
                table: "StaffDocuments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentTypes_Name",
                table: "StaffDocumentTypes",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrPermissionGrants");

            migrationBuilder.DropTable(
                name: "HrRequestEvents");

            migrationBuilder.DropTable(
                name: "StaffDocumentEvents");

            migrationBuilder.DropTable(
                name: "HrRequests");

            migrationBuilder.DropTable(
                name: "StaffDocuments");

            migrationBuilder.DropTable(
                name: "StaffDocumentTypes");
        }
    }
}
