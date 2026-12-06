namespace MedCare.Application.Doctors.DTOs;

public class DoctorListDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public Guid SpecialtyId { get; set; }
    public string? SpecialtyName { get; set; }
    public List<Guid> BranchIds { get; set; } = new();
}