using MedCare.Application.Administration.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace MedCare.Infrastructure.Repositories;
public sealed class AdministrationRepository(MedCareDbContext context) : IAdministrationRepository
{
    public Task<bool> UserNameExistsAsync(string userName, CancellationToken ct) => context.Users.AnyAsync(x => x.UserName == userName, ct);
    public Task<User?> GetUserAsync(Guid id, CancellationToken ct) => context.Users.Include(x=>x.UserRoles).ThenInclude(x=>x.Role).Include(x=>x.Doctor).Include(x=>x.UserBranches).ThenInclude(x=>x.Branch).FirstOrDefaultAsync(x=>x.Id==id,ct);
    public async Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken ct) => await context.Users.AsNoTracking().Include(x=>x.UserRoles).ThenInclude(x=>x.Role).Include(x=>x.Doctor).Include(x=>x.UserBranches).ThenInclude(x=>x.Branch).OrderBy(x=>x.FullName).ToListAsync(ct);
    public Task AddUserAsync(User user, CancellationToken ct) => context.Users.AddAsync(user,ct).AsTask();
    public Task<Doctor?> GetDoctorAsync(Guid id, CancellationToken ct) => context.Doctors.FirstOrDefaultAsync(x=>x.Id==id,ct);
    public Task<bool> DoctorLinkedToAnotherUserAsync(Guid doctorId, Guid userId, CancellationToken ct) => context.Users.AnyAsync(x=>x.DoctorId==doctorId && x.Id!=userId,ct);
    public async Task<IReadOnlyList<Branch>> GetActiveBranchesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => await context.Branches.Where(x=>ids.Contains(x.Id) && x.IsActive).ToListAsync(ct);
    public async Task<bool> RolesExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => await context.Roles.CountAsync(x=>ids.Contains(x.Id) && x.IsActive,ct)==ids.Count;
    public async Task<IReadOnlyList<Role>> GetRolesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => await context.Roles.Where(x=>ids.Contains(x.Id) && x.IsActive).ToListAsync(ct);
    public async Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken ct) => await context.Roles.AsNoTracking().Include(x=>x.RolePermissions).ThenInclude(x=>x.Permission).OrderBy(x=>x.Name).ToListAsync(ct);
    public Task<Role?> GetRoleAsync(Guid id, CancellationToken ct) => context.Roles.Include(x=>x.RolePermissions).ThenInclude(x=>x.Permission).FirstOrDefaultAsync(x=>x.Id==id,ct);
    public Task<bool> RoleNameExistsAsync(string name, CancellationToken ct) => context.Roles.AnyAsync(x=>x.Name==name,ct);
    public Task AddRoleAsync(Role role, CancellationToken ct) => context.Roles.AddAsync(role,ct).AsTask();
    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken ct) => await context.Permissions.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Module).ThenBy(x=>x.Name).ToListAsync(ct);
    public async Task<bool> PermissionsExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => await context.Permissions.CountAsync(x=>ids.Contains(x.Id) && x.IsActive,ct)==ids.Count;
}
