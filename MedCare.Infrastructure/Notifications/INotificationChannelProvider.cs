using MedCare.Domain.Notifications;

namespace MedCare.Infrastructure.Notifications;

public interface INotificationChannelProvider
{
    Task<NotificationProviderResult> SendAsync(
        NotificationChannel channel,
        string recipient,
        string title,
        string message,
        CancellationToken cancellationToken);
}

public sealed record NotificationProviderResult(
    bool Success,
    string? ProviderReference,
    string? ErrorMessage);
