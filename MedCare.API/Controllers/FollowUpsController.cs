using MedCare.Application.FollowUps.DTOs;
using MedCare.Application.FollowUps.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/followups")]
public class FollowUpsController : ControllerBase
{
    private readonly IFollowUpService _service;

    public FollowUpsController(IFollowUpService service)
    {
        _service = service;
    }

    /// <param name="bucket">overdue | today | upcoming | open (default) | closed | all</param>
    [Authorize(Policy = "FollowUps.View")]
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetList(
        [FromQuery] string? bucket,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? doctorId,
        CancellationToken cancellationToken)
        => Run(() => _service.GetListAsync(bucket, branchId, doctorId, cancellationToken));

    [Authorize(Policy = "FollowUps.View")]
    [HttpGet("patient/{patientId:guid}")]
    public Task<ActionResult<IReadOnlyList<FollowUpDto>>> GetByPatient(Guid patientId, CancellationToken cancellationToken)
        => Run(() => _service.GetByPatientAsync(patientId, cancellationToken));

    [Authorize(Policy = "FollowUps.View")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FollowUpDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Policy = "FollowUps.Create")]
    [HttpPost]
    public Task<ActionResult<FollowUpDto>> Create([FromBody] CreateFollowUpDto dto, CancellationToken cancellationToken)
        => Run(() => _service.CreateAsync(dto, cancellationToken));

    [Authorize(Policy = "FollowUps.Manage")]
    [HttpPut("{id:guid}/complete")]
    public Task<ActionResult<FollowUpDto>> Complete(Guid id, [FromBody] CompleteFollowUpDto dto, CancellationToken cancellationToken)
        => Run(() => _service.CompleteAsync(id, dto, cancellationToken));

    [Authorize(Policy = "FollowUps.Manage")]
    [HttpPut("{id:guid}/cancel")]
    public Task<ActionResult<FollowUpDto>> Cancel(Guid id, [FromBody] CancelFollowUpDto dto, CancellationToken cancellationToken)
        => Run(() => _service.CancelAsync(id, dto, cancellationToken));

    private async Task<ActionResult<T>> Run<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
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
}
