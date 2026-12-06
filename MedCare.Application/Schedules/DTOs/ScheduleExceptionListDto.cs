using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.DTOs;
public class ScheduleExceptionListDto
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }
    public DateOnly ExceptionDate { get; set; }
    public ScheduleExceptionType Type { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public int? SlotDurationMinutes { get; set; }
    public string? Reason { get; set; }
}