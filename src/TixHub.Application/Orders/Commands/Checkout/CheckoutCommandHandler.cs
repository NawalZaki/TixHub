using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders;

namespace TixHub.Application.Orders.Commands.Checkout;

public sealed class CheckoutCommandHandler(
    IApplicationDbContext db,
    IPaymentGateway paymentGateway)
    : IRequestHandler<CheckoutCommand, Result<CheckoutResponse>>
{
    public async Task<Result<CheckoutResponse>> Handle(CheckoutCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var reservation = await db.Reservations
            .Include(r => r.Seats)
            .FirstOrDefaultAsync(r => r.Id == request.ReservationId, ct);

        if (reservation is null)
            return Result.Failure<CheckoutResponse>(Error.NotFound("Reservation", request.ReservationId));

        if (reservation.CustomerId != request.CustomerId)
            return Result.Failure<CheckoutResponse>(Error.Unauthorized());

        if (!reservation.IsActive(now))
            return Result.Failure<CheckoutResponse>(
                Error.BusinessRule("Reservation.Expired", "Reservation has expired."));

        var ev = await db.Events.FindAsync([reservation.EventId], ct);
        if (ev is null) return Result.Failure<CheckoutResponse>(Error.NotFound("Event", reservation.EventId));

        // Calculate total using BR-9 price logic
        var categories = await db.TicketCategories
            .Where(tc => tc.EventId == reservation.EventId)
            .ToListAsync(ct);

        var seatIds = reservation.Seats.Select(s => s.SeatId).ToList();
        var total = 0m;
        foreach (var seatId in seatIds)
        {
            var cat = categories.FirstOrDefault(c => c.SeatIds.Contains(seatId));
            if (cat is null) return Result.Failure<CheckoutResponse>(
                Error.BusinessRule("Order.SeatHasNoCategory", $"Seat {seatId} has no ticket category."));
            total += cat.PriceAt(reservation.CreatedAt);
        }

        // BR-4: idempotency — check no existing confirmed order for this reservation
        var existingOrder = await db.Orders.FirstOrDefaultAsync(
            o => o.ReservationId == reservation.Id, ct);

        if (existingOrder is { Status: Domain.Orders.Enums.OrderStatus.Confirmed })
            return new CheckoutResponse(existingOrder.Id, "Confirmed");

        // Create order
        var order = Order.Create(request.CustomerId, reservation.EventId,
            reservation.Id, total, ev.StartsAt);

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct); // persist order before payment

        // Charge payment (runs async; a slow gateway must not block others - NFR-7)
        var charge = await paymentGateway.ChargeAsync(
            new(order.Id, request.CustomerId, total), ct);

        if (charge.Result == PaymentResult.Success)
        {
            // Check reservation still valid after payment completes
            if (reservation.IsExpired(DateTime.UtcNow))
            {
                // BR: seats no longer available — refund fully
                await paymentGateway.RefundAsync(
                    new(order.Id, charge.Reference!, total), ct);
                order.Expire();
                await db.SaveChangesAsync(ct);
                return new CheckoutResponse(order.Id, "Expired",
                    "Reservation expired during payment; you have been refunded.");
            }

            var tickets = seatIds.Select(seatId =>
            {
                var cat = categories.First(c => c.SeatIds.Contains(seatId));
                return Ticket.Create(order.Id, reservation.EventId, seatId, cat.PriceAt(reservation.CreatedAt));
            });

            order.Confirm(charge.Reference!, tickets);
            reservation.Release();
            await db.SaveChangesAsync(ct);
            return new CheckoutResponse(order.Id, "Confirmed");
        }

        return new CheckoutResponse(order.Id, "Failed", charge.FailureReason);
    }
}
