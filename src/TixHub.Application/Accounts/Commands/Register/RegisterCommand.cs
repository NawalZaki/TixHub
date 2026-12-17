using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.Register;

public sealed record RegisterCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password) : IRequest<Result<RegisterResponse>>;

public sealed record RegisterResponse(Guid UserId, string Token);
