using MedCare.Domain.Payments;
namespace MedCare.Application.Payments.Interfaces;
public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetByInvoiceAsync(Guid invoiceId,CancellationToken cancellationToken = default);
    Task AddAsync(Payment payment,CancellationToken cancellationToken = default);
    Task<bool> TransactionReferenceExistsAsync(string reference, Guid exceptPaymentId, CancellationToken cancellationToken = default);
}
