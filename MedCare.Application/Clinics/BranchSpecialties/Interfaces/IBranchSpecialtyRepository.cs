using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.BranchSpecialties.Interfaces;

public interface IBranchSpecialtyRepository
{
    Task<Branch?> GetBranchAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Specialty>> GetSpecialtiesAsync(IReadOnlyCollection<Guid> specialtyIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchSpecialty>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task ReplaceForBranchAsync(Guid branchId, IReadOnlyCollection<Guid> specialtyIds, CancellationToken cancellationToken = default);
}
