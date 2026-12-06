using MedCare.Domain.Payments;

namespace MedCare.Application.Payments.DTOs;

public sealed class StartOnlinePaymentDto
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
}

public sealed class OnlinePaymentCheckoutDto
{
    public Guid PaymentId { get; set; }
    public string CheckoutUrl { get; set; } = string.Empty;
    public string ProviderOrderId { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
}

public sealed class ConfirmManualPaymentDto
{
    public string TransactionReference { get; set; } = string.Empty;
}
