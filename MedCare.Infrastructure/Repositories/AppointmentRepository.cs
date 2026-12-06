using MedCare.Application.Appointments.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AppointmentRepository(MedCareDbContext context, IHttpContextAccessor? httpContextAccessor = null)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor ?? new HttpContextAccessor();
    }

    private IQueryable<Appointment> ApplyBranchScope(IQueryable<Appointment> query)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin"))
            return query;

        var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
            return query.Where(_ => false);

        return query.Where(x => _context.UserBranches.Any(assignment =>
            assignment.UserId == userId && assignment.BranchId == x.BranchId && assignment.IsActive && assignment.Branch.IsActive));
    }

    public async Task<Appointment?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Appointments)
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .Include(x => x.BranchService)
            .Include(x => x.Invoice)
            .Include(x => x.QueueTicket)
            .FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<Appointment>> GetByDateAsync(Guid branchId, DateTime date, CancellationToken cancellationToken = default)
    {
        var startOfDay = date.Date;
        var endOfDay = startOfDay.AddDays(1);

        return await ApplyBranchScope(_context.Appointments)
            .Where(x => x.BranchId == branchId && x.IsActive && x.StartAt >= startOfDay && x.StartAt < endOfDay)
            .OrderBy(x => x.StartAt)
            .ToListAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<Appointment>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Appointments)
            .Where(x => x.PatientId == patientId && x.IsActive)
            .Include(x => x.Doctor)
            .Include(x => x.Branch)
            .OrderByDescending(x => x.StartAt)
            .ToListAsync(cancellationToken);
    }


    public async Task<bool> HasDoctorConflictAsync(Guid doctorId, DateTime startAt, DateTime endAt, CancellationToken cancellationToken = default)
    {
        return await _context.Appointments.AnyAsync(x =>
            x.DoctorId == doctorId &&
            x.IsActive &&
            x.Status != AppointmentStatus.Cancelled &&
            x.Status != AppointmentStatus.Rejected &&
            startAt < x.EndAt &&
            endAt > x.StartAt, cancellationToken);
    }

    public async Task<bool> HasPatientConflictAsync(Guid patientId, DateTime startAt, DateTime endAt, CancellationToken cancellationToken = default)
    {
        return await _context.Appointments.AnyAsync(x =>
            x.PatientId == patientId &&
            x.IsActive &&
            x.Status != AppointmentStatus.Cancelled &&
            x.Status != AppointmentStatus.Rejected &&
            startAt < x.EndAt &&
            endAt > x.StartAt, cancellationToken);
    }


    public async Task<bool> HasDoctorConflictExcludingAsync(Guid doctorId, DateTime startAt, DateTime endAt, Guid excludedAppointmentId, CancellationToken cancellationToken = default)
    {
        return await _context.Appointments.AnyAsync(x =>
            x.Id != excludedAppointmentId &&
            x.DoctorId == doctorId &&
            x.IsActive &&
            x.Status != AppointmentStatus.Cancelled &&
            x.Status != AppointmentStatus.Rejected &&
            startAt < x.EndAt &&
            endAt > x.StartAt, cancellationToken);
    }

    public async Task<bool> HasPatientConflictExcludingAsync(Guid patientId, DateTime startAt, DateTime endAt, Guid excludedAppointmentId, CancellationToken cancellationToken = default)
    {
        return await _context.Appointments.AnyAsync(x =>
            x.Id != excludedAppointmentId &&
            x.PatientId == patientId &&
            x.IsActive &&
            x.Status != AppointmentStatus.Cancelled &&
            x.Status != AppointmentStatus.Rejected &&
            startAt < x.EndAt &&
            endAt > x.StartAt, cancellationToken);
    }

    public async Task<IReadOnlyList<Appointment>> GetByDoctorAsync(Guid doctorId, DateTime fromInclusive, DateTime toExclusive, Guid? branchId, CancellationToken cancellationToken = default)
    {
        return await ApplyBranchScope(_context.Appointments)
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Branch)
            .Include(x => x.QueueTicket)
            .Where(x => x.DoctorId == doctorId
                        && x.IsActive
                        && x.StartAt >= fromInclusive
                        && x.StartAt < toExclusive
                        && (branchId == null || x.BranchId == branchId))
            .ToListAsync(cancellationToken);
    }

    // Added explicitly: a new child with a pre-set Guid key put into a *tracked* parent's collection can be
    // mistaken for an existing row (UPDATE instead of INSERT).
    public async Task AddStatusHistoryAsync(AppointmentStatusHistory entry, CancellationToken cancellationToken = default)
    {
        await _context.AppointmentStatusHistories.AddAsync(entry, cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentStatusHistory>> GetStatusHistoryAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        // Branch scoping is applied through the appointment, so a user cannot read another branch's history.
        return await ApplyBranchScope(_context.Appointments)
            .Where(x => x.Id == appointmentId)
            .SelectMany(x => x.StatusHistory)
            .OrderBy(x => x.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Appointment appointment,CancellationToken cancellationToken = default)
    {
        await _context.Appointments.AddAsync(appointment,cancellationToken);
    }
    public async Task AcquireBookingLocksAsync(Guid doctorId,Guid patientId,CancellationToken cancellationToken = default)
    {
        var transaction = _context.Database.CurrentTransaction;

        if (transaction is null)
            throw new InvalidOperationException("An active database transaction is required.");

        var resources = new[] {$"Doctor:{doctorId:N}",$"Patient:{patientId:N}"};

        Array.Sort(resources, StringComparer.Ordinal);

        var connection = _context.Database.GetDbConnection();

        foreach (var resource in resources)
        {
            await using var command = connection.CreateCommand();

            command.Transaction = transaction.GetDbTransaction();

            command.CommandText = @"DECLARE @result int;

            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            SELECT @result;";

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@resource";
            parameter.DbType = System.Data.DbType.String;
            parameter.Size = 255;
            parameter.Value = resource;

            command.Parameters.Add(parameter);

            var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));

            if (result < 0)
            {
                throw new TimeoutException($"Could not acquire appointment booking lock. Result: {result}");
            }
        }

    }
    public async Task<bool> HasBlockingAppointmentsOnDateAsync(Guid doctorId,Guid branchId,DateOnly date,CancellationToken cancellationToken = default)
    {
        var startOfDay = date.ToDateTime(TimeOnly.MinValue);
        var endOfDay = startOfDay.AddDays(1);

        return await _context.Appointments.AnyAsync(x =>
            x.DoctorId == doctorId &&
            x.BranchId == branchId &&
            x.IsActive && (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress) && x.StartAt < endOfDay && x.EndAt > startOfDay,cancellationToken);
    }

    public async Task<bool> HasBlockingAppointmentsOutsideWorkingHoursAsync(Guid doctorId,Guid branchId,DateOnly date,TimeOnly startTime,TimeOnly endTime,CancellationToken cancellationToken = default)
    {
        var workingStart = date.ToDateTime(startTime);
        var workingEnd = date.ToDateTime(endTime);

        return await _context.Appointments.AnyAsync(x =>
            x.DoctorId == doctorId && x.BranchId == branchId && x.IsActive && (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress) && (x.StartAt < workingStart || x.EndAt > workingEnd),cancellationToken);
    }

}