using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetSeatMap;

public sealed record GetSeatMapQuery(Guid EventId) : IRequest<Result<SeatMapResponse>>;

public sealed record SeatMapSeat(
    Guid SeatId,
    string Section,
    string Row,
    int Number,
    bool IsAvailable,
    string? TicketCategoryName,
    decimal? Price);

public sealed record SeatMapResponse(Guid EventId, IReadOnlyList<SeatMapSeat> Seats);
