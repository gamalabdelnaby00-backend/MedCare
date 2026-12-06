using MedCare.Application.Notifications.DTOs;

namespace MedCare.Application.Notifications.Interfaces;

public interface INotificationService
{
    Task SendToUserAsync(Guid userId, string title, string message, string type = "General", CancellationToken cancellationToken = default);
    Task<int> SendToRoleAsync(string roleCode, string title, string message, string type = "General", CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
