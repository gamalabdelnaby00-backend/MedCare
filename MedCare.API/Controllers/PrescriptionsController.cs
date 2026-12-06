using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "MedicalRecords.Prescriptions.Manage")]
public sealed class PrescriptionsController(IPrescriptionService prescriptionService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PrescriptionDetailsDto>> Create([FromBody] CreatePrescriptionDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await prescriptionService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PrescriptionDetailsDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await prescriptionService.GetByIdAsync(id, cancellationToken);
        return result is null ? NotFound(new { message = "Prescription was not found." }) : Ok(result);
    }

    [HttpGet("visit/{medicalVisitId:guid}")]
    public async Task<ActionResult<IReadOnlyList<PrescriptionDetailsDto>>> GetByMedicalVisit(Guid medicalVisitId, CancellationToken cancellationToken)
    {
        try { return Ok(await prescriptionService.GetByMedicalVisitAsync(medicalVisitId, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}
