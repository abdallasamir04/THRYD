using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentPortalFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountAuditEvents_Action",
                table: "AccountAuditEvents");

            migrationBuilder.AddColumn<byte>(
                name: "Status",
                table: "Students",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<string>(
                name: "StudentNumber",
                table: "Students",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HiddenFromStudents",
                table: "SchoolCalendarEvents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetStudentId",
                table: "AccountAuditEvents",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CredentialExports",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CredentialCount = table.Column<int>(type: "int", nullable: false),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    LastDownloadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DeletedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredentialExports", x => x.Id);
                    table.CheckConstraint("CK_CredentialExports_Kind", "[Kind] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_CredentialExports_Status", "[Status] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "StudentProfileChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<byte>(type: "tinyint", nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ActorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentProfileChanges", x => x.Id);
                    table.CheckConstraint("CK_StudentProfileChanges_Field", "[Field] BETWEEN 1 AND 2");
                    table.CheckConstraint("CK_StudentProfileChanges_Source", "[Source] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_StudentProfileChanges_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentStatusChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStatusChanges", x => x.Id);
                    table.CheckConstraint("CK_StudentStatusChanges_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Students_Status",
                table: "Students",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Students_StudentNumber",
                table: "Students",
                column: "StudentNumber",
                unique: true,
                filter: "[StudentNumber] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_Status",
                table: "Students",
                sql: "[Status] BETWEEN 1 AND 5");

            migrationBuilder.CreateIndex(
                name: "UX_AspNetUsers_Student",
                table: "AspNetUsers",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AspNetUsers_OnePerson",
                table: "AspNetUsers",
                sql: "[StaffMemberId] IS NULL OR [StudentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AccountAuditEvents_TargetStudentId",
                table: "AccountAuditEvents",
                column: "TargetStudentId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountAuditEvents_Action",
                table: "AccountAuditEvents",
                sql: "[Action] BETWEEN 1 AND 17");

            migrationBuilder.CreateIndex(
                name: "IX_CredentialExports_Status_CreatedAt",
                table: "CredentialExports",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfileChanges_ReviewedAt",
                table: "StudentProfileChanges",
                column: "ReviewedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfileChanges_StudentId_ChangedAt",
                table: "StudentProfileChanges",
                columns: new[] { "StudentId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_StudentId_EffectiveFrom_Id",
                table: "StudentStatusChanges",
                columns: new[] { "StudentId", "EffectiveFrom", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Students_StudentId",
                table: "AspNetUsers",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Students_StudentId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "CredentialExports");

            migrationBuilder.DropTable(
                name: "StudentProfileChanges");

            migrationBuilder.DropTable(
                name: "StudentStatusChanges");

            migrationBuilder.DropIndex(
                name: "IX_Students_Status",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "UX_Students_StudentNumber",
                table: "Students");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_Status",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "UX_AspNetUsers_Student",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AspNetUsers_OnePerson",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AccountAuditEvents_TargetStudentId",
                table: "AccountAuditEvents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountAuditEvents_Action",
                table: "AccountAuditEvents");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "StudentNumber",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "HiddenFromStudents",
                table: "SchoolCalendarEvents");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TargetStudentId",
                table: "AccountAuditEvents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountAuditEvents_Action",
                table: "AccountAuditEvents",
                sql: "[Action] BETWEEN 1 AND 11");
        }
    }
}
