using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Events.Commands.AddTicketCategory;

public sealed record AddTicketCategoryCommand(
    Guid OrganizerId,
    Guid EventId,
    string Name,
    decimal Price,
    IReadOnlyList<Guid> SeatIds,
    decimal? EarlyBirdPrice = null,
    DateTime? EarlyBirdEndsAt = null) : IRequest<Result<Guid>>;
