using MedCare.Application.Payments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/webhooks/paymob")]
public sealed class PaymobWebhookController(IPaymobPaymentService paymobService, ILogger<PaymobWebhookController> logger) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(128 * 1024)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawJson = await reader.ReadToEndAsync(cancellationToken);
        var hmac = Request.Query["hmac"].ToString();
        try
        {
            var processed = await paymobService.ProcessWebhookAsync(rawJson, hmac, cancellationToken);
            return processed ? Ok(new { received = true }) : Unauthorized(new { message = "Invalid or unmatched payment callback." });
        }
        catch (System.Text.Json.JsonException exception)
        {
            logger.LogWarning(exception, "Invalid JSON received from Paymob webhook.");
            return BadRequest(new { message = "Invalid callback payload." });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Paymob webhook processing failed.");
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }
}
