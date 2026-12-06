using System.Security.Claims;
using MedCare.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace MedCare.Infrastructure.Security;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId =>
        Guid.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    public string? UserName => User?.FindFirst(ClaimTypes.Name)?.Value;

    public Guid? DoctorId =>
        Guid.TryParse(User?.FindFirst("doctor_id")?.Value, out var id) ? id : null;
}
