using MedCare.Domain.Common;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
namespace MedCare.Domain.Schedules;

public class ScheduleDay : BaseEntity
{
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int SlotDurationMinutes { get; set; } = 30;
    public Doctor Doctor { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public ICollection<ScheduleBreak> Breaks { get; set; } = new List<ScheduleBreak>();
}
