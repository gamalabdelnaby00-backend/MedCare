using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.MedicalRecords.Services;
using MedCare.Application.Patients.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Doctors;
using MedCare.Domain.MedicalRecords;
using MedCare.Domain.Patients;
using Moq;

namespace Tests.Visits;

public class MedicalVisitServiceTests
{
    [Fact]
    public async Task CreateVisitAsync_ShouldCreateMedicalRecordAndVisitForCheckedInAppointment()
    {
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();
        MedicalRecord? savedRecord = null;
        MedicalVisit? savedVisit = null;

        var patient = new Patient { Id = patientId, FullName = "Patient One", IsActive = true };
        var appointment = new Appointment
        {
            Id = appointmentId,
            PatientId = patientId,
            DoctorId = doctorId,
            Doctor = new Doctor { Id = doctorId, FullName = "Doctor One" },
            Status = AppointmentStatus.CheckedIn,
            IsActive = true
        };

        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetByPatientIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync((MedicalRecord?)null);
        records.Setup(x => x.AddMedicalRecordAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Callback<MedicalRecord, CancellationToken>((record, _) => savedRecord = record).Returns(Task.CompletedTask);
        records.Setup(x => x.AddMedicalVisitAsync(It.IsAny<MedicalVisit>(), It.IsAny<CancellationToken>()))
            .Callback<MedicalVisit, CancellationToken>((visit, _) => savedVisit = visit).Returns(Task.CompletedTask);

        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(patient);
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>())).ReturnsAsync(appointment);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new MedicalRecordService(records.Object, patients.Object, appointments.Object, unitOfWork.Object);
        var result = await service.CreateVisitAsync(patientId, new CreateMedicalVisitDto
        {
            AppointmentId = appointmentId,
            ChiefComplaint = "  Headache  ",
            Symptoms = "Pain",
            Diagnoses = [new CreateDiagnosisDto { Name = "Headache", IsPrimary = true }],
            VitalSigns = new CreateVitalSignsDto { Temperature = 37.2m, HeartRate = 75, Weight = 70m }
        });

        Assert.NotNull(savedRecord);
        Assert.Equal(patientId, savedRecord!.PatientId);
        Assert.NotNull(savedVisit);
        Assert.Equal(savedRecord.Id, savedVisit!.MedicalRecordId);
        Assert.Equal(appointmentId, savedVisit.AppointmentId);
        Assert.Equal(doctorId, savedVisit.DoctorId);
        Assert.Equal("Headache", savedVisit.ChiefComplaint);
        Assert.Single(savedVisit.Diagnoses);
        Assert.Single(savedVisit.VitalSigns);
        Assert.Equal("Doctor One", result.DoctorName);
        Assert.Single(result.Diagnoses);
        Assert.Single(result.VitalSigns);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateVisitAsync_ShouldRejectAppointmentNotCheckedIn()
    {
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Patient { Id = patientId, IsActive = true });
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Appointment { Id = appointmentId, PatientId = patientId, DoctorId = Guid.NewGuid(), Status = AppointmentStatus.Confirmed, IsActive = true });
        var records = new Mock<IMedicalRecordRepository>();
        var service = new MedicalRecordService(records.Object, patients.Object, appointments.Object, Mock.Of<IUnitOfWork>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId }));

        Assert.Contains("checked-in", exception.Message, StringComparison.OrdinalIgnoreCase);
        records.Verify(x => x.AddMedicalVisitAsync(It.IsAny<MedicalVisit>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateVisitAsync_ShouldRejectAppointmentBelongingToAnotherPatient()
    {
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(new Patient { Id = patientId, IsActive = true });
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>())).ReturnsAsync(new Appointment { Id = appointmentId, PatientId = Guid.NewGuid(), DoctorId = Guid.NewGuid(), Status = AppointmentStatus.CheckedIn, IsActive = true });
        var records = new Mock<IMedicalRecordRepository>();
        var service = new MedicalRecordService(records.Object, patients.Object, appointments.Object, Mock.Of<IUnitOfWork>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId }));

        Assert.Contains("does not belong", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateVisitAsync_ShouldRejectInvalidVitalSigns()
    {
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(new Patient { Id = patientId, IsActive = true });
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>())).ReturnsAsync(new Appointment { Id = appointmentId, PatientId = patientId, DoctorId = Guid.NewGuid(), Status = AppointmentStatus.CheckedIn, IsActive = true });
        var records = new Mock<IMedicalRecordRepository>();
        var service = new MedicalRecordService(records.Object, patients.Object, appointments.Object, Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateVisitAsync(patientId, new CreateMedicalVisitDto
        {
            AppointmentId = appointmentId,
            VitalSigns = new CreateVitalSignsDto { OxygenSaturation = 150 }
        }));

        records.Verify(x => x.AddMedicalVisitAsync(It.IsAny<MedicalVisit>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Fact]
    public async Task CreateVisitAsync_ShouldRejectDuplicateVisitForSameAppointment()
    {
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(new Patient { Id = patientId, IsActive = true });
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(appointmentId, It.IsAny<CancellationToken>())).ReturnsAsync(new Appointment { Id = appointmentId, PatientId = patientId, DoctorId = Guid.NewGuid(), Status = AppointmentStatus.CheckedIn, IsActive = true });
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.HasVisitForAppointmentAsync(appointmentId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new MedicalRecordService(records.Object, patients.Object, appointments.Object, Mock.Of<IUnitOfWork>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId }));

        Assert.Contains("already exists", exception.Message, StringComparison.OrdinalIgnoreCase);
        records.Verify(x => x.AddMedicalVisitAsync(It.IsAny<MedicalVisit>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateForPatientAsync_ShouldCreateMedicalRecordWhenMissing()
    {
        var patientId = Guid.NewGuid();
        MedicalRecord? savedRecord = null;
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(new Patient { Id = patientId, IsActive = true });
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetByPatientIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync((MedicalRecord?)null);
        records.Setup(x => x.AddMedicalRecordAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>()))
            .Callback<MedicalRecord, CancellationToken>((record, _) => savedRecord = record).Returns(Task.CompletedTask);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new MedicalRecordService(records.Object, patients.Object, Mock.Of<IAppointmentRepository>(), unitOfWork.Object);

        var result = await service.UpdateForPatientAsync(patientId, new UpdateMedicalRecordDto { BloodType = " O+ ", Allergies = "  Penicillin " });

        Assert.NotNull(savedRecord);
        Assert.Equal("O+", savedRecord!.BloodType);
        Assert.Equal("Penicillin", savedRecord.Allergies);
        Assert.Equal(patientId, result.PatientId);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

}
