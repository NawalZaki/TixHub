using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.CancelEvent;

public sealed class CancelEventCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CancelEventCommand, Result>
{
    public async Task<Result> Handle(CancelEventCommand request, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([request.EventId], ct);

        if (ev is null)
            return Result.Failure(Error.NotFound("Event", request.EventId));

        if (ev.OrganizerId != request.OrganizerId)
            return Result.Failure(Error.Unauthorized("Only the organizer can cancel this event."));

        var cancelResult = ev.Cancel(DateTime.UtcNow);
        if (cancelResult.IsFailure) return cancelResult;

        // Mark all active reservations released immediately
        // so no new purchases sneak in after the response
        var activeReservations = await db.Reservations
            .Where(r => r.EventId == request.EventId && !r.IsReleased)
            .ToListAsync(ct);

        foreach (var r in activeReservations) r.Release();

        await db.SaveChangesAsync(ct);
        // Domain event EventCancelledDomainEvent triggers bulk refund job (F9)
        return Result.Success();
    }
}
