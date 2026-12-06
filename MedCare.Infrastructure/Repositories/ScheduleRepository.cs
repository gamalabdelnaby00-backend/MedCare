using MedCare.Application.Schedules.Interfaces;
using MedCare.Domain.Schedules;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class ScheduleRepository : IScheduleRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public ScheduleRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<ScheduleDay> ScopedDays(IQueryable<ScheduleDay> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.BranchId && ub.IsActive && ub.Branch.IsActive));
    }

    private IQueryable<ScheduleException> ScopedExceptions(IQueryable<ScheduleException> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.BranchId && ub.IsActive && ub.Branch.IsActive));
    }

    private async Task EnsureBranchAccessAsync(Guid branchId, CancellationToken cancellationToken)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId) ||
            !await _context.UserBranches.AnyAsync(x => x.UserId == userId && x.BranchId == branchId && x.IsActive && x.Branch.IsActive, cancellationToken))
            throw new UnauthorizedAccessException("You are not assigned to the selected branch.");
    }

    public async Task<ScheduleDay?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await ScopedDays(_context.ScheduleDays)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .Include(x => x.Breaks)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleDay>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        return await ScopedDays(_context.ScheduleDays)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .Include(x => x.Breaks)
            .Where(x => x.BranchId == branchId)
            .OrderBy(x => x.DayOfWeek)
            .ThenBy(x => x.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleDay>> GetByDoctorAndBranchAsync(Guid doctorId,Guid branchId,CancellationToken cancellationToken = default)
    {
        return await ScopedDays(_context.ScheduleDays)
            .Where(x => x.DoctorId == doctorId && x.BranchId == branchId)
            .Include(x => x.Breaks)
            .OrderBy(x => x.DayOfWeek)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsForDoctorBranchDayAsync(Guid doctorId,Guid branchId,DayOfWeek dayOfWeek,CancellationToken cancellationToken = default)
    {
        return await ScopedDays(_context.ScheduleDays).AnyAsync(x => x.DoctorId == doctorId
                 && x.BranchId == branchId
                 && x.DayOfWeek == dayOfWeek
                 && x.IsActive,cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduleException>> GetExceptionsAsync(Guid doctorId,Guid branchId,DateOnly fromDate,DateOnly toDate,CancellationToken cancellationToken = default)
    {
        return await ScopedExceptions(_context.ScheduleExceptions)
            .Where(x => x.DoctorId == doctorId && x.BranchId == branchId && 
                        x.ExceptionDate >= fromDate && x.ExceptionDate <= toDate)
            .OrderBy(x => x.ExceptionDate)
            .ToListAsync(cancellationToken);
    }
    public async Task AddScheduleDayAsync(ScheduleDay scheduleDay,CancellationToken cancellationToken = default)
    {
        await EnsureBranchAccessAsync(scheduleDay.BranchId, cancellationToken);
        await _context.ScheduleDays.AddAsync(scheduleDay, cancellationToken);
    }
    public async Task AddExceptionAsync(ScheduleException scheduleException,CancellationToken cancellationToken = default)
    {
        await EnsureBranchAccessAsync(scheduleException.BranchId, cancellationToken);
        await _context.ScheduleExceptions.AddAsync(scheduleException,cancellationToken);
    }
    public async Task<IReadOnlyList<ScheduleBreak>> GetBreaksByScheduleDayAsync(Guid scheduleDayId,CancellationToken cancellationToken = default)
    {
        var accessibleScheduleIds = ScopedDays(_context.ScheduleDays).Select(x => x.Id);
        return await _context.ScheduleBreaks
            .Where(x => accessibleScheduleIds.Contains(x.ScheduleDayId))
            .Where(x => x.ScheduleDayId == scheduleDayId)
            .OrderBy(x => x.StartTime)
            .ToListAsync(cancellationToken);
    }
    public async Task AddBreakAsync(ScheduleBreak scheduleBreak,CancellationToken cancellationToken = default)
    {
        var schedule = await ScopedDays(_context.ScheduleDays).FirstOrDefaultAsync(x => x.Id == scheduleBreak.ScheduleDayId, cancellationToken);
        if (schedule is null) throw new UnauthorizedAccessException("Schedule does not belong to an assigned branch.");
        await _context.ScheduleBreaks.AddAsync(scheduleBreak, cancellationToken);
    }
}