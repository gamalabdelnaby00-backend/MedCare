using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Interfaces;
public interface IMedicalAttachmentRepository
{
    Task<MedicalAttachment?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicalAttachment>> GetByMedicalVisitAsync(Guid medicalVisitId,CancellationToken cancellationToken = default);
    Task AddAsync(MedicalAttachment attachment,CancellationToken cancellationToken = default);
}