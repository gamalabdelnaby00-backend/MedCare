using MedCare.Domain.Notifications;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MedCare.Infrastructure.Notifications;

public sealed class NotificationDeliveryWorker(
    IServiceScopeFactory scopeFactory,
    INotificationChannelProvider provider,
    IOptions<NotificationProviderOptions> options,
    ILogger<NotificationDeliveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = Math.Max(1, options.Value.PollingIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Notification worker iteration failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(interval), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<MedCareDbContext>();
        var settings = options.Value;
        var now = DateTime.UtcNow;
        var retryBefore = now.AddSeconds(-Math.Max(1, settings.RetryDelaySeconds));
        var staleBefore = now.AddMinutes(-Math.Max(1, settings.ProcessingLeaseMinutes));

        var ids = await context.NotificationDeliveries
            .AsNoTracking()
            .Where(x => x.Channel != NotificationChannel.InApp &&
                        x.AttemptCount < settings.MaxAttempts &&
                        ((x.Status == NotificationStatus.Pending &&
                          (x.LastAttemptAt == null || x.LastAttemptAt <= retryBefore)) ||
                         (x.Status == NotificationStatus.Failed &&
                          (x.LastAttemptAt == null || x.LastAttemptAt <= retryBefore)) ||
                         (x.Status == NotificationStatus.Processing && x.LastAttemptAt < staleBefore)))
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var id in ids)
            await ProcessOneAsync(context, id, settings, cancellationToken);
    }

    private async Task ProcessOneAsync(
        MedCareDbContext context,
        Guid id,
        NotificationProviderOptions settings,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var retryBefore = now.AddSeconds(-Math.Max(1, settings.RetryDelaySeconds));
        var staleBefore = now.AddMinutes(-Math.Max(1, settings.ProcessingLeaseMinutes));

        // Atomic conditional claim: only one worker can claim this delivery.
        var claimed = await context.NotificationDeliveries
            .Where(x => x.Id == id && x.AttemptCount < settings.MaxAttempts &&
                        ((x.Status == NotificationStatus.Pending &&
                          (x.LastAttemptAt == null || x.LastAttemptAt <= retryBefore)) ||
                         (x.Status == NotificationStatus.Failed &&
                          (x.LastAttemptAt == null || x.LastAttemptAt <= retryBefore)) ||
                         (x.Status == NotificationStatus.Processing && x.LastAttemptAt < staleBefore)))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, NotificationStatus.Processing)
                .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                .SetProperty(x => x.LastAttemptAt, now), cancellationToken);

        if (claimed == 0)
            return;

        var delivery = await context.NotificationDeliveries
            .Include(x => x.Notification)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (delivery is null)
            return;

        try
        {
            if (string.IsNullOrWhiteSpace(delivery.Recipient))
                throw new InvalidOperationException("Notification recipient is missing.");

            var result = await provider.SendAsync(
                delivery.Channel,
                delivery.Recipient,
                delivery.Notification.Title,
                delivery.Notification.Message,
                cancellationToken);

            delivery.Status = result.Success ? NotificationStatus.Sent : NotificationStatus.Failed;
            delivery.ProviderReference = result.ProviderReference;
            delivery.ErrorMessage = result.ErrorMessage;
            if (result.Success)
                delivery.SentAt = DateTime.UtcNow;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            delivery.Status = NotificationStatus.Failed;
            delivery.ErrorMessage = ex.Message;
            logger.LogError(ex, "Delivery {DeliveryId} failed.", id);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
