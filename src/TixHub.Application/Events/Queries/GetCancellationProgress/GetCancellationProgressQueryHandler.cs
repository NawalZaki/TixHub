using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Events.Queries.GetCancellationProgress;

public sealed class GetCancellationProgressQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCancellationProgressQuery, Result<CancellationProgressResponse>>
{
    public async Task<Result<CancellationProgressResponse>> Handle(
        GetCancellationProgressQuery request, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure<CancellationProgressResponse>(
            Error.NotFound("Event", request.EventId));

        if (ev.OrganizerId != request.OrganizerId)
            return Result.Failure<CancellationProgressResponse>(Error.Unauthorized());

        var orders = await db.Orders
            .Where(o => o.EventId == request.EventId)
            .Select(o => o.Status)
            .ToListAsync(ct);

        var refunded = orders.Count(s => s == OrderStatus.Refunded);
        var confirmed = orders.Count(s => s == OrderStatus.Confirmed); // still pending refund
        var total = orders.Count(s => s != OrderStatus.PendingPayment && s != OrderStatus.Expired);

        return new CancellationProgressResponse(
            ev.Id, ev.Title, total, refunded, confirmed, 0); // failed tracked in outbox (future)
    }
}
