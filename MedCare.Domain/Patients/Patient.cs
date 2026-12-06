using MedCare.Domain.Common;
using MedCare.Domain.Appointments;
using MedCare.Domain.MedicalRecords;
namespace MedCare.Domain.Patients;
public class Patient : BaseEntity
{
    public int PatientNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public PatientGender Gender { get; set; } = PatientGender.Unknown;
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public MedicalRecord? MedicalRecord { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<PatientBranch> Branches { get; set; } = new List<PatientBranch>();
}
