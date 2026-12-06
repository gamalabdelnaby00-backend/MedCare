using MedCare.Application.AuditLogs.DTOs;

namespace MedCare.Application.AuditLogs.Interfaces;

public interface IAuditLogQueryService
{
    Task<IReadOnlyList<AuditLogListDto>> SearchAsync(DateTime? fromUtc, DateTime? toUtc, Guid? userId, string? entityName, int page, int pageSize, CancellationToken cancellationToken = default);
}
