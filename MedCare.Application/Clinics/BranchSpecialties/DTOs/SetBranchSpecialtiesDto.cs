namespace MedCare.Application.Clinics.BranchSpecialties.DTOs;

public class SetBranchSpecialtiesDto
{
    public List<Guid> SpecialtyIds { get; set; } = new();
}
