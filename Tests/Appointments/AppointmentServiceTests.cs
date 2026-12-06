
using System;
using System.Threading;
using System.Threading.Tasks;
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
using Xunit;

namespace Tests.Appointments;

public class AppointmentServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointmentRepository = new();
    private readonly Mock<IPatientRepository> _patientRepository = new();
    private readonly Mock<IBranchRepository> _branchRepository = new();
    private readonly Mock<IDoctorRepository> _doctorRepository = new();
    private readonly Mock<IBranchServiceRepository> _branchServiceRepository = new();
    private readonly Mock<IScheduleRepository> _scheduleRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private AppointmentService CreateService()
    {
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        return new AppointmentService(
            _appointmentRepository.Object,
            _patientRepository.Object,
            _branchRepository.Object,
            _doctorRepository.Object,
            _branchServiceRepository.Object,
            _scheduleRepository.Object,
            _unitOfWork.Object);
    }

    private static CreateAppointmentDto CreateValidDto()
    {
        return new CreateAppointmentDto
        {
            PatientId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            BranchServiceId = Guid.NewGuid(),
            StartAt = DateTime.Today.AddDays(14).AddHours(10)
        };
    }

    private static Appointment CreateAppointment(
        AppointmentStatus status = AppointmentStatus.Pending,
        bool isActive = true)
    {
        return new Appointment
        {
            Status = status,
            IsActive = isActive,
            StartAt = DateTime.UtcNow.AddHours(-2),
            EndAt = DateTime.UtcNow.AddHours(-1)
        };
    }

    private void SetupAppointment(Appointment? appointment)
    {
        _appointmentRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);
    }

    // Create validation tests

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenRequiredIdsAreEmpty()
    {
        var dto = CreateValidDto();
        dto.PatientId = Guid.Empty;

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenStartAtIsDefault()
    {
        var dto = CreateValidDto();
        dto.StartAt = default;

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenStartAtIsInThePast()
    {
        var dto = CreateValidDto();
        dto.StartAt = DateTime.Now.AddMinutes(-5);

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));

        Assert.Contains("future", exception.Message.ToLowerInvariant());
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenSourceIsInvalid()
    {
        var dto = CreateValidDto();
        dto.Source = (AppointmentSource)999;

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenVisitReasonExceeds1000Characters()
    {
        var dto = CreateValidDto();
        dto.VisitReason = new string('A', 1001);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));
    }

    // Confirm tests

    [Fact]
    public async Task ConfirmAsync_ShouldSetStatusToConfirmed()
    {
        var appointment = CreateAppointment();
        SetupAppointment(appointment);

        var service = CreateService();

        var result = await service.ConfirmAsync(Guid.NewGuid());

        Assert.Equal(AppointmentStatus.Confirmed, result.Status);
        Assert.NotNull(result.ConfirmedAt);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_ShouldThrow_WhenAppointmentDoesNotExist()
    {
        SetupAppointment(null);

        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.ConfirmAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ConfirmAsync_ShouldThrow_WhenAppointmentIsInactive()
    {
        var appointment = CreateAppointment(isActive: false);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ConfirmAsync_ShouldThrow_WhenStatusIsNotPending()
    {
        var appointment = CreateAppointment(AppointmentStatus.Completed);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(Guid.NewGuid()));
    }

    // Check-in tests

    [Fact]
    public async Task CheckInAsync_ShouldSetStatusToCheckedIn()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        SetupAppointment(appointment);

        var service = CreateService();

        var result = await service.CheckInAsync(Guid.NewGuid());

        Assert.Equal(AppointmentStatus.CheckedIn, result.Status);
        Assert.NotNull(result.CheckedInAt);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CheckInAsync_ShouldThrow_WhenStatusIsNotConfirmed()
    {
        var appointment = CreateAppointment(AppointmentStatus.Pending);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CheckInAsync(Guid.NewGuid()));
    }

    // Complete tests

    [Fact]
    public async Task CompleteAsync_ShouldSetStatusToCompleted()
    {
        var appointment = CreateAppointment(AppointmentStatus.CheckedIn);
        SetupAppointment(appointment);

        var service = CreateService();

        var result = await service.CompleteAsync(Guid.NewGuid());

        Assert.Equal(AppointmentStatus.Completed, result.Status);
        Assert.NotNull(result.CompletedAt);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_ShouldThrow_WhenStatusIsNotCheckedIn()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CompleteAsync(Guid.NewGuid()));
    }

    // Cancel tests

    [Fact]
    public async Task CancelAsync_ShouldCancelAppointment_AndTrimReason()
    {
        var appointment = CreateAppointment(AppointmentStatus.Pending);
        SetupAppointment(appointment);

        var service = CreateService();

        var dto = new CancelAppointmentDto
        {
            CancellationReason = "  Patient requested cancellation  "
        };

        var result = await service.CancelAsync(Guid.NewGuid(), dto);

        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        Assert.Equal("Patient requested cancellation", result.CancellationReason);
        Assert.NotNull(result.CancelledAt);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelAsync_ShouldSetReasonToNull_WhenReasonIsEmpty()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        SetupAppointment(appointment);

        var service = CreateService();

        var dto = new CancelAppointmentDto
        {
            CancellationReason = "   "
        };

        var result = await service.CancelAsync(Guid.NewGuid(), dto);

        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        Assert.Null(result.CancellationReason);
    }

    [Fact]
    public async Task CancelAsync_ShouldThrow_WhenStatusCannotBeCancelled()
    {
        var appointment = CreateAppointment(AppointmentStatus.Completed);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CancelAsync(
                Guid.NewGuid(),
                new CancelAppointmentDto()));
    }

    // Reject tests

    [Fact]
    public async Task RejectAsync_ShouldSetStatusToRejected()
    {
        var appointment = CreateAppointment(AppointmentStatus.Pending);
        SetupAppointment(appointment);

        var service = CreateService();

        var result = await service.RejectAsync(Guid.NewGuid());

        Assert.Equal(AppointmentStatus.Rejected, result.Status);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RejectAsync_ShouldThrow_WhenStatusIsNotPending()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RejectAsync(Guid.NewGuid()));
    }

    // No-show tests

    [Fact]
    public async Task MarkNoShowAsync_ShouldSetStatusToNoShow_WhenAppointmentHasEnded()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        appointment.EndAt = DateTime.UtcNow.AddMinutes(-5);

        SetupAppointment(appointment);

        var service = CreateService();

        var result = await service.MarkNoShowAsync(Guid.NewGuid());

        Assert.Equal(AppointmentStatus.NoShow, result.Status);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MarkNoShowAsync_ShouldThrow_WhenAppointmentHasNotEnded()
    {
        var appointment = CreateAppointment(AppointmentStatus.Confirmed);
        appointment.EndAt = DateTime.UtcNow.AddMinutes(30);

        SetupAppointment(appointment);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.MarkNoShowAsync(Guid.NewGuid()));
    }
}
