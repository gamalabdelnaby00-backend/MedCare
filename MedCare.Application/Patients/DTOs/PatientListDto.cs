using MedCare.Domain.Patients;

namespace MedCare.Application.Patients.DTOs;

public class PatientListDto
{
    public Guid Id { get; set; }
    public int PatientNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public PatientGender Gender { get; set; }
    public DateTime CreatedAt { get; set; }
}
