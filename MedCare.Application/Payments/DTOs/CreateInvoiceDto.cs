namespace MedCare.Application.Payments.DTOs;

public sealed class CreateInvoiceDto
{
    public Guid AppointmentId { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Notes { get; set; }
}
