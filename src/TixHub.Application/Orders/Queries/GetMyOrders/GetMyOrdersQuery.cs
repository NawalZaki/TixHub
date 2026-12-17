using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Queries.GetMyOrders;

public sealed record GetMyOrdersQuery(Guid CustomerId, int Page = 1, int PageSize = 20)
    : IRequest<Result<GetMyOrdersResponse>>;

public sealed record OrderDto(
    Guid OrderId,
    Guid EventId,
    string EventTitle,
    decimal Total,
    string Status,
    DateTime CreatedAt,
    int TicketCount);

public sealed record GetMyOrdersResponse(IReadOnlyList<OrderDto> Items, int Total, int Page, int PageSize);
