using MedCare.Application.Reports.DTOs;
using MedCare.Application.Reports.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Payments;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Reports;

public sealed class ReportService(MedCareDbContext context) : IReportService
{
    private static readonly AppointmentStatus[] DashboardStatuses =
    [
        AppointmentStatus.Pending,
        AppointmentStatus.Confirmed,
        AppointmentStatus.Completed,
        AppointmentStatus.Cancelled,
        AppointmentStatus.NoShow
    ];

    public async Task<DashboardReportDto> GetDashboardAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);
        var appointments = AppointmentQuery(range.BranchId, range.Start, range.End);

        var statusCounts = await appointments
            .GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var total = statusCounts.Values.Sum();
        var served = await appointments
            .Select(x => x.PatientId)
            .Distinct()
            .CountAsync(cancellationToken);

        var newPatients = await context.Patients
            .Where(p => p.CreatedAt >= range.Start && p.CreatedAt < range.End)
            .Where(p => p.Appointments.Any(a =>
                a.BranchId == range.BranchId &&
                a.StartAt >= range.Start && a.StartAt < range.End))
            .CountAsync(cancellationToken);

        var (gross, refunds) = await GetRevenueTotalsAsync(range, cancellationToken);

        return new DashboardReportDto(
            total,
            GetCount(statusCounts, AppointmentStatus.Pending),
            GetCount(statusCounts, AppointmentStatus.Confirmed),
            GetCount(statusCounts, AppointmentStatus.Completed),
            GetCount(statusCounts, AppointmentStatus.Cancelled),
            GetCount(statusCounts, AppointmentStatus.NoShow),
            served,
            newPatients,
            gross,
            refunds,
            gross - refunds);
    }

    public async Task<IReadOnlyList<AppointmentStatusReportDto>> GetAppointmentStatusesAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);
        var rows = await AppointmentQuery(range.BranchId, range.Start, range.End)
            .GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(x => x.Status)
            .Select(x => new AppointmentStatusReportDto(
                (int)x.Status,
                x.Status.ToString(),
                x.Count))
            .ToList();
    }

    public async Task<RevenueReportDto> GetRevenueAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);

        var payments = context.Payments.Where(p =>
            p.Status == PaymentStatus.Completed &&
            p.PaidAt.HasValue &&
            p.PaidAt.Value >= range.Start &&
            p.PaidAt.Value < range.End &&
            p.Invoice.Appointment.BranchId == range.BranchId);

        var byMethod = await payments
            .GroupBy(p => p.Method)
            .Select(g => new
            {
                Method = g.Key,
                Amount = g.Sum(x => x.Amount),
                Transactions = g.Count()
            })
            .ToListAsync(cancellationToken);

        var (gross, refunds) = await GetRevenueTotalsAsync(range, cancellationToken);

        return new RevenueReportDto(
            gross,
            refunds,
            gross - refunds,
            byMethod.Select(x => new RevenueByMethodDto(
                (int)x.Method,
                x.Method.ToString(),
                x.Amount,
                x.Transactions)).OrderBy(x => x.Method).ToList());
    }

    public async Task<IReadOnlyList<DoctorPerformanceReportDto>> GetDoctorPerformanceAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);
        var rows = await AppointmentQuery(range.BranchId, range.Start, range.End)
            .GroupBy(a => new { a.DoctorId, a.Doctor.FullName })
            .Select(g => new
            {
                g.Key.DoctorId,
                DoctorName = g.Key.FullName,
                Total = g.Count(),
                Completed = g.Count(x => x.Status == AppointmentStatus.Completed),
                Cancelled = g.Count(x => x.Status == AppointmentStatus.Cancelled),
                ServiceValue = g.Where(x => x.Status == AppointmentStatus.Completed)
                    .Sum(x => (decimal?)x.ServicePrice) ?? 0m
            })
            .OrderByDescending(x => x.Total)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new DoctorPerformanceReportDto(
            x.DoctorId,
            x.DoctorName,
            x.Total,
            x.Completed,
            x.Cancelled,
            x.ServiceValue)).ToList();
    }

    public async Task<IReadOnlyList<ServicePerformanceReportDto>> GetServicePerformanceAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);
        var rows = await AppointmentQuery(range.BranchId, range.Start, range.End)
            .GroupBy(a => new
            {
                a.BranchServiceId,
                ServiceName = a.BranchService.ClinicService.Name
            })
            .Select(g => new
            {
                g.Key.BranchServiceId,
                g.Key.ServiceName,
                Total = g.Count(),
                Completed = g.Count(x => x.Status == AppointmentStatus.Completed),
                ServiceValue = g.Where(x => x.Status == AppointmentStatus.Completed)
                    .Sum(x => (decimal?)x.ServicePrice) ?? 0m
            })
            .OrderByDescending(x => x.Total)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new ServicePerformanceReportDto(
            x.BranchServiceId,
            x.ServiceName,
            x.Total,
            x.Completed,
            x.ServiceValue)).ToList();
    }

    public async Task<IReadOnlyList<PatientTrendReportDto>> GetPatientTrendAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var range = await PrepareAsync(userId, filter, cancellationToken);
        var rows = await AppointmentQuery(range.BranchId, range.Start, range.End)
            .GroupBy(a => new { a.StartAt.Year, a.StartAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Patients = g.Select(x => x.PatientId).Distinct().Count(),
                Appointments = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new PatientTrendReportDto(
            x.Year,
            x.Month,
            x.Patients,
            x.Appointments)).ToList();
    }

    private IQueryable<MedCare.Domain.Appointments.Appointment> AppointmentQuery(
        Guid branchId,
        DateTime start,
        DateTime end) => context.Appointments.Where(a =>
            a.BranchId == branchId &&
            a.StartAt >= start &&
            a.StartAt < end);

    private async Task<(decimal Gross, decimal Refunds)> GetRevenueTotalsAsync(
        ReportRange range,
        CancellationToken cancellationToken)
    {
        var gross = await context.Payments
            .Where(p =>
                p.Status == PaymentStatus.Completed &&
                p.PaidAt.HasValue &&
                p.PaidAt.Value >= range.Start &&
                p.PaidAt.Value < range.End &&
                p.Invoice.Appointment.BranchId == range.BranchId)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var refunds = await context.PaymentRefunds
            .Where(r =>
                r.Status == RefundStatus.Completed &&
                r.RefundDate >= range.Start &&
                r.RefundDate < range.End &&
                r.Payment.Invoice.Appointment.BranchId == range.BranchId)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;

        return (gross, refunds);
    }

    private async Task<ReportRange> PrepareAsync(
        Guid userId,
        ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (userId == Guid.Empty)
            throw new ArgumentException("Authenticated user is required.", nameof(userId));

        if (filter.BranchId == Guid.Empty)
            throw new ArgumentException("BranchId is required.", nameof(filter.BranchId));

        var start = filter.StartDate.Date;
        var end = filter.EndDate.Date;

        if (end < start)
            throw new ArgumentException("EndDate must be on or after StartDate.");

        if ((end - start).TotalDays > 365)
            throw new ArgumentException("Report date range cannot exceed 366 calendar days.");

        var branchExists = await context.Branches
            .AnyAsync(x => x.Id == filter.BranchId && x.IsActive, cancellationToken);

        if (!branchExists)
            throw new KeyNotFoundException("Branch was not found or is inactive.");

        var user = await context.Users
            .AsNoTracking()
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null || !user.IsActive || user.IsLocked)
            throw new UnauthorizedAccessException("The current user is inactive or locked.");

        var isAdministrator = user.UserRoles.Any(x =>
            x.Role.IsActive &&
            string.Equals(x.Role.Name, "Admin", StringComparison.OrdinalIgnoreCase));

        var hasBranchAccess = isAdministrator || await context.Set<UserBranch>()
            .AnyAsync(x =>
                x.UserId == userId &&
                x.BranchId == filter.BranchId &&
                x.IsActive &&
                x.Branch.IsActive &&
                x.User.IsActive &&
                !x.User.IsLocked,
                cancellationToken);

        if (!hasBranchAccess)
            throw new UnauthorizedAccessException("You are not assigned to this branch.");

        return new ReportRange(filter.BranchId, start, end.AddDays(1));
    }

    private static int GetCount(
        IReadOnlyDictionary<AppointmentStatus, int> counts,
        AppointmentStatus status) => counts.TryGetValue(status, out var count) ? count : 0;

    private sealed record ReportRange(Guid BranchId, DateTime Start, DateTime End);
}
