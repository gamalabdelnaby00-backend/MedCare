using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public sealed class PrescriptionRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IPrescriptionRepository
{
    private IQueryable<Prescription> Scoped(IQueryable<Prescription> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.MedicalVisit.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
    }
    public Task<Prescription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.Prescriptions).Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Prescription>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default) =>
        await Scoped(context.Prescriptions).Include(x => x.Items)
            .Where(x => x.MedicalVisitId == medicalVisitId)
            .OrderByDescending(x => x.PrescriptionDate)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Prescription prescription, CancellationToken cancellationToken = default) =>
        await context.Prescriptions.AddAsync(prescription, cancellationToken);
}
