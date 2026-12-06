
using MedCare.Application.Doctors.DTOs;
using MedCare.Application.Doctors.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DoctorListDto>>> GetAll(CancellationToken cancellationToken)
    {
        var doctors = await _doctorService.GetAllAsync(cancellationToken);

        return Ok(doctors);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DoctorListDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var doctor = await _doctorService.GetByIdAsync(id, cancellationToken);

        if (doctor is null)
            return NotFound(new { message = "Doctor not found." });

        return Ok(doctor);
    }

    [AllowAnonymous]
    [HttpGet("branch/{branchId:guid}")]
    public async Task<ActionResult<IReadOnlyList<DoctorListDto>>> GetByBranch(Guid branchId, CancellationToken cancellationToken)
    {
        var doctors = await _doctorService.GetByBranchAsync(branchId, cancellationToken);

        return Ok(doctors);
    }



    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Doctors.Update")]
    public async Task<ActionResult<DoctorListDto>> Update(
        Guid id,
        [FromBody] UpdateDoctorDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _doctorService.UpdateAsync(id, dto, cancellationToken));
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

    [HttpPost]
    [Authorize(Policy = "Doctors.Create")]
    public async Task<ActionResult<DoctorListDto>> Create([FromBody] CreateDoctorDto dto, CancellationToken cancellationToken)
    {
        var doctor = await _doctorService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = doctor.Id }, doctor);
    }
}
