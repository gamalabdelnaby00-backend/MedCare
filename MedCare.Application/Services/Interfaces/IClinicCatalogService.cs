using MedCare.Application.Services.DTOs;

namespace MedCare.Application.Services.Interfaces;
public interface IClinicCatalogService
{
    Task<ClinicServiceListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ClinicServiceListDto> CreateAsync(CreateClinicServiceDto dto,CancellationToken cancellationToken = default);
}