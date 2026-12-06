using MedCare.Domain.FollowUps;

namespace MedCare.Application.FollowUps.DTOs;

public class FollowUpDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int? PatientNumber { get; set; }
    public Guid MedicalVisitId { get; set; }
    public DateTime VisitDate { get; set; }
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly EligibleUntil { get; set; }
    public FollowUpStatus Status { get; set; }
    /// <summary>Open and past its due date.</summary>
    public bool IsOverdue { get; set; }
    public string? Notes { get; set; }
    public string? Result { get; set; }
    public string? CancellationReason { get; set; }
    public FollowUpPriceType PriceType { get; set; }
    public decimal PriceValue { get; set; }
    public Guid? FollowUpAppointmentId { get; set; }
    public Guid? FollowUpVisitId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosedByName { get; set; }
}

public class CreateFollowUpDto
{
    public Guid MedicalVisitId { get; set; }
    public DateOnly DueDate { get; set; }
    public string? Notes { get; set; }
}

public class CompleteFollowUpDto
{
    public string Result { get; set; } = string.Empty;
    /// <summary>Optional: the new medical visit that fulfilled this follow-up (must belong to the same patient).</summary>
    public Guid? FollowUpVisitId { get; set; }
}

public class CancelFollowUpDto
{
    public string Reason { get; set; } = string.Empty;
}

public class FollowUpPolicyDto
{
    public Guid ClinicId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int ValidityDays { get; set; } = 7;
    public FollowUpPriceType PriceType { get; set; } = FollowUpPriceType.Free;
    public decimal PriceValue { get; set; }
}

public class UpdateFollowUpPolicyDto
{
    public bool IsEnabled { get; set; } = true;
    public int ValidityDays { get; set; } = 7;
    public FollowUpPriceType PriceType { get; set; } = FollowUpPriceType.Free;
    public decimal PriceValue { get; set; }
}
