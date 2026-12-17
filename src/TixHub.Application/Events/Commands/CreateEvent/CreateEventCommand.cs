using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.CreateEvent;

public sealed record CreateEventCommand(
    Guid OrganizerId,
    Guid VenueId,
    string Title,
    string Description,
    string Category,
    string City,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime? SalesOpenAt = null) : IRequest<Result<Guid>>;
