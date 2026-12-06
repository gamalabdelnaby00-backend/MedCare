using MedCare.Domain.Common;
namespace MedCare.Domain.MedicalRecords;
public class Diagnosis : BaseEntity
{
    public Guid MedicalVisitId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public bool IsPrimary { get; set; }
    public MedicalVisit MedicalVisit { get; set; } = null!;
}
