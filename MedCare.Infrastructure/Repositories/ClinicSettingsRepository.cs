using MedCare.Application.Settings.Interfaces;
using MedCare.Domain.Settings;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public sealed class ClinicSettingsRepository(MedCareDbContext context) : IClinicSettingsRepository
{
    public Task<ClinicSettings?> GetByClinicIdAsync(Guid clinicId, CancellationToken cancellationToken = default) =>
        context.ClinicSettings.FirstOrDefaultAsync(x => x.ClinicId == clinicId, cancellationToken);

    public Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default) =>
        context.Clinics.AnyAsync(x => x.Id == clinicId, cancellationToken);

    public Task AddAsync(ClinicSettings settings, CancellationToken cancellationToken = default) =>
        context.ClinicSettings.AddAsync(settings, cancellationToken).AsTask();
}
