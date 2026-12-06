namespace MedCare.Application.Schedules.DTOs;
public class ScheduleBreakListDto
{
    public Guid Id { get; set; }
    public Guid ScheduleDayId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Reason { get; set; }
}