using MedCare.Domain.Queues;

namespace MedCare.Application.Queues.DTOs;

public class QueueTicketDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public DateOnly QueueDate { get; set; }
    public int QueueNumber { get; set; }
    public QueueStatus Status { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? CalledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? PatientName { get; set; }
    public int? PatientNumber { get; set; }
    public string? DoctorName { get; set; }
    public DateTime? AppointmentStartAt { get; set; }
}
