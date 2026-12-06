using MedCare.Application.Clinics.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class BranchRepository : IBranchRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public BranchRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<Branch> Scoped(IQueryable<Branch> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(b => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == b.Id && ub.IsActive && ub.Branch.IsActive));
    }

    public async Task<Branch?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.Branches)
            .Include(x => x.Clinic)
            .Include(x => x.Services)
            .Include(x => x.Specialties).ThenInclude(x => x.Specialty)
            .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<Branch>> GetByClinicAsync(Guid clinicId,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.Branches)
            .Where(x => x.ClinicId == clinicId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Branch branch,CancellationToken cancellationToken = default)
    {
        await _context.Branches.AddAsync(branch,cancellationToken);
    }

    public async Task<IReadOnlyList<BranchSpecialty>> GetSpecialtiesAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        var accessibleBranchIds = Scoped(_context.Branches).Select(b => b.Id);
        return await _context.BranchSpecialties.Where(x => accessibleBranchIds.Contains(x.BranchId))
            .Where(x => x.BranchId == branchId)
            .Include(x => x.Specialty)
            .OrderBy(x => x.Specialty.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Specialty?> GetSpecialtyByIdAsync(Guid specialtyId,CancellationToken cancellationToken = default)
    {
        return _context.Specialties.Include(x => x.Department).FirstOrDefaultAsync(x => x.Id == specialtyId,cancellationToken);
    }

    public Task<BranchSpecialty?> GetBranchSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default)
    {
        var accessibleBranchIds = Scoped(_context.Branches).Select(b => b.Id);
        return _context.BranchSpecialties.Where(x => accessibleBranchIds.Contains(x.BranchId))
            .Include(x => x.Specialty).ThenInclude(x => x.Department)
            .FirstOrDefaultAsync(x => x.BranchId == branchId && x.SpecialtyId == specialtyId,cancellationToken);
    }

    public async Task AddSpecialtyAsync(BranchSpecialty branchSpecialty,CancellationToken cancellationToken = default)
    {
        var branchIsAccessible = await Scoped(_context.Branches).AnyAsync(x => x.Id == branchSpecialty.BranchId, cancellationToken);
        if (!branchIsAccessible)
            throw new UnauthorizedAccessException("You are not assigned to the selected branch.");
        await _context.BranchSpecialties.AddAsync(branchSpecialty,cancellationToken);
    }

    public Task<bool> HasDoctorsWithSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default)
    {
        var accessibleBranchIds = Scoped(_context.Branches).Select(b => b.Id);
        return _context.DoctorBranches.AnyAsync(x =>
            accessibleBranchIds.Contains(x.BranchId) &&
            x.BranchId == branchId &&
            x.Doctor.Specialty != null &&
            x.Doctor.Specialty.SpecialtyId == specialtyId,
            cancellationToken);
    }

}