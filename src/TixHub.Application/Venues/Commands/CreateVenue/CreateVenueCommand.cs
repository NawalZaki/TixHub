using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Venues.Commands.CreateVenue;

public sealed record CreateVenueCommand(
    Guid OrganizerId,
    string Name,
    string Address,
    string City,
    int Capacity) : IRequest<Result<Guid>>;
