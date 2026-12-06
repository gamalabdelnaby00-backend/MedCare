using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Queues.Interfaces;
using MedCare.Application.Queues.Services;
using MedCare.Domain.Queues;
using Moq;
using Xunit;

namespace Tests.Queue;

public class QueueServiceTests
{
    private readonly Mock<IQueueRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IAppointmentService> _appointments = new();

    private QueueService CreateService()
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return new QueueService(_repository.Object, _unitOfWork.Object, _appointments.Object);
    }

    private QueueTicket ArrangeTicket(QueueStatus status, Guid? appointmentId = null)
    {
        var ticket = new QueueTicket
        {
            Id = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            AppointmentId = appointmentId,
            QueueDate = DateOnly.FromDateTime(DateTime.Today),
            QueueNumber = 7,
            Status = status,
            IsActive = true
        };
        _repository.Setup(x => x.GetByIdAsync(ticket.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
        return ticket;
    }

    [Fact]
    public async Task CallAsync_WaitingTicket_BecomesCalled()
    {
        var ticket = ArrangeTicket(QueueStatus.Waiting);
        var result = await CreateService().CallAsync(ticket.Id);

        Assert.Equal(QueueStatus.Called, result.Status);
        Assert.NotNull(result.CalledAt);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(QueueStatus.Called)]
    [InlineData(QueueStatus.InProgress)]
    [InlineData(QueueStatus.Completed)]
    [InlineData(QueueStatus.Skipped)]
    public async Task CallAsync_OnlyWaitingTicketsCanBeCalled(QueueStatus status)
    {
        var ticket = ArrangeTicket(status);
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CallAsync(ticket.Id));
    }

    [Fact]
    public async Task SkipAsync_ThenRequeue_ReturnsTicketToWaitingAndKeepsItsNumber()
    {
        var ticket = ArrangeTicket(QueueStatus.Called);
        var service = CreateService();

        var skipped = await service.SkipAsync(ticket.Id);
        Assert.Equal(QueueStatus.Skipped, skipped.Status);

        var requeued = await service.RequeueAsync(ticket.Id);
        Assert.Equal(QueueStatus.Waiting, requeued.Status);
        Assert.Null(requeued.CalledAt);
        Assert.Equal(7, requeued.QueueNumber);
    }

    [Fact]
    public async Task RequeueAsync_OnlySkippedTicketsCanReturn()
    {
        var ticket = ArrangeTicket(QueueStatus.Waiting);
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().RequeueAsync(ticket.Id));
    }

    [Fact]
    public async Task StartAsync_TicketWithAppointment_DelegatesToAppointmentService()
    {
        var appointmentId = Guid.NewGuid();
        var ticket = ArrangeTicket(QueueStatus.Called, appointmentId);
        _appointments.Setup(x => x.StartAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppointmentResponseDto());

        await CreateService().StartAsync(ticket.Id);

        _appointments.Verify(x => x.StartAsync(appointmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartAsync_TicketWithoutAppointment_TransitionsTheTicketDirectly()
    {
        var ticket = ArrangeTicket(QueueStatus.Waiting);

        var result = await CreateService().StartAsync(ticket.Id);

        Assert.Equal(QueueStatus.InProgress, result.Status);
        Assert.NotNull(result.StartedAt);
        _appointments.Verify(x => x.StartAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(QueueStatus.InProgress)]
    [InlineData(QueueStatus.Completed)]
    [InlineData(QueueStatus.Skipped)]
    public async Task StartAsync_OnlyWaitingOrCalledTicketsCanStart(QueueStatus status)
    {
        var ticket = ArrangeTicket(status, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().StartAsync(ticket.Id));
        _appointments.Verify(x => x.StartAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CompleteAsync_TicketWithAppointment_DelegatesToAppointmentService()
    {
        var appointmentId = Guid.NewGuid();
        var ticket = ArrangeTicket(QueueStatus.InProgress, appointmentId);
        _appointments.Setup(x => x.CompleteAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppointmentResponseDto());

        await CreateService().CompleteAsync(ticket.Id);

        _appointments.Verify(x => x.CompleteAsync(appointmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_RequiresAnInProgressTicket()
    {
        var ticket = ArrangeTicket(QueueStatus.Waiting, Guid.NewGuid());
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CompleteAsync(ticket.Id));
    }

    [Fact]
    public async Task Transitions_UnknownTicket_ThrowKeyNotFound()
    {
        _repository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QueueTicket?)null);
        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CallAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.StartAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CompleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByBranchAndDateAsync_MapsTicketsInOrderReturnedByRepository()
    {
        var branchId = Guid.NewGuid();
        var date = DateOnly.FromDateTime(DateTime.Today);
        _repository.Setup(x => x.GetByBranchAndDateAsync(branchId, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<QueueTicket>
            {
                new() { BranchId = branchId, QueueDate = date, QueueNumber = 1, Status = QueueStatus.Waiting },
                new() { BranchId = branchId, QueueDate = date, QueueNumber = 2, Status = QueueStatus.Called }
            });

        var result = await CreateService().GetByBranchAndDateAsync(branchId, date);

        Assert.Equal(new[] { 1, 2 }, new[] { result[0].QueueNumber, result[1].QueueNumber });
    }
}
