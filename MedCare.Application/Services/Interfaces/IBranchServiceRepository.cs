using MedCare.Domain.Services;

namespace MedCare.Application.Services.Interfaces;

public interface IBranchServiceRepository
{
    Task<BranchService?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchService>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task AddAsync(BranchService branchService,CancellationToken cancellationToken = default);
}