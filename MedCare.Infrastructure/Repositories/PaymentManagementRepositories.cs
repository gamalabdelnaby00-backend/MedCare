using MedCare.Application.Payments.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Payments;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public sealed class InvoiceRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IInvoiceRepository
{
    private IQueryable<Invoice> Scoped(IQueryable<Invoice> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(a => a.UserId == userId && a.BranchId == x.Appointment.BranchId && a.IsActive && a.Branch.IsActive));
    }

    public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.Invoices).Include(x => x.Appointment)
            .Include(x => x.Payments).ThenInclude(x => x.Refunds)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Invoice?> GetByAppointmentIdAsync(Guid appointmentId, CancellationToken cancellationToken = default) =>
        Scoped(context.Invoices).FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

    public async Task<IReadOnlyList<Invoice>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await Scoped(context.Invoices).Include(x => x.Appointment)
            .Include(x => x.Payments).ThenInclude(x => x.Refunds)
            .Where(x => x.Appointment.PatientId == patientId)
            .OrderByDescending(x => x.IssueDate).ToListAsync(cancellationToken);

    public Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default) =>
        context.Invoices.AddAsync(invoice, cancellationToken).AsTask();
}

public sealed class PaymentRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IPaymentRepository
{
    private IQueryable<Payment> Scoped(IQueryable<Payment> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(a => a.UserId == userId && a.BranchId == x.Invoice.Appointment.BranchId && a.IsActive && a.Branch.IsActive));
    }

    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.Payments).Include(x => x.Refunds)
            .Include(x => x.Invoice).ThenInclude(x => x.Appointment)
            .Include(x => x.Invoice).ThenInclude(x => x.Payments).ThenInclude(x => x.Refunds)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Payment>> GetByInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default) =>
        await Scoped(context.Payments).AsNoTracking().Include(x => x.Refunds)
            .Where(x => x.InvoiceId == invoiceId).ToListAsync(cancellationToken);

    public Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
        context.Payments.AddAsync(payment, cancellationToken).AsTask();

    public Task<bool> TransactionReferenceExistsAsync(string reference, Guid exceptPaymentId, CancellationToken cancellationToken = default) =>
        context.Payments.AnyAsync(x => x.Id != exceptPaymentId && x.TransactionReference == reference, cancellationToken);
}

public sealed class PaymentRefundRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IPaymentRefundRepository
{
    private IQueryable<PaymentRefund> Scoped(IQueryable<PaymentRefund> query)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin")) return query;
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId)) return query.Where(_ => false);
        return query.Where(x => context.UserBranches.Any(a => a.UserId == userId && a.BranchId == x.Payment.Invoice.Appointment.BranchId && a.IsActive && a.Branch.IsActive));
    }

    public Task<PaymentRefund?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Scoped(context.PaymentRefunds).Include(x => x.Payment).ThenInclude(x => x.Invoice).ThenInclude(x => x.Appointment)
            .Include(x => x.Payment).ThenInclude(x => x.Invoice).ThenInclude(x => x.Payments).ThenInclude(x => x.Refunds)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PaymentRefund>> GetByPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        await Scoped(context.PaymentRefunds).AsNoTracking().Where(x => x.PaymentId == paymentId).ToListAsync(cancellationToken);

    public Task AddAsync(PaymentRefund paymentRefund, CancellationToken cancellationToken = default) =>
        context.PaymentRefunds.AddAsync(paymentRefund, cancellationToken).AsTask();

    public Task<bool> TransactionReferenceExistsAsync(string reference, Guid exceptRefundId, CancellationToken cancellationToken = default) =>
        context.PaymentRefunds.AnyAsync(x => x.Id != exceptRefundId && x.TransactionReference == reference, cancellationToken);
}

public sealed class PaymentAppointmentRepository(MedCareDbContext context, IHttpContextAccessor accessor) : IPaymentAppointmentRepository
{
    public Task<Appointment?> GetForInvoiceAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var query = context.Appointments.AsQueryable();
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true && !user.IsInRole("Admin"))
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId)) query = query.Where(_ => false);
            else query = query.Where(x => context.UserBranches.Any(a => a.UserId == userId && a.BranchId == x.BranchId && a.IsActive && a.Branch.IsActive));
        }
        return query.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);
    }
}
