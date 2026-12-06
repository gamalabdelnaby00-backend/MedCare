namespace MedCare.Domain.Clinics;

public class BranchSpecialty
{
    public Guid BranchId { get; set; }
    public Guid SpecialtyId { get; set; }
    public bool IsActive { get; set; } = true;
    public Branch Branch { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
}
