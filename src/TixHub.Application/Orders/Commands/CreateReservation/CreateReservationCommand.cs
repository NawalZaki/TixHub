using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.CreateReservation;

public sealed record CreateReservationCommand(
    Guid CustomerId,
    Guid EventId,
    IReadOnlyList<Guid> SeatIds) : IRequest<Result<CreateReservationResponse>>;

public sealed record CreateReservationResponse(
    Guid ReservationId,
    DateTime ExpiresAt,
    IReadOnlyList<Guid> UnavailableSeats);
