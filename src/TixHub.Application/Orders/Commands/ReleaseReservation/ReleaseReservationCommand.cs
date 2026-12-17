using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.ReleaseReservation;

/// <summary>US-5.3: Customer releases their reservation before it expires.</summary>
public sealed record ReleaseReservationCommand(Guid CustomerId, Guid ReservationId) : IRequest<Result>;
