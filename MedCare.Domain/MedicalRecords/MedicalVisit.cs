using MedCare.Domain.Appointments;
using MedCare.Domain.Common;
using MedCare.Domain.Doctors;

namespace MedCare.Domain.MedicalRecords;

public class MedicalVisit : BaseEntity
{
    public Guid MedicalRecordId { get; set; }
    public Guid AppointmentId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime VisitDate { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Symptoms { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? FollowUpNotes { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public ICollection<Diagnosis> Diagnoses { get; set; } = new List<Diagnosis>();
    public ICollection<VitalSigns> VitalSigns { get; set; } = new List<VitalSigns>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public ICollection<MedicalAttachment> Attachments { get; set; } = new List<MedicalAttachment>();
    public ICollection<LabOrder> LabOrders { get; set; } = new List<LabOrder>();
}