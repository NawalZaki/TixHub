using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Queries.GetMyOrders;

public sealed class GetMyOrdersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetMyOrdersQuery, Result<GetMyOrdersResponse>>
{
    public async Task<Result<GetMyOrdersResponse>> Handle(GetMyOrdersQuery request, CancellationToken ct)
    {
        var pageSize = Math.Min(request.PageSize, 50);

        var query = db.Orders.Where(o => o.CustomerId == request.CustomerId);
        var total = await query.CountAsync(ct);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((request.Page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id, o.EventId, o.Total, o.Status, o.CreatedAt,
                TicketCount = o.Tickets.Count(),
                EventTitle = db.Events
                    .Where(e => e.Id == o.EventId)
                    .Select(e => e.Title)
                    .FirstOrDefault() ?? string.Empty
            })
            .ToListAsync(ct);

        var items = orders.Select(o => new OrderDto(
            o.Id, o.EventId, o.EventTitle, o.Total, o.Status.ToString(), o.CreatedAt, o.TicketCount
        )).ToList();

        return new GetMyOrdersResponse(items, total, request.Page, pageSize);
    }
}
