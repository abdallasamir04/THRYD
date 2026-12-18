using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchoolPoliciesModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SchoolPolicyCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicyCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Reference = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 100000, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicies", x => x.Id);
                    table.CheckConstraint("CK_SchoolPolicies_PublishedHasEffectiveDate", "[Status] <> 2 OR [EffectiveDate] IS NOT NULL");
                    table.CheckConstraint("CK_SchoolPolicies_ReviewAfterEffective", "[ReviewDate] IS NULL OR [EffectiveDate] IS NULL OR [ReviewDate] >= [EffectiveDate]");
                    table.CheckConstraint("CK_SchoolPolicies_Revision", "[Revision] >= 1");
                    table.CheckConstraint("CK_SchoolPolicies_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_SchoolPolicies_SchoolPolicyCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "SchoolPolicyCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolPolicies_StaffMembers_ResponsibleStaffId",
                        column: x => x.ResponsibleStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchoolPolicyAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PolicyId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "char(32)", unicode: false, fixedLength: true, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicyAttachments", x => x.Id);
                    table.CheckConstraint("CK_SchoolPolicyAttachments_Size", "[SizeBytes] > 0");
                    table.ForeignKey(
                        name: "FK_SchoolPolicyAttachments_SchoolPolicies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "SchoolPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_CategoryId",
                table: "SchoolPolicies",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_Reference",
                table: "SchoolPolicies",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_ResponsibleStaffId",
                table: "SchoolPolicies",
                column: "ResponsibleStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_Status_CategoryId",
                table: "SchoolPolicies",
                columns: new[] { "Status", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_UpdatedAt",
                table: "SchoolPolicies",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyAttachments_PolicyId_RemovedAt",
                table: "SchoolPolicyAttachments",
                columns: new[] { "PolicyId", "RemovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyAttachments_StoredName",
                table: "SchoolPolicyAttachments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyCategories_Name",
                table: "SchoolPolicyCategories",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rolling back drops the three School Policies tables. Once a policy or category exists it refuses instead, so no
            // policy is ever lost by a rollback: restore the pre-migration backup to undo the module after it has been used.
            migrationBuilder.Sql("""
                EXEC(N'IF EXISTS (SELECT 1 FROM [SchoolPolicies]) OR EXISTS (SELECT 1 FROM [SchoolPolicyCategories]) OR EXISTS (SELECT 1 FROM [SchoolPolicyAttachments])
                    THROW 50007, N''SchoolPoliciesModule cannot be rolled back: school policies or categories exist. Nothing was changed.'', 1;');
                """);

            migrationBuilder.DropTable(
                name: "SchoolPolicyAttachments");

            migrationBuilder.DropTable(
                name: "SchoolPolicies");

            migrationBuilder.DropTable(
                name: "SchoolPolicyCategories");
        }
    }
}
