using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateScheduleIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ScheduleExceptions_DoctorId_BranchId_ExceptionDate",
                table: "ScheduleExceptions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleDays_DoctorId_BranchId_DayOfWeek",
                table: "ScheduleDays");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleExceptions_DoctorId_BranchId_ExceptionDate",
                table: "ScheduleExceptions",
                columns: new[] { "DoctorId", "BranchId", "ExceptionDate" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleDays_DoctorId_BranchId_DayOfWeek",
                table: "ScheduleDays",
                columns: new[] { "DoctorId", "BranchId", "DayOfWeek" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ScheduleExceptions_DoctorId_BranchId_ExceptionDate",
                table: "ScheduleExceptions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleDays_DoctorId_BranchId_DayOfWeek",
                table: "ScheduleDays");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleExceptions_DoctorId_BranchId_ExceptionDate",
                table: "ScheduleExceptions",
                columns: new[] { "DoctorId", "BranchId", "ExceptionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleDays_DoctorId_BranchId_DayOfWeek",
                table: "ScheduleDays",
                columns: new[] { "DoctorId", "BranchId", "DayOfWeek" },
                unique: true);
        }
    }
}
