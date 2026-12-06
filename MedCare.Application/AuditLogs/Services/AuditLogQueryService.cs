using MedCare.Application.AuditLogs.DTOs;
using MedCare.Application.AuditLogs.Interfaces;

namespace MedCare.Application.AuditLogs.Services;

public sealed class AuditLogQueryService(IAuditLogQueryRepository repository) : IAuditLogQueryService
{
    public async Task<IReadOnlyList<AuditLogListDto>> SearchAsync(DateTime? fromUtc, DateTime? toUtc, Guid? userId, string? entityName, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (fromUtc.HasValue && toUtc.HasValue && fromUtc > toUtc) throw new ArgumentException("From date must be before or equal to To date.");
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(pageSize));
        var rows = await repository.SearchAsync(fromUtc, toUtc, userId, entityName?.Trim(), page, pageSize, cancellationToken);
        return rows.Select(x => new AuditLogListDto
        {
            Id = x.Id, UserId = x.UserId, UserName = x.User?.UserName,
            Action = x.Action, EntityName = x.EntityName, EntityId = x.EntityId,
            Description = x.Description, IpAddress = x.IpAddress, ActionDate = x.ActionDate
        }).ToArray();
    }
}
