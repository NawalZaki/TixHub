using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Orders.Enums;
using TixHub.Infrastructure.Persistence;

namespace TixHub.Infrastructure.BackgroundJobs;

/// <summary>
/// US-11.2: Sends a reminder email 24 hours before each event.
/// Runs every 10 minutes; idempotent — tracks sent reminders in a simple in-memory set.
/// Production: use an Outbox/DB flag instead.
/// </summary>
public sealed class EventReminderJob(
    IServiceScopeFactory scopeFactory,
    ILogger<EventReminderJob> logger)
    : BackgroundService
{
    private static readonly HashSet<Guid> _sentReminders = [];
    private static readonly Lock _lock = new();
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { logger.LogError(ex, "Error in EventReminderJob."); }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TixHubDbContext>();
        var messaging = scope.ServiceProvider.GetRequiredService<IMessagingProvider>();
        var now = DateTime.UtcNow;

        // Events starting in the next 24–25 hours (10-min window avoids double-send)
        var windowStart = now.Add(ReminderWindow);
        var windowEnd = windowStart.AddMinutes(10);

        var upcomingEvents = await db.Events
            .Where(e => e.StartsAt >= windowStart && e.StartsAt < windowEnd)
            .ToListAsync(ct);

        foreach (var ev in upcomingEvents)
        {
            bool alreadySent;
            lock (_lock) { alreadySent = _sentReminders.Contains(ev.Id); }
            if (alreadySent) continue;

            var customerIds = await db.Orders
                .Where(o => o.EventId == ev.Id && o.Status == OrderStatus.Confirmed)
                .Select(o => o.CustomerId)
                .Distinct()
                .ToListAsync(ct);

            var customers = await db.Users
                .Where(u => customerIds.Contains(u.Id))
                .ToListAsync(ct);

            foreach (var customer in customers)
            {
                try
                {
                    await messaging.SendEmailAsync(new(
                        customer.Email,
                        $"Reminder: {ev.Title} is tomorrow!",
                        $"Hi {customer.FirstName},\n\nDon't forget! \"{ev.Title}\" starts at {ev.StartsAt:f}.\n\nSee you there!\nTixHub"), ct);
                }
                catch { /* NFR-6 */ }
            }

            lock (_lock) { _sentReminders.Add(ev.Id); }
            logger.LogInformation("Reminders sent for event {EventId}.", ev.Id);
        }
    }
}
