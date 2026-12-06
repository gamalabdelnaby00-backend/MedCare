using MedCare.Application.Clinics.BranchSpecialties.DTOs;

namespace MedCare.Application.Clinics.BranchSpecialties.Interfaces;

public interface IBranchSpecialtyService
{
    Task<IReadOnlyList<BranchSpecialtyDto>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchSpecialtyDto>> SetForBranchAsync(Guid branchId, SetBranchSpecialtiesDto dto, CancellationToken cancellationToken = default);
}
