namespace MedCare.Application.Notifications.Interfaces;

public interface IBranchNotificationRecipientRepository
{
    Task<IReadOnlyList<Guid>> GetUserIdsAsync(
        Guid branchId,
        IEnumerable<string>? roleNames = null,
        CancellationToken cancellationToken = default);
}
