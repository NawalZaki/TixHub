using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetEventDetails;

public sealed class GetEventDetailsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetEventDetailsQuery, Result<EventDetailsResponse>>
{
    public async Task<Result<EventDetailsResponse>> Handle(GetEventDetailsQuery request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

        if (ev is null)
            return Result.Failure<EventDetailsResponse>(Error.NotFound("Event", request.EventId));

        // Load seat counts from join table
        var categorySeatCounts = await db.TicketCategorySeats
            .Where(tcs => ev.TicketCategories.Select(tc => tc.Id).Contains(tcs.TicketCategoryId))
            .GroupBy(tcs => tcs.TicketCategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var categories = ev.TicketCategories.Select(tc => new TicketCategoryDetail(
            tc.Id,
            tc.Name,
            tc.Price,
            tc.EarlyBirdPrice,
            tc.EarlyBirdEndsAt,
            categorySeatCounts.FirstOrDefault(c => c.CategoryId == tc.Id)?.Count ?? 0
        )).ToList();

        return new EventDetailsResponse(
            ev.Id, ev.Title, ev.Description, ev.Category, ev.City,
            ev.StartsAt, ev.EndsAt, ev.State.ToString(), categories);
    }
}
