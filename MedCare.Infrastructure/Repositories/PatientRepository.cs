using MedCare.Application.Patients.DTOs;
using MedCare.Application.Patients.Interfaces;
using MedCare.Domain.Patients;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class PatientRepository : IPatientRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    public PatientRepository(MedCareDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private IQueryable<Patient> ApplyBranchScope(IQueryable<Patient> query)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return query; // Public booking workflow; it returns only the fields required for booking.

        if (user.IsInRole("Admin"))
            return query;

        var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
            return query.Where(_ => false);

        return query.Where(patient => _context.PatientBranches.Any(link =>
            link.PatientId == patient.Id &&
            _context.UserBranches.Any(assignment => assignment.UserId == userId &&
                assignment.BranchId == link.BranchId && assignment.IsActive && assignment.Branch.IsActive)));
    }
    public async Task<Patient?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Patients).FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }
    public async Task<Patient?> GetByPhoneNumberAsync(string phoneNumber,CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Patients).FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber,cancellationToken);
    }
    public async Task<Patient?> GetByPatientNumberAsync(int patientNumber,CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Patients).FirstOrDefaultAsync(x => x.PatientNumber == patientNumber,cancellationToken);
    }
    public async Task<IReadOnlyList<Patient>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Patients.AsNoTracking()).OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
    }
    public async Task<bool> ExistsByPhoneNumberAsync(string phoneNumber,CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Patients).AnyAsync(x => x.PhoneNumber == phoneNumber,cancellationToken);
    }
    public async Task AddAsync(Patient patient,CancellationToken cancellationToken = default)
    {
        await _context.Patients.AddAsync(patient,cancellationToken);
    }

    public async Task AddToDefaultBranchAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin"))
            return;

        var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
            throw new UnauthorizedAccessException("The authenticated user identifier is invalid.");

        var assignments = await _context.UserBranches
            .Where(x => x.UserId == userId && x.IsActive && x.Branch.IsActive)
            .OrderByDescending(x => x.IsPrimary)
            .Select(x => new { x.BranchId, x.IsPrimary })
            .ToListAsync(cancellationToken);

        if (assignments.Count == 0)
            throw new UnauthorizedAccessException("The authenticated user is not assigned to an active branch.");

        var primary = assignments.FirstOrDefault(x => x.IsPrimary);
        if (assignments.Count > 1 && primary is null)
            throw new InvalidOperationException("Select a branch when creating a patient because this user has multiple assigned branches.");

        await AddToBranchAsync(patientId, primary?.BranchId ?? assignments[0].BranchId, cancellationToken);
    }

    public async Task AddToBranchAsync(Guid patientId, Guid branchId, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty || branchId == Guid.Empty)
            throw new ArgumentException("Patient and branch are required.");

        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true && !user.IsInRole("Admin"))
        {
            var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdValue, out var userId) ||
                !await _context.UserBranches.AnyAsync(x => x.UserId == userId && x.BranchId == branchId && x.IsActive && x.Branch.IsActive, cancellationToken))
                throw new UnauthorizedAccessException("You are not assigned to the selected branch.");
        }

        if (!await _context.Branches.AnyAsync(x => x.Id == branchId && x.IsActive, cancellationToken))
            throw new KeyNotFoundException("The selected branch was not found or is inactive.");

        var existsLocally = _context.PatientBranches.Local.Any(x => x.PatientId == patientId && x.BranchId == branchId);
        if (existsLocally) return;

        var exists = await _context.PatientBranches.AnyAsync(x => x.PatientId == patientId && x.BranchId == branchId, cancellationToken);
        if (!exists)
        {
            await _context.PatientBranches.AddAsync(new PatientBranch
            {
                PatientId = patientId,
                BranchId = branchId,
                LinkedAtUtc = DateTime.UtcNow
            }, cancellationToken);
        }
    }

    public async Task<(IReadOnlyList<Patient> Items, int TotalCount)> SearchAsync(PatientSearchDto searchDto,CancellationToken cancellationToken = default)
    {
        var query = ApplyBranchScope(_context.Patients.AsNoTracking());

        if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
        {
            var searchTerm = searchDto.SearchTerm.Trim();
            query = query.Where(x => x.FullName.Contains(searchTerm) || x.PhoneNumber.Contains(searchTerm));
        }

        if (searchDto.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == searchDto.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.PatientNumber)
            .Skip((searchDto.PageNumber - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

}