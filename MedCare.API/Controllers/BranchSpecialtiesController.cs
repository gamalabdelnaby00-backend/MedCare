using MedCare.Application.Clinics.BranchSpecialties.DTOs;
using MedCare.Application.Clinics.BranchSpecialties.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/branches/{branchId:guid}/specialties")]
public class BranchSpecialtiesController : ControllerBase
{
    private readonly IBranchSpecialtyService _service;
    public BranchSpecialtiesController(IBranchSpecialtyService service) => _service = service;

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BranchSpecialtyDto>>> Get(Guid branchId, CancellationToken cancellationToken) =>
        Ok(await _service.GetByBranchAsync(branchId, cancellationToken));

    [HttpPut]
    [Authorize(Policy = "Branches.Update")]
    public async Task<ActionResult<IReadOnlyList<BranchSpecialtyDto>>> Set(Guid branchId, [FromBody] SetBranchSpecialtiesDto dto, CancellationToken cancellationToken) =>
        Ok(await _service.SetForBranchAsync(branchId, dto, cancellationToken));
}
