using MedCare.Domain.Common;
using MedCare.Domain.Patients;
namespace MedCare.Domain.MedicalRecords;
public class MedicalRecord : BaseEntity
{
    public Guid PatientId { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? MedicalHistory { get; set; }
    public string? FamilyMedicalHistory { get; set; }
    public Patient Patient { get; set; } = null!;
    public ICollection<MedicalVisit> Visits { get; set; } = new List<MedicalVisit>();
}
