using MedCare.Domain.Payments;

namespace MedCare.Application.Payments.Interfaces;
public interface IPaymentRefundRepository
{
    Task<PaymentRefund?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentRefund>> GetByPaymentAsync(Guid paymentId,CancellationToken cancellationToken = default);
    Task AddAsync(PaymentRefund paymentRefund,CancellationToken cancellationToken = default);
    Task<bool> TransactionReferenceExistsAsync(string reference, Guid exceptRefundId, CancellationToken cancellationToken = default);
}