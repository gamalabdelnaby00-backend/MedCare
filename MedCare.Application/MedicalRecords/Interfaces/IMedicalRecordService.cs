using MedCare.Application.MedicalRecords.DTOs;

namespace MedCare.Application.MedicalRecords.Interfaces;

public interface IMedicalRecordService
{
    Task<MedicalRecordDetailsDto?> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<MedicalRecordDetailsDto> UpdateForPatientAsync(Guid patientId, UpdateMedicalRecordDto dto, CancellationToken cancellationToken = default);
    Task<MedicalVisitListDto> CreateVisitAsync(Guid patientId, CreateMedicalVisitDto dto, CancellationToken cancellationToken = default);
    Task<MedicalVisitListDto?> GetVisitByIdAsync(Guid visitId, CancellationToken cancellationToken = default);
}
