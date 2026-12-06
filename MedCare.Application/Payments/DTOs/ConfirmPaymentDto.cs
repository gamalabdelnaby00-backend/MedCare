namespace MedCare.Application.Payments.DTOs;

public sealed class ConfirmPaymentDto
{
    public Guid PaymentId { get; set; }
    public string TransactionReference { get; set; } = string.Empty;
}
