using MedCare.Domain.Common;
using MedCare.Domain.Clinics;
namespace MedCare.Domain.Settings;
public class ClinicSettings : BaseEntity
{
    public Guid ClinicId { get; set; }
    public string DefaultLanguage { get; set; } = "ar";
    public string CurrencyCode { get; set; } = "EGP";
    public string TimeZone { get; set; } = "Africa/Cairo";
    public int DefaultAppointmentDurationMinutes { get; set; } = 30;
    public int BookingAdvanceDays { get; set; } = 30;
    public bool AllowOnlineBooking { get; set; } = true;
    public bool RequireReceptionConfirmation { get; set; } = true;
    public Clinic Clinic { get; set; } = null!;
}
