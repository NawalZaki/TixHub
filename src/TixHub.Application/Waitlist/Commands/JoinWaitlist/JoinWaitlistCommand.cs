using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Waitlist.Commands.JoinWaitlist;

/// <summary>US-10.1: Customer joins the waitlist of a sold-out event.</summary>
public sealed record JoinWaitlistCommand(Guid CustomerId, Guid EventId, int SeatCount)
    : IRequest<Result<Guid>>;
