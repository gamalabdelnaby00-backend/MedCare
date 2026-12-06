using MedCare.Domain.Clinics;
using MedCare.Domain.Common;

namespace MedCare.Domain.FollowUps;

/// <summary>Clinic-wide re-visit policy. When a clinic has no row, the defaults below are used.</summary>
public class FollowUpPolicy : BaseEntity
{
    public Guid ClinicId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int ValidityDays { get; set; } = 7;
    public FollowUpPriceType PriceType { get; set; } = FollowUpPriceType.Free;
    public decimal PriceValue { get; set; }

    public Clinic Clinic { get; set; } = null!;
}
