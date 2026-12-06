namespace MedCare.Application.Appointments.DTOs;

public class RescheduleAppointmentDto
{
    public DateTime NewStartAt { get; set; }
    public string Reason { get; set; } = string.Empty;
}
