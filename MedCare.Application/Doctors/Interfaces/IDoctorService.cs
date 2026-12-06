using MedCare.Application.Doctors.DTOs;

namespace MedCare.Application.Doctors.Interfaces;
public interface IDoctorService
{
    Task<DoctorListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<DoctorListDto> CreateAsync(CreateDoctorDto dto,CancellationToken cancellationToken = default);
    Task<DoctorListDto> UpdateAsync(Guid id, UpdateDoctorDto dto, CancellationToken cancellationToken = default);
}