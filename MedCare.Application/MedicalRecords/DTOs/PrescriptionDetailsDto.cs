namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class PrescriptionDetailsDto
{
    public Guid Id { get; set; }
    public Guid MedicalVisitId { get; set; }
    public DateTime PrescriptionDate { get; set; }
    public string? Notes { get; set; }
    public IReadOnlyList<PrescriptionItemDetailsDto> Items { get; set; } = [];
}

public sealed class PrescriptionItemDetailsDto
{
    public Guid Id { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string? ActiveIngredient { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}
