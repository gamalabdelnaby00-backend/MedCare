using MedCare.Application.Common.Interfaces;
using MedCare.Application.Settings.DTOs;
using MedCare.Application.Settings.Interfaces;
using MedCare.Domain.Settings;

namespace MedCare.Application.Settings.Services;

public sealed class ClinicSettingsService(
    IClinicSettingsRepository repository,
    IUnitOfWork unitOfWork) : IClinicSettingsService
{
    public async Task<ClinicSettingsDto?> GetByClinicIdAsync(Guid clinicId, CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.", nameof(clinicId));
        var settings = await repository.GetByClinicIdAsync(clinicId, cancellationToken);
        return settings is null ? null : Map(settings);
    }

    public async Task<ClinicSettingsDto> UpdateAsync(Guid clinicId, UpdateClinicSettingsDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.", nameof(clinicId));
        var language = dto.DefaultLanguage?.Trim().ToLowerInvariant();
        var currency = dto.CurrencyCode?.Trim().ToUpperInvariant();
        var timeZone = dto.TimeZone?.Trim();
        if (language is not ("ar" or "en")) throw new ArgumentException("Default language must be ar or en.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Length is < 3 or > 10) throw new ArgumentException("Currency code is invalid.");
        if (string.IsNullOrWhiteSpace(timeZone) || timeZone.Length > 100) throw new ArgumentException("Time zone is invalid.");
        if (dto.DefaultAppointmentDurationMinutes is < 5 or > 480) throw new ArgumentOutOfRangeException(nameof(dto.DefaultAppointmentDurationMinutes));
        if (dto.BookingAdvanceDays is < 0 or > 365) throw new ArgumentOutOfRangeException(nameof(dto.BookingAdvanceDays));
        if (!await repository.ClinicExistsAsync(clinicId, cancellationToken)) throw new KeyNotFoundException("Clinic was not found.");

        var settings = await repository.GetByClinicIdAsync(clinicId, cancellationToken);
        if (settings is null)
        {
            settings = new ClinicSettings { ClinicId = clinicId };
            await repository.AddAsync(settings, cancellationToken);
        }

        settings.DefaultLanguage = language;
        settings.CurrencyCode = currency;
        settings.TimeZone = timeZone;
        settings.DefaultAppointmentDurationMinutes = dto.DefaultAppointmentDurationMinutes;
        settings.BookingAdvanceDays = dto.BookingAdvanceDays;
        settings.AllowOnlineBooking = dto.AllowOnlineBooking;
        settings.RequireReceptionConfirmation = dto.RequireReceptionConfirmation;
        settings.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(settings);
    }

    private static ClinicSettingsDto Map(ClinicSettings x) => new()
    {
        ClinicId = x.ClinicId,
        DefaultLanguage = x.DefaultLanguage,
        CurrencyCode = x.CurrencyCode,
        TimeZone = x.TimeZone,
        DefaultAppointmentDurationMinutes = x.DefaultAppointmentDurationMinutes,
        BookingAdvanceDays = x.BookingAdvanceDays,
        AllowOnlineBooking = x.AllowOnlineBooking,
        RequireReceptionConfirmation = x.RequireReceptionConfirmation
    };
}
