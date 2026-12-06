using MedCare.Application.Queues.DTOs;

namespace MedCare.Application.Queues.Interfaces;

public interface IQueueService
{
    Task<IReadOnlyList<QueueTicketDto>> GetByBranchAndDateAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken = default);
    Task<QueueTicketDto> CallAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QueueTicketDto> StartAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QueueTicketDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QueueTicketDto> SkipAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QueueTicketDto> RequeueAsync(Guid id, CancellationToken cancellationToken = default);
}
