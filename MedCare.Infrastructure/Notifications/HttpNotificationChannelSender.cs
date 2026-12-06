using System.Net.Http.Json;
using System.Text.Json;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Domain.Notifications;
using MedCare.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace MedCare.Infrastructure.Notifications;

public sealed class HttpNotificationChannelSender(
    HttpClient httpClient,
    IOptions<NotificationProviderOptions> options) : INotificationChannelSender
{
    public async Task<NotificationSendResult> SendAsync(
        NotificationChannel channel,
        string recipient,
        string message,
        CancellationToken cancellationToken = default)
    {
        var provider = channel switch
        {
            NotificationChannel.SMS => options.Value.Sms,
            NotificationChannel.WhatsApp => options.Value.WhatsApp,
            _ => null
        };

        if (provider is null)
            return new(false, ErrorMessage: $"Channel '{channel}' is not an external delivery channel.");
        if (!provider.Enabled)
            return new(false, ErrorMessage: $"The {channel} provider is disabled.");
        if (!Uri.TryCreate(provider.Endpoint, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            return new(false, ErrorMessage: $"The {channel} provider endpoint is missing or invalid.");

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new ProviderMessageRequest(recipient, message))
        };

        if (!string.IsNullOrWhiteSpace(provider.ApiKey))
        {
            request.Headers.TryAddWithoutValidation(
                provider.ApiKeyHeader,
                $"{provider.ApiKeyPrefix}{provider.ApiKey}");
        }

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var safeBody = body.Length > 1000 ? body[..1000] : body;
                return new(false, ErrorMessage: $"Provider returned {(int)response.StatusCode}: {safeBody}");
            }

            string? providerReference = null;
            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    using var document = JsonDocument.Parse(body);
                    if (document.RootElement.TryGetProperty("messageId", out var messageId) &&
                        messageId.ValueKind == JsonValueKind.String)
                        providerReference = messageId.GetString();
                }
                catch (JsonException)
                {
                    // A successful provider may return an empty or non-JSON body.
                }
            }

            return new(true, providerReference);
        }
        catch (HttpRequestException exception)
        {
            return new(false, ErrorMessage: exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, ErrorMessage: "The provider request timed out.");
        }
    }

    private sealed record ProviderMessageRequest(string To, string Message);
}
