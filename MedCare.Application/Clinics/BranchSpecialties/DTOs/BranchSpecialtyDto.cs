namespace MedCare.Application.Clinics.BranchSpecialties.DTOs;

public class BranchSpecialtyDto
{
    public Guid BranchId { get; set; }
    public Guid SpecialtyId { get; set; }
    public string SpecialtyName { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}
