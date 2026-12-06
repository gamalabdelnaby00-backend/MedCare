using MedCare.Application.Users.DTOs;

namespace MedCare.Application.Users.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto dto,CancellationToken cancellationToken = default);
}
