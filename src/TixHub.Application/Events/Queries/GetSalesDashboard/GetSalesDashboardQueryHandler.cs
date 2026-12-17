using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Events.Queries.GetSalesDashboard;

public sealed class GetSalesDashboardQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSalesDashboardQuery, Result<SalesDashboardResponse>>
{
    public async Task<Result<SalesDashboardResponse>> Handle(
        GetSalesDashboardQuery request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

        if (ev is null) return Result.Failure<SalesDashboardResponse>(
            Error.NotFound("Event", request.EventId));

        if (ev.OrganizerId != request.OrganizerId)
            return Result.Failure<SalesDashboardResponse>(Error.Unauthorized());

        // Only confirmed orders (not cancelled/refunded) — US-12 AC
        var tickets = await db.Orders
            .Where(o => o.EventId == request.EventId && o.Status == OrderStatus.Confirmed)
            .SelectMany(o => o.Tickets.Select(t => new { t.SeatId, t.Price, o.CreatedAt }))
            .ToListAsync(ct);

        // Category lookup via join table
        var categorySeatMap = await db.TicketCategorySeats
            .Where(tcs => ev.TicketCategories.Select(tc => tc.Id).Contains(tcs.TicketCategoryId))
            .ToListAsync(ct);

        var categoryNameBySeat = categorySeatMap
            .GroupBy(x => x.SeatId)
            .ToDictionary(
                g => g.Key,
                g => ev.TicketCategories
                    .FirstOrDefault(tc => tc.Id == g.First().TicketCategoryId)?.Name ?? "Unknown");

        // By category
        var byCategory = tickets
            .GroupBy(t => categoryNameBySeat.GetValueOrDefault(t.SeatId, "Unknown"))
            .Select(g => new CategorySales(g.Key, g.Count(), g.Sum(t => t.Price)))
            .OrderByDescending(c => c.Revenue)
            .ToList();

        // By day
        var byDay = tickets
            .GroupBy(t => DateOnly.FromDateTime(t.CreatedAt))
            .Select(g => new DailySales(g.Key, g.Count(), g.Sum(t => t.Price)))
            .OrderBy(d => d.Date)
            .ToList();

        return new SalesDashboardResponse(
            ev.Id, ev.Title,
            tickets.Count, tickets.Sum(t => t.Price),
            byCategory, byDay);
    }
}
