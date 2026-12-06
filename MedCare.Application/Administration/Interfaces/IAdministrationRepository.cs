using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using MedCare.Domain.Users;
namespace MedCare.Application.Administration.Interfaces;
public interface IAdministrationRepository
{
    Task<bool> UserNameExistsAsync(string userName, CancellationToken ct);
    Task<User?> GetUserAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken ct);
    Task AddUserAsync(User user, CancellationToken ct);
    Task<Doctor?> GetDoctorAsync(Guid id, CancellationToken ct);
    Task<bool> DoctorLinkedToAnotherUserAsync(Guid doctorId, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<Branch>> GetActiveBranchesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<bool> RolesExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Role>> GetRolesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken ct);
    Task<Role?> GetRoleAsync(Guid id, CancellationToken ct);
    Task<bool> RoleNameExistsAsync(string name, CancellationToken ct);
    Task AddRoleAsync(Role role, CancellationToken ct);
    Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken ct);
    Task<bool> PermissionsExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}
