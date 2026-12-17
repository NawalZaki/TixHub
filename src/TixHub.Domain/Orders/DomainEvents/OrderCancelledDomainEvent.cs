using MediatR;

namespace TixHub.Domain.Orders.DomainEvents;

public sealed record OrderCancelledDomainEvent(Guid OrderId, Guid CustomerId, decimal RefundAmount) : INotification;
