using MedCare.Application.Settings.DTOs;
using MedCare.Application.Settings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/clinics/{clinicId:guid}/settings")]
[Authorize(Policy = "Settings.Manage")]
public sealed class ClinicSettingsController(IClinicSettingsService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ClinicSettingsDto>> Get(Guid clinicId, CancellationToken cancellationToken)
    {
        var result = await service.GetByClinicIdAsync(clinicId, cancellationToken);
        return result is null ? NotFound(new { message = "Clinic settings were not found." }) : Ok(result);
    }

    [HttpPut]
    public async Task<ActionResult<ClinicSettingsDto>> Update(Guid clinicId, UpdateClinicSettingsDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await service.UpdateAsync(clinicId, dto, cancellationToken)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
