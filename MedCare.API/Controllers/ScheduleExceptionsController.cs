
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScheduleExceptionsController : ControllerBase
{
    private readonly IScheduleExceptionService _service;

    public ScheduleExceptionsController(IScheduleExceptionService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "Schedules.View")]
    public async Task<IActionResult> GetByDoctorAndBranch([FromQuery] Guid doctorId, [FromQuery] Guid branchId, [FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.GetByDoctorAndBranchAsync(doctorId, branchId, fromDate, toDate, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "Schedules.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateScheduleExceptionDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(nameof(GetByDoctorAndBranch),
                new
                {
                    doctorId = result.DoctorId,
                    branchId = result.BranchId,
                    fromDate = result.ExceptionDate,
                    toDate = result.ExceptionDate
                }, result);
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
}