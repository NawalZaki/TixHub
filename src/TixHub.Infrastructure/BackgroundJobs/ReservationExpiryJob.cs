using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Domain.Orders.Enums;
using TixHub.Infrastructure.Persistence;

namespace TixHub.Infrastructure.BackgroundJobs;

/// <summary>
/// BR-2: Runs every 30 seconds. Finds expired reservations and marks their orders as Expired.
/// NFR-4: survives restart — idempotent, reads DB state on each wake.
/// </summary>
public sealed class ReservationExpiryJob(
    IServiceScopeFactory scopeFactory,
    ILogger<ReservationExpiryJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ReservationExpiryJob started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredReservationsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error in ReservationExpiryJob.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessExpiredReservationsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TixHubDbContext>();
        var now = DateTime.UtcNow;

        // Find expired, unreleased reservations
        var expiredReservations = await db.Reservations
            .Where(r => !r.IsReleased && r.ExpiresAt <= now)
            .ToListAsync(ct);

        if (expiredReservations.Count == 0) return;

        var reservationIds = expiredReservations.Select(r => r.Id).ToList();

        // Expire their pending orders
        var pendingOrders = await db.Orders
            .Where(o => reservationIds.Contains(o.ReservationId) &&
                        o.Status == OrderStatus.PendingPayment)
            .ToListAsync(ct);

        foreach (var reservation in expiredReservations)
            reservation.Release();

        foreach (var order in pendingOrders)
            order.Expire();

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Expired {R} reservations and {O} orders.",
            expiredReservations.Count, pendingOrders.Count);
    }
}
