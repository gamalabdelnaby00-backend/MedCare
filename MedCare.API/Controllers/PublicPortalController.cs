using MedCare.Application.PublicPortal.DTOs;
using MedCare.Application.PublicPortal.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MedCare.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public")]
public sealed class PublicPortalController(IPublicPortalService publicPortalService) : ControllerBase
{
    [HttpGet("clinic")]
    [ProducesResponseType<PublicClinicProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicClinicProfileDto>> GetClinic(CancellationToken cancellationToken)
    {
        var profile = await publicPortalService.GetClinicProfileAsync(cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("availability")]
    [ProducesResponseType<IReadOnlyList<PublicTimeSlotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicTimeSlotDto>>> GetAvailability(
        [FromQuery] Guid branchId,
        [FromQuery] Guid doctorId,
        [FromQuery] Guid branchServiceId,
        [FromQuery] DateOnly date,
        CancellationToken cancellationToken)
    {
        try
        {
            var slots = await publicPortalService.GetAvailableSlotsAsync(
                branchId, doctorId, branchServiceId, date, cancellationToken);
            return Ok(slots);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [EnableRateLimiting("PublicBookings")]
    [HttpPost("bookings")]
    [ProducesResponseType<PublicBookingResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublicBookingResponseDto>> CreateBooking(
        [FromBody] PublicBookingRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var booking = await publicPortalService.CreateBookingAsync(request, cancellationToken);
            return Created($"api/appointments/{booking.AppointmentId}", booking);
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
