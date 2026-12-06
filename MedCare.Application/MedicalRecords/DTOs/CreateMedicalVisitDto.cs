namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class CreateMedicalVisitDto
{
    public Guid AppointmentId { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Symptoms { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? FollowUpNotes { get; set; }
    public CreateVitalSignsDto? VitalSigns { get; set; }
    public IReadOnlyList<CreateDiagnosisDto> Diagnoses { get; set; } = [];
}

public sealed class CreateVitalSignsDto
{
    public decimal? Temperature { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? OxygenSaturation { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Height { get; set; }
}

public sealed class CreateDiagnosisDto
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public bool IsPrimary { get; set; }
}
