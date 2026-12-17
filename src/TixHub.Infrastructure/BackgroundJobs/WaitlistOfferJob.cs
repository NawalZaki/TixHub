using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Events.Enums;
using TixHub.Domain.Orders.Enums;
using TixHub.Infrastructure.Persistence;

namespace TixHub.Infrastructure.BackgroundJobs;

/// <summary>
/// US-10.2 / BR-8: When seats become free on a sold-out event,
/// offer them to the next waitlist customer (FIFO).
/// Runs every 30 seconds.
/// </summary>
public sealed class WaitlistOfferJob(
    IServiceScopeFactory scopeFactory,
    ILogger<WaitlistOfferJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("WaitlistOfferJob started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { logger.LogError(ex, "Error in WaitlistOfferJob."); }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<TixHubDbContext>();
        var msg   = scope.ServiceProvider.GetRequiredService<IMessagingProvider>();
        var now   = DateTime.UtcNow;

        // Events that are OnSale (returned from SoldOut when seats freed)
        // and have active waitlist entries with no pending offer
        var eventIds = await db.WaitlistEntries
            .Where(w => w.IsActive && !w.OfferedAt.HasValue)
            .Select(w => w.EventId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var eventId in eventIds)
        {
            var ev = await db.Events.FindAsync([eventId], ct);
            if (ev is null || ev.State != EventState.OnSale) continue;

            // Count free seats: total venue seats minus held (reserved or confirmed)
            var heldCount = await db.Reservations
                .Where(r => r.EventId == eventId && !r.IsReleased && r.ExpiresAt > now)
                .SelectMany(r => r.Seats)
                .CountAsync(ct)
              + await db.Orders
                .Where(o => o.EventId == eventId && o.Status == OrderStatus.Confirmed)
                .SelectMany(o => o.Tickets)
                .CountAsync(ct);

            var totalSeats = await db.Seats
                .Where(s => s.VenueId == ev.VenueId)
                .CountAsync(ct);

            var freeSeats = totalSeats - heldCount;
            if (freeSeats <= 0) continue;

            // BR-8: take next waitlist entry in join order (FIFO by JoinedAt)
            var next = await db.WaitlistEntries
                .Where(w => w.EventId == eventId && w.IsActive
                         && !w.OfferedAt.HasValue
                         && w.SeatCount <= freeSeats)
                .OrderBy(w => w.JoinedAt)
                .FirstOrDefaultAsync(ct);

            if (next is null) continue;

            // Send offer — holds for 15 min (BR-8)
            next.SendOffer(now);
            await db.SaveChangesAsync(ct);

            // Notify customer
            var customer = await db.Users.FindAsync([next.CustomerId], ct);
            if (customer is not null)
            {
                try
                {
                    await msg.SendEmailAsync(new(
                        customer.Email,
                        $"Seats available — {ev.Title}",
                        $"Hi {customer.FirstName},\n\n" +
                        $"Good news! {next.SeatCount} seat(s) are now available for \"{ev.Title}\".\n" +
                        $"This offer is held for you until {next.OfferExpiresAt:t} UTC.\n\n" +
                        $"Book now before the offer expires!\nTixHub"), ct);
                }
                catch { /* NFR-6: messaging failure must not block */ }
            }

            logger.LogInformation(
                "Waitlist offer sent to customer {CustomerId} for event {EventId}.",
                next.CustomerId, eventId);
        }

        // Expire stale offers — move to next customer in line
        var expiredOffers = await db.WaitlistEntries
            .Where(w => w.IsActive && w.OfferExpiresAt.HasValue && w.OfferExpiresAt < now)
            .ToListAsync(ct);

        foreach (var entry in expiredOffers)
            entry.Remove(); // offer not used → entry removed, next wake picks the next person

        if (expiredOffers.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Expired {N} waitlist offers.", expiredOffers.Count);
        }
    }
}
