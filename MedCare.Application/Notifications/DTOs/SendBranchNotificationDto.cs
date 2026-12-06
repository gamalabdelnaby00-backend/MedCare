using MedCare.Domain.Notifications;

namespace MedCare.Application.Notifications.DTOs;

public sealed class SendBranchNotificationDto
{
    public Guid BranchId { get; set; }
    public List<string> RoleNames { get; set; } = [];
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "General";
    public List<NotificationChannel> Channels { get; set; } = [NotificationChannel.InApp];
}
