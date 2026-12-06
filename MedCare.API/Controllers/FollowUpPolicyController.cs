using MedCare.Application.FollowUps.DTOs;
using MedCare.Application.FollowUps.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

/// <summary>The clinic's re-visit (follow-up) policy: enabled, validity in days, and the follow-up price rule.</summary>
[ApiController]
[Route("api/clinics/{clinicId:guid}/follow-up-policy")]
public class FollowUpPolicyController : ControllerBase
{
    private readonly IFollowUpService _service;

    public FollowUpPolicyController(IFollowUpService service)
    {
        _service = service;
    }

    // Any signed-in user may read it (the follow-up form shows the validity); only settings managers change it.
    [Authorize]
    [HttpGet]
    public async Task<ActionResult<FollowUpPolicyDto>> Get(Guid clinicId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPolicyAsync(clinicId, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Settings.Manage")]
    [HttpPut]
    public async Task<ActionResult<FollowUpPolicyDto>> Update(Guid clinicId, [FromBody] UpdateFollowUpPolicyDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.UpdatePolicyAsync(clinicId, dto, cancellationToken)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
