
using MedCare.Application.Services.DTOs;
using MedCare.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BranchServicesController : ControllerBase
{
    private readonly IBranchServiceCatalog _branchServiceCatalog;

    public BranchServicesController(IBranchServiceCatalog branchServiceCatalog)
    {
        _branchServiceCatalog = branchServiceCatalog;
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _branchServiceCatalog.GetByIdAsync(id, cancellationToken);

        if (result is null)
            return NotFound();

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("branch/{branchId:guid}")]
    public async Task<IActionResult> GetByBranch(Guid branchId, CancellationToken cancellationToken)
    {
        var result = await _branchServiceCatalog.GetByBranchAsync(branchId, cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "Services.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateBranchServiceDto dto, CancellationToken cancellationToken)
    {
        var result = await _branchServiceCatalog.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(GetById),
            new { id = result.Id }, result);
    }
}