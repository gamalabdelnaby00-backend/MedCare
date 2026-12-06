namespace MedCare.Application.Services.DTOs;

public class ClinicServiceListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DefaultDurationMinutes { get; set; }
    public bool IsActive { get; set; }
}