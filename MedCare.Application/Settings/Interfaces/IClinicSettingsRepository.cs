using MedCare.Domain.Settings;

namespace MedCare.Application.Settings.Interfaces;

public interface IClinicSettingsRepository
{
    Task<ClinicSettings?> GetByClinicIdAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task AddAsync(ClinicSettings settings, CancellationToken cancellationToken = default);
}
