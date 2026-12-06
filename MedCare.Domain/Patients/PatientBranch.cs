namespace MedCare.Domain.Patients;

/// <summary>Associates a shared patient record with a clinic branch.</summary>
public sealed class PatientBranch
{
    public Guid PatientId { get; set; }
    public Guid BranchId { get; set; }
    public DateTime LinkedAtUtc { get; set; } = DateTime.UtcNow;
    public Patient Patient { get; set; } = null!;
    public MedCare.Domain.Clinics.Branch Branch { get; set; } = null!;
}
