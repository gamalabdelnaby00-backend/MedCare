using MedCare.Domain.Appointments;
using MedCare.Domain.Common;
using MedCare.Domain.Patients;
namespace MedCare.Domain.Payments;
public class Invoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid AppointmentId { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public string? Notes { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
