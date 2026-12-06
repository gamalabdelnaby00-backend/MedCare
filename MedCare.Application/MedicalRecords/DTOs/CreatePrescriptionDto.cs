namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class CreatePrescriptionDto
{
    public Guid MedicalVisitId { get; set; }
    public string? Notes { get; set; }
    public List<CreatePrescriptionItemDto> Items { get; set; } = [];
}

public sealed class CreatePrescriptionItemDto
{
    public string MedicationName { get; set; } = string.Empty;
    public string? ActiveIngredient { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}
