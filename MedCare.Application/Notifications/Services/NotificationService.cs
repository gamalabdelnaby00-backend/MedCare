using MedCare.Application.Notifications.DTOs;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Domain.Notifications;

namespace MedCare.Application.Notifications.Services;

public sealed class NotificationService(INotificationRepository repository) : INotificationService
{
    public async Task SendToUserAsync(Guid userId, string title, string message, string type = "General", CancellationToken cancellationToken = default)
    {
        Validate(title, message, type);
        await repository.AddRangeAsync([Create(userId, title, message, type)], cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SendToRoleAsync(string roleCode, string title, string message, string type = "General", CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(roleCode)) throw new ArgumentException("Role code is required.", nameof(roleCode));
        Validate(title, message, type);
        var userIds = await repository.GetActiveUserIdsByRoleAsync(roleCode.Trim(), cancellationToken);
        if (userIds.Count == 0) return 0;
        var notifications = userIds.Distinct().Select(id => Create(id, title, message, type)).ToArray();
        await repository.AddRangeAsync(notifications, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return notifications.Length;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty) throw new ArgumentException("User id is required.", nameof(userId));
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var items = await repository.GetByUserAsync(userId, (page - 1) * pageSize, pageSize, cancellationToken);
        return items.Select(Map).ToArray();
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
        => repository.GetUnreadCountAsync(userId, cancellationToken);

    public async Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        var notification = await repository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.UserId != userId) return false;
        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(cancellationToken);
        }
        return true;
    }

    public async Task<int> MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var items = await repository.GetByUserAsync(userId, 0, 5000, cancellationToken);
        var unread = items.Where(x => !x.IsRead).ToArray();
        foreach (var item in unread) { item.IsRead = true; item.ReadAt = DateTime.UtcNow; }
        if (unread.Length > 0) await repository.SaveChangesAsync(cancellationToken);
        return unread.Length;
    }

    private static Notification Create(Guid userId, string title, string message, string type) => new()
    {
        UserId = userId, Title = title.Trim(), Message = message.Trim(), Type = type.Trim(), SentAt = DateTime.UtcNow
    };

    private static NotificationDto Map(Notification item) => new()
    {
        Id = item.Id, Title = item.Title, Message = item.Message, Type = item.Type,
        IsRead = item.IsRead, CreatedAt = item.CreatedAt, ReadAt = item.ReadAt
    };

    private static void Validate(string title, string message, string type)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 300) throw new ArgumentException("Title is required and must not exceed 300 characters.");
        if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Message is required.");
        if (string.IsNullOrWhiteSpace(type) || type.Trim().Length > 100) throw new ArgumentException("Type is required and must not exceed 100 characters.");
    }
}
