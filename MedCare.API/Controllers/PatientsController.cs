
using MedCare.Application.Patients.DTOs;
using MedCare.Application.Patients.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpGet]
    [Authorize(Policy = "Patients.View")]
    public async Task<ActionResult<IReadOnlyList<PatientListDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var patients = await _patientService.GetAllAsync(cancellationToken);

        return Ok(patients);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Patients.View")]
    public async Task<ActionResult<PatientDetailsDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetByIdAsync(id, cancellationToken);

        if (patient is null)
            return NotFound();

        return Ok(patient);
    }

    [HttpGet("number/{patientNumber:int}")]
    [Authorize(Policy = "Patients.View")]
    public async Task<ActionResult<PatientDetailsDto>> GetByPatientNumber(
        int patientNumber,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetByPatientNumberAsync(
            patientNumber, cancellationToken);

        if (patient is null)
            return NotFound();

        return Ok(patient);
    }

    [HttpPost]
    [Authorize(Policy = "Patients.Create")]
    public async Task<ActionResult<PatientDetailsDto>> Create(
        [FromBody] CreatePatientDto dto,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = patient.Id },
            patient);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Patients.Update")]
    public async Task<ActionResult<PatientDetailsDto>> Update(
        Guid id,
        [FromBody] UpdatePatientDto dto,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.UpdateAsync(
            id, dto, cancellationToken);

        if (patient is null)
            return NotFound();

        return Ok(patient);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = "Patients.Update")]
    public async Task<IActionResult> SetActiveStatus(
        Guid id,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken)
    {
        var updated = await _patientService.SetActiveStatusAsync(
            id, isActive, cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpGet("search")]
    [Authorize(Policy = "Patients.View")]
    public async Task<ActionResult<PatientSearchResultDto>> Search(
        [FromQuery] PatientSearchDto searchDto,
        CancellationToken cancellationToken)
    {
        var result = await _patientService.SearchAsync(
            searchDto, cancellationToken);

        return Ok(result);
    }
}
