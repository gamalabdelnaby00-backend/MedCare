using MedCare.Domain.Users;
namespace MedCare.Application.Users.Interfaces;
public interface IPermissionRepository
{
    Task<Permission?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<Permission?> GetByCodeAsync(string code,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Permission>> GetAllAsync(CancellationToken cancellationToken = default);
}
