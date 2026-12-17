using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.PublishEvent;

public sealed class PublishEventCommandHandler(IApplicationDbContext db)
    : IRequestHandler<PublishEventCommand, Result>
{
    public async Task<Result> Handle(PublishEventCommand request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

        if (ev is null) return Result.Failure(Error.NotFound("Event", request.EventId));
        if (ev.OrganizerId != request.OrganizerId) return Result.Failure(Error.Unauthorized());

        // Load all venue seat IDs to validate full coverage
        var venueSeatIds = await db.Seats
            .Where(s => s.VenueId == ev.VenueId)
            .Select(s => s.Id)
            .ToListAsync(ct);

        var result = ev.Publish(venueSeatIds);
        if (result.IsFailure) return result;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
