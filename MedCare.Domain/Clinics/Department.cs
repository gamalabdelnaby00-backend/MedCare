using MedCare.Domain.Common;
namespace MedCare.Domain.Clinics;
public class Department : BaseEntity
{
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Clinic Clinic { get; set; } = null!;
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
}
