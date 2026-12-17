using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Orders.DomainEvents;

namespace TixHub.Application.Notifications.EventHandlers;

/// <summary>US-11.3: Email when order is cancelled or refunded.</summary>
public sealed class OrderCancelledNotificationHandler(
    IApplicationDbContext db,
    IMessagingProvider messaging)
    : INotificationHandler<OrderCancelledDomainEvent>
{
    public async Task Handle(OrderCancelledDomainEvent notification, CancellationToken ct)
    {
        try
        {
            var customer = await db.Users.FindAsync([notification.CustomerId], ct);
            if (customer is null) return;

            var body = $"""
                Hi {customer.FirstName},

                Your order has been cancelled and you will receive a refund of {notification.RefundAmount:C}.

                TixHub
                """;

            await messaging.SendEmailAsync(
                new(customer.Email, "Your order has been cancelled", body), ct);
        }
        catch { /* NFR-6 */ }
    }
}
