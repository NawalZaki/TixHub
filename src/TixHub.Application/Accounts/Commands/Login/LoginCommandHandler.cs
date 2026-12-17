using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.Login;

public sealed class LoginCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher hasher,
    IJwtTokenGenerator jwtGenerator)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email.ToLower(), ct);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            return Result.Failure<LoginResponse>(Error.Unauthorized("Invalid email or password."));

        if (!user.IsActive)
            return Result.Failure<LoginResponse>(Error.Unauthorized("Account is deactivated."));

        var token = jwtGenerator.GenerateToken(user);
        return new LoginResponse(user.Id, token);
    }
}
