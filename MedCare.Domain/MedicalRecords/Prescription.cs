using MedCare.Domain.Common;
namespace MedCare.Domain.MedicalRecords;
public class Prescription : BaseEntity
{
    public Guid MedicalVisitId { get; set; }
    public DateTime PrescriptionDate { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public MedicalVisit MedicalVisit { get; set; } = null!;
    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}
