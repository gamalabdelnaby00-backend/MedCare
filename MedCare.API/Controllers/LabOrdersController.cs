using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "MedicalRecords.LabOrders.Manage")]
public sealed class LabOrdersController(ILabOrderService labOrderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<LabOrderDetailsDto>> Create(CreateLabOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await labOrderService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LabOrderDetailsDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await labOrderService.GetByIdAsync(id, cancellationToken);
            return result is null ? NotFound(new { message = "Lab order was not found." }) : Ok(result);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("visit/{medicalVisitId:guid}")]
    public async Task<ActionResult<IReadOnlyList<LabOrderDetailsDto>>> GetByVisit(Guid medicalVisitId, CancellationToken cancellationToken)
    {
        try { return Ok(await labOrderService.GetByMedicalVisitAsync(medicalVisitId, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpPost("{id:guid}/results")]
    public async Task<ActionResult<LabOrderDetailsDto>> AddResult(Guid id, AddLabResultDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await labOrderService.AddResultAsync(id, dto, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<LabOrderDetailsDto>> UpdateStatus(Guid id, UpdateLabOrderStatusDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await labOrderService.UpdateStatusAsync(id, dto.Status, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}
