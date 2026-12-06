using MedCare.Domain.Common;

namespace MedCare.Domain.MedicalRecords;
public class LabOrder : BaseEntity
{
    public Guid MedicalVisitId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string? TestCode { get; set; }
    public string? Instructions { get; set; }
    public DateTime OrderedAt { get; set; } = DateTime.UtcNow;
    public LabOrderStatus Status { get; set; } = LabOrderStatus.Pending;
    public MedicalVisit MedicalVisit { get; set; } = null!;
    public ICollection<LabResult> Results { get; set; } = new List<LabResult>();
}