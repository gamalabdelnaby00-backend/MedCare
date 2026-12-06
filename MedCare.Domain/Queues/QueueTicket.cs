using MedCare.Domain.Appointments;
using MedCare.Domain.Clinics;
using MedCare.Domain.Common;

namespace MedCare.Domain.Queues;

public class QueueTicket : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public DateOnly QueueDate { get; set; }
    public int QueueNumber { get; set; }
    public QueueStatus Status { get; set; } = QueueStatus.Waiting;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CalledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Branch Branch { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}