using MedCare.Application.Clinics.BranchSpecialties.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class BranchSpecialtyRepository : IBranchSpecialtyRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public BranchSpecialtyRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<Branch> ScopedBranches(IQueryable<Branch> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.Id && ub.IsActive && ub.Branch.IsActive));
    }

    public Task<Branch?> GetBranchAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        ScopedBranches(_context.Branches).FirstOrDefaultAsync(x => x.Id == branchId, cancellationToken);

    public async Task<IReadOnlyList<Specialty>> GetSpecialtiesAsync(IReadOnlyCollection<Guid> specialtyIds, CancellationToken cancellationToken = default)
    {
        if (specialtyIds.Count == 0) return Array.Empty<Specialty>();
        return await _context.Specialties
            .Include(x => x.Department)
            .Where(x => specialtyIds.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BranchSpecialty>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        var accessibleBranchIds = ScopedBranches(_context.Branches).Select(x => x.Id);
        return await _context.BranchSpecialties
            .Where(x => accessibleBranchIds.Contains(x.BranchId) && x.BranchId == branchId)
            .Include(x => x.Specialty).ThenInclude(x => x.Department)
            .OrderBy(x => x.Specialty.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceForBranchAsync(Guid branchId, IReadOnlyCollection<Guid> specialtyIds, CancellationToken cancellationToken = default)
    {
        if (!await ScopedBranches(_context.Branches).AnyAsync(x => x.Id == branchId, cancellationToken))
            throw new UnauthorizedAccessException("You are not assigned to the selected branch.");

        var current = await _context.BranchSpecialties
            .Where(x => x.BranchId == branchId)
            .ToListAsync(cancellationToken);
        var desired = specialtyIds.ToHashSet();
        _context.BranchSpecialties.RemoveRange(current.Where(x => !desired.Contains(x.SpecialtyId)));
        var existing = current.Select(x => x.SpecialtyId).ToHashSet();
        var additions = desired.Except(existing).Select(id => new BranchSpecialty
        {
            BranchId = branchId,
            SpecialtyId = id,
            IsActive = true
        });
        await _context.BranchSpecialties.AddRangeAsync(additions, cancellationToken);
    }
}
