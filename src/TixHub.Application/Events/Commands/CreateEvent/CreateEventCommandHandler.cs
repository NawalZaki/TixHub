using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Events;

namespace TixHub.Application.Events.Commands.CreateEvent;

public sealed class CreateEventCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateEventCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken ct)
    {
        // Verify venue belongs to organizer
        var venue = await db.Venues.FindAsync([request.VenueId], ct);
        if (venue is null) return Result.Failure<Guid>(Error.NotFound("Venue", request.VenueId));
        if (venue.OwnerId != request.OrganizerId)
            return Result.Failure<Guid>(Error.Unauthorized("Venue does not belong to you."));

        var result = Event.Create(
            request.OrganizerId, request.VenueId,
            request.Title, request.Description, request.Category, request.City,
            request.StartsAt, request.EndsAt, request.SalesOpenAt);

        if (result.IsFailure) return Result.Failure<Guid>(result.Error);

        db.Events.Add(result.Value);
        await db.SaveChangesAsync(ct);
        return result.Value.Id;
    }
}
