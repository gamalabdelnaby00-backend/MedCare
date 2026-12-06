namespace MedCare.Application.AuditLogs.DTOs;

public sealed class AuditLogListDto
{
    public Guid Id { get; init; }
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public string Action { get; init; } = string.Empty;
    public string EntityName { get; init; } = string.Empty;
    public Guid? EntityId { get; init; }
    public string? Description { get; init; }
    public string? IpAddress { get; init; }
    public DateTime ActionDate { get; init; }
}
