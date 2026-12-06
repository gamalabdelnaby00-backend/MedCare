namespace MedCare.Application.Settings.DTOs;

public sealed class UpdateClinicSettingsDto
{
    public string DefaultLanguage { get; init; } = "ar";
    public string CurrencyCode { get; init; } = "EGP";
    public string TimeZone { get; init; } = "Africa/Cairo";
    public int DefaultAppointmentDurationMinutes { get; init; } = 30;
    public int BookingAdvanceDays { get; init; } = 30;
    public bool AllowOnlineBooking { get; init; } = true;
    public bool RequireReceptionConfirmation { get; init; } = true;
}
