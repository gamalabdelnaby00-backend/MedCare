using MedCare.Domain.Common;
namespace MedCare.Domain.Clinics;
public class Specialty : BaseEntity
{
    public Guid DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Department Department { get; set; } = null!;
}
