using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.PublishEvent;

public sealed record PublishEventCommand(Guid OrganizerId, Guid EventId) : IRequest<Result>;
