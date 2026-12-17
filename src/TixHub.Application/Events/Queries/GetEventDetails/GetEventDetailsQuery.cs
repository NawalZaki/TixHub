using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetEventDetails;

public sealed record GetEventDetailsQuery(Guid EventId) : IRequest<Result<EventDetailsResponse>>;

public sealed record TicketCategoryDetail(
    Guid Id, string Name, decimal Price, decimal? EarlyBirdPrice, DateTime? EarlyBirdEndsAt, int SeatCount);

public sealed record EventDetailsResponse(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string City,
    DateTime StartsAt,
    DateTime EndsAt,
    string State,
    IReadOnlyList<TicketCategoryDetail> TicketCategories);
