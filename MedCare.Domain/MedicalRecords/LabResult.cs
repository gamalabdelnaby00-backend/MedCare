using MedCare.Domain.Common;
namespace MedCare.Domain.MedicalRecords;
public class LabResult : BaseEntity
{
    public Guid LabOrderId { get; set; }
    public string ResultValue { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public string? ReferenceRange { get; set; }
    public string? Notes { get; set; }
    public DateTime ResultDate { get; set; } = DateTime.UtcNow;
    public LabOrder LabOrder { get; set; } = null!;
}
