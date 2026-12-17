using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Events.Enums;
using TixHub.Domain.Waitlist;

namespace TixHub.Application.Waitlist.Commands.JoinWaitlist;

public sealed class JoinWaitlistCommandHandler(IApplicationDbContext db)
    : IRequestHandler<JoinWaitlistCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(JoinWaitlistCommand request, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure<Guid>(Error.NotFound("Event", request.EventId));

        if (ev.State != EventState.SoldOut)
            return Result.Failure<Guid>(Error.BusinessRule(
                "Waitlist.EventNotSoldOut", "Can only join waitlist for sold-out events."));

        // A customer cannot join the same event's waitlist twice
        var alreadyJoined = await db.WaitlistEntries
            .AnyAsync(w => w.EventId == request.EventId
                        && w.CustomerId == request.CustomerId
                        && w.IsActive, ct);

        if (alreadyJoined)
            return Result.Failure<Guid>(Error.Conflict("Waitlist.AlreadyJoined"));

        if (request.SeatCount < 1 || request.SeatCount > 6)
            return Result.Failure<Guid>(Error.Validation("SeatCount",
                "Seat count must be between 1 and 6."));

        var entry = WaitlistEntry.Create(request.EventId, request.CustomerId,
            request.SeatCount, DateTime.UtcNow);

        db.WaitlistEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return entry.Id;
    }
}
