using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.Interfaces;

public interface IScheduleRepository
{
    Task<ScheduleDay?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleDay>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleDay>> GetByDoctorAndBranchAsync(Guid doctorId,Guid branchId,CancellationToken cancellationToken = default);
    Task<bool> ExistsForDoctorBranchDayAsync(Guid doctorId,Guid branchId,DayOfWeek dayOfWeek,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleException>> GetExceptionsAsync(Guid doctorId,Guid branchId,DateOnly fromDate,DateOnly toDate,CancellationToken cancellationToken = default);
    Task AddScheduleDayAsync(ScheduleDay scheduleDay,CancellationToken cancellationToken = default);
    Task AddExceptionAsync(ScheduleException scheduleException,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleBreak>> GetBreaksByScheduleDayAsync(Guid scheduleDayId,CancellationToken cancellationToken = default);
    Task AddBreakAsync(ScheduleBreak scheduleBreak,CancellationToken cancellationToken = default);
}