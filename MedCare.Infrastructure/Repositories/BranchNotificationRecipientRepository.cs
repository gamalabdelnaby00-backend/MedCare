
using MedCare.Application.Notifications.Interfaces;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public class BranchNotificationRecipientRepository(
    MedCareDbContext context)
    : IBranchNotificationRecipientRepository
{
    public async Task<IReadOnlyList<Guid>> GetUserIdsAsync(
        Guid branchId,
        IEnumerable<string>? roleNames = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<UserBranch> query = context
            .Set<UserBranch>()
            .AsNoTracking()
            .Where(x => x.BranchId == branchId && x.IsActive && !x.User.IsLocked);

        var roles = roleNames?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct()
            .ToArray();

        if (roles is { Length: > 0 })
        {
            query = query.Where(x =>
                x.User.UserRoles.Any(ur =>
                    roles.Contains(ur.Role.Name)));
        }

        return await query
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
