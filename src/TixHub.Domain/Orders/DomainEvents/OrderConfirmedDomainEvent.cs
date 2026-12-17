using MediatR;

namespace TixHub.Domain.Orders.DomainEvents;

public sealed record OrderConfirmedDomainEvent(Guid OrderId, Guid CustomerId, Guid EventId) : INotification;
