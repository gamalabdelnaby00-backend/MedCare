using MedCare.Domain.Appointments;
using MedCare.Domain.Notifications;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.API.BackgroundServices;

/// <summary>
/// Creates in-app reminders for confirmed appointments. A reminder is identified
/// by its appointment id and lead-time, so repeated polling does not create duplicates
/// while this application instance is running.
/// </summary>
public sealed class AppointmentReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AppointmentReminderBackgroundService> logger) : BackgroundService
{
    private const string ReminderTypePrefix = "AppointmentReminder_24h_";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = configuration.GetValue("AppointmentReminders:Enabled", true);
        if (!enabled)
        {
            logger.LogInformation("Appointment reminders are disabled.");
            return;
        }

        var intervalMinutes = Math.Clamp(configuration.GetValue("AppointmentReminders:CheckIntervalMinutes", 5), 1, 60);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));

        // Run once on startup, then continue on the configured interval.
        do
        {
            try
            {
                await CreateDueRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "An error occurred while creating appointment reminders.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CreateDueRemindersAsync(CancellationToken cancellationToken)
    {
        var intervalMinutes = Math.Clamp(configuration.GetValue("AppointmentReminders:CheckIntervalMinutes", 5), 1, 60);
        var leadHours = Math.Clamp(configuration.GetValue("AppointmentReminders:LeadHours", 24), 1, 168);

        // Appointment times are stored in the clinic's configured local clock in the current model.
        var now = DateTime.Now;
        var target = now.AddHours(leadHours);
        var tolerance = TimeSpan.FromMinutes(intervalMinutes);
        var from = target.Subtract(tolerance);
        var to = target.Add(tolerance);

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedCareDbContext>();

        var appointments = await db.Appointments
            .AsNoTracking()
            .Where(x => x.IsActive
                && x.Status == AppointmentStatus.Confirmed
                && x.StartAt >= from
                && x.StartAt <= to)
            .Select(x => new
            {
                x.Id,
                x.StartAt,
                PatientName = x.Patient.FullName,
                BranchName = x.Branch.Name,
                DoctorName = x.Doctor.FullName
            })
            .ToListAsync(cancellationToken);

        if (appointments.Count == 0)
            return;

        var recipients = await db.Users
            .AsNoTracking()
            .Where(x => x.IsActive && !x.IsLocked
                && x.UserRoles.Any(ur => ur.Role.Name == "Admin" || ur.Role.Name == "Reception"))
            .Select(x => x.Id)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (recipients.Count == 0)
        {
            logger.LogWarning("No active Admin or Reception users were found for appointment reminders.");
            return;
        }

        var reminderTypes = appointments
            .Select(x => ReminderTypePrefix + x.Id.ToString("N"))
            .ToArray();

        // Type is used as an idempotency key without adding a database migration.
        var existing = await db.Notifications
            .AsNoTracking()
            .Where(x => reminderTypes.Contains(x.Type))
            .Select(x => new { x.UserId, x.Type })
            .ToListAsync(cancellationToken);

        var existingKeys = existing
            .Select(x => $"{x.UserId}:{x.Type}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var notifications = new List<Notification>();
        foreach (var appointment in appointments)
        {
            var type = ReminderTypePrefix + appointment.Id.ToString("N");
            var title = "تذكير بموعد قادم";
            var message = $"تذكير: موعد المريض {appointment.PatientName} مع د. {appointment.DoctorName} بفرع {appointment.BranchName} غدًا بتاريخ {appointment.StartAt:dd/MM/yyyy HH:mm}.";

            foreach (var userId in recipients)
            {
                if (existingKeys.Contains($"{userId}:{type}"))
                    continue;

                notifications.Add(new Notification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    SentAt = DateTime.UtcNow
                });
            }
        }

        if (notifications.Count == 0)
            return;

        await db.Notifications.AddRangeAsync(notifications, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created {Count} appointment reminder notifications for {AppointmentCount} appointments.",
            notifications.Count, appointments.Count);
    }
}
