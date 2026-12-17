using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Queries.GetMyTickets;

public sealed record GetMyTicketsQuery(Guid CustomerId, Guid OrderId)
    : IRequest<Result<GetMyTicketsResponse>>;

public sealed record TicketDto(
    Guid TicketId,
    Guid SeatId,
    string SeatDisplay,
    string UniqueCode,
    decimal Price,
    bool IsValid,
    bool IsUsed,
    string QrCodeBase64);

public sealed record GetMyTicketsResponse(Guid OrderId, IReadOnlyList<TicketDto> Tickets);
