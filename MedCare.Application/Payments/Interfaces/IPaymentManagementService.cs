using MedCare.Application.Payments.DTOs;

namespace MedCare.Application.Payments.Interfaces;

public interface IPaymentManagementService
{
    Task<InvoiceDetailsDto> CreateInvoiceAsync(CreateInvoiceDto dto, CancellationToken cancellationToken = default);
    Task<InvoiceDetailsDto?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<InvoiceDetailsDto> AddPaymentAsync(CreatePaymentDto dto, CancellationToken cancellationToken = default);
    Task<InvoiceDetailsDto> ConfirmManualPaymentAsync(Guid paymentId, string transactionReference, CancellationToken cancellationToken = default);
    Task<InvoiceDetailsDto> ConfirmRefundAsync(Guid refundId, string transactionReference, CancellationToken cancellationToken = default);
    Task<InvoiceDetailsDto> RefundPaymentAsync(CreateRefundDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceDetailsDto>> GetPatientInvoicesAsync(Guid patientId, CancellationToken cancellationToken = default);
}
