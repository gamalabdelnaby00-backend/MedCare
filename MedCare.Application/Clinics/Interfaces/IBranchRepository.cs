using MedCare.Domain.Clinics;
namespace MedCare.Application.Clinics.Interfaces;
public interface IBranchRepository
{
    Task<Branch?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Branch>> GetByClinicAsync(Guid clinicId,CancellationToken cancellationToken = default);
    Task AddAsync(Branch branch,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BranchSpecialty>> GetSpecialtiesAsync(Guid branchId,CancellationToken cancellationToken = default);
    Task<Specialty?> GetSpecialtyByIdAsync(Guid specialtyId,CancellationToken cancellationToken = default);
    Task<BranchSpecialty?> GetBranchSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default);
    Task AddSpecialtyAsync(BranchSpecialty branchSpecialty,CancellationToken cancellationToken = default);
    Task<bool> HasDoctorsWithSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default);
}
