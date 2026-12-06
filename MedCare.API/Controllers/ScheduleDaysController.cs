
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScheduleDaysController : ControllerBase
{
    private readonly IScheduleDayService _scheduleDayService;
    private readonly IScheduleAvailabilityService _scheduleAvailabilityService;

    public ScheduleDaysController(IScheduleDayService scheduleDayService, IScheduleAvailabilityService scheduleAvailabilityService)
    {
        _scheduleDayService = scheduleDayService;
        _scheduleAvailabilityService = scheduleAvailabilityService;
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Schedules.View")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var schedule = await _scheduleDayService.GetByIdAsync(id, cancellationToken);

        if (schedule is null)
            return NotFound(new { message = "Schedule not found." });

        return Ok(schedule);
    }

    [HttpGet("branch/{branchId:guid}")]
    [Authorize(Policy = "Schedules.View")]
    public async Task<IActionResult> GetByBranch(Guid branchId, CancellationToken cancellationToken)
    {
        var schedules = await _scheduleDayService.GetByBranchAsync(branchId, cancellationToken);

        return Ok(schedules);
    }

    [HttpPost]
    [Authorize(Policy = "Schedules.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateScheduleDayDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var schedule = await _scheduleDayService.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(nameof(GetById),
                new { id = schedule.Id }, schedule);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots(Guid doctorId, Guid branchId, DateOnly date, CancellationToken cancellationToken)
    {
        try
        {
            var slots = await _scheduleAvailabilityService.GetAvailableSlotsAsync(doctorId, branchId, date, cancellationToken);
            return Ok(slots);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
