using MedCare.Application.Users.DTOs;
using MedCare.Application.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto,CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(dto,cancellationToken);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "اسم المستخدم أو كلمة المرور غير صحيحة."
            });
        }

        return Ok(result);
    }
}
