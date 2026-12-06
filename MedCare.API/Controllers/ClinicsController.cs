
using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClinicsController : ControllerBase
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClinicListDto>>> GetAll(CancellationToken cancellationToken)
    {
        var clinics = await _clinicService.GetAllAsync(cancellationToken);

        return Ok(clinics);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClinicListDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var clinic = await _clinicService.GetByIdAsync(id, cancellationToken);

        if (clinic is null)
            return NotFound(new
            {
                message = "Clinic not found."
            });

        return Ok(clinic);
    }

    [Authorize(Policy = "Clinics.Create")]
    [HttpPost]
    public async Task<ActionResult<ClinicListDto>> Create([FromBody] CreateClinicDto dto, CancellationToken cancellationToken)
    {
        var clinic = await _clinicService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = clinic.Id }, clinic);
    }
}
