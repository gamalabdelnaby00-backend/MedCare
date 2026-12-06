namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class MedicalAttachmentDto
{
    public Guid Id { get; init; }
    public Guid MedicalVisitId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
}
