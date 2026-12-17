using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.AssignGateStaff;

/// <summary>US-1.3: Organizer assigns gate staff to their event.</summary>
public sealed record AssignGateStaffCommand(Guid OrganizerId, Guid EventId, Guid StaffUserId)
    : IRequest<Result>;
