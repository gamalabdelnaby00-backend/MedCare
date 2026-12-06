namespace MedCare.Application.Schedules.DTOs;
public class CreateScheduleBreakDto
{
    public Guid ScheduleDayId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Reason { get; set; }
}