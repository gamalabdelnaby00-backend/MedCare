using MedCare.Application.Schedules.DTOs;

namespace MedCare.Application.Schedules.Interfaces;
public interface IScheduleExceptionService
{
    Task<IReadOnlyList<ScheduleExceptionListDto>> GetByDoctorAndBranchAsync(Guid doctorId,Guid branchId,DateOnly fromDate,DateOnly toDate,CancellationToken cancellationToken = default);
    Task<ScheduleExceptionListDto> CreateAsync(CreateScheduleExceptionDto dto,CancellationToken cancellationToken = default);
}