using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetCancellationProgress;

/// <summary>US-9.2: Organizer tracks refund progress after cancelling.</summary>
public sealed record GetCancellationProgressQuery(Guid OrganizerId, Guid EventId)
    : IRequest<Result<CancellationProgressResponse>>;

public sealed record CancellationProgressResponse(
    Guid EventId,
    string EventTitle,
    int TotalOrders,
    int Refunded,
    int Pending,
    int Failed);
