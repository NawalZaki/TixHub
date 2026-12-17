using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Accounts.Enums;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.AssignGateStaff;

public sealed class AssignGateStaffCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AssignGateStaffCommand, Result>
{
    public async Task<Result> Handle(AssignGateStaffCommand request, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure(Error.NotFound("Event", request.EventId));
        if (ev.OrganizerId != request.OrganizerId) return Result.Failure(Error.Unauthorized());

        var staff = await db.Users.FindAsync([request.StaffUserId], ct);
        if (staff is null) return Result.Failure(Error.NotFound("User", request.StaffUserId));
        if (!staff.HasRole(Role.GateStaff))
            return Result.Failure(Error.BusinessRule("User.NotGateStaff",
                "User does not have the GateStaff role."));

        ev.AssignGateStaff(request.StaffUserId);

        // Persist to join table
        var exists = await db.EventGateStaff
            .AnyAsync(x => x.EventId == request.EventId && x.UserId == request.StaffUserId, ct);
        if (!exists)
            db.EventGateStaff.Add(new EventGateStaff
            {
                EventId = request.EventId,
                UserId = request.StaffUserId
            });

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
