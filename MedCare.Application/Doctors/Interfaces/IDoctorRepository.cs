using MedCare.Domain.Doctors;
namespace MedCare.Application.Doctors.Interfaces;

public interface IDoctorRepository
{
    Task<Doctor?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Doctor>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Doctor>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<bool> SpecialtyExistsAsync(Guid specialtyId, CancellationToken cancellationToken = default);
    Task AddAsync(Doctor doctor,CancellationToken cancellationToken = default);
}
