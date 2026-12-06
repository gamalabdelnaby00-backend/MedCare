using MedCare.Application.Notifications.DTOs;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Domain.Notifications;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Notifications;

public sealed class NotificationAudienceService(MedCareDbContext context)
    : INotificationAudienceService
{
    public async Task<int> SendToBranchAsync(
        SendBranchNotificationDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BranchId == Guid.Empty)
            throw new ArgumentException("BranchId is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("Title is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Message is required.", nameof(request));

        var channels = request.Channels.Distinct().ToList();
        if (channels.Count == 0)
            throw new ArgumentException("At least one channel is required.", nameof(request));

        var roleNames = request.RoleNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        IQueryable<UserBranch> query = context.Set<UserBranch>()
            .AsNoTracking()
            .Where(x => x.BranchId == request.BranchId &&
                        x.IsActive && x.User.IsActive && !x.User.IsLocked);

        if (roleNames.Length > 0)
        {
            query = query.Where(x => x.User.UserRoles.Any(ur => roleNames.Contains(ur.Role.Name)));
        }

        var users = await query
            .Select(x => new { x.UserId, x.User.PhoneNumber })
            .Distinct()
            .ToListAsync(cancellationToken);

        var notifications = new List<Notification>(users.Count);
        foreach (var user in users)
        {
            var notification = new Notification
            {
                UserId = user.UserId,
                Title = request.Title.Trim(),
                Message = request.Message.Trim(),
                Type = string.IsNullOrWhiteSpace(request.Type) ? "General" : request.Type.Trim(),
                IsRead = false
            };

            foreach (var channel in channels)
            {
                if (channel == NotificationChannel.InApp)
                {
                    notification.Deliveries.Add(new NotificationDelivery
                    {
                        Channel = channel,
                        Status = NotificationStatus.Sent,
                        SentAt = DateTime.UtcNow
                    });
                }
                else if (channel is NotificationChannel.SMS or NotificationChannel.WhatsApp &&
                         !string.IsNullOrWhiteSpace(user.PhoneNumber))
                {
                    notification.Deliveries.Add(new NotificationDelivery
                    {
                        Channel = channel,
                        Recipient = user.PhoneNumber,
                        Status = NotificationStatus.Pending
                    });
                }
            }

            notifications.Add(notification);
        }

        if (notifications.Count == 0)
            return 0;

        await context.Notifications.AddRangeAsync(notifications, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return notifications.Count;
    }
}
