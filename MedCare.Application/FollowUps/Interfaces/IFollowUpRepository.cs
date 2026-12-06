using MedCare.Domain.FollowUps;

namespace MedCare.Application.FollowUps.Interfaces;

public sealed record FollowUpVisitContext(Guid VisitId, Guid PatientId, Guid DoctorId, Guid BranchId, Guid ClinicId, DateTime VisitDate);

public sealed class FollowUpQuery
{
    public Guid? BranchId { get; init; }
    public Guid? DoctorId { get; init; }
    public Guid? PatientId { get; init; }
    public IReadOnlyCollection<FollowUpStatus>? Statuses { get; init; }
    public DateOnly? DueFrom { get; init; }
    public DateOnly? DueTo { get; init; }
    /// <summary>True for closed items: newest closure first. Otherwise earliest due date first.</summary>
    public bool NewestClosedFirst { get; init; }
    public int Take { get; init; } = 500;
}

public interface IFollowUpRepository
{
    /// <summary>The visit's patient/doctor/branch, only if the signed-in user may see that branch.</summary>
    Task<FollowUpVisitContext?> GetVisitContextAsync(Guid visitId, CancellationToken cancellationToken = default);
    Task<bool> VisitBelongsToPatientAsync(Guid visitId, Guid patientId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveForVisitAsync(Guid visitId, CancellationToken cancellationToken = default);

    /// <summary>Tracked, branch-scoped, with patient/doctor/branch/visit loaded.</summary>
    Task<FollowUp?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FollowUp>> ListAsync(FollowUpQuery query, CancellationToken cancellationToken = default);
    Task AddAsync(FollowUp followUp, CancellationToken cancellationToken = default);

    Task<FollowUpPolicy?> GetPolicyAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task AddPolicyAsync(FollowUpPolicy policy, CancellationToken cancellationToken = default);
    Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default);
}
