using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Queries.GetAttendance;

/// <summary>US-13.2: Organizer sees live attendance (lags ≤10s per NFR).</summary>
public sealed record GetAttendanceQuery(Guid OrganizerId, Guid EventId)
    : IRequest<Result<AttendanceResponse>>;

public sealed record AttendanceResponse(
    Guid EventId,
    int TotalTickets,
    int AdmittedCount,
    int RemainingCount,
    DateTime AsOf);
