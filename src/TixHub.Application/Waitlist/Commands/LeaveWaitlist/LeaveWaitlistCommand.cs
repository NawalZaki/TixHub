using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Waitlist.Commands.LeaveWaitlist;

/// <summary>US-10.3: Customer leaves the waitlist.</summary>
public sealed record LeaveWaitlistCommand(Guid CustomerId, Guid EventId) : IRequest<Result>;
