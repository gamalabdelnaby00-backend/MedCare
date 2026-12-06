using MedCare.Application.Services.DTOs;

namespace MedCare.Application.Services.Interfaces;

public interface IBranchServiceCatalog
{
    Task<BranchServiceListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchServiceListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<BranchServiceListDto> CreateAsync(CreateBranchServiceDto dto,CancellationToken cancellationToken = default);
}
