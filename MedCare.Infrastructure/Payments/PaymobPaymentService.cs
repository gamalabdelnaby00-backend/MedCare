using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MedCare.Application.Payments.DTOs;
using MedCare.Application.Payments.Interfaces;
using MedCare.Domain.Payments;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Payments;

/// <summary>
/// Paymob Intention API integration. Card and wallet details are entered only on Paymob-hosted checkout.
/// The signed transaction-processed webhook is the only source that settles an online payment.
/// </summary>
public sealed class PaymobPaymentService(
    HttpClient httpClient,
    IConfiguration configuration,
    MedCareDbContext dbContext,
    IPaymentManagementService paymentManagementService,
    ILogger<PaymobPaymentService> logger) : IPaymobPaymentService
{
    public async Task<OnlinePaymentCheckoutDto> StartCheckoutAsync(
        StartOnlinePaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.InvoiceId == Guid.Empty || dto.Amount <= 0)
            throw new ArgumentException("A valid invoice and positive amount are required.");
        if (dto.Method is not (PaymentMethod.Visa or PaymentMethod.VodafoneCash))
            throw new ArgumentException("Paymob checkout supports Visa and Vodafone Cash in this configuration.");

        var secretKey = Required("SecretKey");
        var publicKey = Required("PublicKey");
        var integrationId = RequiredInt(dto.Method == PaymentMethod.Visa ? "VisaIntegrationId" : "WalletIntegrationId");
        var notificationUrl = Required("NotificationUrl");
        var redirectionUrl = Required("RedirectionUrl");
        var baseUrl = configuration["Paymob:BaseUrl"]?.TrimEnd('/') ?? "https://accept.paymob.com";
        var checkoutBaseUrl = (configuration["Paymob:CheckoutBaseUrl"] ?? "https://eg.checkout.paymob.com").TrimEnd('/');

        var marker = $"MEDCARE-PAYMOB-{Guid.NewGuid():N}";
        var invoice = await paymentManagementService.AddPaymentAsync(new CreatePaymentDto
        {
            InvoiceId = dto.InvoiceId,
            Amount = decimal.Round(dto.Amount, 2, MidpointRounding.AwayFromZero),
            Method = dto.Method,
            TransactionReference = marker,
            Notes = "Online payment initiated; awaiting Paymob confirmation."
        }, cancellationToken);

        var paymentDetails = invoice.Payments.SingleOrDefault(x => x.TransactionReference == marker)
            ?? throw new InvalidOperationException("The pending payment could not be retrieved after creation.");

        var payment = await dbContext.Payments
            .Include(x => x.Invoice).ThenInclude(x => x.Appointment).ThenInclude(x => x.Patient)
            .FirstOrDefaultAsync(x => x.Id == paymentDetails.Id, cancellationToken)
            ?? throw new InvalidOperationException("The newly created payment was not found.");

        var patient = payment.Invoice.Appointment.Patient;
        var fullName = (patient.FullName ?? "Patient").Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var firstName = fullName.Length > 0 ? fullName[0] : "Patient";
        var lastName = fullName.Length > 1 ? fullName[1] : "";
        var phone = NormalizeEgyptianPhone(patient.PhoneNumber);
        if (phone.Length < 10)
        {
            payment.Status = PaymentStatus.Failed;
            payment.TransactionReference = null;
            payment.Notes = "Paymob checkout could not start because the patient phone number is invalid.";
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("A valid patient phone number is required for Paymob checkout.");
        }

        var amountCents = checked((long)decimal.Round(payment.Amount * 100m, 0, MidpointRounding.AwayFromZero));
        var requestBody = new
        {
            amount = amountCents,
            currency = "EGP",
            payment_methods = new[] { integrationId },
            items = new[]
            {
                new
                {
                    name = $"MedCare Invoice {payment.Invoice.InvoiceNumber}",
                    amount = amountCents,
                    description = "Medical clinic service",
                    quantity = 1
                }
            },
            billing_data = new
            {
                apartment = "",
                first_name = firstName,
                last_name = lastName,
                street = "",
                building = "",
                phone_number = phone,
                city = "",
                country = "EG",
                email = patient.Email ?? "",
                floor = "",
                state = ""
            },
            special_reference = payment.Id.ToString("N"),
            expiration = 3600,
            notification_url = notificationUrl,
            redirection_url = redirectionUrl
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/intention/");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Token", secretKey);
        request.Content = JsonContent.Create(requestBody);
        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            payment.Status = PaymentStatus.Failed;
            payment.TransactionReference = null;
            payment.Notes = "Paymob checkout could not be reached.";
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogError(exception, "Could not reach Paymob while starting checkout.");
            throw new InvalidOperationException("The payment provider could not be reached. The payment attempt was marked as failed.");
        }

        using (response)
        {
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                payment.Status = PaymentStatus.Failed;
                payment.TransactionReference = null;
                payment.Notes = "Paymob intention creation failed.";
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogError("Paymob intention request failed with HTTP {StatusCode}.", (int)response.StatusCode);
                throw new InvalidOperationException("The payment provider could not start checkout. Check Paymob configuration and integration IDs.");
            }

            JsonDocument responseJson;
            try
            {
                responseJson = JsonDocument.Parse(responseText);
            }
            catch (JsonException exception)
            {
                payment.Status = PaymentStatus.Failed;
                payment.TransactionReference = null;
                payment.Notes = "Paymob returned an invalid intention response.";
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogError(exception, "Paymob returned invalid JSON while starting checkout.");
                throw new InvalidOperationException("The payment provider returned an invalid checkout response.");
            }

            using (responseJson)
            {
        var root = responseJson.RootElement;
        var clientSecret = root.TryGetProperty("client_secret", out var clientSecretElement)
            ? clientSecretElement.GetString() : null;
        var orderId = root.TryGetProperty("intention_order_id", out var orderElement)
            ? orderElement.ToString() : null;

        if (string.IsNullOrWhiteSpace(clientSecret) || string.IsNullOrWhiteSpace(orderId))
        {
            payment.Status = PaymentStatus.Failed;
            payment.TransactionReference = null;
            payment.Notes = "Paymob returned an incomplete intention response.";
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("Paymob returned an incomplete checkout response.");
        }

        payment.PaymobOrderId = orderId;
        payment.PaymobExpiresAtUtc = DateTime.UtcNow.AddSeconds(3600);
        payment.TransactionReference = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        var checkoutUrl = $"{checkoutBaseUrl}/?publicKey={Uri.EscapeDataString(publicKey)}&clientSecret={Uri.EscapeDataString(clientSecret)}";
        return new OnlinePaymentCheckoutDto
        {
            PaymentId = payment.Id,
            ProviderOrderId = orderId,
            CheckoutUrl = checkoutUrl,
            Status = PaymentStatus.Pending.ToString()
        };
            }
        }
    }

    public async Task<bool> StartRefundAsync(Guid refundId, CancellationToken cancellationToken = default)
    {
        if (refundId == Guid.Empty)
            throw new ArgumentException("A valid refund ID is required.", nameof(refundId));

        var refund = await dbContext.PaymentRefunds
            .Include(x => x.Payment)
            .FirstOrDefaultAsync(x => x.Id == refundId, cancellationToken)
            ?? throw new KeyNotFoundException("Refund was not found.");

        if (refund.Status != RefundStatus.Pending)
            throw new InvalidOperationException("Only pending refunds can be sent to Paymob.");
        if (refund.Payment.Method is not (PaymentMethod.Visa or PaymentMethod.VodafoneCash))
            throw new InvalidOperationException("Only Visa and Vodafone Cash refunds can be sent to Paymob.");
        if (!long.TryParse(refund.Payment.PaymobTransactionId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var transactionId))
            throw new InvalidOperationException("The original Paymob transaction ID is missing or invalid.");

        const string requestMarker = "PAYMOB_REFUND_REQUESTED:";
        if (!string.IsNullOrWhiteSpace(refund.TransactionReference) && refund.TransactionReference.StartsWith(requestMarker, StringComparison.Ordinal))
            throw new InvalidOperationException("A Paymob refund request was already submitted or has an unknown result. Reconcile it with Paymob before retrying.");
        if (!string.IsNullOrWhiteSpace(refund.TransactionReference))
            throw new InvalidOperationException("This refund already has a provider transaction reference.");

        var secretKey = Required("SecretKey");
        var amountCents = checked((long)decimal.Round(refund.Amount * 100m, 0, MidpointRounding.AwayFromZero));
        // Persist the operation marker before the network call. If the request times out, the
        // application will not blindly retry a potentially successful refund.
        refund.TransactionReference = requestMarker + refund.Id.ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{(configuration["Paymob:BaseUrl"]?.TrimEnd('/') ?? "https://accept.paymob.com")}/api/acceptance/void_refund/refund");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Token", secretKey);
        request.Content = JsonContent.Create(new { transaction_id = transactionId, amount_cents = amountCents });

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Paymob refund request outcome is unknown for refund {RefundId}.", refundId);
            throw new InvalidOperationException("Paymob could not be reached. The refund was marked as submitted to prevent duplicate refunds; reconcile it in Paymob before retrying.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Paymob refund request timed out for refund {RefundId}.", refundId);
            throw new InvalidOperationException("Paymob refund request timed out. Its result is unknown; reconcile it in Paymob before retrying.");
        }

        using (response)
        {
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // A definitive HTTP rejection can be retried after correcting the cause.
                refund.TransactionReference = null;
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogWarning("Paymob rejected refund {RefundId} with HTTP {StatusCode}: {Body}", refundId, (int)response.StatusCode, responseText);
                throw new InvalidOperationException("Paymob rejected the refund request. Review the provider response/logs before retrying.");
            }

            using var json = JsonDocument.Parse(responseText);
            var root = json.RootElement;
            var accepted = root.TryGetProperty("success", out var successElement) && successElement.ValueKind == JsonValueKind.True;
            var pending = root.TryGetProperty("pending", out var pendingElement) && pendingElement.ValueKind == JsonValueKind.True;
            if (!accepted && !pending)
            {
                refund.TransactionReference = null;
                await dbContext.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException("Paymob did not accept the refund request.");
            }

            // Completion is deliberately deferred until the signed transaction callback confirms it.
            return true;
        }
    }

    public async Task<bool> ProcessWebhookAsync(string rawJson, string hmac, CancellationToken cancellationToken = default)
    {
        var hmacSecret = configuration["Paymob:HmacSecret"];
        if (string.IsNullOrWhiteSpace(hmacSecret) || string.IsNullOrWhiteSpace(rawJson) || string.IsNullOrWhiteSpace(hmac))
            return false;

        using var document = JsonDocument.Parse(rawJson);
        if (document.RootElement.TryGetProperty("type", out var callbackType) &&
            callbackType.ValueKind == JsonValueKind.String && callbackType.GetString() != "TRANSACTION")
            return false;
        if (!document.RootElement.TryGetProperty("obj", out var obj) || obj.ValueKind != JsonValueKind.Object)
            return false;

        if (!PaymobHmacVerifier.VerifyTransactionProcessed(obj, hmacSecret, hmac))
            return false;

        var orderId = GetNestedValue(obj, "order", "id");
        var transactionId = GetValue(obj, "id");
        var currency = GetValue(obj, "currency");
        var amountCentsText = GetValue(obj, "amount_cents");
        if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(transactionId) ||
            !long.TryParse(amountCentsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var amountCents))
            return false;

        var success = bool.TryParse(GetValue(obj, "success"), out var successValue) && successValue;
        var pending = bool.TryParse(GetValue(obj, "pending"), out var pendingValue) && pendingValue;
        var voided = bool.TryParse(GetValue(obj, "is_voided"), out var voidedValue) && voidedValue;
        var refunded = bool.TryParse(GetValue(obj, "is_refunded"), out var refundedValue) && refundedValue;
        var integrationId = GetValue(obj, "integration_id");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var payment = await dbContext.Payments
            .Include(x => x.Invoice).ThenInclude(x => x.Appointment)
            .Include(x => x.Invoice).ThenInclude(x => x.Payments).ThenInclude(x => x.Refunds)
            .FirstOrDefaultAsync(x => x.PaymobOrderId == orderId, cancellationToken);

        if (payment is null)
            return false;

        if (currency != "EGP")
            return false;

        // Paymob sends a transaction callback after a refund. The refund transaction points
        // back to the original payment through parent_transaction; refunded_amount_cents is
        // cumulative, so we settle only the pending refund amounts covered by that total.
        var parentTransactionId = GetValue(obj, "parent_transaction");
        var refundedAmountText = GetValue(obj, "refunded_amount_cents");
        if (long.TryParse(parentTransactionId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parentId) &&
            long.TryParse(payment.PaymobTransactionId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var originalTransactionId) &&
            parentId == originalTransactionId &&
            long.TryParse(refundedAmountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var cumulativeRefundedCents) &&
            cumulativeRefundedCents > 0)
        {
            var completedCents = payment.Refunds.Where(x => x.Status == RefundStatus.Completed)
                .Sum(x => decimal.ToInt64(decimal.Round(x.Amount * 100m, 0, MidpointRounding.AwayFromZero)));
            var pendingRefunds = payment.Refunds
                .Where(x => x.Status == RefundStatus.Pending && x.TransactionReference != null && x.TransactionReference.StartsWith("PAYMOB_REFUND_REQUESTED:", StringComparison.Ordinal))
                .OrderBy(x => x.RefundDate).ToList();

            foreach (var pendingRefund in pendingRefunds)
            {
                var pendingCents = decimal.ToInt64(decimal.Round(pendingRefund.Amount * 100m, 0, MidpointRounding.AwayFromZero));
                if (cumulativeRefundedCents < completedCents + pendingCents)
                    break;

                pendingRefund.Status = RefundStatus.Completed;
                pendingRefund.RefundDate = DateTime.UtcNow;
                pendingRefund.TransactionReference = transactionId;
                completedCents += pendingCents;
            }

            if (completedCents > 0)
            {
                var totalRefunded = payment.Refunds.Where(x => x.Status == RefundStatus.Completed).Sum(x => x.Amount);
                payment.Status = totalRefunded >= payment.Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
                var invoiceForRefund = payment.Invoice;
                var paidAmount = invoiceForRefund.Payments.Where(x => x.Status is PaymentStatus.Completed or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded).Sum(x => x.Amount);
                var allRefunded = invoiceForRefund.Payments.SelectMany(x => x.Refunds).Where(x => x.Status == RefundStatus.Completed).Sum(x => x.Amount);
                var netAmount = paidAmount - allRefunded;
                invoiceForRefund.Status = netAmount <= 0 ? InvoiceStatus.Unpaid
                    : netAmount >= invoiceForRefund.TotalAmount ? InvoiceStatus.Paid
                    : InvoiceStatus.PartiallyPaid;
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
        }

        if (amountCents != decimal.ToInt64(payment.Amount * 100m))
            return false;

        var configuredIntegration = configuration[
            payment.Method == PaymentMethod.Visa ? "Paymob:VisaIntegrationId" : "Paymob:WalletIntegrationId"];
        if (!string.Equals(integrationId, configuredIntegration, StringComparison.Ordinal))
            return false;

        if (payment.PaymobTransactionId == transactionId || payment.Status != PaymentStatus.Pending)
        {
            await transaction.CommitAsync(cancellationToken);
            return true; // A valid duplicate or late callback is acknowledged without changing a terminal payment.
        }

        if (payment.PaymobExpiresAtUtc.HasValue && payment.PaymobExpiresAtUtc.Value <= DateTime.UtcNow)
        {
            payment.Status = PaymentStatus.Failed;
            payment.Notes = "Paymob checkout expired before payment confirmation.";
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        if (pending)
        {
            await transaction.CommitAsync(cancellationToken);
            return true; // A pending provider callback is acknowledged but does not settle the invoice.
        }

        payment.PaymobTransactionId = transactionId;
        payment.Status = success && !pending && !voided && !refunded
            ? PaymentStatus.Completed
            : PaymentStatus.Failed;
        payment.PaidAt = payment.Status == PaymentStatus.Completed ? DateTime.UtcNow : null;

        var invoice = payment.Invoice;
        var paid = invoice.Payments.Where(x => x.Status is PaymentStatus.Completed or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded).Sum(x => x.Amount);
        var refundedAmount = invoice.Payments.SelectMany(x => x.Refunds).Where(x => x.Status == RefundStatus.Completed).Sum(x => x.Amount);
        var netPaid = paid - refundedAmount;
        invoice.Status = netPaid <= 0 ? InvoiceStatus.Unpaid
            : netPaid >= invoice.TotalAmount ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private string Required(string key) =>
        !string.IsNullOrWhiteSpace(configuration[$"Paymob:{key}"])
            ? configuration[$"Paymob:{key}"]!.Trim()
            : throw new InvalidOperationException($"Paymob:{key} is not configured.");

    private int RequiredInt(string key) =>
        int.TryParse(configuration[$"Paymob:{key}"], out var value) && value > 0
            ? value
            : throw new InvalidOperationException($"Paymob:{key} must contain a valid positive integration ID.");

    private static string NormalizeEgyptianPhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.StartsWith("00", StringComparison.Ordinal)) digits = digits[2..];
        if (digits.StartsWith("20", StringComparison.Ordinal)) return $"+{digits}";
        if (digits.StartsWith('0')) return $"+2{digits}";
        return digits.Length >= 10 ? $"+2{digits}" : digits;
    }

    private static string GetValue(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return string.Empty;
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();
    }

    private static string GetNestedValue(JsonElement element, string parent, string child) =>
        element.TryGetProperty(parent, out var nested) && nested.ValueKind == JsonValueKind.Object
            ? GetValue(nested, child)
            : string.Empty;
}
