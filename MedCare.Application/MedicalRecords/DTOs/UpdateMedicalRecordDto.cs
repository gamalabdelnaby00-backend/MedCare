namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class UpdateMedicalRecordDto
{
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? MedicalHistory { get; set; }
    public string? FamilyMedicalHistory { get; set; }
}
