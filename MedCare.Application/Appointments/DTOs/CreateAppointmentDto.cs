using MedCare.Domain.Appointments;

namespace MedCare.Application.Appointments.DTOs;

public class CreateAppointmentDto
{
    public Guid PatientId { get; set; }
    public Guid BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid BranchServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public AppointmentSource Source { get; set; } = AppointmentSource.Website;
    public string? VisitReason { get; set; }
    public string? Notes { get; set; }
}
