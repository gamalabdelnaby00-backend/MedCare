using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Appointments.Services;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Application.Services.Interfaces;
using MedCare.Domain.Appointments;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Tests.Appointments;

public class AppointmentLifecycleTests
{
    [Fact]
    public async Task FullLifecycle_ShouldMoveAppointmentThroughAllValidStates()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        // Pending -> Confirmed
        var confirmed = await service.ConfirmAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Confirmed, confirmed.Status);
        Assert.NotNull(confirmed.ConfirmedAt);

        // Confirmed -> CheckedIn
        var checkedIn = await service.CheckInAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.CheckedIn, checkedIn.Status);
        Assert.NotNull(checkedIn.CheckedInAt);

        // CheckedIn -> Completed
        var completed = await service.CompleteAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Completed, completed.Status);
        Assert.NotNull(completed.CompletedAt);

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        Assert.NotNull(appointment.ConfirmedAt);
        Assert.NotNull(appointment.CheckedInAt);
        Assert.NotNull(appointment.CompletedAt);
    }

    [Fact]
    public async Task CancelAsync_ShouldCancelPendingAppointment()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        var result = await service.CancelAsync(
            appointment.Id,
            new CancelAppointmentDto
            {
                CancellationReason = " Patient requested cancellation "
            });

        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        Assert.NotNull(result.CancelledAt);
        Assert.Equal("Patient requested cancellation", result.CancellationReason);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
    }

    [Fact]
    public async Task CancelAsync_ShouldCancelConfirmedAppointment()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Confirmed;

        var service = CreateService(appointment);

        var result = await service.CancelAsync(
            appointment.Id,
            new CancelAppointmentDto
            {
                CancellationReason = "Emergency"
            });

        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        Assert.NotNull(result.CancelledAt);
        Assert.Equal("Emergency", result.CancellationReason);
    }

    [Fact]
    public async Task CancelAsync_ShouldAllowEmptyCancellationReason()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        var result = await service.CancelAsync(
            appointment.Id,
            new CancelAppointmentDto
            {
                CancellationReason = "   "
            });

        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        Assert.Null(result.CancellationReason);
    }

    [Fact]
    public async Task RejectAsync_ShouldRejectPendingAppointment()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        var result = await service.RejectAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Rejected, result.Status);
        Assert.Equal(AppointmentStatus.Rejected, appointment.Status);
    }

    [Fact]
    public async Task MarkNoShowAsync_ShouldMarkConfirmedAppointmentAfterEndTime()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Confirmed;
        appointment.EndAt = DateTime.UtcNow.AddMinutes(-10);

        var service = CreateService(appointment);

        var result = await service.MarkNoShowAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.NoShow, result.Status);
        Assert.Equal(AppointmentStatus.NoShow, appointment.Status);
    }

    [Fact]
    public async Task MarkNoShowAsync_ShouldNotChangeStatusBeforeAppointmentEnds()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Confirmed;
        appointment.EndAt = DateTime.UtcNow.AddHours(1);

        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MarkNoShowAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    [Fact]
    public async Task CompleteAsync_ShouldNotCompletePendingAppointment()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CompleteAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        Assert.Null(appointment.CompletedAt);
    }

    [Fact]
    public async Task CheckInAsync_ShouldNotCheckInPendingAppointment()
    {
        var appointment = CreateAppointment();
        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CheckInAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        Assert.Null(appointment.CheckedInAt);
    }

    [Fact]
    public async Task ConfirmAsync_ShouldNotConfirmAlreadyConfirmedAppointment()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Confirmed;

        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    [Fact]
    public async Task CancelAsync_ShouldNotCancelCompletedAppointment()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Completed;

        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CancelAsync(
                appointment.Id,
                new CancelAppointmentDto
                {
                    CancellationReason = "Test"
                }));

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        Assert.Null(appointment.CancelledAt);
    }

    [Fact]
    public async Task RejectAsync_ShouldNotRejectConfirmedAppointment()
    {
        var appointment = CreateAppointment();
        appointment.Status = AppointmentStatus.Confirmed;

        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RejectAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    [Fact]
    public async Task ConfirmAsync_ShouldNotConfirmInactiveAppointment()
    {
        var appointment = CreateAppointment();
        appointment.IsActive = false;

        var service = CreateService(appointment);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(appointment.Id));

        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
    }

    private static Appointment CreateAppointment()
    {
        return new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            BranchServiceId = Guid.NewGuid(),
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddMinutes(30),
            Status = AppointmentStatus.Pending,
            IsActive = true
        };
    }

    private static AppointmentService CreateService(Appointment appointment)
    {
        var appointmentRepository = new Mock<IAppointmentRepository>();

        appointmentRepository
            .Setup(x => x.GetByIdAsync(
                appointment.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        var unitOfWork = new Mock<IUnitOfWork>();

        unitOfWork
            .Setup(x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        return new AppointmentService(
            appointmentRepository.Object,
            Mock.Of<IPatientRepository>(),
            Mock.Of<IBranchRepository>(),
            Mock.Of<IDoctorRepository>(),
            Mock.Of<IBranchServiceRepository>(),
            Mock.Of<IScheduleRepository>(),
            unitOfWork.Object);
    }
}
