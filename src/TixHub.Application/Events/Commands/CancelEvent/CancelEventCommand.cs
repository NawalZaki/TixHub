using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.CancelEvent;

/// <summary>
/// US-9.1: Organizer cancels their event.
/// Returns immediately (within 2s) — bulk refunds run as a background job.
/// </summary>
public sealed record CancelEventCommand(Guid OrganizerId, Guid EventId) : IRequest<Result>;
