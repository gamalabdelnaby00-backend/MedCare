using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public sealed class LabOrderRepository(MedCareDbContext context, IHttpContextAccessor accessor) : ILabOrderRepository
{
    private IQueryable<LabOrder> Scoped(IQueryable<LabOrder> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.MedicalVisit.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
    }
    public Task<LabOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.LabOrders).Include(x => x.Results).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LabOrder>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default) =>
        await Scoped(context.LabOrders).Include(x => x.Results)
            .Where(x => x.MedicalVisitId == medicalVisitId)
            .OrderByDescending(x => x.OrderedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(LabOrder labOrder, CancellationToken cancellationToken = default) =>
        await context.LabOrders.AddAsync(labOrder, cancellationToken);
}
