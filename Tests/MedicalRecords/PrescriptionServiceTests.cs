using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.MedicalRecords.Services;
using MedCare.Domain.MedicalRecords;
using Moq;

namespace Tests.MedicalRecords;

public class PrescriptionServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreatePrescriptionWithItems()
    {
        var visitId = Guid.NewGuid();
        Prescription? saved = null;
        var prescriptions = new Mock<IPrescriptionRepository>();
        prescriptions.Setup(x => x.AddAsync(It.IsAny<Prescription>(), It.IsAny<CancellationToken>()))
            .Callback<Prescription, CancellationToken>((entity, _) => saved = entity)
            .Returns(Task.CompletedTask);
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalVisit { Id = visitId });
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new PrescriptionService(prescriptions.Object, records.Object, unitOfWork.Object);
        var result = await service.CreateAsync(new CreatePrescriptionDto
        {
            MedicalVisitId = visitId,
            Notes = " Take after food ",
            Items = [new CreatePrescriptionItemDto { MedicationName = " Medicine A " }]
        });

        Assert.NotNull(saved);
        Assert.Equal(visitId, saved!.MedicalVisitId);
        Assert.Equal("Medicine A", saved.Items.Single().MedicationName);
        Assert.Equal("Take after food", result.Notes);
        Assert.Single(result.Items);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectWhenVisitDoesNotExist()
    {
        var visitId = Guid.NewGuid();
        var prescriptions = new Mock<IPrescriptionRepository>();
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MedicalVisit?)null);
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new PrescriptionService(prescriptions.Object, records.Object, unitOfWork.Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(new CreatePrescriptionDto
        {
            MedicalVisitId = visitId,
            Items = [new CreatePrescriptionItemDto { MedicationName = "Medicine A" }]
        }));
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectEmptyMedicationList()
    {
        var service = new PrescriptionService(
            Mock.Of<IPrescriptionRepository>(),
            Mock.Of<IMedicalRecordRepository>(),
            Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(new CreatePrescriptionDto
        {
            MedicalVisitId = Guid.NewGuid(),
            Items = []
        }));
    }
}
