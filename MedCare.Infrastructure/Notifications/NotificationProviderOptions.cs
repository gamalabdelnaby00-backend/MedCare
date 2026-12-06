namespace MedCare.Infrastructure.Notifications;

public sealed class NotificationProviderOptions
{
    public const string SectionName = "NotificationProviders";
    public int PollingIntervalSeconds { get; set; } = 10;
    public int MaxAttempts { get; set; } = 5;
    public int RetryDelaySeconds { get; set; } = 60;
    public int ProcessingLeaseMinutes { get; set; } = 5;
    public ChannelOptions Sms { get; set; } = new();
    public ChannelOptions WhatsApp { get; set; } = new();
}


public sealed class ChannelOptions
{
    public bool Enabled { get; set; }

    public string Endpoint { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string ApiKeyHeader { get; set; } = "Authorization";

    public string ApiKeyPrefix { get; set; } = "Bearer";

    public string Sender { get; set; } = string.Empty;
}

