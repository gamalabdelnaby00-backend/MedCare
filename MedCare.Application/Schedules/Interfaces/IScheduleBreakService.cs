using MedCare.Application.Schedules.DTOs;

namespace MedCare.Application.Schedules.Interfaces;
public interface IScheduleBreakService
{
    Task<IReadOnlyList<ScheduleBreakListDto>> GetByScheduleDayAsync(Guid scheduleDayId,CancellationToken cancellationToken = default);
    Task<ScheduleBreakListDto> CreateAsync(CreateScheduleBreakDto dto,CancellationToken cancellationToken = default);
}