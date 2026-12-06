using MedCare.Application.MedicalRecords.DTOs;

namespace MedCare.Application.MedicalRecords.Interfaces;

public interface ILabOrderService
{
    Task<LabOrderDetailsDto> CreateAsync(CreateLabOrderDto dto, CancellationToken cancellationToken = default);
    Task<LabOrderDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrderDetailsDto>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default);
    Task<LabOrderDetailsDto> AddResultAsync(Guid id, AddLabResultDto dto, CancellationToken cancellationToken = default);
    Task<LabOrderDetailsDto> UpdateStatusAsync(Guid id, MedCare.Domain.MedicalRecords.LabOrderStatus status, CancellationToken cancellationToken = default);
}
