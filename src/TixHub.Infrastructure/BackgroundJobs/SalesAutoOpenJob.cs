using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Domain.Events.Enums;
using TixHub.Infrastructure.Persistence;

namespace TixHub.Infrastructure.BackgroundJobs;

/// <summary>
/// F3 AC: Sales open automatically at the scheduled time without manual action.
/// BR-10: Sales close automatically when the event starts.
/// Runs every 60 seconds.
/// </summary>
public sealed class SalesAutoOpenJob(
    IServiceScopeFactory scopeFactory,
    ILogger<SalesAutoOpenJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("SalesAutoOpenJob started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error in SalesAutoOpenJob.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TixHubDbContext>();
        var now = DateTime.UtcNow;

        // Open sales for published events whose SalesOpenAt has passed
        var toOpen = await db.Events
            .Where(e => e.State == EventState.Published &&
                        e.SalesOpenAt.HasValue &&
                        e.SalesOpenAt.Value <= now)
            .ToListAsync(ct);

        foreach (var ev in toOpen)
            ev.OpenSales(now);

        // BR-10: Close sales for on-sale events whose start time has passed
        var toClose = await db.Events
            .Where(e => (e.State == EventState.OnSale || e.State == EventState.SoldOut) &&
                        e.StartsAt <= now)
            .ToListAsync(ct);

        foreach (var ev in toClose)
            ev.CloseSales(now);

        if (toOpen.Count > 0 || toClose.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Opened {O} events, closed {C} events.", toOpen.Count, toClose.Count);
        }
    }
}
