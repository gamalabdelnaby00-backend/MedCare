namespace MedCare.Application.Appointments.DTOs;

public sealed class PublicAppointmentResponseDto
{
    public int PatientNumber { get; set; }
    public Guid AppointmentId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Status { get; set; } = "Pending";
    public string Message { get; set; } = "تم استلام طلب الحجز وسيتم مراجعته من الاستقبال.";
}
