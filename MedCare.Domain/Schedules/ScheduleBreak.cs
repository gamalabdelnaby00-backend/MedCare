namespace MedCare.Domain.Schedules;
public class ScheduleBreak
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScheduleDayId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Reason { get; set; }
    public ScheduleDay ScheduleDay { get; set; } = null!;
}
