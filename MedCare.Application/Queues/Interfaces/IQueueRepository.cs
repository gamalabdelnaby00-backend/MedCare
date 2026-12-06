using MedCare.Domain.Queues;

namespace MedCare.Application.Queues.Interfaces;
public interface IQueueRepository
{
    Task<QueueTicket?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<QueueTicket?> GetByAppointmentIdAsync(Guid appointmentId,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QueueTicket>> GetByBranchAndDateAsync(Guid branchId,DateOnly date,CancellationToken cancellationToken = default);
    Task<int> GetNextQueueNumberAsync(Guid branchId,DateOnly date,CancellationToken cancellationToken = default);
    Task AddAsync(QueueTicket queueTicket,CancellationToken cancellationToken = default);
}