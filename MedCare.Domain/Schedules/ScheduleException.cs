using MedCare.Domain.Common;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
namespace MedCare.Domain.Schedules;
public class ScheduleException : BaseEntity
{
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }
    public DateOnly ExceptionDate { get; set; }
    public ScheduleExceptionType Type { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public int? SlotDurationMinutes { get; set; }
    public string? Reason { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
