namespace MedCare.Application.Clinics.DTOs;

public class BranchSpecialtyDto
{
    public Guid BranchId { get; set; }
    public Guid SpecialtyId { get; set; }
    public string SpecialtyName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
