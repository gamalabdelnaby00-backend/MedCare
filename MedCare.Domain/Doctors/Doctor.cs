using MedCare.Domain.Common;
using MedCare.Domain.Schedules;
namespace MedCare.Domain.Doctors;
public class Doctor : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? Biography { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? LicenseNumber { get; set; }
    public string? ProfileImageKey { get; set; }
    public ICollection<DoctorBranch> Branches { get; set; } = new List<DoctorBranch>();
    public DoctorSpecialty? Specialty { get; set; }
    public ICollection<ScheduleDay> WorkSchedules { get; set; } = new List<ScheduleDay>();
    public ICollection<ScheduleException> ScheduleExceptions { get; set; } = new List<ScheduleException>();
}
