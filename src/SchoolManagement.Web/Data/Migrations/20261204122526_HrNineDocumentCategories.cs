using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// The school's nine document categories, in order: Avatar, ID Copy, Contract, Graduation Certificate, Birth Certificate,
    /// Military Certificate, Labor Office Notice, Social Insurance Print, Criminal Record (last). Categories that are the same
    /// document keep their id (1 ID, 2 contract, 4 graduation, 7 military, 8 criminal record), so their documents and requests
    /// stay where they are. Ids 3, 5 and 6 (Certificates, Professional Qualifications, Experience Certificates) become Avatar,
    /// Birth Certificate and Labor Office Notice: if any document or request uses one of them, the migration stops with an
    /// error and changes nothing, so no file is ever silently moved to another category. Id 9 is added.
    /// </summary>
    public partial class HrNineDocumentCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [StaffDocuments] WHERE [StaffDocumentTypeId] IN (3, 5, 6))
                    THROW 51011, N'HrNineDocumentCategories: staff documents use Certificates, Professional Qualifications or Experience Certificates, which become Avatar, Birth Certificate and Labor Office Notice. Nothing was changed: decide what happens to those documents first.', 1;
                IF EXISTS (SELECT 1 FROM [HrRequests] WHERE [StaffDocumentTypeId] IN (3, 5, 6))
                    THROW 51012, N'HrNineDocumentCategories: requests refer to Certificates, Professional Qualifications or Experience Certificates. Nothing was changed: decide what happens to those requests first.', 1;
                IF EXISTS (SELECT 1 FROM [StaffDocumentTypes] WHERE [Id] > 8)
                    THROW 51013, N'HrNineDocumentCategories: an unexpected document category exists. Nothing was changed.', 1;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes");

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "A copy of the national ID card or passport.", "ID Copy", 20 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "The signed employment contract and its renewals.", "Contract", 30 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "A recent personal photo of the staff member.", "Avatar", 10 });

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
                columns: new[] { "Description", "Name", "TracksExpiry" },
                values: new object[] { "The staff member's birth certificate.", "Birth Certificate", false });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "The labor office notice for the staff member.", "Labor Office Notice", 70 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "Military service status certificate, where applicable.", "Military Certificate", 60 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Name", "SortOrder" },
                values: new object[] { "Criminal Record", 90 });

            migrationBuilder.InsertData(
                table: "StaffDocumentTypes",
                columns: new[] { "Id", "Audience", "CreatedAt", "Description", "IsActive", "IsRequired", "Name", "SortOrder", "TracksExpiry", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 9, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "The social insurance print (insurance record).", true, false, "Social Insurance Print", 80, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null });

            // Every approved category is in use, in the fixed order.
            migrationBuilder.Sql("UPDATE [StaffDocumentTypes] SET [IsActive] = 1 WHERE [IsActive] = 0;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes",
                sql: "[Id] BETWEEN 1 AND 9");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes");

            migrationBuilder.DeleteData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "National ID card, passport or other official identification.", "National ID / Identification", 10 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "Signed employment contracts and their renewals. Contract dates stay on the staff record.", "Employment Contracts", 20 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "Training and other certificates that are not academic or professional qualifications.", "Certificates", 30 });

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
                columns: new[] { "Description", "Name", "TracksExpiry" },
                values: new object[] { "Teaching licences and professional qualifications.", "Professional Qualifications", true });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "Certificates of previous employment.", "Experience Certificates", 60 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "Name", "SortOrder" },
                values: new object[] { "Military service status, where applicable.", "Military Service Documents", 70 });

            migrationBuilder.UpdateData(
                table: "StaffDocumentTypes",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Name", "SortOrder" },
                values: new object[] { "Criminal Record Certificate", 80 });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StaffDocumentTypes_Approved",
                table: "StaffDocumentTypes",
                sql: "[Id] BETWEEN 1 AND 8");
        }
    }
}
