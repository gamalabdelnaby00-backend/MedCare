using MedCare.Application.Services.Interfaces;
using MedCare.Domain.Services;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;
public class BranchServiceRepository : IBranchServiceRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public BranchServiceRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<BranchService> Scoped(IQueryable<BranchService> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.BranchId && ub.IsActive && ub.Branch.IsActive));
    }

    public async Task<BranchService?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.BranchServices)
            .Include(x => x.Branch)
            .Include(x => x.ClinicService)
            .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<BranchService>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.BranchServices)
            .Include(x => x.Branch)
            .Include(x => x.ClinicService)
            .Where(x => x.BranchId == branchId)
            .OrderBy(x => x.ClinicService.Name)
            .ToListAsync(cancellationToken);
    }
    public async Task AddAsync(BranchService branchService,CancellationToken cancellationToken = default)
    {
        var user = _accessor.HttpContext?.User;
        var branchExists = await _context.Branches.AnyAsync(x => x.Id == branchService.BranchId && x.IsActive, cancellationToken);
        if (!branchExists) throw new KeyNotFoundException("Branch was not found or is inactive.");

        if (user?.Identity?.IsAuthenticated == true && !user.IsInRole("Admin"))
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId) ||
                !await _context.UserBranches.AnyAsync(x => x.UserId == userId && x.BranchId == branchService.BranchId && x.IsActive && x.Branch.IsActive, cancellationToken))
                throw new UnauthorizedAccessException("You are not assigned to the selected branch.");
        }

        await _context.BranchServices.AddAsync(branchService,cancellationToken);
    }
}