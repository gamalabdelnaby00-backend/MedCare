using System.Text.Json;
using MedCare.Infrastructure.Payments;

namespace Tests.Payments;

public sealed class PaymobHmacVerifierTests
{
    private const string Secret = "medcare-test-secret";
    private const string Expected = "b828f95e19a0e06fe2cc21409fde9d23356935d3398df075dc33fc6b37aacba9a4907564b96458722c71ad9dd5889a2a3df59f6184a92fbd18c8c05785dd4dff";

    private const string Payload = """
    {
      "amount_cents": 100,
      "created_at": "2020-03-25T18:39:44.719228",
      "currency": "EGP",
      "error_occured": false,
      "has_parent_transaction": false,
      "id": 2556706,
      "integration_id": 6741,
      "is_3d_secure": true,
      "is_auth": false,
      "is_capture": false,
      "is_refunded": false,
      "is_standalone_payment": true,
      "is_voided": false,
      "order": { "id": 4778239 },
      "owner": 4705,
      "pending": false,
      "source_data": { "pan": "2346", "sub_type": "MasterCard", "type": "card" },
      "success": true
    }
    """;

    [Fact]
    public void ComputeTransactionProcessedHmac_ShouldFollowDocumentedFieldOrder()
    {
        using var document = JsonDocument.Parse(Payload);
        var actual = PaymobHmacVerifier.ComputeTransactionProcessedHmac(document.RootElement, Secret);
        Assert.Equal(Expected, actual);
    }

    [Fact]
    public void VerifyTransactionProcessed_ShouldRejectModifiedSignature()
    {
        using var document = JsonDocument.Parse(Payload);
        Assert.False(PaymobHmacVerifier.VerifyTransactionProcessed(document.RootElement, Secret, new string('0', 128)));
    }
}
