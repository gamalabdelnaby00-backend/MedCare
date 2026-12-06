using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Interfaces;
public interface ILabOrderRepository
{
    Task<LabOrder?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrder>> GetByMedicalVisitAsync(Guid medicalVisitId,CancellationToken cancellationToken = default);
    Task AddAsync(LabOrder labOrder,CancellationToken cancellationToken = default);
}