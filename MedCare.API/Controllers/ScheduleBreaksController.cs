
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScheduleBreaksController : ControllerBase
{
    private readonly IScheduleBreakService _scheduleBreakService;

    public ScheduleBreaksController(IScheduleBreakService scheduleBreakService)
    {
        _scheduleBreakService = scheduleBreakService;
    }

    [HttpGet("schedule-day/{scheduleDayId:guid}")]
    [Authorize(Policy = "Schedules.View")]
    public async Task<IActionResult> GetByScheduleDay(Guid scheduleDayId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleBreakService.GetByScheduleDayAsync(scheduleDayId, cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "Schedules.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateScheduleBreakDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleBreakService.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(nameof(GetByScheduleDay),
                new { scheduleDayId = result.ScheduleDayId }, result);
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
