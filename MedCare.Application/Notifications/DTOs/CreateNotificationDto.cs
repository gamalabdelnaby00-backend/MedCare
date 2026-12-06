namespace MedCare.Application.Notifications.DTOs;

public sealed class CreateNotificationDto
{
    public Guid? UserId { get; init; }
    public string? RoleCode { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Type { get; init; } = "General";
}
