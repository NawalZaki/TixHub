using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Waitlist.Commands.LeaveWaitlist;

public sealed class LeaveWaitlistCommandHandler(IApplicationDbContext db)
    : IRequestHandler<LeaveWaitlistCommand, Result>
{
    public async Task<Result> Handle(LeaveWaitlistCommand request, CancellationToken ct)
    {
        var entry = await db.WaitlistEntries
            .FirstOrDefaultAsync(w => w.EventId == request.EventId
                                   && w.CustomerId == request.CustomerId
                                   && w.IsActive, ct);

        if (entry is null)
            return Result.Failure(Error.NotFound("WaitlistEntry", request.CustomerId));

        entry.Remove();
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
