using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.ReleaseReservation;

public sealed class ReleaseReservationCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ReleaseReservationCommand, Result>
{
    public async Task<Result> Handle(ReleaseReservationCommand request, CancellationToken ct)
    {
        var reservation = await db.Reservations
            .FirstOrDefaultAsync(r => r.Id == request.ReservationId, ct);

        if (reservation is null)
            return Result.Failure(Error.NotFound("Reservation", request.ReservationId));

        if (reservation.CustomerId != request.CustomerId)
            return Result.Failure(Error.Unauthorized());

        if (!reservation.IsActive(DateTime.UtcNow))
            return Result.Failure(Error.BusinessRule("Reservation.AlreadyInactive",
                "Reservation is already expired or released."));

        reservation.Release();
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
