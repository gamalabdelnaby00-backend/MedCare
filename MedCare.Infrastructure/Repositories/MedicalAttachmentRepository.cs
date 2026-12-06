using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public sealed class MedicalAttachmentRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IMedicalAttachmentRepository
{
    private IQueryable<MedicalAttachment> Scoped(IQueryable<MedicalAttachment> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.MedicalVisit.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
    }
    public Task<MedicalAttachment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.MedicalAttachments).FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);

    public async Task<IReadOnlyList<MedicalAttachment>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default) =>
        await Scoped(context.MedicalAttachments).Where(x => x.MedicalVisitId == medicalVisitId && x.IsActive)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);

    public async Task AddAsync(MedicalAttachment attachment, CancellationToken cancellationToken = default) =>
        await context.MedicalAttachments.AddAsync(attachment, cancellationToken);
}
