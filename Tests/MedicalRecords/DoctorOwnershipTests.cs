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

namespace Tests.MedicalRecords;

/// <summary>A doctor-linked account may write medical data only for its own appointments and visits.</summary>
public class DoctorOwnershipTests
{
    private readonly Guid _ownDoctorId = Guid.NewGuid();
    private readonly Guid _otherDoctorId = Guid.NewGuid();

    private Mock<ICurrentUserService> CurrentUser(Guid? doctorId)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.SetupGet(x => x.DoctorId).Returns(doctorId);
        return mock;
    }

    private static Mock<IUnitOfWork> UnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return mock;
    }

    // ---------- visits ----------

    private MedicalRecordService ArrangeVisitService(Guid appointmentDoctorId, Guid? signedInDoctor, out Guid patientId, out Guid appointmentId, out Mock<IUnitOfWork> unitOfWork)
    {
        var pId = Guid.NewGuid();
        var aId = Guid.NewGuid();
        patientId = pId;
        appointmentId = aId;

        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetByPatientIdAsync(pId, It.IsAny<CancellationToken>())).ReturnsAsync((MedicalRecord?)null);
        records.Setup(x => x.AddMedicalRecordAsync(It.IsAny<MedicalRecord>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        records.Setup(x => x.AddMedicalVisitAsync(It.IsAny<MedicalVisit>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var patients = new Mock<IPatientRepository>();
        patients.Setup(x => x.GetByIdAsync(pId, It.IsAny<CancellationToken>())).ReturnsAsync(new Patient { Id = pId, FullName = "Patient", IsActive = true });
        var appointments = new Mock<IAppointmentRepository>();
        appointments.Setup(x => x.GetByIdAsync(aId, It.IsAny<CancellationToken>())).ReturnsAsync(new Appointment
        {
            Id = aId,
            PatientId = pId,
            DoctorId = appointmentDoctorId,
            Doctor = new Doctor { Id = appointmentDoctorId, FullName = "Doctor" },
            Status = AppointmentStatus.InProgress,
            IsActive = true
        });
        unitOfWork = UnitOfWork();

        return new MedicalRecordService(records.Object, patients.Object, appointments.Object, unitOfWork.Object, CurrentUser(signedInDoctor).Object);
    }

    [Fact]
    public async Task CreateVisitAsync_OtherDoctorsAppointment_IsRejected()
    {
        var service = ArrangeVisitService(_otherDoctorId, _ownDoctorId, out var patientId, out var appointmentId, out var unitOfWork);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId }));

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateVisitAsync_OwnAppointment_IsAllowedForInProgressAppointments()
    {
        var service = ArrangeVisitService(_ownDoctorId, _ownDoctorId, out var patientId, out var appointmentId, out var unitOfWork);

        var result = await service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId, ChiefComplaint = "Cough" });

        Assert.Equal(_ownDoctorId, result.DoctorId);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateVisitAsync_AccountWithoutDoctor_IsNotRestricted()
    {
        var service = ArrangeVisitService(_otherDoctorId, null, out var patientId, out var appointmentId, out _);

        var result = await service.CreateVisitAsync(patientId, new CreateMedicalVisitDto { AppointmentId = appointmentId });

        Assert.Equal(_otherDoctorId, result.DoctorId);
    }

    // ---------- prescriptions ----------

    private PrescriptionService ArrangePrescriptionService(Guid visitDoctorId, Guid? signedInDoctor, Guid visitId, out Mock<IUnitOfWork> unitOfWork)
    {
        var prescriptions = new Mock<IPrescriptionRepository>();
        prescriptions.Setup(x => x.AddAsync(It.IsAny<Prescription>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>())).ReturnsAsync(new MedicalVisit { Id = visitId, DoctorId = visitDoctorId });
        unitOfWork = UnitOfWork();
        return new PrescriptionService(prescriptions.Object, records.Object, unitOfWork.Object, CurrentUser(signedInDoctor).Object);
    }

    private static CreatePrescriptionDto Prescription(Guid visitId) => new()
    {
        MedicalVisitId = visitId,
        Items = [new CreatePrescriptionItemDto { MedicationName = "Medicine A" }]
    };

    [Fact]
    public async Task PrescriptionCreate_OtherDoctorsVisit_IsRejected()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangePrescriptionService(_otherDoctorId, _ownDoctorId, visitId, out var unitOfWork);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(Prescription(visitId)));

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PrescriptionCreate_OwnVisit_IsAllowed()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangePrescriptionService(_ownDoctorId, _ownDoctorId, visitId, out var unitOfWork);

        await service.CreateAsync(Prescription(visitId));

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PrescriptionCreate_AccountWithoutDoctor_IsNotRestricted()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangePrescriptionService(_otherDoctorId, null, visitId, out var unitOfWork);

        await service.CreateAsync(Prescription(visitId));

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---------- lab orders ----------

    private LabOrderService ArrangeLabService(Guid visitDoctorId, Guid? signedInDoctor, Guid visitId, out Mock<IUnitOfWork> unitOfWork)
    {
        var orders = new Mock<ILabOrderRepository>();
        orders.Setup(x => x.AddAsync(It.IsAny<LabOrder>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>())).ReturnsAsync(new MedicalVisit { Id = visitId, DoctorId = visitDoctorId });
        unitOfWork = UnitOfWork();
        return new LabOrderService(orders.Object, records.Object, unitOfWork.Object, CurrentUser(signedInDoctor).Object);
    }

    [Fact]
    public async Task LabOrderCreate_OtherDoctorsVisit_IsRejected()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangeLabService(_otherDoctorId, _ownDoctorId, visitId, out var unitOfWork);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new CreateLabOrderDto { MedicalVisitId = visitId, TestName = "CBC" }));

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LabOrderCreate_OwnVisit_IsAllowed()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangeLabService(_ownDoctorId, _ownDoctorId, visitId, out var unitOfWork);

        await service.CreateAsync(new CreateLabOrderDto { MedicalVisitId = visitId, TestName = "CBC" });

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LabOrderCreate_AccountWithoutDoctor_IsNotRestricted()
    {
        var visitId = Guid.NewGuid();
        var service = ArrangeLabService(_otherDoctorId, null, visitId, out var unitOfWork);

        await service.CreateAsync(new CreateLabOrderDto { MedicalVisitId = visitId, TestName = "CBC" });

        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
