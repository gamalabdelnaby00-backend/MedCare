using MedCare.Domain.AuditLogs;

namespace MedCare.Application.AuditLogs.Interfaces;

public interface IAuditLogQueryRepository
{
    Task<IReadOnlyList<AuditLog>> SearchAsync(DateTime? fromUtc, DateTime? toUtc, Guid? userId, string? entityName, int page, int pageSize, CancellationToken cancellationToken = default);
}
