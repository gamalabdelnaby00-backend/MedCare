using MedCare.Domain.Common;
namespace MedCare.Domain.Payments;
public class PaymentRefund : BaseEntity
{
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public string? TransactionReference { get; set; }
    public DateTime RefundDate { get; set; } = DateTime.UtcNow;
    public RefundStatus Status { get; set; } = RefundStatus.Pending;
    public Payment Payment { get; set; } = null!;
}
