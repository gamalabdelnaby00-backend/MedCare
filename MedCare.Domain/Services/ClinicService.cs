using MedCare.Domain.Common;
namespace MedCare.Domain.Services;
public class ClinicService : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DefaultDurationMinutes { get; set; } = 30;
    public ICollection<BranchService> BranchServices { get; set; } = new List<BranchService>();
}
