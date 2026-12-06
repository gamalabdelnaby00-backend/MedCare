
using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [Authorize(Policy = "Appointments.View")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentResponseDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            return NotFound();

        return Ok(appointment);
    }

    [Authorize(Policy = "Appointments.View")]
    [HttpGet("branch/{branchId:guid}")]
    public async Task<ActionResult<IReadOnlyList<AppointmentResponseDto>>> GetByDate(
        Guid branchId,
        [FromQuery] DateTime date,
        CancellationToken cancellationToken)
    {
        var appointments = await _appointmentService.GetByDateAsync(
            branchId, date, cancellationToken);

        return Ok(appointments);
    }

    [Authorize(Policy = "Appointments.View")]
    [HttpGet("patient/{patientId:guid}")]
    public async Task<ActionResult<IReadOnlyList<AppointmentResponseDto>>> GetByPatient(
        Guid patientId,
        CancellationToken cancellationToken)
    {
        var appointments = await _appointmentService.GetByPatientAsync(
            patientId, cancellationToken);

        return Ok(appointments);
    }

    [Authorize(Policy = "Appointments.Create")]
    [HttpPost]
    public async Task<ActionResult<AppointmentResponseDto>> Create(
        [FromBody] CreateAppointmentDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = appointment.Id },
                appointment);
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

    [Authorize(Policy = "Appointments.Confirm")]
    [HttpPut("{id:guid}/confirm")]
    public async Task<ActionResult<AppointmentResponseDto>> Confirm(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.ConfirmAsync(id, cancellationToken);
            return Ok(appointment);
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

    [Authorize(Policy = "Appointments.CheckIn")]
    [HttpPut("{id:guid}/check-in")]
    public async Task<ActionResult<AppointmentResponseDto>> CheckIn(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.CheckInAsync(id, cancellationToken);
            return Ok(appointment);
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

    [Authorize(Policy = "Appointments.Complete")]
    [HttpPut("{id:guid}/complete")]
    public async Task<ActionResult<AppointmentResponseDto>> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.CompleteAsync(id, cancellationToken);
            return Ok(appointment);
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

    [Authorize(Policy = "Appointments.Cancel")]
    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<AppointmentResponseDto>> Cancel(
        Guid id,
        [FromBody] CancelAppointmentDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.CancelAsync(id, dto, cancellationToken);
            return Ok(appointment);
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

    [Authorize(Policy = "Appointments.Reject")]
    [HttpPut("{id:guid}/reject")]
    public async Task<ActionResult<AppointmentResponseDto>> Reject(
        Guid id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] RejectAppointmentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            // A body with a reason is the normal path; an empty body keeps the legacy behaviour.
            var appointment = string.IsNullOrWhiteSpace(dto?.Reason)
                ? await _appointmentService.RejectAsync(id, cancellationToken)
                : await _appointmentService.RejectWithReasonAsync(id, dto!, cancellationToken);
            return Ok(appointment);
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

    [Authorize(Policy = "Appointments.NoShow")]
    [HttpPut("{id:guid}/no-show")]
    public async Task<ActionResult<AppointmentResponseDto>> MarkNoShow(Guid id,CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await _appointmentService.MarkNoShowAsync(id, cancellationToken);
            return Ok(appointment);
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
    [Authorize(Policy = "Appointments.Reschedule")]
    [HttpPut("{id:guid}/reschedule")]
    public async Task<ActionResult<AppointmentResponseDto>> Reschedule(
        Guid id,
        [FromBody] RescheduleAppointmentDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _appointmentService.RescheduleAsync(id, dto, cancellationToken));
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

    [Authorize(Policy = "Appointments.Start")]
    [HttpPut("{id:guid}/start")]
    public async Task<ActionResult<AppointmentResponseDto>> Start(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _appointmentService.StartAsync(id, cancellationToken));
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

    [Authorize(Policy = "Appointments.View")]
    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IReadOnlyList<AppointmentStatusHistoryDto>>> GetHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _appointmentService.GetHistoryAsync(id, cancellationToken));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
