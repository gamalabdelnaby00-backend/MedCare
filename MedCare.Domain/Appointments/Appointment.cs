using MedCare.Domain.Clinics;
using MedCare.Domain.Common;
using MedCare.Domain.Doctors;
using MedCare.Domain.Patients;
using MedCare.Domain.Payments;
using MedCare.Domain.Queues;
using MedCare.Domain.Services;

namespace MedCare.Domain.Appointments;
public class Appointment : BaseEntity
{
    public Guid PatientId { get; set; }
    public Guid BranchId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public QueueTicket? QueueTicket { get; set; }
    /// <summary>Human-friendly sequential number (shown as MC-{number}). Null for appointments created before it was introduced.</summary>
    public int? ReferenceNumber { get; set; }
    public ICollection<AppointmentStatusHistory> StatusHistory { get; set; } = new List<AppointmentStatusHistory>();
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public AppointmentSource Source { get; set; }
    public string? VisitReason { get; set; }
    public string? Notes { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public Patient Patient { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Guid DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public Guid BranchServiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public decimal ServicePrice { get; set; }
    public BranchService BranchService { get; set; } = null!;
}