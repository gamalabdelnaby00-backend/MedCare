using MedCare.Application.Common.Interfaces;
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.Services;
public class ScheduleBreakService : IScheduleBreakService
{
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleBreakService(IScheduleRepository scheduleRepository,IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _unitOfWork = unitOfWork;
    }
    public async Task<IReadOnlyList<ScheduleBreakListDto>> GetByScheduleDayAsync(Guid scheduleDayId,CancellationToken cancellationToken = default)
    {
        var scheduleDay = await _scheduleRepository.GetByIdAsync(scheduleDayId, cancellationToken);

        if (scheduleDay is null)
            throw new KeyNotFoundException("Schedule day was not found.");

        var breaks = await _scheduleRepository.GetBreaksByScheduleDayAsync(scheduleDayId, cancellationToken);

        return breaks.Select(MapToDto).ToList();
    }
    public async Task<ScheduleBreakListDto> CreateAsync(CreateScheduleBreakDto dto,CancellationToken cancellationToken = default)
    {
        if (dto.ScheduleDayId == Guid.Empty)
            throw new ArgumentException("Schedule day is required.");

        if (dto.StartTime >= dto.EndTime)
            throw new ArgumentException("Break start time must be before end time.");

        var scheduleDay = await _scheduleRepository.GetByIdAsync(dto.ScheduleDayId, cancellationToken);

        if (scheduleDay is null || !scheduleDay.IsActive)
            throw new KeyNotFoundException("Active schedule day was not found.");

        if (dto.StartTime < scheduleDay.StartTime || dto.EndTime > scheduleDay.EndTime)
        {
            throw new ArgumentException("Break must be within the schedule working hours.");
        }

        var existingBreaks = await _scheduleRepository.GetBreaksByScheduleDayAsync(dto.ScheduleDayId, cancellationToken);

        var hasOverlap = existingBreaks.Any(x => dto.StartTime < x.EndTime && dto.EndTime > x.StartTime);

        if (hasOverlap)
            throw new InvalidOperationException("Break overlaps with another existing break.");

        var scheduleBreak = new ScheduleBreak
        {
            ScheduleDayId = dto.ScheduleDayId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim()
        };

        await _scheduleRepository.AddBreakAsync(scheduleBreak, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(scheduleBreak);
    }

    private static ScheduleBreakListDto MapToDto(ScheduleBreak entity)
    {
        return new ScheduleBreakListDto
        {
            Id = entity.Id,
            ScheduleDayId = entity.ScheduleDayId,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            Reason = entity.Reason
        };
    }
}