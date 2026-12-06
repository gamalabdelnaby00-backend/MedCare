namespace MedCare.Application.Payments.DTOs;

public sealed class CreateRefundDto
{
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public string? TransactionReference { get; set; }
}
