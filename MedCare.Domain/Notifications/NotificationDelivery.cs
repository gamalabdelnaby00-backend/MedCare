using MedCare.Domain.Common;
namespace MedCare.Domain.Notifications;
public class NotificationDelivery : BaseEntity
{
    public Guid NotificationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public string? Recipient { get; set; }
    public string? ProviderReference { get; set; }
    public string? ErrorMessage { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public Notification Notification { get; set; } = null!;
}
