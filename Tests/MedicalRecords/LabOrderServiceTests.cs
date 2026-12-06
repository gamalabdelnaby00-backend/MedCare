using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.MedicalRecords.Services;
using MedCare.Domain.MedicalRecords;
using Moq;

namespace Tests.MedicalRecords;

public class LabOrderServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreatePendingOrderForExistingVisit()
    {
        var visitId = Guid.NewGuid();
        LabOrder? saved = null;
        var orders = new Mock<ILabOrderRepository>();
        orders.Setup(x => x.AddAsync(It.IsAny<LabOrder>(), It.IsAny<CancellationToken>()))
            .Callback<LabOrder, CancellationToken>((order, _) => saved = order)
            .Returns(Task.CompletedTask);
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalVisit { Id = visitId });
        var unit = new Mock<IUnitOfWork>();
        unit.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new LabOrderService(orders.Object, records.Object, unit.Object);

        var result = await service.CreateAsync(new CreateLabOrderDto { MedicalVisitId = visitId, TestName = " CBC ", TestCode = " CBC01 " });

        Assert.NotNull(saved);
        Assert.Equal("CBC", saved!.TestName);
        Assert.Equal("CBC01", saved.TestCode);
        Assert.Equal(LabOrderStatus.Pending, result.Status);
        unit.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectMissingVisit()
    {
        var visitId = Guid.NewGuid();
        var records = new Mock<IMedicalRecordRepository>();
        records.Setup(x => x.GetVisitByIdAsync(visitId, It.IsAny<CancellationToken>())).ReturnsAsync((MedicalVisit?)null);
        var unit = new Mock<IUnitOfWork>();
        var service = new LabOrderService(Mock.Of<ILabOrderRepository>(), records.Object, unit.Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(new CreateLabOrderDto { MedicalVisitId = visitId, TestName = "CBC" }));
        unit.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddResultAsync_ShouldMovePendingOrderToInProgress()
    {
        var order = new LabOrder { Id = Guid.NewGuid(), TestName = "CBC", Status = LabOrderStatus.Pending };
        var orders = new Mock<ILabOrderRepository>();
        orders.Setup(x => x.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        var unit = new Mock<IUnitOfWork>();
        unit.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new LabOrderService(orders.Object, Mock.Of<IMedicalRecordRepository>(), unit.Object);

        var result = await service.AddResultAsync(order.Id, new AddLabResultDto { ResultValue = "Normal" });

        Assert.Single(order.Results);
        Assert.Equal(LabOrderStatus.InProgress, result.Status);
        Assert.Equal("Normal", result.Results.Single().ResultValue);
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldNotCompleteOrderWithoutResults()
    {
        var order = new LabOrder { Id = Guid.NewGuid(), TestName = "X-Ray", Status = LabOrderStatus.InProgress };
        var orders = new Mock<ILabOrderRepository>();
        orders.Setup(x => x.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        var service = new LabOrderService(orders.Object, Mock.Of<IMedicalRecordRepository>(), Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateStatusAsync(order.Id, LabOrderStatus.Completed));
    }

    [Fact]
    public async Task AddResultAsync_ShouldRejectCancelledOrder()
    {
        var order = new LabOrder { Id = Guid.NewGuid(), TestName = "MRI", Status = LabOrderStatus.Cancelled };
        var orders = new Mock<ILabOrderRepository>();
        orders.Setup(x => x.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        var service = new LabOrderService(orders.Object, Mock.Of<IMedicalRecordRepository>(), Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddResultAsync(order.Id, new AddLabResultDto { ResultValue = "Result" }));
    }
}
