using MedCare.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Tests.Notifications;

public class NotificationProviderOptionsTests
{
    [Fact]
    public void Defaults_KeepExternalChannelsDisabled()
    {
        var options = new NotificationProviderOptions();

        Assert.False(options.Sms.Enabled);
        Assert.False(options.WhatsApp.Enabled);
        Assert.True(options.MaxAttempts > 0);
    }

    [Fact]
    public void Bind_ReadsChannelSettingsFromConfigurationSection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["NotificationProviders:MaxAttempts"] = "3",
                ["NotificationProviders:Sms:Enabled"] = "true",
                ["NotificationProviders:Sms:Endpoint"] = "https://sms.example.test/send",
                ["NotificationProviders:Sms:Sender"] = "MedCare"
            })
            .Build();

        var options = new NotificationProviderOptions();
        configuration.GetSection(NotificationProviderOptions.SectionName).Bind(options);

        Assert.Equal(3, options.MaxAttempts);
        Assert.True(options.Sms.Enabled);
        Assert.Equal("https://sms.example.test/send", options.Sms.Endpoint);
        Assert.Equal("MedCare", options.Sms.Sender);
        Assert.False(options.WhatsApp.Enabled);
    }
}
