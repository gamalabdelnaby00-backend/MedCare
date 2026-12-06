using MedCare.Application.Settings.DTOs;

namespace MedCare.Application.Settings.Interfaces;

public interface IClinicSettingsService
{
    Task<ClinicSettingsDto?> GetByClinicIdAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<ClinicSettingsDto> UpdateAsync(Guid clinicId, UpdateClinicSettingsDto dto, CancellationToken cancellationToken = default);
}
