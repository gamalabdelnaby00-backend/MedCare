using MedCare.Application.Schedules.DTOs;

namespace MedCare.Application.Schedules.Interfaces;
public interface IScheduleDayService
{
    Task<ScheduleDayListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleDayListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<ScheduleDayListDto> CreateAsync(CreateScheduleDayDto dto,CancellationToken cancellationToken = default);
}