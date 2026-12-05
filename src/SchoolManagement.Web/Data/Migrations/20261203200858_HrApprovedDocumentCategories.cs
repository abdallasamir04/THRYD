using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SchoolManagement.Web.Data.Migrations
{
    /// <summary>
    /// The school's approved document categories: exactly eight, Criminal Record last. Renames categories 1–8 and removes the
    /// four seeded categories after Criminal Record (9–12: Medical, Social Insurance, Labor Office, Other) — only when nothing
    /// refers to them. If any staff document (current or historical) or request uses one of them, or the school added a
    /// category of its own, the migration stops with an error and changes nothing, so no record is ever deleted silently.
    /// </summary>
    public partial class HrApprovedDocumentCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [StaffDocuments] WHERE [StaffDocumentTypeId] > 8)
                    THROW 51001, N'HrApprovedDocumentCategories: staff documents use a category after Criminal Record (Medical, Social Insurance, Labor Office or Other). Nothing was changed: decide what happens to those documents first.', 1;
                IF EXISTS (SELECT 1 FROM [HrRequests] WHERE [StaffDocumentTypeId] > 8)
                    THROW 51002, N'HrApprovedDocumentCategories: requests refer to a category after Criminal Record. Nothing was changed: decide what happens to those requests first.', 1;
                IF EXISTS (SELECT 1 FROM [StaffDocumentTypes] WHERE [Id] > 12)
                    THROW 51003, N'HrApprovedDocumentCategories: the school added document categories of its own. Nothing was changed: decide what happens to them first.', 1;
                """);

            migrationBuilder.DeleteData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "Name" },
                values: new object[] { "National ID card, passport or other official identification.", "National ID / Identification" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "Name" },
                values: new object[] { "Signed employment contracts and their renewals. Contract dates stay on the staff record.", "Employment Contracts" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "Name" },
                values: new object[] { "Training and other certificates that are not academic or professional qualifications.", "Certificates" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "Name" },
                values: new object[] { "University degree, diploma or other academic qualification.", "Graduation Certificate / Academic Qualification" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 5,
                column: "Name",
                value: "Professional Qualifications");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                column: "Name",
                value: "Experience Certificates");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                column: "Name",
                value: "Military Service Documents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes",
                sql: "[Id] BETWEEN 1 AND 8");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "Name" },
                values: new object[] { "National ID card or passport.", "Personal Identification" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "Name" },
                values: new object[] { "Signed employment contract and its renewals. Contract dates stay on the staff record.", "Employment Contract" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "Name" },
                values: new object[] { "School and other educational certificates.", "Educational Certificate" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "Name" },
                values: new object[] { "University degree or graduation certificate.", "Graduation Certificate" });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 5,
                column: "Name",
                value: "Professional Certificate");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                column: "Name",
                value: "Experience Certificate");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                column: "Name",
                value: "Military Service Document");

            migrationBuilder.InsertData(
                table: "StaffDocumentTypes",
                columns: new[] { "Id", "Audience", "CreatedAt", "Description", "IsActive", "IsRequired", "Name", "SortOrder", "TracksExpiry", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 9, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Medical fitness or health certificate.", true, false, "Medical / Health Certificate", 90, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 10, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Social insurance registration and forms.", true, false, "Social Insurance Document", 100, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 11, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Labor office registration and permits.", true, false, "Labor Office Document", 110, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 12, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Any other employment document.", true, false, "Other Employment Document", 120, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });
        }
    }
}
