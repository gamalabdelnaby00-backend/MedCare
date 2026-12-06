using MedCare.Application.Patients.DTOs;

namespace MedCare.Application.Patients.Interfaces;
public interface IPatientService
{
    Task<IReadOnlyList<PatientListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PatientDetailsDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<PatientDetailsDto?> GetByPatientNumberAsync(int patientNumber,CancellationToken cancellationToken = default);
    Task<PatientDetailsDto> CreateAsync(CreatePatientDto dto,CancellationToken cancellationToken = default);
    Task<PatientDetailsDto?> UpdateAsync(Guid id,UpdatePatientDto dto,CancellationToken cancellationToken = default);
    Task<bool> SetActiveStatusAsync(Guid id,bool isActive,CancellationToken cancellationToken = default);
    Task<PatientSearchResultDto> SearchAsync(PatientSearchDto searchDto,CancellationToken cancellationToken = default);
}
