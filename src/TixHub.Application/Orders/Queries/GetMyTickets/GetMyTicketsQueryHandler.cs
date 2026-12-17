using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Orders.Queries.GetMyTickets;

public sealed class GetMyTicketsQueryHandler(IApplicationDbContext db, IQrCodeGenerator qrGenerator)
    : IRequestHandler<GetMyTicketsQuery, Result<GetMyTicketsResponse>>
{
    public async Task<Result<GetMyTicketsResponse>> Handle(GetMyTicketsQuery request, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.Tickets)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, ct);

        if (order is null)
            return Result.Failure<GetMyTicketsResponse>(Error.NotFound("Order", request.OrderId));

        // NFR-9: customers only see their own orders
        if (order.CustomerId != request.CustomerId)
            return Result.Failure<GetMyTicketsResponse>(Error.Unauthorized());

        // Load seat display names
        var seatIds = order.Tickets.Select(t => t.SeatId).ToList();
        var seats = await db.Seats
            .Where(s => seatIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.DisplayName, ct);

        var tickets = order.Tickets.Select(t =>
        {
            var qr = qrGenerator.GenerateBase64(t.UniqueCode);
            return new TicketDto(
                t.Id,
                t.SeatId,
                seats.GetValueOrDefault(t.SeatId, "?"),
                t.UniqueCode,
                t.Price,
                t.IsValid,
                t.IsUsed,
                qr);
        }).ToList();

        return new GetMyTicketsResponse(order.Id, tickets);
    }
}
