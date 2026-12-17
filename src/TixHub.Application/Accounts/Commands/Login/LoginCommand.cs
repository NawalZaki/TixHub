using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<LoginResponse>>;

public sealed record LoginResponse(Guid UserId, string Token);
