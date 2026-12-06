using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientNumberSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "PatientNumberSequence",
                startValue: 2L);

            migrationBuilder.AlterColumn<int>(
                name: "PatientNumber",
                table: "Patients",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR dbo.PatientNumberSequence",
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "PatientNumberSequence");

            migrationBuilder.AlterColumn<int>(
                name: "PatientNumber",
                table: "Patients",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValueSql: "NEXT VALUE FOR dbo.PatientNumberSequence");
        }
    }
}
