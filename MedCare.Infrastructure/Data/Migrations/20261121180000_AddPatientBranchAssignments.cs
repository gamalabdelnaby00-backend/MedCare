using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations;

public sealed partial class AddPatientBranchAssignments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PatientBranches",
            columns: table => new
            {
                PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                LinkedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PatientBranches", x => new { x.PatientId, x.BranchId });
                table.ForeignKey("FK_PatientBranches_Patients_PatientId", x => x.PatientId, "Patients", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PatientBranches_Branches_BranchId", x => x.BranchId, "Branches", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PatientBranches_BranchId_PatientId",
            table: "PatientBranches",
            columns: new[] { "BranchId", "PatientId" });

        // Preserve access to existing patient files by linking each patient to every branch
        // where they already have an appointment. No patient or appointment data is deleted.
        migrationBuilder.Sql("""
            INSERT INTO [PatientBranches] ([PatientId], [BranchId], [LinkedAtUtc])
            SELECT DISTINCT a.[PatientId], a.[BranchId], SYSUTCDATETIME()
            FROM [Appointments] AS a
            WHERE NOT EXISTS (
                SELECT 1 FROM [PatientBranches] AS pb
                WHERE pb.[PatientId] = a.[PatientId] AND pb.[BranchId] = a.[BranchId]
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "PatientBranches");
    }
}
