using MedCare.Application.Clinics.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class ClinicRepository : IClinicRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public ClinicRepository(MedCareDbContext context, IHttpContextAccessor accessor)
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

    public async Task<Clinic?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        var accessibleBranchIds = ScopedBranches(_context.Branches).Select(x => x.Id);
        return await _context.Clinics
            .Include(x => x.Branches.Where(branch => accessibleBranchIds.Contains(branch.Id)))
            .Include(x => x.Departments)
            .ThenInclude(x => x.Specialties)
            .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<Clinic>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Clinics.OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Clinic clinic,CancellationToken cancellationToken = default)
    {
        await _context.Clinics.AddAsync(clinic,cancellationToken);
    }
}