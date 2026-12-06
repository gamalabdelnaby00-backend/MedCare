using System.Security.Claims;
using MedCare.Application.FollowUps.Interfaces;
using MedCare.Domain.FollowUps;
using MedCare.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public class FollowUpRepository : IFollowUpRepository
{
    private static readonly FollowUpStatus[] ActiveStatuses = [FollowUpStatus.Open, FollowUpStatus.Scheduled];

    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public FollowUpRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    /// <summary>null = every branch (Admin). Otherwise only the user's active branches; nobody signed in = none.</summary>
    private async Task<Guid[]?> AllowedBranchesAsync(CancellationToken cancellationToken)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true) return [];
        if (user.IsInRole("Admin")) return null;
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return [];

        return await _context.UserBranches
            .Where(x => x.UserId == userId && x.IsActive && x.Branch.IsActive)
            .Select(x => x.BranchId)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<FollowUpVisitContext?> GetVisitContextAsync(Guid visitId, CancellationToken cancellationToken = default)
    {
        var allowed = await AllowedBranchesAsync(cancellationToken);

        var query = _context.MedicalVisits.AsNoTracking().Where(x => x.Id == visitId);
        if (allowed is not null)
            query = query.Where(x => allowed.Contains(x.Appointment.BranchId));

        return await query
            .Select(x => new FollowUpVisitContext(
                x.Id,
                x.MedicalRecord.PatientId,
                x.DoctorId,
                x.Appointment.BranchId,
                x.Appointment.Branch.ClinicId,
                x.VisitDate))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> VisitBelongsToPatientAsync(Guid visitId, Guid patientId, CancellationToken cancellationToken = default)
        => _context.MedicalVisits.AnyAsync(x => x.Id == visitId && x.MedicalRecord.PatientId == patientId, cancellationToken);

    public Task<bool> HasActiveForVisitAsync(Guid visitId, CancellationToken cancellationToken = default)
        => _context.FollowUps.AnyAsync(x => x.MedicalVisitId == visitId && ActiveStatuses.Contains(x.Status), cancellationToken);

    public async Task<FollowUp?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var allowed = await AllowedBranchesAsync(cancellationToken);

        var query = _context.FollowUps
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .Include(x => x.MedicalVisit)
            .Where(x => x.Id == id);
        if (allowed is not null)
            query = query.Where(x => allowed.Contains(x.BranchId));

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FollowUp>> ListAsync(FollowUpQuery query, CancellationToken cancellationToken = default)
    {
        var allowed = await AllowedBranchesAsync(cancellationToken);

        var items = _context.FollowUps
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .Include(x => x.MedicalVisit)
            .AsQueryable();

        if (allowed is not null) items = items.Where(x => allowed.Contains(x.BranchId));
        if (query.BranchId is Guid branchId) items = items.Where(x => x.BranchId == branchId);
        if (query.DoctorId is Guid doctorId) items = items.Where(x => x.DoctorId == doctorId);
        if (query.PatientId is Guid patientId) items = items.Where(x => x.PatientId == patientId);
        if (query.Statuses is { Count: > 0 } statuses) items = items.Where(x => statuses.Contains(x.Status));
        if (query.DueFrom is DateOnly from) items = items.Where(x => x.DueDate >= from);
        if (query.DueTo is DateOnly to) items = items.Where(x => x.DueDate <= to);

        items = query.NewestClosedFirst
            ? items.OrderByDescending(x => x.ClosedAt)
            : items.OrderBy(x => x.DueDate).ThenBy(x => x.Patient.FullName);

        return await items.Take(Math.Clamp(query.Take, 1, 1000)).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(FollowUp followUp, CancellationToken cancellationToken = default)
        => await _context.FollowUps.AddAsync(followUp, cancellationToken);

    public Task<FollowUpPolicy?> GetPolicyAsync(Guid clinicId, CancellationToken cancellationToken = default)
        => _context.FollowUpPolicies.FirstOrDefaultAsync(x => x.ClinicId == clinicId, cancellationToken);

    public async Task AddPolicyAsync(FollowUpPolicy policy, CancellationToken cancellationToken = default)
        => await _context.FollowUpPolicies.AddAsync(policy, cancellationToken);

    public Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default)
        => _context.Clinics.AnyAsync(x => x.Id == clinicId && x.IsActive, cancellationToken);
}
