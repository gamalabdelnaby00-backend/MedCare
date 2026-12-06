using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class LabOrderDetailsDto
{
    public Guid Id { get; set; }
    public Guid MedicalVisitId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string? TestCode { get; set; }
    public string? Instructions { get; set; }
    public DateTime OrderedAt { get; set; }
    public LabOrderStatus Status { get; set; }
    public IReadOnlyList<LabResultDetailsDto> Results { get; set; } = [];
}

public sealed class LabResultDetailsDto
{
    public Guid Id { get; set; }
    public string ResultValue { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public string? ReferenceRange { get; set; }
    public string? Notes { get; set; }
    public DateTime ResultDate { get; set; }
}
