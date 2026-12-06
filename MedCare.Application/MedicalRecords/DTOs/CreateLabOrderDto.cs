namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class CreateLabOrderDto
{
    public Guid MedicalVisitId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string? TestCode { get; set; }
    public string? Instructions { get; set; }
}
