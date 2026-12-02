using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class UnassignedTimetableTeacher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Timetable_TeacherSlot",
                table: "TimetableAssignments");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "TimetableAssignments",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "UX_Timetable_TeacherSlot",
                table: "TimetableAssignments",
                columns: new[] { "TeacherId", "Day", "TimeSlotId" },
                unique: true,
                filter: "[EndedOn] IS NULL AND [TeacherId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Timetable_TeacherSlot",
                table: "TimetableAssignments");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "TimetableAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Timetable_TeacherSlot",
                table: "TimetableAssignments",
                columns: new[] { "TeacherId", "Day", "TimeSlotId" },
                unique: true,
                filter: "[EndedOn] IS NULL");
        }
    }
}
