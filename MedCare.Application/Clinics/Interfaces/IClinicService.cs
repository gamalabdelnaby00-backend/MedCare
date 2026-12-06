using MedCare.Application.Clinics.DTOs;

namespace MedCare.Application.Clinics.Interfaces;
public interface IClinicService
{
    Task<ClinicListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ClinicListDto> CreateAsync(CreateClinicDto dto,CancellationToken cancellationToken = default);
}