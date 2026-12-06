using MedCare.Application.Clinics.Structure.DTOs;
using MedCare.Application.Clinics.Structure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

/// <summary>Departments and specialties of the clinic (the source of the specialty list used for doctors and branches).</summary>
[ApiController]
[Route("api")]
public class ClinicStructureController : ControllerBase
{
    private readonly IClinicStructureService _service;

    public ClinicStructureController(IClinicStructureService service)
    {
        _service = service;
    }

    // Reading the lists needs only a signed-in user: the names are not sensitive and the doctor form depends on them.
    [Authorize]
    [HttpGet("departments/clinic/{clinicId:guid}")]
    public async Task<ActionResult<IReadOnlyList<ClinicDepartmentDto>>> GetDepartments(Guid clinicId, CancellationToken cancellationToken)
        => await Run(() => _service.GetDepartmentsAsync(clinicId, cancellationToken));

    [Authorize]
    [HttpGet("specialties/clinic/{clinicId:guid}")]
    public async Task<ActionResult<IReadOnlyList<ClinicSpecialtyDto>>> GetSpecialties(Guid clinicId, CancellationToken cancellationToken)
        => await Run(() => _service.GetSpecialtiesAsync(clinicId, cancellationToken));

    [Authorize(Policy = "Specialties.Manage")]
    [HttpPost("departments")]
    public async Task<ActionResult<ClinicDepartmentDto>> CreateDepartment([FromBody] CreateDepartmentDto dto, CancellationToken cancellationToken)
        => await Run(() => _service.CreateDepartmentAsync(dto, cancellationToken));

    [Authorize(Policy = "Specialties.Manage")]
    [HttpPost("specialties/defaults")]
    public async Task<ActionResult<SeedDefaultsResultDto>> SeedDefaults([FromBody] SeedDefaultsRequestDto dto, CancellationToken cancellationToken)
        => await Run(() => _service.SeedDefaultsAsync(dto.ClinicId, cancellationToken));

    [Authorize(Policy = "Specialties.Manage")]
    [HttpPut("departments/{id:guid}/status")]
    public async Task<ActionResult<ClinicDepartmentDto>> SetDepartmentStatus(Guid id, [FromBody] SetActiveStatusDto dto, CancellationToken cancellationToken)
        => await Run(() => _service.SetDepartmentActiveAsync(id, dto.IsActive, cancellationToken));

    [Authorize(Policy = "Specialties.Manage")]
    [HttpPost("specialties")]
    public async Task<ActionResult<ClinicSpecialtyDto>> CreateSpecialty([FromBody] CreateSpecialtyDto dto, CancellationToken cancellationToken)
        => await Run(() => _service.CreateSpecialtyAsync(dto, cancellationToken));

    [Authorize(Policy = "Specialties.Manage")]
    [HttpPut("specialties/{id:guid}/status")]
    public async Task<ActionResult<ClinicSpecialtyDto>> SetSpecialtyStatus(Guid id, [FromBody] SetActiveStatusDto dto, CancellationToken cancellationToken)
        => await Run(() => _service.SetSpecialtyActiveAsync(id, dto.IsActive, cancellationToken));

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
