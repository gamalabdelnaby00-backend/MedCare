using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Queues.DTOs;
using MedCare.Application.Queues.Interfaces;
using MedCare.Domain.Queues;

namespace MedCare.Application.Queues.Services;

public class QueueService : IQueueService
{
    private readonly IQueueRepository _queueRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentService _appointmentService;

    public QueueService(IQueueRepository queueRepository, IUnitOfWork unitOfWork, IAppointmentService appointmentService)
    {
        _queueRepository = queueRepository;
        _unitOfWork = unitOfWork;
        _appointmentService = appointmentService;
    }

    public async Task<IReadOnlyList<QueueTicketDto>> GetByBranchAndDateAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var tickets = await _queueRepository.GetByBranchAndDateAsync(branchId, date, cancellationToken);
        return tickets.Select(Map).ToList();
    }

    public Task<QueueTicketDto> CallAsync(Guid id, CancellationToken cancellationToken = default)
        => TransitionAsync(id, cancellationToken, ticket =>
        {
            if (ticket.Status != QueueStatus.Waiting)
                throw new InvalidOperationException("Only waiting tickets can be called.");
            ticket.Status = QueueStatus.Called;
            ticket.CalledAt = DateTime.UtcNow;
        });

    public async Task<QueueTicketDto> StartAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ticket = await _queueRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Queue ticket was not found.");
        if (ticket.Status is not (QueueStatus.Waiting or QueueStatus.Called))
            throw new InvalidOperationException("Only waiting or called tickets can be started.");

        // The appointment moves to InProgress together with the ticket (same save).
        if (ticket.AppointmentId is Guid appointmentId)
        {
            await _appointmentService.StartAsync(appointmentId, cancellationToken);
            return Map(ticket);
        }

        return await TransitionAsync(id, cancellationToken, t =>
        {
            var now = DateTime.UtcNow;
            t.Status = QueueStatus.InProgress;
            t.CalledAt ??= now;
            t.StartedAt = now;
        });
    }

    public async Task<QueueTicketDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ticket = await _queueRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Queue ticket was not found.");
        if (ticket.Status != QueueStatus.InProgress)
            throw new InvalidOperationException("Only in-progress tickets can be completed.");

        // Finishing the consultation completes the appointment and closes the ticket in one save.
        if (ticket.AppointmentId is Guid appointmentId)
        {
            await _appointmentService.CompleteAsync(appointmentId, cancellationToken);
            return Map(ticket);
        }

        return await TransitionAsync(id, cancellationToken, t =>
        {
            t.Status = QueueStatus.Completed;
            t.CompletedAt = DateTime.UtcNow;
        });
    }

    public Task<QueueTicketDto> SkipAsync(Guid id, CancellationToken cancellationToken = default)
        => TransitionAsync(id, cancellationToken, ticket =>
        {
            if (ticket.Status is not (QueueStatus.Waiting or QueueStatus.Called))
                throw new InvalidOperationException("Only waiting or called tickets can be skipped.");
            ticket.Status = QueueStatus.Skipped;
        });

    public Task<QueueTicketDto> RequeueAsync(Guid id, CancellationToken cancellationToken = default)
        => TransitionAsync(id, cancellationToken, ticket =>
        {
            if (ticket.Status != QueueStatus.Skipped)
                throw new InvalidOperationException("Only skipped tickets can be returned to the queue.");
            ticket.Status = QueueStatus.Waiting;
            ticket.CalledAt = null;
        });

    private async Task<QueueTicketDto> TransitionAsync(Guid id, CancellationToken cancellationToken, Action<QueueTicket> change)
    {
        var ticket = await _queueRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Queue ticket was not found.");
        if (!ticket.IsActive)
            throw new InvalidOperationException("Queue ticket is inactive.");

        change(ticket);
        ticket.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(ticket);
    }

    private static QueueTicketDto Map(QueueTicket ticket) => new()
    {
        Id = ticket.Id,
        BranchId = ticket.BranchId,
        AppointmentId = ticket.AppointmentId,
        QueueDate = ticket.QueueDate,
        QueueNumber = ticket.QueueNumber,
        Status = ticket.Status,
        IssuedAt = ticket.IssuedAt,
        CalledAt = ticket.CalledAt,
        StartedAt = ticket.StartedAt,
        CompletedAt = ticket.CompletedAt,
        PatientName = ticket.Appointment?.Patient?.FullName,
        PatientNumber = ticket.Appointment?.Patient?.PatientNumber,
        DoctorName = ticket.Appointment?.Doctor?.FullName,
        AppointmentStartAt = ticket.Appointment?.StartAt
    };
}
