
using MedCare.Domain.Patients;

namespace MedCare.Application.Patients.DTOs;

public class CreatePatientDto
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public PatientGender Gender { get; set; } = PatientGender.Unknown;
    public string? Address { get; set; }
    public string? Notes { get; set; }
    /// <summary>Optional branch that owns this patient relationship.</summary>
    public Guid? BranchId { get; set; }
}
