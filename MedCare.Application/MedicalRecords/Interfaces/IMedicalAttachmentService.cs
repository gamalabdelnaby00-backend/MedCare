using MedCare.Application.MedicalRecords.DTOs;

namespace MedCare.Application.MedicalRecords.Interfaces;

public interface IMedicalAttachmentService
{
    Task<MedicalAttachmentDto> UploadAsync(Guid medicalVisitId, Stream content, string fileName,
        string contentType, long fileSize, string? description, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicalAttachmentDto>> GetByVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default);
    Task<MedicalAttachmentDownload?> GetForDownloadAsync(Guid attachmentId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid attachmentId, CancellationToken cancellationToken = default);
}

public sealed record MedicalAttachmentDownload(Stream Content, string FileName, string ContentType);
