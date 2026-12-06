
using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var branch = await _branchService.GetByIdAsync(
            id, cancellationToken);

        if (branch is null)
            return NotFound(new { message = "Branch not found." });

        return Ok(branch);
    }

    [AllowAnonymous]
    [HttpGet("clinic/{clinicId:guid}")]
    public async Task<IActionResult> GetByClinic(
        Guid clinicId,
        CancellationToken cancellationToken)
    {
        var branches = await _branchService.GetByClinicAsync(
            clinicId, cancellationToken);

        return Ok(branches);
    }

    [Authorize(Policy = "Branches.Update")]
    [HttpPost("{branchId:guid}/specialties/{specialtyId:guid}")]
    public async Task<IActionResult> AddSpecialty(Guid branchId,Guid specialtyId,CancellationToken cancellationToken)
    {
        var specialty = await _branchService.AddSpecialtyAsync(branchId,specialtyId,cancellationToken);
        return Ok(specialty);
    }

    [Authorize(Policy = "Branches.Update")]
    [HttpPut("{branchId:guid}/specialties/{specialtyId:guid}/status")]
    public async Task<IActionResult> SetSpecialtyActive(Guid branchId,Guid specialtyId,[FromBody] SetBranchSpecialtyStatusDto dto,CancellationToken cancellationToken)
    {
        var specialty = await _branchService.SetSpecialtyActiveAsync(branchId,specialtyId,dto.IsActive,cancellationToken);
        return Ok(specialty);
    }

    [Authorize(Policy = "Branches.Create")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateBranchDto dto,
        CancellationToken cancellationToken)
    {
        var branch = await _branchService.CreateAsync(
            dto, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = branch.Id },
            branch);
    }
}
