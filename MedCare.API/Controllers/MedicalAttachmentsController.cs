using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MedicalAttachmentsController(IMedicalAttachmentService service) : ControllerBase
{
    private const long MaxFileSize = 15 * 1024 * 1024;

    [HttpPost("visit/{medicalVisitId:guid}")]
    [Authorize(Policy = "MedicalRecords.Attachments.Manage")]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<ActionResult<MedicalAttachmentDto>> Upload(Guid medicalVisitId, IFormFile file,
        [FromForm] string? description, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("A file is required.");
        if (file.Length > MaxFileSize) return BadRequest("Maximum file size is 15 MB.");
        await using var stream = file.OpenReadStream();
        var result = await service.UploadAsync(medicalVisitId, stream, file.FileName, file.ContentType,
            file.Length, description, cancellationToken);
        return CreatedAtAction(nameof(GetByVisit), new { medicalVisitId }, result);
    }

    [HttpGet("visit/{medicalVisitId:guid}")]
    [Authorize(Policy = "MedicalRecords.Attachments.View")]
    public async Task<ActionResult<IReadOnlyList<MedicalAttachmentDto>>> GetByVisit(Guid medicalVisitId, CancellationToken cancellationToken) =>
        Ok(await service.GetByVisitAsync(medicalVisitId, cancellationToken));

    [HttpGet("{id:guid}/download")]
    [Authorize(Policy = "MedicalRecords.Attachments.View")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await service.GetForDownloadAsync(id, cancellationToken);
        if (file is null) return NotFound();
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "MedicalRecords.Attachments.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
