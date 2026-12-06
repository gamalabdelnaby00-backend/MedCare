using MedCare.Domain.Clinics;
using MedCare.Domain.Common;
using MedCare.Domain.Doctors;
using MedCare.Domain.MedicalRecords;
using MedCare.Domain.Patients;

namespace MedCare.Domain.FollowUps;

/// <summary>
/// A follow-up requested by the doctor during a medical visit. It records who must come back, when, until when the
/// follow-up price applies, how it ended, and (later) which appointment/visit fulfilled it.
/// </summary>
public class FollowUp : BaseEntity
{
    public Guid PatientId { get; set; }
    public Guid MedicalVisitId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }

    /// <summary>Date the doctor wants to see the patient again.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>Last day the follow-up price applies (visit date + policy validity at the time of creation).</summary>
    public DateOnly EligibleUntil { get; set; }

    public FollowUpStatus Status { get; set; } = FollowUpStatus.Open;

    public string? Notes { get; set; }
    public string? Result { get; set; }
    public string? CancellationReason { get; set; }

    // Snapshot of the policy when the follow-up was created, so the price reason can be reviewed later.
    public FollowUpPriceType PriceType { get; set; } = FollowUpPriceType.Free;
    public decimal PriceValue { get; set; }

    public Guid? FollowUpAppointmentId { get; set; }
    public Guid? FollowUpVisitId { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? ClosedAt { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public string? ClosedByName { get; set; }

    public Patient Patient { get; set; } = null!;
    public MedicalVisit MedicalVisit { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
