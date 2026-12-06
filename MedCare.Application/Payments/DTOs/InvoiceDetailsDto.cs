using MedCare.Domain.Payments;

namespace MedCare.Application.Payments.DTOs;

public sealed class InvoiceDetailsDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime IssueDate { get; set; }
    public IReadOnlyList<PaymentDetailsDto> Payments { get; set; } = [];
}

public sealed class PaymentDetailsDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? TransactionReference { get; set; }
    public decimal RefundedAmount { get; set; }
    public IReadOnlyList<RefundDetailsDto> Refunds { get; set; } = [];
}

public sealed class RefundDetailsDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public RefundStatus Status { get; set; }
    public DateTime RefundDate { get; set; }
    public string? Reason { get; set; }
}
