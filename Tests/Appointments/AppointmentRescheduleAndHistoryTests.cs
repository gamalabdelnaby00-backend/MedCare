using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Appointments.Services;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.Queues.Interfaces;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Application.Services.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Queues;
using MedCare.Domain.Schedules;
using Moq;
using Xunit;

namespace Tests.Appointments;

public class AppointmentRescheduleAndHistoryTests
{
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IScheduleRepository> _schedules = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IQueueRepository> _queue = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly List<AppointmentStatusHistory> _history = new();

    private static readonly DateTime OldStart = DateTime.Today.AddDays(14).AddHours(10);
    private static readonly DateTime NewStart = DateTime.Today.AddDays(15).AddHours(11);

    private AppointmentService CreateService()
    {
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _unitOfWork
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<AppointmentResponseDto>>>(),
                It.IsAny<IsolationLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<AppointmentResponseDto>> operation, IsolationLevel _, CancellationToken token) => operation(token));

        _appointments
            .Setup(x => x.AddStatusHistoryAsync(It.IsAny<AppointmentStatusHistory>(), It.IsAny<CancellationToken>()))
            .Callback<AppointmentStatusHistory, CancellationToken>((entry, _) => _history.Add(entry))
            .Returns(Task.CompletedTask);

        _currentUser.SetupGet(x => x.UserId).Returns(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        _currentUser.SetupGet(x => x.UserName).Returns("Reception User");

        return new AppointmentService(
            _appointments.Object,
            Mock.Of<IPatientRepository>(),
            Mock.Of<IBranchRepository>(),
            Mock.Of<IDoctorRepository>(),
            Mock.Of<IBranchServiceRepository>(),
            _schedules.Object,
            _unitOfWork.Object,
            null,
            _queue.Object,
            _currentUser.Object);
    }

    private Appointment ArrangeAppointment(AppointmentStatus status = AppointmentStatus.Confirmed)
    {
        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            BranchServiceId = Guid.NewGuid(),
            StartAt = OldStart,
            EndAt = OldStart.AddMinutes(30),
            Status = status,
            IsActive = true
        };

        _appointments
            .Setup(x => x.GetByIdAsync(appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        return appointment;
    }

    private void ArrangeScheduleFor(Appointment appointment, DateTime start)
    {
        var day = new ScheduleDay
        {
            Id = Guid.NewGuid(),
            DoctorId = appointment.DoctorId,
            BranchId = appointment.BranchId,
            IsActive = true,
            DayOfWeek = start.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            SlotDurationMinutes = 30,
            Breaks = new List<ScheduleBreak>()
        };

        _schedules
            .Setup(x => x.GetByDoctorAndBranchAsync(appointment.DoctorId, appointment.BranchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { day });

        _schedules
            .Setup(x => x.GetExceptionsAsync(appointment.DoctorId, appointment.BranchId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScheduleException>());

        _appointments
            .Setup(x => x.AcquireBookingLocksAsync(appointment.DoctorId, appointment.PatientId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private void ArrangeNoConflicts(Appointment appointment)
    {
        _appointments
            .Setup(x => x.HasDoctorConflictExcludingAsync(appointment.DoctorId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _appointments
            .Setup(x => x.HasPatientConflictExcludingAsync(appointment.PatientId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
    }

    // ---------- Reschedule ----------

    [Fact]
    public async Task RescheduleAsync_ValidRequest_MovesAppointmentAndRecordsHistory()
    {
        var appointment = ArrangeAppointment();
        ArrangeScheduleFor(appointment, NewStart);
        ArrangeNoConflicts(appointment);
        var service = CreateService();

        var result = await service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "  Patient asked for a later day  " });

        Assert.Equal(NewStart, result.StartAt);
        Assert.Equal(NewStart.AddMinutes(30), result.EndAt);
        Assert.Equal(AppointmentStatus.Confirmed, result.Status);

        var entry = Assert.Single(_history);
        Assert.Equal("Rescheduled", entry.Action);
        Assert.Equal(OldStart, entry.PreviousStartAt);
        Assert.Equal(NewStart, entry.NewStartAt);
        Assert.Equal("Patient asked for a later day", entry.Reason);
        Assert.Equal("Reception User", entry.ChangedByName);
        Assert.NotNull(entry.ChangedByUserId);

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RescheduleAsync_ChecksConflictsExcludingTheAppointmentItself()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        ArrangeScheduleFor(appointment, NewStart);
        ArrangeNoConflicts(appointment);
        var service = CreateService();

        await service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "Reason" });

        _appointments.Verify(x => x.HasDoctorConflictExcludingAsync(appointment.DoctorId, NewStart, NewStart.AddMinutes(30), appointment.Id, It.IsAny<CancellationToken>()), Times.Once);
        _appointments.Verify(x => x.HasPatientConflictExcludingAsync(appointment.PatientId, NewStart, NewStart.AddMinutes(30), appointment.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RescheduleAsync_WithoutReason_Throws(string reason)
    {
        var appointment = ArrangeAppointment();
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = reason }));

        Assert.Empty(_history);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RescheduleAsync_ToThePast_Throws()
    {
        var appointment = ArrangeAppointment();
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = DateTime.Now.AddHours(-2), Reason = "Reason" }));
    }

    [Fact]
    public async Task RescheduleAsync_SameStartTime_Throws()
    {
        var appointment = ArrangeAppointment();
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = OldStart, Reason = "Reason" }));
    }

    [Theory]
    [InlineData(AppointmentStatus.CheckedIn)]
    [InlineData(AppointmentStatus.InProgress)]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.Rejected)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task RescheduleAsync_OnlyPendingOrConfirmedAreAllowed(AppointmentStatus status)
    {
        var appointment = ArrangeAppointment(status);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "Reason" }));

        Assert.Equal(OldStart, appointment.StartAt);
    }

    [Fact]
    public async Task RescheduleAsync_WhenDoctorIsBusy_ThrowsAndDoesNotSave()
    {
        var appointment = ArrangeAppointment();
        ArrangeScheduleFor(appointment, NewStart);
        _appointments
            .Setup(x => x.HasDoctorConflictExcludingAsync(appointment.DoctorId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "Reason" }));

        Assert.Equal(OldStart, appointment.StartAt);
        Assert.Empty(_history);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RescheduleAsync_WhenPatientIsBusy_ThrowsAndDoesNotSave()
    {
        var appointment = ArrangeAppointment();
        ArrangeScheduleFor(appointment, NewStart);
        _appointments
            .Setup(x => x.HasDoctorConflictExcludingAsync(appointment.DoctorId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _appointments
            .Setup(x => x.HasPatientConflictExcludingAsync(appointment.PatientId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "Reason" }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RescheduleAsync_OutsideWorkingHours_Throws()
    {
        var appointment = ArrangeAppointment();
        var lateStart = DateTime.Today.AddDays(15).AddHours(20);
        ArrangeScheduleFor(appointment, lateStart);
        ArrangeNoConflicts(appointment);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RescheduleAsync(appointment.Id, new RescheduleAppointmentDto { NewStartAt = lateStart, Reason = "Reason" }));
    }

    [Fact]
    public async Task RescheduleAsync_UnknownAppointment_ThrowsKeyNotFound()
    {
        var service = CreateService();
        _appointments
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.RescheduleAsync(Guid.NewGuid(), new RescheduleAppointmentDto { NewStartAt = NewStart, Reason = "Reason" }));
    }

    // ---------- Reject with reason ----------

    [Fact]
    public async Task RejectWithReasonAsync_StoresReasonAndHistory()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        var service = CreateService();

        var result = await service.RejectWithReasonAsync(appointment.Id, new RejectAppointmentDto { Reason = "  Doctor unavailable  " });

        Assert.Equal(AppointmentStatus.Rejected, result.Status);
        Assert.Equal("Doctor unavailable", appointment.CancellationReason);
        var entry = Assert.Single(_history);
        Assert.Equal("Rejected", entry.Action);
        Assert.Equal(AppointmentStatus.Pending, entry.FromStatus);
        Assert.Equal(AppointmentStatus.Rejected, entry.ToStatus);
        Assert.Equal("Doctor unavailable", entry.Reason);
    }

    [Fact]
    public async Task RejectWithReasonAsync_WithoutReason_Throws()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RejectWithReasonAsync(appointment.Id, new RejectAppointmentDto { Reason = " " }));

        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
    }

    [Fact]
    public async Task RejectAsync_WithoutReason_StillWorksForBackwardCompatibility()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        var service = CreateService();

        var result = await service.RejectAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Rejected, result.Status);
        Assert.Null(appointment.CancellationReason);
    }

    // ---------- Status history on the normal lifecycle ----------

    [Fact]
    public async Task Lifecycle_RecordsOneHistoryEntryPerTransition()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        var service = CreateService();

        await service.ConfirmAsync(appointment.Id);
        await service.CheckInAsync(appointment.Id);
        await service.StartAsync(appointment.Id);
        await service.CompleteAsync(appointment.Id);

        Assert.Equal(
            new[] { "Confirmed", "CheckedIn", "ConsultationStarted", "Completed" },
            _history.OrderBy(x => x.ChangedAt).Select(x => x.Action).ToArray());
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
    }

    [Fact]
    public async Task CancelAsync_RecordsReasonInHistory()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Confirmed);
        var service = CreateService();

        await service.CancelAsync(appointment.Id, new CancelAppointmentDto { CancellationReason = "Emergency" });

        var entry = Assert.Single(_history);
        Assert.Equal("Cancelled", entry.Action);
        Assert.Equal("Emergency", entry.Reason);
    }

    // ---------- Start consultation (InProgress) ----------

    [Fact]
    public async Task StartAsync_CheckedInAppointment_BecomesInProgress()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.CheckedIn);
        var service = CreateService();

        var result = await service.StartAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.InProgress, result.Status);
    }

    [Theory]
    [InlineData(AppointmentStatus.Pending)]
    [InlineData(AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.InProgress)]
    [InlineData(AppointmentStatus.Completed)]
    public async Task StartAsync_OnlyCheckedInAppointmentsCanStart(AppointmentStatus status)
    {
        var appointment = ArrangeAppointment(status);
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartAsync(appointment.Id));
    }

    [Fact]
    public async Task StartAsync_MovesWaitingQueueTicketToInProgress()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.CheckedIn);
        var ticket = new QueueTicket { AppointmentId = appointment.Id, BranchId = appointment.BranchId, Status = QueueStatus.Waiting };
        _queue.Setup(x => x.GetByAppointmentIdAsync(appointment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
        var service = CreateService();

        await service.StartAsync(appointment.Id);

        Assert.Equal(QueueStatus.InProgress, ticket.Status);
        Assert.NotNull(ticket.StartedAt);
        Assert.NotNull(ticket.CalledAt);
    }

    [Fact]
    public async Task CompleteAsync_AcceptsInProgressAppointmentAndClosesTicket()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.InProgress);
        var ticket = new QueueTicket { AppointmentId = appointment.Id, BranchId = appointment.BranchId, Status = QueueStatus.InProgress };
        _queue.Setup(x => x.GetByAppointmentIdAsync(appointment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
        var service = CreateService();

        var result = await service.CompleteAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Completed, result.Status);
        Assert.Equal(QueueStatus.Completed, ticket.Status);
        Assert.NotNull(ticket.CompletedAt);
    }

    // ---------- Reference number & history query ----------

    [Fact]
    public async Task Responses_FormatTheReferenceNumber()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        appointment.ReferenceNumber = 1005;
        var service = CreateService();

        var result = await service.ConfirmAsync(appointment.Id);

        Assert.Equal("MC-1005", result.ReferenceNumber);
    }

    [Fact]
    public async Task Responses_LeaveReferenceNumberEmptyForOldAppointments()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Pending);
        var service = CreateService();

        var result = await service.ConfirmAsync(appointment.Id);

        Assert.Null(result.ReferenceNumber);
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsMappedEntries()
    {
        var appointment = ArrangeAppointment(AppointmentStatus.Confirmed);
        var entry = new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            Action = "Rescheduled",
            FromStatus = AppointmentStatus.Confirmed,
            ToStatus = AppointmentStatus.Confirmed,
            Reason = "Reason",
            ChangedByName = "Reception User"
        };
        _appointments.Setup(x => x.GetStatusHistoryAsync(appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { entry });
        var service = CreateService();

        var history = await service.GetHistoryAsync(appointment.Id);

        var item = Assert.Single(history);
        Assert.Equal("Rescheduled", item.Action);
        Assert.Equal("Reception User", item.ChangedByName);
    }

    [Fact]
    public async Task GetHistoryAsync_UnknownAppointment_ThrowsKeyNotFound()
    {
        var service = CreateService();
        _appointments.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appointment?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetHistoryAsync(Guid.NewGuid()));
    }
}
