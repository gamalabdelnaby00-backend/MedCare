using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Services;

public sealed class MedicalAttachmentService(
    IMedicalAttachmentRepository attachments,
    IMedicalRecordRepository medicalRecords,
    IMedicalFileStorage storage,
    IUnitOfWork unitOfWork) : IMedicalAttachmentService
{
    private const long MaxFileSize = 15 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    public async Task<MedicalAttachmentDto> UploadAsync(Guid medicalVisitId, Stream content, string fileName,
        string contentType, long fileSize, string? description, CancellationToken cancellationToken = default)
    {
        if (medicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit is required.", nameof(medicalVisitId));
        if (content is null || !content.CanRead) throw new ArgumentException("A readable file stream is required.", nameof(content));
        if (fileSize <= 0 || fileSize > MaxFileSize) throw new ArgumentOutOfRangeException(nameof(fileSize), "File size must be between 1 byte and 15 MB.");
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));

        var extension = Path.GetExtension(Path.GetFileName(fileName));
        if (!AllowedTypes.TryGetValue(extension, out var expectedType) || !string.Equals(expectedType, contentType, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only PDF, JPG, PNG and WEBP files with matching content types are allowed.", nameof(contentType));

        var visit = await medicalRecords.GetVisitByIdAsync(medicalVisitId, cancellationToken);
        if (visit is null) throw new KeyNotFoundException("Medical visit was not found.");

        // Buffer with a hard limit so the actual stream size and file signature are verified,
        // rather than trusting the client-provided Content-Type, extension or length.
        await using var verifiedContent = new MemoryStream();
        var buffer = new byte[81920];
        long actualSize = 0;
        int bytesRead;
        while ((bytesRead = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
        {
            actualSize += bytesRead;
            if (actualSize > MaxFileSize)
                throw new ArgumentOutOfRangeException(nameof(content), "The uploaded file exceeds 15 MB.");
            await verifiedContent.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        if (actualSize != fileSize)
            throw new ArgumentException("The uploaded file size does not match the declared file size.", nameof(fileSize));

        var signature = verifiedContent.ToArray();
        if (!HasValidSignature(extension, signature))
            throw new ArgumentException("The file content does not match its declared file type.", nameof(content));

        verifiedContent.Position = 0;
        var storageKey = await storage.SaveAsync(verifiedContent, extension.ToLowerInvariant(), cancellationToken);
        var attachment = new MedicalAttachment
        {
            MedicalVisitId = medicalVisitId,
            FileName = Path.GetFileName(fileName),
            StorageKey = storageKey,
            ContentType = expectedType,
            FileSize = fileSize,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };

        try
        {
            await attachments.AddAsync(attachment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }

        return Map(attachment);
    }

    public async Task<IReadOnlyList<MedicalAttachmentDto>> GetByVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default)
    {
        if (medicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit is required.", nameof(medicalVisitId));
        var visit = await medicalRecords.GetVisitByIdAsync(medicalVisitId, cancellationToken);
        if (visit is null) throw new KeyNotFoundException("Medical visit was not found.");
        var items = await attachments.GetByMedicalVisitAsync(medicalVisitId, cancellationToken);
        return items.Select(Map).ToArray();
    }

    public async Task<MedicalAttachmentDownload?> GetForDownloadAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        if (attachmentId == Guid.Empty) throw new ArgumentException("Attachment id is required.", nameof(attachmentId));
        var attachment = await attachments.GetByIdAsync(attachmentId, cancellationToken);
        if (attachment is null) return null;
        var stream = await storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        return stream is null ? null : new MedicalAttachmentDownload(stream, attachment.FileName, attachment.ContentType);
    }

    public async Task<bool> DeleteAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        if (attachmentId == Guid.Empty) throw new ArgumentException("Attachment id is required.", nameof(attachmentId));
        var attachment = await attachments.GetByIdAsync(attachmentId, cancellationToken);
        if (attachment is null) return false;
        // Persist the soft-delete first. If physical cleanup fails, the file remains an
        // orphan for later cleanup, but the database never points to a deliberately deleted file.
        attachment.IsActive = false;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(attachment.StorageKey, cancellationToken);
        return true;
    }

    private static bool HasValidSignature(string extension, byte[] bytes)
    {
        static bool StartsWith(byte[] source, params byte[] signature) =>
            source.Length >= signature.Length && source.AsSpan(0, signature.Length).SequenceEqual(signature);

        return extension.ToLowerInvariant() switch
        {
            ".pdf" => StartsWith(bytes, 0x25, 0x50, 0x44, 0x46, 0x2D),
            ".jpg" or ".jpeg" => StartsWith(bytes, 0xFF, 0xD8, 0xFF),
            ".png" => StartsWith(bytes, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            ".webp" => bytes.Length >= 12 &&
                StartsWith(bytes, 0x52, 0x49, 0x46, 0x46) &&
                bytes.AsSpan(8, 4).SequenceEqual(new byte[] { 0x57, 0x45, 0x42, 0x50 }),
            _ => false
        };
    }

    private static MedicalAttachmentDto Map(MedicalAttachment item) => new()
    {
        Id = item.Id, MedicalVisitId = item.MedicalVisitId, FileName = item.FileName,
        ContentType = item.ContentType, FileSize = item.FileSize, Description = item.Description, CreatedAt = item.CreatedAt
    };
}
