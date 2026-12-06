namespace MedCare.Application.Doctors.DTOs;

public class UpdateDoctorDto
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? Biography { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? LicenseNumber { get; set; }
    public string? ProfileImageKey { get; set; }
    public Guid SpecialtyId { get; set; }
    public List<Guid> BranchIds { get; set; } = new();
    public bool IsActive { get; set; } = true;
}
