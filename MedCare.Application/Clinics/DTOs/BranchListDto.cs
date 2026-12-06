
namespace MedCare.Application.Clinics.DTOs;

public class BranchListDto
{
    public Guid Id { get; set; }

    public Guid ClinicId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public string? City { get; set; }

    public bool IsActive { get; set; }
}
