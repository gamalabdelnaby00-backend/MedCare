using MedCare.Application.Users.Interfaces;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MedCareDbContext _context;

    public UserRepository(MedCareDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await _context.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<User?> GetByUserNameAsync(string userName,CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(x => x.UserRoles).ThenInclude(x => x.Role).ThenInclude(x => x.RolePermissions).ThenInclude(x => x.Permission)
            .FirstOrDefaultAsync(x => x.UserName == userName,cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(User user,CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }
}
