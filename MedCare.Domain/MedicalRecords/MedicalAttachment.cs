using MedCare.Domain.Common;
namespace MedCare.Domain.MedicalRecords;
public class MedicalAttachment : BaseEntity
{
    public Guid MedicalVisitId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string? Description { get; set; }
    public MedicalVisit MedicalVisit { get; set; } = null!;
}
