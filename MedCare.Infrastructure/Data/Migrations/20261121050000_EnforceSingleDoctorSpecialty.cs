using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations;

public partial class EnforceSingleDoctorSpecialty : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_DoctorSpecialties_DoctorId",
            table: "DoctorSpecialties",
            column: "DoctorId",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_DoctorSpecialties_DoctorId",
            table: "DoctorSpecialties");
    }
}
