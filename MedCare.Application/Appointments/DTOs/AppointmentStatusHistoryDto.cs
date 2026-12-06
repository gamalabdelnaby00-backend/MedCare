using MedCare.Domain.Appointments;

namespace MedCare.Application.Appointments.DTOs;

public class AppointmentStatusHistoryDto
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public AppointmentStatus? FromStatus { get; set; }
    public AppointmentStatus ToStatus { get; set; }
    public DateTime? PreviousStartAt { get; set; }
    public DateTime? NewStartAt { get; set; }
    public string? Reason { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? ChangedByName { get; set; }
    public DateTime ChangedAt { get; set; }
}
