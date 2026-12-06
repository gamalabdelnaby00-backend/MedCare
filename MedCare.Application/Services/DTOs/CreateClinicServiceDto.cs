namespace MedCare.Application.Services.DTOs;

public class CreateClinicServiceDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DefaultDurationMinutes { get; set; } = 30;
}