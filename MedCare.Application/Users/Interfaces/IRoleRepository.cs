using MedCare.Domain.Users;
namespace MedCare.Application.Users.Interfaces;
public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<Role?> GetByNameAsync(string name,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);
}
