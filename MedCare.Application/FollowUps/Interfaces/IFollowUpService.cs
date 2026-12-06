using MedCare.Application.FollowUps.DTOs;

namespace MedCare.Application.FollowUps.Interfaces;

public interface IFollowUpService
{
    Task<FollowUpDto> CreateAsync(CreateFollowUpDto dto, CancellationToken cancellationToken = default);

    /// <param name="bucket">overdue | today | upcoming | open | closed | all</param>
    Task<IReadOnlyList<FollowUpDto>> GetListAsync(string? bucket, Guid? branchId, Guid? doctorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FollowUpDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<FollowUpDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FollowUpDto> CompleteAsync(Guid id, CompleteFollowUpDto dto, CancellationToken cancellationToken = default);
    Task<FollowUpDto> CancelAsync(Guid id, CancelFollowUpDto dto, CancellationToken cancellationToken = default);

    Task<FollowUpPolicyDto> GetPolicyAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<FollowUpPolicyDto> UpdatePolicyAsync(Guid clinicId, UpdateFollowUpPolicyDto dto, CancellationToken cancellationToken = default);
}
