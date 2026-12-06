using MedCare.Domain.Common;
namespace MedCare.Domain.Payments;

public class Payment : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime? PaidAt { get; set; }
    public string? TransactionReference { get; set; }
    public string? PaymobOrderId { get; set; }
    public string? PaymobTransactionId { get; set; }
    public DateTime? PaymobExpiresAtUtc { get; set; }
    public string? Notes { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public ICollection<PaymentRefund> Refunds { get; set; } = new List<PaymentRefund>();
}
