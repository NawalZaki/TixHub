using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Events.Enums;

namespace TixHub.Application.Events.Queries.ListEvents;

public sealed class ListEventsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ListEventsQuery, Result<ListEventsResponse>>
{
    public async Task<Result<ListEventsResponse>> Handle(ListEventsQuery request, CancellationToken ct)
    {
        var pageSize = Math.Min(request.PageSize, 50); // F4: max 50 per page

        var query = db.Events
            .Where(e => e.State != EventState.Draft && e.State != EventState.Cancelled)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.City))
            query = query.Where(e => e.City == request.City);

        if (!string.IsNullOrWhiteSpace(request.Category))
            query = query.Where(e => e.Category == request.Category);

        if (request.FromDate.HasValue)
            query = query.Where(e => e.StartsAt >= request.FromDate.Value);

        if (request.ToDate.HasValue)
            query = query.Where(e => e.StartsAt <= request.ToDate.Value);

        var total = await query.CountAsync(ct);

        var events = await query
            .OrderBy(e => e.StartsAt)
            .Skip((request.Page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new
            {
                e.Id, e.Title, e.Category, e.City, e.StartsAt, e.State,
                MinPrice = e.TicketCategories.Min(tc => (decimal?)tc.Price) ?? 0m
            })
            .ToListAsync(ct);

        var items = events
            .Select(e => new EventSummary(e.Id, e.Title, e.Category, e.City, e.StartsAt, e.State.ToString(), e.MinPrice))
            .ToList();

        return new ListEventsResponse(items, total, request.Page, pageSize);
    }
}
