
using MedCare.Application.Services.DTOs;
using MedCare.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClinicServicesController : ControllerBase
{
    private readonly IClinicCatalogService _clinicCatalogService;

    public ClinicServicesController(IClinicCatalogService clinicCatalogService)
    {
        _clinicCatalogService = clinicCatalogService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClinicServiceListDto>>> GetAll(CancellationToken cancellationToken)
    {
        var services = await _clinicCatalogService.GetAllAsync(cancellationToken);

        return Ok(services);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClinicServiceListDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var service = await _clinicCatalogService.GetByIdAsync(id, cancellationToken);

        if (service is null)
            return NotFound(new { message = "Service not found." });

        return Ok(service);
    }

    [HttpPost]
    [Authorize(Policy = "Services.Manage")]
    public async Task<ActionResult<ClinicServiceListDto>> Create([FromBody] CreateClinicServiceDto dto, CancellationToken cancellationToken)
    {
        var service = await _clinicCatalogService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(GetById),
            new { id = service.Id }, service);
    }
}