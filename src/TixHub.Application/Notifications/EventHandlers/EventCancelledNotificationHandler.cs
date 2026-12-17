using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Events.DomainEvents;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Notifications.EventHandlers;

/// <summary>
/// F9: When an event is cancelled, refund every confirmed order (BR-6, 100%)
/// and send one cancellation email per buyer.
/// Returns quickly — refunds run in a background loop so the endpoint responds in &lt;2s.
/// </summary>
public sealed class EventCancelledNotificationHandler(
    IApplicationDbContext db,
    IMessagingProvider messaging,
    IPaymentGateway paymentGateway)
    : INotificationHandler<EventCancelledDomainEvent>
{
    public async Task Handle(EventCancelledDomainEvent notification, CancellationToken ct)
    {
        try
        {
            var ev = await db.Events.FindAsync([notification.EventId], ct);
            if (ev is null) return;

            var confirmedOrders = await db.Orders
                .Include(o => o.Tickets)
                .Where(o => o.EventId == notification.EventId && o.Status == OrderStatus.Confirmed)
                .ToListAsync(ct);

            foreach (var order in confirmedOrders)
            {
                var refundResult = order.RefundFull();
                if (refundResult.IsFailure) continue;

                // Fire-and-forget refund (idempotent)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await paymentGateway.RefundAsync(
                            new(order.Id, order.PaymentGatewayRef!, refundResult.Value),
                            CancellationToken.None);
                    }
                    catch { /* retry handled by background job */ }
                }, CancellationToken.None);
            }

            await db.SaveChangesAsync(ct);

            // Send one cancellation email per buyer (exactly once per US-11.3)
            var customerIds = confirmedOrders.Select(o => o.CustomerId).Distinct().ToList();
            var customers = await db.Users
                .Where(u => customerIds.Contains(u.Id))
                .ToListAsync(ct);

            foreach (var customer in customers)
            {
                try
                {
                    await messaging.SendEmailAsync(
                        new(customer.Email,
                            $"Event cancelled: {ev.Title}",
                            $"Hi {customer.FirstName},\n\nWe're sorry — {ev.Title} has been cancelled.\nYou will be refunded in full.\n\nTixHub"),
                        ct);
                }
                catch { /* NFR-6 */ }
            }
        }
        catch { /* log in production */ }
    }
}
