using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MedCare.Infrastructure.Payments;

/// <summary>Verifies Paymob Transaction Processed callback signatures.</summary>
public static class PaymobHmacVerifier
{
    public static bool VerifyTransactionProcessed(JsonElement obj, string secret, string suppliedHmac)
    {
        if (obj.ValueKind != JsonValueKind.Object || string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(suppliedHmac))
            return false;
        var expected = ComputeTransactionProcessedHmac(obj, secret);
        if (suppliedHmac.Length != expected.Length) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(expected), Convert.FromHexString(suppliedHmac));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static string ComputeTransactionProcessedHmac(JsonElement obj, string secret)
    {
        // Paymob's documented Transaction Processed callback field order.
        string[] values =
        [
            GetValue(obj, "amount_cents"), GetValue(obj, "created_at"), GetValue(obj, "currency"),
            GetValue(obj, "error_occured"), GetValue(obj, "has_parent_transaction"), GetValue(obj, "id"),
            GetValue(obj, "integration_id"), GetValue(obj, "is_3d_secure"), GetValue(obj, "is_auth"),
            GetValue(obj, "is_capture"), GetValue(obj, "is_refunded"), GetValue(obj, "is_standalone_payment"),
            GetValue(obj, "is_voided"), GetNestedValue(obj, "order", "id"), GetValue(obj, "owner"),
            GetValue(obj, "pending"), GetNestedValue(obj, "source_data", "pan"),
            GetNestedValue(obj, "source_data", "sub_type"), GetNestedValue(obj, "source_data", "type"),
            GetValue(obj, "success")
        ];
        var payload = string.Concat(values);
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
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
