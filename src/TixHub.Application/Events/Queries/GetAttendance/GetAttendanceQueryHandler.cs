using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Application.Events.Queries.GetAttendance;

public sealed class GetAttendanceQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetAttendanceQuery, Result<AttendanceResponse>>
{
    public async Task<Result<AttendanceResponse>> Handle(GetAttendanceQuery request, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure<AttendanceResponse>(
            Error.NotFound("Event", request.EventId));

        if (ev.OrganizerId != request.OrganizerId)
            return Result.Failure<AttendanceResponse>(Error.Unauthorized());

        var tickets = await db.Orders
            .Where(o => o.EventId == request.EventId && o.Status == OrderStatus.Confirmed)
            .SelectMany(o => o.Tickets.Where(t => t.IsValid))
            .Select(t => new { t.IsUsed })
            .ToListAsync(ct);

        var total = tickets.Count;
        var admitted = tickets.Count(t => t.IsUsed);

        return new AttendanceResponse(
            request.EventId, total, admitted, total - admitted, DateTime.UtcNow);
    }
}
