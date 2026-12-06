using System.Data;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Payments.DTOs;
using MedCare.Application.Payments.Interfaces;
using MedCare.Domain.Payments;

namespace MedCare.Application.Payments.Services;

public sealed class PaymentManagementService(
    IInvoiceRepository invoices,
    IPaymentRepository payments,
    IPaymentRefundRepository refunds,
    IPaymentAppointmentRepository appointments,
    IUnitOfWork unitOfWork) : IPaymentManagementService
{
    public async Task<InvoiceDetailsDto> CreateInvoiceAsync(CreateInvoiceDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.AppointmentId == Guid.Empty) throw new ArgumentException("Appointment is required.");
        if (dto.DiscountAmount < 0 || dto.TaxAmount < 0) throw new ArgumentOutOfRangeException(nameof(dto), "Discount and tax cannot be negative.");

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (await invoices.GetByAppointmentIdAsync(dto.AppointmentId, ct) is not null)
                throw new InvalidOperationException("An invoice already exists for this appointment.");

            var appointment = await appointments.GetForInvoiceAsync(dto.AppointmentId, ct)
                ?? throw new KeyNotFoundException("Appointment was not found.");
            if (!appointment.IsActive || appointment.Status is MedCare.Domain.Appointments.AppointmentStatus.Cancelled or MedCare.Domain.Appointments.AppointmentStatus.Rejected)
                throw new InvalidOperationException("Cannot invoice an inactive, cancelled or rejected appointment.");

            var subtotal = decimal.Round(appointment.ServicePrice, 2, MidpointRounding.AwayFromZero);
            if (dto.DiscountAmount > subtotal) throw new ArgumentException("Discount cannot exceed the service price.");
            var total = decimal.Round(subtotal - dto.DiscountAmount + dto.TaxAmount, 2, MidpointRounding.AwayFromZero);
            var invoice = new Invoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..21].ToUpperInvariant(),
                AppointmentId = appointment.Id,
                SubTotal = subtotal,
                DiscountAmount = dto.DiscountAmount,
                TaxAmount = dto.TaxAmount,
                TotalAmount = total,
                Status = InvoiceStatus.Unpaid,
                DueDate = dto.DueDate,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            };
            await invoices.AddAsync(invoice, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return Map(invoice, appointment.PatientId);
        }, IsolationLevel.Serializable, cancellationToken);
    }

    public async Task<InvoiceDetailsDto?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(invoiceId, cancellationToken);
        if (invoice is null) return null;
        if (ExpireProviderPayments(invoice)) await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(invoice, invoice.Appointment.PatientId);
    }

    public async Task<InvoiceDetailsDto> AddPaymentAsync(CreatePaymentDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.InvoiceId == Guid.Empty || dto.Amount <= 0 || !Enum.IsDefined(dto.Method) ||
            dto.Method is PaymentMethod.Card or PaymentMethod.EWallet or PaymentMethod.Online)
            throw new ArgumentException("A valid invoice, supported payment method and positive payment amount are required.");
        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var invoice = await invoices.GetByIdAsync(dto.InvoiceId, ct) ?? throw new KeyNotFoundException("Invoice was not found.");
            if (invoice.Status == InvoiceStatus.Cancelled) throw new InvalidOperationException("Cannot pay a cancelled invoice.");
            ExpireProviderPayments(invoice);
            var paid = invoice.Payments
                .Where(p => p.Status is PaymentStatus.Completed or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded)
                .Sum(p => p.Amount);
            var refunded = invoice.Payments.SelectMany(p => p.Refunds)
                .Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount);
            var pendingPayments = invoice.Payments.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);
            var amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0)
                throw new ArgumentException("Payment amount must be at least 0.01.");
            var remaining = invoice.TotalAmount - paid + refunded - pendingPayments;
            if (amount > remaining)
                throw new ArgumentException("Payment exceeds the remaining invoice balance.");

            // Cash is settled at the clinic counter. Bank transfer and InstaPay remain pending
            // for manual verification; Visa and Vodafone Cash are settled only by Paymob webhook.
            var isCash = dto.Method == PaymentMethod.Cash;
            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                Amount = amount,
                Method = dto.Method,
                Status = isCash ? PaymentStatus.Completed : PaymentStatus.Pending,
                PaidAt = isCash ? DateTime.UtcNow : null,
                TransactionReference = Clean(dto.TransactionReference),
                Notes = Clean(dto.Notes)
            };
            await payments.AddAsync(payment, ct);
            invoice.Payments.Add(payment);
            RecalculateInvoiceStatus(invoice);
            await unitOfWork.SaveChangesAsync(ct);
            return Map(invoice, invoice.Appointment.PatientId);
        }, IsolationLevel.Serializable, cancellationToken);
    }

    public async Task<InvoiceDetailsDto> ConfirmManualPaymentAsync(Guid paymentId, string transactionReference, CancellationToken cancellationToken = default)
    {
        if (paymentId == Guid.Empty || string.IsNullOrWhiteSpace(transactionReference))
            throw new ArgumentException("Payment and transaction reference are required.");

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var payment = await payments.GetByIdAsync(paymentId, ct)
                ?? throw new KeyNotFoundException("Payment was not found.");

            if (payment.Method is not (PaymentMethod.InstaPay or PaymentMethod.BankTransfer))
                throw new InvalidOperationException("Only InstaPay or bank-transfer payments can be manually confirmed.");

            if (payment.Status == PaymentStatus.Completed)
                return Map(payment.Invoice, payment.Invoice.Appointment.PatientId);

            if (payment.Status != PaymentStatus.Pending)
                throw new InvalidOperationException("Only pending payments can be confirmed.");

            var reference = transactionReference.Trim();
            if (reference.Length > 150)
                throw new ArgumentException("Transaction reference cannot exceed 150 characters.");

            if (await payments.TransactionReferenceExistsAsync(reference, payment.Id, ct))
                throw new InvalidOperationException("This transaction reference has already been used.");

            payment.TransactionReference = reference;
            payment.Status = PaymentStatus.Completed;
            payment.PaidAt = DateTime.UtcNow;
            RecalculateInvoiceStatus(payment.Invoice);
            await unitOfWork.SaveChangesAsync(ct);
            return Map(payment.Invoice, payment.Invoice.Appointment.PatientId);
        }, IsolationLevel.Serializable, cancellationToken);
    }

    public async Task<InvoiceDetailsDto> ConfirmRefundAsync(Guid refundId, string transactionReference, CancellationToken cancellationToken = default)
    {
        if (refundId == Guid.Empty || string.IsNullOrWhiteSpace(transactionReference))
            throw new ArgumentException("Refund and provider transaction reference are required.");

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var refund = await refunds.GetByIdAsync(refundId, ct)
                ?? throw new KeyNotFoundException("Refund was not found.");
            if (refund.Status == RefundStatus.Completed)
                return Map(refund.Payment.Invoice, refund.Payment.Invoice.Appointment.PatientId);
            if (refund.Payment.Method is PaymentMethod.Visa or PaymentMethod.VodafoneCash)
                throw new InvalidOperationException("Visa and Vodafone Cash refunds must be confirmed by the signed Paymob callback, not manually.");
            if (refund.Status != RefundStatus.Pending)
                throw new InvalidOperationException("Only pending refunds can be confirmed.");

            var reference = transactionReference.Trim();
            if (reference.Length > 150)
                throw new ArgumentException("Refund transaction reference cannot exceed 150 characters.");
            if (await refunds.TransactionReferenceExistsAsync(reference, refund.Id, ct))
                throw new InvalidOperationException("This refund transaction reference has already been used.");

            refund.TransactionReference = reference;
            refund.Status = RefundStatus.Completed;
            refund.RefundDate = DateTime.UtcNow;

            var payment = refund.Payment;
            var completedRefunds = payment.Refunds.Where(x => x.Status == RefundStatus.Completed).Sum(x => x.Amount);
            payment.Status = completedRefunds >= payment.Amount
                ? PaymentStatus.Refunded
                : PaymentStatus.PartiallyRefunded;

            RecalculateInvoiceStatus(payment.Invoice);
            await unitOfWork.SaveChangesAsync(ct);
            return Map(payment.Invoice, payment.Invoice.Appointment.PatientId);
        }, IsolationLevel.Serializable, cancellationToken);
    }

    public async Task<InvoiceDetailsDto> RefundPaymentAsync(CreateRefundDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.PaymentId == Guid.Empty || dto.Amount <= 0)
            throw new ArgumentException("A valid payment and positive refund amount are required.");
        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var payment = await payments.GetByIdAsync(dto.PaymentId, ct) ?? throw new KeyNotFoundException("Payment was not found.");
            if (payment.Status is not (PaymentStatus.Completed or PaymentStatus.PartiallyRefunded))
                throw new InvalidOperationException("Only completed payments can be refunded.");
            var alreadyRefundedOrReserved = payment.Refunds
                .Where(r => r.Status is RefundStatus.Completed or RefundStatus.Pending)
                .Sum(r => r.Amount);
            var amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0)
                throw new ArgumentException("Refund amount must be at least 0.01.");
            if (amount > payment.Amount - alreadyRefundedOrReserved)
                throw new ArgumentException("Refund exceeds the refundable payment balance.");

            // A cash refund is an explicit cashier action. Electronic refunds stay pending
            // until the payment provider confirms the refund; never report them as completed here.
            var isCash = payment.Method == PaymentMethod.Cash;
            if ((payment.Method is PaymentMethod.Visa or PaymentMethod.VodafoneCash) && !string.IsNullOrWhiteSpace(dto.TransactionReference))
                throw new ArgumentException("Electronic refund references are assigned only after Paymob confirms the refund.");
            var refund = new PaymentRefund
            {
                PaymentId = payment.Id,
                Amount = amount,
                Reason = Clean(dto.Reason),
                TransactionReference = Clean(dto.TransactionReference),
                Status = isCash ? RefundStatus.Completed : RefundStatus.Pending,
                RefundDate = DateTime.UtcNow
            };
            await refunds.AddAsync(refund, ct);
            payment.Refunds.Add(refund);

            if (isCash)
            {
                var totalRefunded = payment.Refunds
                    .Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount);
                payment.Status = totalRefunded >= payment.Amount
                    ? PaymentStatus.Refunded
                    : PaymentStatus.PartiallyRefunded;
            }

            var invoice = payment.Invoice;
            RecalculateInvoiceStatus(invoice);
            await unitOfWork.SaveChangesAsync(ct);
            return Map(invoice, invoice.Appointment.PatientId);
        }, IsolationLevel.Serializable, cancellationToken);
    }

    public async Task<IReadOnlyList<InvoiceDetailsDto>> GetPatientInvoicesAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty) throw new ArgumentException("Patient is required.");
        var items = await invoices.GetByPatientAsync(patientId, cancellationToken);
        var changed = false;
        foreach (var invoice in items) changed |= ExpireProviderPayments(invoice);
        if (changed) await unitOfWork.SaveChangesAsync(cancellationToken);
        return items.Select(x => Map(x, patientId)).ToList();
    }

    private static bool ExpireProviderPayments(Invoice invoice)
    {
        var now = DateTime.UtcNow;
        var expired = invoice.Payments.Where(payment =>
            payment.Status == PaymentStatus.Pending &&
            payment.PaymobExpiresAtUtc.HasValue &&
            payment.PaymobExpiresAtUtc.Value <= now).ToList();

        foreach (var payment in expired)
        {
            payment.Status = PaymentStatus.Failed;
            payment.Notes = "Online checkout expired before payment confirmation.";
        }

        return expired.Count > 0;
    }

    private static void RecalculateInvoiceStatus(Invoice invoice)
    {
        var paid = invoice.Payments
            .Where(p => p.Status is PaymentStatus.Completed or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded)
            .Sum(p => p.Amount);
        var refunded = invoice.Payments.SelectMany(p => p.Refunds)
            .Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount);
        var netPaid = paid - refunded;
        invoice.Status = netPaid <= 0
            ? InvoiceStatus.Unpaid
            : netPaid >= invoice.TotalAmount
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static InvoiceDetailsDto Map(Invoice invoice, Guid patientId)
    {
        var paid = invoice.Payments.Where(p => p.Status is PaymentStatus.Completed or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded).Sum(p => p.Amount);
        var refunded = invoice.Payments.SelectMany(p => p.Refunds).Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount);
        var netPaid = paid - refunded;
        return new InvoiceDetailsDto
        {
            Id = invoice.Id, InvoiceNumber = invoice.InvoiceNumber, AppointmentId = invoice.AppointmentId,
            PatientId = patientId, SubTotal = invoice.SubTotal, DiscountAmount = invoice.DiscountAmount,
            TaxAmount = invoice.TaxAmount, TotalAmount = invoice.TotalAmount, PaidAmount = paid,
            RefundedAmount = refunded, RemainingAmount = Math.Max(0, invoice.TotalAmount - netPaid),
            Status = invoice.Status, IssueDate = invoice.IssueDate,
            Payments = invoice.Payments.Select(p => new PaymentDetailsDto
            {
                Id = p.Id, Amount = p.Amount, Method = p.Method, Status = p.Status, PaidAt = p.PaidAt, TransactionReference = p.TransactionReference,
                RefundedAmount = p.Refunds.Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount),
                Refunds = p.Refunds.Select(r => new RefundDetailsDto { Id = r.Id, Amount = r.Amount, Status = r.Status, RefundDate = r.RefundDate, Reason = r.Reason }).ToList()
            }).ToList()
        };
    }
}
