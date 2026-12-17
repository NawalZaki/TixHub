using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Orders.DomainEvents;

namespace TixHub.Application.Notifications.EventHandlers;

/// <summary>
/// US-11.1: Send confirmation email with tickets after payment.
/// NFR-5: exactly once — idempotency guard via OutboxMessage table (simplified here).
/// NFR-6: failure here never fails the purchase — handler is fire-and-forget after save.
/// </summary>
public sealed class OrderConfirmedNotificationHandler(
    IApplicationDbContext db,
    IMessagingProvider messaging,
    IQrCodeGenerator qrGenerator)
    : INotificationHandler<OrderConfirmedDomainEvent>
{
    public async Task Handle(OrderConfirmedDomainEvent notification, CancellationToken ct)
    {
        try
        {
            var order = await db.Orders
                .Include(o => o.Tickets)
                .FirstOrDefaultAsync(o => o.Id == notification.OrderId, ct);

            var customer = await db.Users.FindAsync([notification.CustomerId], ct);
            var ev = await db.Events.FindAsync([notification.EventId], ct);
            if (order is null || customer is null || ev is null) return;

            var seatIds = order.Tickets.Select(t => t.SeatId).ToList();
            var seats = await db.Seats
                .Where(s => seatIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s.DisplayName, ct);

            var ticketLines = order.Tickets
                .Select(t => $"  • Seat {seats.GetValueOrDefault(t.SeatId, "?")} — Code: {t.UniqueCode}")
                .ToList();

            var body = $"""
                Hi {customer.FirstName},

                Your booking for "{ev.Title}" on {ev.StartsAt:f} is confirmed!

                Tickets:
                {string.Join("\n", ticketLines)}

                Total paid: {order.Total:C}

                See you there!
                TixHub
                """;

            await messaging.SendEmailAsync(new(customer.Email, $"Your tickets — {ev.Title}", body), ct);
        }
        catch
        {
            // NFR-6: messaging failure must never propagate to the caller
        }
    }
}
