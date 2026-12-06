using MedCare.Application.Administration.DTOs;
namespace MedCare.Application.Administration.Interfaces;
public interface IAdministrationService
{
    Task<IReadOnlyList<ManagedUserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<ManagedUserDto> CreateUserAsync(CreateManagedUserDto dto, CancellationToken ct = default);
    Task SetUserStatusAsync(Guid userId, bool isActive, bool isLocked, CancellationToken ct = default);
    Task SetUserDoctorAsync(Guid userId, Guid? doctorId, CancellationToken ct = default);
    Task SetUserBranchesAsync(Guid userId, IReadOnlyCollection<Guid> branchIds, Guid? primaryBranchId, CancellationToken ct = default);
    Task<IReadOnlyList<RoleDetailsDto>> GetRolesAsync(CancellationToken ct = default);
    Task<RoleDetailsDto> CreateRoleAsync(CreateRoleDto dto, CancellationToken ct = default);
    Task<RoleDetailsDto> SetRolePermissionsAsync(Guid roleId, IReadOnlyCollection<Guid> permissionIds, CancellationToken ct = default);
    Task<IReadOnlyList<PermissionItemDto>> GetPermissionsAsync(CancellationToken ct = default);
}
