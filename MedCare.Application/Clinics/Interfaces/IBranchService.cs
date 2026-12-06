using MedCare.Application.Clinics.DTOs;

namespace MedCare.Application.Clinics.Interfaces;

public interface IBranchService
{
    Task<BranchListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchListDto>> GetByClinicAsync(Guid clinicId,CancellationToken cancellationToken = default);
    Task<BranchListDto> CreateAsync(CreateBranchDto dto,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchSpecialtyDto>> GetSpecialtiesAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<BranchSpecialtyDto> AddSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default);
    Task<BranchSpecialtyDto> SetSpecialtyActiveAsync(Guid branchId,Guid specialtyId,bool isActive,CancellationToken cancellationToken = default);
}