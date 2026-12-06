using MedCare.Domain.Common;
using MedCare.Domain.Users;
namespace MedCare.Domain.AuditLogs;
public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? Description { get; set; }
    public string? IpAddress { get; set; }
    public DateTime ActionDate { get; set; } = DateTime.UtcNow;
    public User? User { get; set; }
}
