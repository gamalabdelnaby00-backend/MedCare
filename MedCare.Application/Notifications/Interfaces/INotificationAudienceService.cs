using MedCare.Application.Notifications.DTOs;

namespace MedCare.Application.Notifications.Interfaces;

public interface INotificationAudienceService
{
    Task<int> SendToBranchAsync(
        SendBranchNotificationDto request,
        CancellationToken cancellationToken = default);
}
