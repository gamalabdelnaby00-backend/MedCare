using MedCare.Domain.Common;
namespace MedCare.Domain.Notifications;
public class NotificationTemplate : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "ar";
    public string Subject { get; set; } = string.Empty;
    public string MessageBody { get; set; } = string.Empty;
}
