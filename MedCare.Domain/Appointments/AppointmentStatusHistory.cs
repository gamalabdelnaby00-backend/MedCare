using MedCare.Domain.Common;

namespace MedCare.Domain.Appointments;

/// <summary>
/// One immutable entry in an appointment's audit trail: who changed it, when, why,
/// and the previous/new status or time.
/// </summary>
public class AppointmentStatusHistory : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    /// <summary>Short action code, e.g. Created, Confirmed, Rescheduled, Rejected.</summary>
    public string Action { get; set; } = string.Empty;

    public AppointmentStatus? FromStatus { get; set; }
    public AppointmentStatus ToStatus { get; set; }

    public DateTime? PreviousStartAt { get; set; }
    public DateTime? NewStartAt { get; set; }

    public string? Reason { get; set; }

    public Guid? ChangedByUserId { get; set; }
    public string? ChangedByName { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
