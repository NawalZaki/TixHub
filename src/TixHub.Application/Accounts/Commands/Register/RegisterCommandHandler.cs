using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Accounts;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.Register;

public sealed class RegisterCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher hasher,
    IJwtTokenGenerator jwtGenerator)
    : IRequestHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> Handle(RegisterCommand request, CancellationToken ct)
    {
        var exists = await db.Users.AnyAsync(u => u.Email == request.Email.ToLower(), ct);
        if (exists)
            return Result.Failure<RegisterResponse>(Error.Conflict("User.Email"));

        var hash = hasher.Hash(request.Password);
        var userResult = User.Create(request.FirstName, request.LastName, request.Email, hash);
        if (userResult.IsFailure) return Result.Failure<RegisterResponse>(userResult.Error);

        db.Users.Add(userResult.Value);
        await db.SaveChangesAsync(ct);

        var token = jwtGenerator.GenerateToken(userResult.Value);
        return new RegisterResponse(userResult.Value.Id, token);
    }
}
