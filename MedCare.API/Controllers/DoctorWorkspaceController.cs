using MedCare.Application.DoctorWorkspace.DTOs;
using MedCare.Application.DoctorWorkspace.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/doctor-workspace")]
public class DoctorWorkspaceController : ControllerBase
{
    private readonly IDoctorWorkspaceService _workspaceService;

    public DoctorWorkspaceController(IDoctorWorkspaceService workspaceService)
    {
        _workspaceService = workspaceService;
    }

    [Authorize(Policy = "DoctorWorkspace.View")]
    [HttpGet("today")]
    public async Task<ActionResult<DoctorWorkspaceDto>> GetToday(
        [FromQuery] DateOnly? date,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _workspaceService.GetAsync(date, branchId, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            // The signed-in account is not linked to a doctor profile.
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
}
