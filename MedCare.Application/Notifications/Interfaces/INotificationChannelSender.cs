using MedCare.Domain.Notifications;

namespace MedCare.Application.Notifications.Interfaces;

public interface INotificationChannelSender
{
    Task<NotificationSendResult> SendAsync(
        NotificationChannel channel,
        string recipient,
        string message,
        CancellationToken cancellationToken = default);
}

public sealed record NotificationSendResult(bool Succeeded, string? ProviderReference = null, string? ErrorMessage = null);
