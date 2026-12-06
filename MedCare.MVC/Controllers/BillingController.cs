using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class BillingController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(Guid? patientId, CancellationToken ct)
    {
        var patients = await Api.GetOrThrowAsync<List<PatientDto>>("api/patients", ct) ?? [];
        ViewBag.Patients = patients; ViewBag.SelectedPatient = patientId ?? Guid.Empty;
        var invoices = patientId is null || patientId == Guid.Empty ? new List<InvoiceDto>() : await Api.GetOrThrowAsync<List<InvoiceDto>>($"api/payments/patients/{patientId}/invoices", ct) ?? [];
        return View(invoices.OrderByDescending(x => x.IssueDate).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid patientId, Guid? appointmentId, CancellationToken ct)
    {
        await FillCreate(patientId, ct);
        return View(new CreateInvoiceForm { PatientId = patientId, AppointmentId = appointmentId ?? Guid.Empty });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateInvoiceForm m, CancellationToken ct)
    {
        try
        {
            var created = await Api.SendAsync<InvoiceDto>(HttpMethod.Post, "api/payments/invoices", new { m.AppointmentId, m.DiscountAmount, m.TaxAmount, DueDate = (DateTime?)null, m.Notes }, ct);
            TempData["Success"] = "تم إصدار الفاتورة.";
            return created is null ? RedirectToAction(nameof(Index), new { patientId = m.PatientId }) : RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        await FillCreate(m.PatientId, ct);
        return View(m);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var invoice = await Api.GetOrThrowAsync<InvoiceDto>($"api/payments/invoices/{id}", ct);
        if (invoice is null) return NotFound();
        ViewBag.PatientName = (await TryGetAsync<PatientDetailsDto>($"api/patients/{invoice.PatientId}", ct))?.FullName ?? "";
        return View(invoice);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPayment(PaymentForm m, CancellationToken ct)
    {
        if (m.Method is 7 or 8)
        {
            var checkout = await Api.SendAsync<CheckoutDto>(HttpMethod.Post, "api/payments/checkout", new { m.InvoiceId, m.Amount, Method = m.Method }, ct);
            if (checkout is not null && Uri.TryCreate(checkout.CheckoutUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
                return Redirect(uri.ToString());
            TempData["Error"] = "لم يرجع مزود الدفع رابط دفع صالحاً.";
            return RedirectToAction(nameof(Details), new { id = m.InvoiceId });
        }
        await Api.SendAsync<InvoiceDto>(HttpMethod.Post, "api/payments/payments", new { m.InvoiceId, m.Amount, Method = m.Method, m.TransactionReference, m.Notes }, ct);
        return Done("تم تسجيل الدفعة.", nameof(Details), new { id = m.InvoiceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(Guid paymentId, Guid invoiceId, string transactionReference, CancellationToken ct)
    {
        await Api.SendAsync<InvoiceDto>(HttpMethod.Post, $"api/payments/payments/{paymentId}/confirm", new { TransactionReference = transactionReference }, ct);
        return Done("تم تأكيد الدفعة.", nameof(Details), new { id = invoiceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Refund(RefundForm m, CancellationToken ct)
    {
        await Api.SendAsync<InvoiceDto>(HttpMethod.Post, "api/payments/refunds", new { m.PaymentId, m.Amount, m.Reason, m.TransactionReference }, ct);
        return Done("تم تسجيل طلب الاسترداد.", nameof(Details), new { id = m.InvoiceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmRefund(Guid refundId, Guid invoiceId, string transactionReference, CancellationToken ct)
    {
        await Api.SendAsync<InvoiceDto>(HttpMethod.Post, $"api/payments/refunds/{refundId}/confirm", new { TransactionReference = transactionReference }, ct);
        return Done("تم تأكيد الاسترداد.", nameof(Details), new { id = invoiceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PaymobRefund(Guid refundId, Guid invoiceId, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Post, $"api/payments/refunds/{refundId}/paymob", null, ct);
        return Done("أُرسل طلب الاسترداد إلى Paymob وبانتظار تأكيده.", nameof(Details), new { id = invoiceId });
    }

    private async Task FillCreate(Guid patientId, CancellationToken ct)
    {
        ViewBag.PatientName = (await TryGetAsync<PatientDetailsDto>($"api/patients/{patientId}", ct))?.FullName ?? "";
        var apps = await TryGetAsync<List<AppointmentDto>>($"api/appointments/patient/{patientId}", ct) ?? [];
        ViewBag.Appointments = apps.Where(x => x.Status is 3 or 4 or 5).OrderByDescending(x => x.StartAt).ToList();
    }
}
