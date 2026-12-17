using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders;

namespace TixHub.Application.Orders.Commands.CreateReservation;

public sealed class CreateReservationCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateReservationCommand, Result<CreateReservationResponse>>
{
    // BR-3: max 6 seats per customer per event
    private const int MaxSeatsPerCustomerPerEvent = 6;

    public async Task<Result<CreateReservationResponse>> Handle(
        CreateReservationCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // Check event is on sale
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure<CreateReservationResponse>(Error.NotFound("Event", request.EventId));
        if (!ev.IsSalesOpen)
            return Result.Failure<CreateReservationResponse>(
                Error.BusinessRule("Event.NotOnSale", "Event is not currently on sale."));

        // BR-3: count existing active reservations + confirmed orders for this customer/event
        var alreadyHeld = await db.Reservations
            .Where(r => r.CustomerId == request.CustomerId &&
                        r.EventId == request.EventId &&
                        !r.IsReleased &&
                        r.ExpiresAt > now)
            .SelectMany(r => r.Seats)
            .CountAsync(ct);

        alreadyHeld += await db.Orders
            .Where(o => o.CustomerId == request.CustomerId &&
                        o.EventId == request.EventId &&
                        (int)o.Status == 2) // Confirmed
            .SelectMany(o => o.Tickets)
            .CountAsync(ct);

        if (alreadyHeld + request.SeatIds.Count > MaxSeatsPerCustomerPerEvent)
            return Result.Failure<CreateReservationResponse>(
                Error.BusinessRule("Reservation.SeatLimitExceeded",
                    $"You may hold at most {MaxSeatsPerCustomerPerEvent} seats per event."));

        // BR-1: find unavailable seats (held by another active reservation or confirmed order)
        var activelySoldSeatIds = await db.Reservations
            .Where(r => r.EventId == request.EventId &&
                        !r.IsReleased &&
                        r.ExpiresAt > now)
            .SelectMany(r => r.Seats.Select(s => s.SeatId))
            .Union(db.Orders
                .Where(o => o.EventId == request.EventId && (int)o.Status == 2)
                .SelectMany(o => o.Tickets.Select(t => t.SeatId)))
            .ToListAsync(ct);

        var unavailable = request.SeatIds.Intersect(activelySoldSeatIds).ToList();
        if (unavailable.Count > 0)
            return Result.Success(new CreateReservationResponse(
                Guid.Empty, DateTime.MinValue, unavailable));

        var reservation = SeatReservation.Create(request.CustomerId, request.EventId,
            request.SeatIds, now);
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(ct);

        return new CreateReservationResponse(reservation.Id, reservation.ExpiresAt, []);
    }
}
