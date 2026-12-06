using MedCare.Application.MedicalRecords.DTOs;

namespace MedCare.Application.MedicalRecords.Interfaces;

public interface IPrescriptionService
{
    Task<PrescriptionDetailsDto> CreateAsync(CreatePrescriptionDto dto, CancellationToken cancellationToken = default);
    Task<PrescriptionDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrescriptionDetailsDto>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default);
}
