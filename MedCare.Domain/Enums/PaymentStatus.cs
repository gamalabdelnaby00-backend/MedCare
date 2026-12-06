namespace MedCare.Domain.Payments;
public enum PaymentStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3,
    PartiallyRefunded = 4,
    Refunded = 5
}
