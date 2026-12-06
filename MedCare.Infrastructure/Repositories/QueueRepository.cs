using MedCare.Application.Queues.Interfaces;
using MedCare.Domain.Queues;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class QueueRepository : IQueueRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public QueueRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private IQueryable<QueueTicket> Scoped(IQueryable<QueueTicket> query)
    {
        var user = _accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.BranchId && ub.IsActive && ub.Branch.IsActive));
    }

    public async Task<QueueTicket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.QueueTickets)
            .Include(x => x.Appointment!)
                .ThenInclude(x => x.Patient)
            .Include(x => x.Appointment!)
                .ThenInclude(x => x.Doctor)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<QueueTicket?> GetByAppointmentIdAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.QueueTickets)
            .Include(x => x.Appointment)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);
    }

    public async Task<IReadOnlyList<QueueTicket>> GetByBranchAndDateAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken = default)
    {
        return await Scoped(_context.QueueTickets)
            .Include(x => x.Appointment!)
                .ThenInclude(x => x.Patient)
            .Include(x => x.Appointment!)
                .ThenInclude(x => x.Doctor)
            .Where(x => x.BranchId == branchId && x.QueueDate == date)
            .OrderBy(x => x.QueueNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetNextQueueNumberAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var lastNumber = await Scoped(_context.QueueTickets)
            .Where(x => x.BranchId == branchId && x.QueueDate == date)
            .MaxAsync(x => (int?)x.QueueNumber, cancellationToken);

        return (lastNumber ?? 0) + 1;
    }

    public async Task AddAsync(QueueTicket queueTicket, CancellationToken cancellationToken = default)
    {
        await _context.QueueTickets.AddAsync(queueTicket, cancellationToken);
    }
}