using MedCare.Application.Payments.DTOs;
using MedCare.Application.Payments.Interfaces;
using MedCare.Domain.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PaymentsController(IPaymentManagementService service, IPaymobPaymentService paymobService) : ControllerBase
{
    [Authorize(Policy = "Payments.Manage")]
    [HttpPost("checkout")]
    public async Task<IActionResult> StartCheckout([FromBody] StartOnlinePaymentDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await paymobService.StartCheckoutAsync(dto, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.Confirm")]
    [HttpPost("payments/{paymentId:guid}/confirm")]
    public async Task<IActionResult> ConfirmManualPayment(Guid paymentId, [FromBody] ConfirmManualPaymentDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await service.ConfirmManualPaymentAsync(paymentId, dto.TransactionReference, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.Manage")]
    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice(CreateInvoiceDto dto, CancellationToken cancellationToken)
    {
        try { var created = await service.CreateInvoiceAsync(dto, cancellationToken); return CreatedAtAction(nameof(GetInvoice), new { invoiceId = created.Id }, created); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.View")]
    [HttpGet("invoices/{invoiceId:guid}")]
    public async Task<IActionResult> GetInvoice(Guid invoiceId, CancellationToken cancellationToken)
    {
        var result = await service.GetInvoiceAsync(invoiceId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = "Payments.View")]
    [HttpGet("patients/{patientId:guid}/invoices")]
    public async Task<IActionResult> GetPatientInvoices(Guid patientId, CancellationToken cancellationToken) =>
        Ok(await service.GetPatientInvoicesAsync(patientId, cancellationToken));

    [Authorize(Policy = "Payments.Manage")]
    [HttpPost("payments")]
    public async Task<IActionResult> AddPayment(CreatePaymentDto dto, CancellationToken cancellationToken)
    {
        if (dto.Method is PaymentMethod.Visa or PaymentMethod.VodafoneCash or PaymentMethod.Card or PaymentMethod.EWallet or PaymentMethod.Online)
            return BadRequest(new { message = "Use the secure checkout endpoint for Visa and Vodafone Cash. InstaPay and bank transfers are confirmed manually." });
        try { return Ok(await service.AddPaymentAsync(dto, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.Refund")]
    [HttpPost("refunds/{refundId:guid}/paymob")]
    public async Task<IActionResult> StartPaymobRefund(Guid refundId, CancellationToken cancellationToken)
    {
        try
        {
            var accepted = await paymobService.StartRefundAsync(refundId, cancellationToken);
            return accepted ? Accepted(new { refundId, status = "PendingProviderConfirmation", message = "Refund request accepted by Paymob; completion awaits the signed provider callback." }) : Conflict();
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.Refund")]
    [HttpPost("refunds/{refundId:guid}/confirm")]
    public async Task<IActionResult> ConfirmRefund(Guid refundId, [FromBody] ConfirmManualPaymentDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await service.ConfirmRefundAsync(refundId, dto.TransactionReference, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [Authorize(Policy = "Payments.Refund")]
    [HttpPost("refunds")]
    public async Task<IActionResult> Refund(CreateRefundDto dto, CancellationToken cancellationToken)
    {
        try { return Ok(await service.RefundPaymentAsync(dto, cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}
