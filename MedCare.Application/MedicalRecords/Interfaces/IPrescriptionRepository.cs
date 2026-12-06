using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Interfaces;

public interface IPrescriptionRepository
{
    Task<Prescription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Prescription>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default);
    Task AddAsync(Prescription prescription, CancellationToken cancellationToken = default);
}
