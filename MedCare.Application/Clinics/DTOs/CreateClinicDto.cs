namespace MedCare.Application.Clinics.DTOs;

public class CreateClinicDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
}