namespace MedCare.Application.Settings.DTOs;

public sealed class ClinicSettingsDto
{
    public Guid ClinicId { get; init; }
    public string DefaultLanguage { get; init; } = "ar";
    public string CurrencyCode { get; init; } = "EGP";
    public string TimeZone { get; init; } = "Africa/Cairo";
    public int DefaultAppointmentDurationMinutes { get; init; }
    public int BookingAdvanceDays { get; init; }
    public bool AllowOnlineBooking { get; init; }
    public bool RequireReceptionConfirmation { get; init; }
}
