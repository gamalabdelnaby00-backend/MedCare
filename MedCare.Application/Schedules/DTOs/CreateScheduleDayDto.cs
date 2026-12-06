namespace MedCare.Application.Schedules.DTOs;
public class CreateScheduleDayDto
{
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int SlotDurationMinutes { get; set; } = 30;
}