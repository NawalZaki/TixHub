using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.GrantRole;

public sealed class GrantRoleCommandHandler(IApplicationDbContext db)
    : IRequestHandler<GrantRoleCommand, Result>
{
    public async Task<Result> Handle(GrantRoleCommand request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.TargetUserId, ct);
        if (user is null)
            return Result.Failure(Error.NotFound("User", request.TargetUserId));

        var result = user.GrantRole(request.Role);
        if (result.IsFailure) return result;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
