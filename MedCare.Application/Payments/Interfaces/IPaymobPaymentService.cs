using MedCare.Application.Payments.DTOs;

namespace MedCare.Application.Payments.Interfaces;

public interface IPaymobPaymentService
{
    Task<OnlinePaymentCheckoutDto> StartCheckoutAsync(StartOnlinePaymentDto dto, CancellationToken cancellationToken = default);
    Task<bool> ProcessWebhookAsync(string rawJson, string hmac, CancellationToken cancellationToken = default);
    Task<bool> StartRefundAsync(Guid refundId, CancellationToken cancellationToken = default);
}
