using MedCare.Domain.Payments;

namespace MedCare.Application.Payments.DTOs;

public sealed class CreatePaymentDto
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
}
