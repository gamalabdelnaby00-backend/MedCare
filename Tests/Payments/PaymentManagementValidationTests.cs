using MedCare.Application.Common.Interfaces;
using MedCare.Application.Payments.Interfaces;
using MedCare.Application.Payments.Services;
using Moq;
using Xunit;

namespace Tests.Payments;

public sealed class PaymentManagementValidationTests
{
    private static PaymentManagementService CreateService() => new(
        new Mock<IInvoiceRepository>().Object,
        new Mock<IPaymentRepository>().Object,
        new Mock<IPaymentRefundRepository>().Object,
        new Mock<IPaymentAppointmentRepository>().Object,
        new Mock<IUnitOfWork>().Object);

    [Fact]
    public async Task CreateInvoice_ShouldRejectNegativeDiscount()
    {
        var service = CreateService();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CreateInvoiceAsync(new() { AppointmentId = Guid.NewGuid(), DiscountAmount = -1 }));
    }

    [Fact]
    public async Task AddPayment_ShouldRejectNonPositiveAmount()
    {
        var service = CreateService();
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddPaymentAsync(new() { InvoiceId = Guid.NewGuid(), Amount = 0 }));
    }

    [Fact]
    public async Task Refund_ShouldRejectNonPositiveAmount()
    {
        var service = CreateService();
        await Assert.ThrowsAsync<ArgumentException>(() => service.RefundPaymentAsync(new() { PaymentId = Guid.NewGuid(), Amount = -2 }));
    }
}
