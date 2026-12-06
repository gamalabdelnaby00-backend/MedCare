using MedCare.Application.AuditLogs.Interfaces;
using MedCare.Domain.AuditLogs;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public sealed class AuditLogQueryRepository(MedCareDbContext context) : IAuditLogQueryRepository
{
    public async Task<IReadOnlyList<AuditLog>> SearchAsync(DateTime? fromUtc, DateTime? toUtc, Guid? userId, string? entityName, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = context.AuditLogs.AsNoTracking().Include(x => x.User).AsQueryable();
        if (fromUtc.HasValue) query = query.Where(x => x.ActionDate >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(x => x.ActionDate <= toUtc.Value);
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        if (!string.IsNullOrWhiteSpace(entityName)) query = query.Where(x => x.EntityName == entityName);
        return await query.OrderByDescending(x => x.ActionDate).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
    }
}
