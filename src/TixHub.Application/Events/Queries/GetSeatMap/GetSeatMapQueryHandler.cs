using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Events.Queries.GetSeatMap;

/// <summary>
/// NFR-3: seat map may lag real status by at most 5 seconds (acceptable for queries).
/// BR-1: actual reservation uses live status, not this cache.
/// </summary>
public sealed class GetSeatMapQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSeatMapQuery, Result<SeatMapResponse>>
{
    public async Task<Result<SeatMapResponse>> Handle(GetSeatMapQuery request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

        if (ev is null)
            return Result.Failure<SeatMapResponse>(Error.NotFound("Event", request.EventId));

        // Load all venue seats
        var seats = await db.Seats
            .Where(s => s.VenueId == ev.VenueId)
            .ToListAsync(ct);

        // Category → seats mapping from join table
        var categorySeatMap = await db.TicketCategorySeats
            .Where(tcs => ev.TicketCategories.Select(tc => tc.Id).Contains(tcs.TicketCategoryId))
            .ToListAsync(ct);

        var now = DateTime.UtcNow;

        // Seats currently reserved or sold (unavailable)
        var heldSeatIds = await db.Reservations
            .Where(r => r.EventId == request.EventId && !r.IsReleased && r.ExpiresAt > now)
            .SelectMany(r => r.Seats.Select(s => s.SeatId))
            .Union(db.Orders
                .Where(o => o.EventId == request.EventId && o.Status == OrderStatus.Confirmed)
                .SelectMany(o => o.Tickets.Select(t => t.SeatId)))
            .ToListAsync(ct);

        var heldSet = heldSeatIds.ToHashSet();

        // Build category lookup
        var categoryBySeat = categorySeatMap.ToDictionary(
            x => x.SeatId,
            x => ev.TicketCategories.FirstOrDefault(tc => tc.Id == x.TicketCategoryId));

        var seatMapSeats = seats.Select(seat =>
        {
            var cat = categoryBySeat.GetValueOrDefault(seat.Id);
            return new SeatMapSeat(
                seat.Id,
                seat.Section,
                seat.Row,
                seat.Number,
                IsAvailable: !heldSet.Contains(seat.Id),
                TicketCategoryName: cat?.Name,
                Price: cat?.PriceAt(now));
        }).ToList();

        return new SeatMapResponse(request.EventId, seatMapSeats);
    }
}
