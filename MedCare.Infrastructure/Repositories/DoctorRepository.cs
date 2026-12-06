using MedCare.Application.Doctors.Interfaces;
using MedCare.Domain.Doctors;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class DoctorRepository : IDoctorRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public DoctorRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<Doctor> Scoped(IQueryable<Doctor> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(d => d.Branches.Any(db => _context.UserBranches.Any(ub =>
            ub.UserId == userId && ub.BranchId == db.BranchId && ub.IsActive && ub.Branch.IsActive)));
    }
    public async Task<Doctor?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.Doctors)
            .Include(x => x.Branches)
            .ThenInclude(x => x.Branch)
            .Include(x => x.Specialty).ThenInclude(x => x!.Specialty)
            .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.Doctors)
            .Include(x => x.Branches)
            .ThenInclude(x => x.Branch)
            .Include(x => x.Specialty).ThenInclude(x => x!.Specialty)
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.Doctors)
            .Where(x => x.Branches.Any(b => b.BranchId == branchId))
            .Include(x => x.Branches)
            .ThenInclude(x => x.Branch)
            .Include(x => x.Specialty).ThenInclude(x => x!.Specialty)
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> SpecialtyExistsAsync(Guid specialtyId, CancellationToken cancellationToken = default)
    {
        return _context.Specialties.AnyAsync(x => x.Id == specialtyId && x.IsActive, cancellationToken);
    }

    public async Task AddAsync(Doctor doctor,CancellationToken cancellationToken = default)
    {
        await _context.Doctors.AddAsync(doctor, cancellationToken);
    }
}
