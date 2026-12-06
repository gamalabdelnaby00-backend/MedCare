using MedCare.Application.AuditLogs.DTOs;
using MedCare.Application.AuditLogs.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Policy = "AuditLogs.View")]
public sealed class AuditLogsController(IAuditLogQueryService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditLogListDto>>> Search([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] Guid? userId, [FromQuery] string? entityName, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        try { return Ok(await service.SearchAsync(fromUtc, toUtc, userId, entityName, page, pageSize, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
