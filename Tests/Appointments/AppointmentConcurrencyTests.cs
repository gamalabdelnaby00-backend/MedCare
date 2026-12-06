
using System;
using System.Collections.Generic;
using System.Data;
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
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using MedCare.Domain.Patients;
using MedCare.Domain.Schedules;
using MedCare.Domain.Services;
using Moq;
using Xunit;

namespace Tests.Appointments;

public class AppointmentConcurrencyTests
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
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<AppointmentResponseDto>>>(),
                It.IsAny<IsolationLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns((
                Func<CancellationToken, Task<AppointmentResponseDto>> operation,
                IsolationLevel isolationLevel,
                CancellationToken token) => operation(token));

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


    private CreateAppointmentDto SetupValidBooking()
    {
        var patientId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();
        var branchServiceId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();

        // Always a future date, so the "start time must be in the future" rule cannot expire this test.
        var startAt = DateTime.Today.AddDays(14).AddHours(10);

        var patient = new Patient
        {
            Id = patientId,
            IsActive = true
        };

        var specialty = new Specialty
        {
            Id = specialtyId,
            Name = "General Medicine",
            IsActive = true
        };

        var doctor = new Doctor
        {
            Id = doctorId,
            IsActive = true,
            FullName = "Test Doctor",
            Specialty = new DoctorSpecialty
            {
                DoctorId = doctorId,
                SpecialtyId = specialtyId,
                Specialty = specialty
            }
        };

        var branch = new Branch
        {
            Id = branchId,
            IsActive = true,
            Specialties =
            [
                new BranchSpecialty
            {
                BranchId = branchId,
                SpecialtyId = specialtyId,
                IsActive = true,
                Specialty = specialty
            }
            ]
        };

        var clinicService = new ClinicService
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Name = "General Consultation"
        };

        var branchService = new BranchService
        {
            Id = branchServiceId,
            BranchId = branchId,
            ClinicServiceId = clinicService.Id,
            IsActive = true,
            Price = 200,
            DurationMinutes = 30,
            ClinicService = clinicService
        };

        var schedule = new ScheduleDay
        {
            Id = Guid.NewGuid(),
            DoctorId = doctorId,
            BranchId = branchId,
            IsActive = true,
            DayOfWeek = startAt.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            SlotDurationMinutes = 30,
            Breaks = new List<ScheduleBreak>()
        };

        _patientRepository
            .Setup(x => x.GetByIdAsync(
                patientId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(patient);

        _branchRepository
            .Setup(x => x.GetByIdAsync(
                branchId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(branch);

        _doctorRepository
            .Setup(x => x.GetByBranchAsync(
                branchId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { doctor });

        _branchServiceRepository
            .Setup(x => x.GetByIdAsync(
                branchServiceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(branchService);

        _scheduleRepository
            .Setup(x => x.GetByDoctorAndBranchAsync(
                doctorId,
                branchId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { schedule });

        _scheduleRepository
            .Setup(x => x.GetExceptionsAsync(
                doctorId,
                branchId,
                It.IsAny<DateOnly>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScheduleException>());

        return new CreateAppointmentDto
        {
            PatientId = patientId,
            BranchId = branchId,
            DoctorId = doctorId,
            BranchServiceId = branchServiceId,
            StartAt = startAt
        };
    }

    [Fact]
    public async Task CreateAsync_ShouldAcquireBookingLockBeforeCheckingDoctorConflict()
    {
        var executionOrder = new List<string>();

        var dto = SetupValidBooking();

        _appointmentRepository
            .Setup(x => x.AcquireBookingLocksAsync(
                dto.DoctorId,
                dto.PatientId,
                It.IsAny<CancellationToken>()))
            .Callback(() => executionOrder.Add("Lock"))
            .Returns(Task.CompletedTask);

        _appointmentRepository
            .Setup(x => x.HasDoctorConflictAsync(
                dto.DoctorId,
                dto.StartAt,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => executionOrder.Add("DoctorConflict"))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));

        Assert.Equal(
            new[] { "Lock", "DoctorConflict" },
            executionOrder);

        _appointmentRepository.Verify(
            x => x.HasPatientConflictAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _appointmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Appointment>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldAcquireBookingLockBeforeCheckingPatientConflict()
    {
        var executionOrder = new List<string>();

        var dto = SetupValidBooking();

        _appointmentRepository
            .Setup(x => x.AcquireBookingLocksAsync(
                dto.DoctorId,
                dto.PatientId,
                It.IsAny<CancellationToken>()))
            .Callback(() => executionOrder.Add("Lock"))
            .Returns(Task.CompletedTask);

        _appointmentRepository
            .Setup(x => x.HasDoctorConflictAsync(
                dto.DoctorId,
                dto.StartAt,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => executionOrder.Add("DoctorConflict"))
            .ReturnsAsync(false);

        _appointmentRepository
            .Setup(x => x.HasPatientConflictAsync(
                dto.PatientId,
                dto.StartAt,
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => executionOrder.Add("PatientConflict"))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(dto));

        Assert.Equal(
            new[] { "Lock", "DoctorConflict", "PatientConflict" },
            executionOrder);

        _appointmentRepository.Verify(
            x => x.AddAsync(
                It.IsAny<Appointment>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
