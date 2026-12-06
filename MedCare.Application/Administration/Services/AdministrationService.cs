using MedCare.Application.Administration.DTOs;
using MedCare.Application.Administration.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Users.Interfaces;
using MedCare.Domain.Users;
namespace MedCare.Application.Administration.Services;
public sealed class AdministrationService(IAdministrationRepository repository, IUserPasswordHasher passwordHasher, IUnitOfWork unitOfWork) : IAdministrationService
{
    public async Task<IReadOnlyList<ManagedUserDto>> GetUsersAsync(CancellationToken ct = default) =>
        (await repository.GetUsersAsync(ct)).Select(MapUser).ToList();

    public async Task<ManagedUserDto> CreateUserAsync(CreateManagedUserDto dto, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var userName = dto.UserName.Trim();
        var fullName = dto.FullName.Trim();
        if (userName.Length is < 3 or > 100) throw new ArgumentException("Username must contain 3 to 100 characters.");
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 250) throw new ArgumentException("Full name is required and must not exceed 250 characters.");
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8) throw new ArgumentException("Password must contain at least 8 characters.");
        if (await repository.UserNameExistsAsync(userName, ct)) throw new InvalidOperationException("Username already exists.");
        var roleIds = dto.RoleIds.Distinct().ToArray();
        if (roleIds.Any(x => x == Guid.Empty) || (roleIds.Length > 0 && !await repository.RolesExistAsync(roleIds, ct))) throw new ArgumentException("One or more roles were not found.");
        var user = new User { UserName = userName, FullName = fullName, Email = Clean(dto.Email), PhoneNumber = Clean(dto.PhoneNumber), IsActive = true, IsLocked = false };
        user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);
        var roles = roleIds.Length == 0 ? [] : await repository.GetRolesByIdsAsync(roleIds, ct);
        foreach (var role in roles) user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, User = user, Role = role });
        await repository.AddUserAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return MapUser(user);
    }

    public async Task SetUserStatusAsync(Guid userId, bool isActive, bool isLocked, CancellationToken ct = default)
    {
        if (userId == Guid.Empty) throw new ArgumentException("User id is required.");
        var user = await repository.GetUserAsync(userId, ct) ?? throw new KeyNotFoundException("User was not found.");
        user.IsActive = isActive; user.IsLocked = isLocked; user.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetUserDoctorAsync(Guid userId, Guid? doctorId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty) throw new ArgumentException("User id is required.");
        var user = await repository.GetUserAsync(userId, ct) ?? throw new KeyNotFoundException("User was not found.");

        if (doctorId is null)
        {
            user.DoctorId = null;
            user.Doctor = null;
        }
        else
        {
            if (doctorId == Guid.Empty) throw new ArgumentException("Doctor id is invalid.");
            var doctor = await repository.GetDoctorAsync(doctorId.Value, ct) ?? throw new KeyNotFoundException("Doctor was not found.");
            if (!doctor.IsActive) throw new InvalidOperationException("Doctor is inactive.");
            if (await repository.DoctorLinkedToAnotherUserAsync(doctor.Id, user.Id, ct))
                throw new InvalidOperationException("This doctor is already linked to another user account.");

            user.DoctorId = doctor.Id;
            user.Doctor = doctor;
        }

        user.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SetUserBranchesAsync(Guid userId, IReadOnlyCollection<Guid> branchIds, Guid? primaryBranchId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty) throw new ArgumentException("User id is required.");
        ArgumentNullException.ThrowIfNull(branchIds);
        var user = await repository.GetUserAsync(userId, ct) ?? throw new KeyNotFoundException("User was not found.");

        var ids = branchIds.Distinct().ToArray();
        if (ids.Any(x => x == Guid.Empty)) throw new ArgumentException("Branch id is invalid.");
        if (ids.Length > 0)
        {
            var branches = await repository.GetActiveBranchesByIdsAsync(ids, ct);
            if (branches.Count != ids.Length) throw new ArgumentException("One or more branches were not found or are inactive.");
        }

        var primary = primaryBranchId is Guid p && ids.Contains(p) ? p : ids.Cast<Guid?>().FirstOrDefault();

        // Assignments are switched on/off rather than deleted, so the history of access stays in the table.
        foreach (var existing in user.UserBranches)
        {
            var keep = ids.Contains(existing.BranchId);
            existing.IsActive = keep;
            existing.IsPrimary = keep && existing.BranchId == primary;
        }

        foreach (var branchId in ids.Where(id => user.UserBranches.All(x => x.BranchId != id)))
        {
            user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branchId, IsActive = true, IsPrimary = branchId == primary });
        }

        user.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RoleDetailsDto>> GetRolesAsync(CancellationToken ct = default) => (await repository.GetRolesAsync(ct)).Select(MapRole).ToList();

    public async Task<RoleDetailsDto> CreateRoleAsync(CreateRoleDto dto, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) throw new ArgumentException("Role name is required and must not exceed 100 characters.");
        if (await repository.RoleNameExistsAsync(name, ct)) throw new InvalidOperationException("Role name already exists.");
        var role = new Role { Name = name, Description = Clean(dto.Description), IsActive = true };
        await repository.AddRoleAsync(role, ct); await unitOfWork.SaveChangesAsync(ct);
        return MapRole(role);
    }

    public async Task<RoleDetailsDto> SetRolePermissionsAsync(Guid roleId, IReadOnlyCollection<Guid> permissionIds, CancellationToken ct = default)
    {
        if (roleId == Guid.Empty) throw new ArgumentException("Role id is required.");
        var role = await repository.GetRoleAsync(roleId, ct) ?? throw new KeyNotFoundException("Role was not found.");
        var ids = permissionIds.Distinct().ToArray();
        if (ids.Any(x => x == Guid.Empty) || (ids.Length > 0 && !await repository.PermissionsExistAsync(ids, ct))) throw new ArgumentException("One or more permissions were not found.");
        role.RolePermissions.Clear();
        foreach (var id in ids) role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = id, Role = role });
        role.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
        return MapRole(role);
    }

    public async Task<IReadOnlyList<PermissionItemDto>> GetPermissionsAsync(CancellationToken ct = default) => (await repository.GetPermissionsAsync(ct)).Select(MapPermission).ToList();
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ManagedUserDto MapUser(User x) => new() { Id=x.Id, UserName=x.UserName, FullName=x.FullName, Email=x.Email, PhoneNumber=x.PhoneNumber, IsActive=x.IsActive, IsLocked=x.IsLocked, Roles=x.UserRoles.Where(r=>r.Role is not null && r.Role.IsActive).Select(r=>r.Role.Name).Distinct().ToList(), DoctorId=x.DoctorId, DoctorName=x.Doctor?.FullName, BranchIds=x.UserBranches.Where(b=>b.IsActive).Select(b=>b.BranchId).ToList(), Branches=x.UserBranches.Where(b=>b.IsActive && b.Branch is not null).Select(b=>b.Branch.Name).OrderBy(n=>n).ToList() };
    private static RoleDetailsDto MapRole(Role x) => new() { Id=x.Id, Name=x.Name, Description=x.Description, IsActive=x.IsActive, Permissions=x.RolePermissions.Where(p=>p.Permission is not null && p.Permission.IsActive).Select(p=>MapPermission(p.Permission)).ToList() };
    private static PermissionItemDto MapPermission(Permission x) => new() { Id=x.Id, Code=x.Code, Name=x.Name, Module=x.Module };
}
