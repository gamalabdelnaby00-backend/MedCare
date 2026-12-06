using MedCare.Application.Queues.DTOs;
using MedCare.Application.Queues.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QueuesController : ControllerBase
{
    private readonly IQueueService _queueService;

    public QueuesController(IQueueService queueService)
    {
        _queueService = queueService;
    }

    [Authorize(Policy = "Queues.View")]
    [HttpGet("branch/{branchId:guid}")]
    public async Task<ActionResult<IReadOnlyList<QueueTicketDto>>> GetByBranchAndDate(
        Guid branchId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var queueDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        return Ok(await _queueService.GetByBranchAndDateAsync(branchId, queueDate, cancellationToken));
    }

    [Authorize(Policy = "Queues.Manage")]
    [HttpPut("{id:guid}/call")]
    public Task<ActionResult<QueueTicketDto>> Call(Guid id, CancellationToken cancellationToken)
        => Run(() => _queueService.CallAsync(id, cancellationToken));

    [Authorize(Policy = "Queues.Manage")]
    [HttpPut("{id:guid}/start")]
    public Task<ActionResult<QueueTicketDto>> Start(Guid id, CancellationToken cancellationToken)
        => Run(() => _queueService.StartAsync(id, cancellationToken));

    [Authorize(Policy = "Queues.Manage")]
    [HttpPut("{id:guid}/complete")]
    public Task<ActionResult<QueueTicketDto>> Complete(Guid id, CancellationToken cancellationToken)
        => Run(() => _queueService.CompleteAsync(id, cancellationToken));

    [Authorize(Policy = "Queues.Manage")]
    [HttpPut("{id:guid}/skip")]
    public Task<ActionResult<QueueTicketDto>> Skip(Guid id, CancellationToken cancellationToken)
        => Run(() => _queueService.SkipAsync(id, cancellationToken));

    [Authorize(Policy = "Queues.Manage")]
    [HttpPut("{id:guid}/requeue")]
    public Task<ActionResult<QueueTicketDto>> Requeue(Guid id, CancellationToken cancellationToken)
        => Run(() => _queueService.RequeueAsync(id, cancellationToken));

    private async Task<ActionResult<QueueTicketDto>> Run(Func<Task<QueueTicketDto>> action)
    {
        try
        {
            return Ok(await action());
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
