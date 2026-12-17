using MediatR;

namespace TixHub.Domain.Events.DomainEvents;

public sealed record EventCancelledDomainEvent(Guid EventId) : INotification;
