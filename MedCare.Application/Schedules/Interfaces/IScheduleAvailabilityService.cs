namespace MedCare.Application.Schedules.Interfaces;
public interface IScheduleAvailabilityService
{
    Task<IReadOnlyList<DateTime>> GetAvailableSlotsAsync(Guid doctorId,Guid branchId,DateOnly date,CancellationToken cancellationToken = default);
}
