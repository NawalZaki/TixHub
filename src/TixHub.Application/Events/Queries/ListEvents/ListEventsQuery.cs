using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.ListEvents;

public sealed record ListEventsQuery(
    string? City = null,
    string? Category = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Page = 1,
    int PageSize = 50) : IRequest<Result<ListEventsResponse>>;

public sealed record EventSummary(
    Guid Id,
    string Title,
    string Category,
    string City,
    DateTime StartsAt,
    string State,
    decimal MinPrice);

public sealed record ListEventsResponse(IReadOnlyList<EventSummary> Items, int Total, int Page, int PageSize);
