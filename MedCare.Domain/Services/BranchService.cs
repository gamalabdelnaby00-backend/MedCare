using MedCare.Domain.Common;
using MedCare.Domain.Clinics;
namespace MedCare.Domain.Services;
public class BranchService : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid ClinicServiceId { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public Branch Branch { get; set; } = null!;
    public ClinicService ClinicService { get; set; } = null!;
}
