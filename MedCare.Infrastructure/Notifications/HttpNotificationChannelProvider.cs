using System.Net.Http.Headers;
using System.Net.Http.Json;
using MedCare.Domain.Notifications;
using Microsoft.Extensions.Options;

namespace MedCare.Infrastructure.Notifications;

public sealed class HttpNotificationChannelProvider(
    HttpClient httpClient,
    IOptions<NotificationProviderOptions> options)
    : INotificationChannelProvider
{
    public async Task<NotificationProviderResult> SendAsync(
        NotificationChannel channel,
        string recipient,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        var settings = channel switch
        {
            NotificationChannel.SMS => options.Value.Sms,
            NotificationChannel.WhatsApp => options.Value.WhatsApp,
            _ => throw new NotSupportedException($"Channel {channel} is not supported.")
        };

        if (!settings.Enabled)
            return new(false, null, "Notification channel is disabled.");

        if (!Uri.TryCreate(settings.Endpoint, UriKind.Absolute, out var endpoint))
            return new(false, null, "Invalid provider endpoint.");

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            var headerValue = string.IsNullOrWhiteSpace(settings.ApiKeyPrefix) ? settings.ApiKey : $"{settings.ApiKeyPrefix} {settings.ApiKey}";
            request.Headers.TryAddWithoutValidation(settings.ApiKeyHeader,headerValue);
        }


        request.Content = JsonContent.Create(new
        {
            to = recipient,
            sender = settings.Sender,
            title,
            message
        });

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new(false, null, $"Provider returned {(int)response.StatusCode}: {body}");

            var reference = response.Headers.TryGetValues("X-Message-Id", out var values)
                ? values.FirstOrDefault()
                : null;

            return new(true, reference, null);
        }
        catch (HttpRequestException ex)
        {
            return new(false, null, ex.Message);
        }
    }
}
