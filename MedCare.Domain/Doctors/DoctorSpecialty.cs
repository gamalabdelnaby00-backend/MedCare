using MedCare.Domain.Clinics;
namespace MedCare.Domain.Doctors;
public class DoctorSpecialty
{
    public Guid DoctorId { get; set; }
    public Guid SpecialtyId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
}
