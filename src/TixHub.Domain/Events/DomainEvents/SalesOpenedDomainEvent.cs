using MediatR;

namespace TixHub.Domain.Events.DomainEvents;

public sealed record SalesOpenedDomainEvent(Guid EventId) : INotification;
