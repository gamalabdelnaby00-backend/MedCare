using MedCare.Domain.Users;
namespace MedCare.Application.Users.Interfaces;
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<User?> GetByUserNameAsync(string userName,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(User user,CancellationToken cancellationToken = default);
}
