namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class MedicalRecordDetailsDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? MedicalHistory { get; set; }
    public string? FamilyMedicalHistory { get; set; }
    public IReadOnlyList<MedicalVisitListDto> Visits { get; set; } = [];
}

public sealed class MedicalVisitListDto
{
    public Guid Id { get; set; }
    public Guid AppointmentId { get; set; }
    public Guid DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public DateTime VisitDate { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Symptoms { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? FollowUpNotes { get; set; }
    public IReadOnlyList<DiagnosisDto> Diagnoses { get; set; } = [];
    public IReadOnlyList<VitalSignsDto> VitalSigns { get; set; } = [];
}

public sealed class DiagnosisDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public bool IsPrimary { get; set; }
}

public sealed class VitalSignsDto
{
    public Guid Id { get; set; }
    public decimal? Temperature { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? OxygenSaturation { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Height { get; set; }
}
