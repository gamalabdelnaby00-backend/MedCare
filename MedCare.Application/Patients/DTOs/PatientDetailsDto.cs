using MedCare.Domain.Patients;

namespace MedCare.Application.Patients.DTOs;

public class PatientDetailsDto
{
    public Guid Id { get; set; }
    public int PatientNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public PatientGender Gender { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}
