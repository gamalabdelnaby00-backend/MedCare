
using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.Interfaces;

public interface IClinicRepository
{
    Task<Clinic?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Clinic>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Clinic clinic,CancellationToken cancellationToken = default);
}
