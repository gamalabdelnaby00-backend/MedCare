using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations;

[DbContext(typeof(MedCareDbContext))]
[Migration("20261121040000_AddBranchSpecialties")]
partial class AddBranchSpecialties
{
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        // The migration operations are explicitly defined in AddBranchSpecialties.Up/Down.
        // The complete model snapshot is maintained separately for future migrations.
    }
}
