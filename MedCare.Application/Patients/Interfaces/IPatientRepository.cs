
using MedCare.Application.Patients.DTOs;
using MedCare.Domain.Patients;

namespace MedCare.Application.Patients.Interfaces;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<Patient?> GetByPhoneNumberAsync(string phoneNumber,CancellationToken cancellationToken = default);
    Task<Patient?> GetByPatientNumberAsync(int patientNumber,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Patient>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsByPhoneNumberAsync(string phoneNumber,CancellationToken cancellationToken = default);
    Task AddAsync(Patient patient,CancellationToken cancellationToken = default);
    Task AddToBranchAsync(Guid patientId, Guid branchId, CancellationToken cancellationToken = default);
    Task AddToDefaultBranchAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Patient> Items, int TotalCount)> SearchAsync(PatientSearchDto searchDto,CancellationToken cancellationToken = default);
}
