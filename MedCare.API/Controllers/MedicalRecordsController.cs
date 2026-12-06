using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MedicalRecordsController(IMedicalRecordService medicalRecordService) : ControllerBase
{
    [HttpGet("patient/{patientId:guid}")]
    [Authorize(Policy = "MedicalRecords.View")]
    public async Task<ActionResult<MedicalRecordDetailsDto>> GetByPatient(Guid patientId, CancellationToken cancellationToken)
    {
        var record = await medicalRecordService.GetByPatientIdAsync(patientId, cancellationToken);
        return record is null ? NotFound() : Ok(record);
    }

    [HttpPut("patient/{patientId:guid}")]
    [Authorize(Policy = "MedicalRecords.Manage")]
    public async Task<ActionResult<MedicalRecordDetailsDto>> UpdateMedicalHistory(Guid patientId, [FromBody] UpdateMedicalRecordDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var record = await medicalRecordService.UpdateForPatientAsync(patientId, dto, cancellationToken);
            return Ok(record);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("patient/{patientId:guid}/visits")]
    [Authorize(Policy = "MedicalVisits.Create")]
    public async Task<ActionResult<MedicalVisitListDto>> CreateVisit(Guid patientId, [FromBody] CreateMedicalVisitDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var visit = await medicalRecordService.CreateVisitAsync(patientId, dto, cancellationToken);
            return CreatedAtAction(nameof(GetVisitById), new { visitId = visit.Id }, visit);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("visits/{visitId:guid}")]
    [Authorize(Policy = "MedicalRecords.View")]
    public async Task<ActionResult<MedicalVisitListDto>> GetVisitById(Guid visitId, CancellationToken cancellationToken)
    {
        var visit = await medicalRecordService.GetVisitByIdAsync(visitId, cancellationToken);
        return visit is null ? NotFound() : Ok(visit);
    }
}
