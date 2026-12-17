using MediatR;
using TixHub.Domain.Accounts.Enums;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Accounts.Commands.GrantRole;

public sealed record GrantRoleCommand(Guid TargetUserId, Role Role) : IRequest<Result>;
