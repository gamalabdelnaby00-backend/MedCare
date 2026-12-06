using MedCare.Application.Common.Interfaces;
using MedCare.Application.Users.DTOs;
using MedCare.Application.Users.Interfaces;

namespace MedCare.Application.Users.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserPasswordHasher _passwordHasher;
    private readonly IAccessTokenGenerator _tokenGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(IUserRepository userRepository,IUserPasswordHasher passwordHasher,IAccessTokenGenerator tokenGenerator,IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _unitOfWork = unitOfWork;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto dto,CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return null;
        }

        var user = await _userRepository.GetByUserNameAsync(dto.UserName.Trim(),cancellationToken);

        if (user is null || !user.IsActive || user.IsLocked || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return null;
        }

        if (!_passwordHasher.VerifyPassword(user, dto.Password))
        {
            return null;
        }

        var activeRoles = user.UserRoles
            .Where(x => x.Role.IsActive)
            .Select(x => x.Role)
            .ToList();

        var roles = activeRoles
            .Select(x => x.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var permissions = activeRoles
            .SelectMany(x => x.RolePermissions)
            .Where(x => x.Permission.IsActive)
            .Select(x => x.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var tokenResult = _tokenGenerator.GenerateToken(user,roles,permissions);

        user.LastLoginAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResponseDto
        {
            UserId = user.Id,
            UserName = user.UserName,
            FullName = user.FullName,
            DoctorId = user.DoctorId,
            AccessToken = tokenResult.Token,
            ExpiresAt = tokenResult.ExpiresAt,
            Roles = roles,
            Permissions = permissions
        };
    }
}
