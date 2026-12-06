using MedCare.Domain.Services;

namespace MedCare.Application.Services.Interfaces;
public interface IClinicServiceRepository
{
    Task<ClinicService?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicService>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(ClinicService clinicService,CancellationToken cancellationToken = default);
}