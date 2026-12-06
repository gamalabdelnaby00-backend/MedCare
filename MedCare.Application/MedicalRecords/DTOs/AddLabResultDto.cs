namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class AddLabResultDto
{
    public string ResultValue { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public string? ReferenceRange { get; set; }
    public string? Notes { get; set; }
}
