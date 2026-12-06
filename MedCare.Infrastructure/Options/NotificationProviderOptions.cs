namespace MedCare.Infrastructure.Options;

public sealed class NotificationProviderOptions
{
    public const string SectionName = "NotificationProviders";
    public ProviderEndpointOptions Sms { get; set; } = new();
    public ProviderEndpointOptions WhatsApp { get; set; } = new();
    public int PollIntervalSeconds { get; set; } = 30;
    public int MaxAttempts { get; set; } = 5;
    public int RetryDelaySeconds { get; set; } = 60;
}

public sealed class ProviderEndpointOptions
{
    public bool Enabled { get; set; }
    public string? Endpoint { get; set; }
    public string? ApiKey { get; set; }
    public string ApiKeyHeader { get; set; } = "Authorization";
    public string ApiKeyPrefix { get; set; } = "Bearer ";
}
