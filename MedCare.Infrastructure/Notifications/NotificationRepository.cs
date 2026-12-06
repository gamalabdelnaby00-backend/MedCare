using MedCare.Application.Notifications.Interfaces;
using MedCare.Domain.Notifications;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Notifications;

public sealed class NotificationRepository(MedCareDbContext context) : INotificationRepository
{
    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Notifications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default)
        => await context.Notifications.Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt).Skip(skip).Take(take).ToListAsync(cancellationToken);

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
        => context.Notifications.CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsByRoleAsync(string roleCode, CancellationToken cancellationToken = default)
        => await context.UserRoles.AsNoTracking()
            .Where(x => x.User.IsActive && !x.User.IsLocked && x.Role.IsActive && x.Role.Name == roleCode)
            .Select(x => x.UserId).Distinct().ToListAsync(cancellationToken);

    public Task AddRangeAsync(IReadOnlyCollection<Notification> notifications, CancellationToken cancellationToken = default)
        => context.Notifications.AddRangeAsync(notifications, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);
}
