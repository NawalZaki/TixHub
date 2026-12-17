using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Events;

namespace TixHub.Application.Events.Commands.AddTicketCategory;

public sealed class AddTicketCategoryCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AddTicketCategoryCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddTicketCategoryCommand request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

        if (ev is null) return Result.Failure<Guid>(Error.NotFound("Event", request.EventId));
        if (ev.OrganizerId != request.OrganizerId)
            return Result.Failure<Guid>(Error.Unauthorized());

        var category = TicketCategory.Create(
            request.EventId, request.Name, request.Price,
            request.EarlyBirdPrice, request.EarlyBirdEndsAt);

        // Check no seat assigned to another category in this event
        var alreadyAssigned = await db.TicketCategorySeats
            .Where(tcs => ev.TicketCategories.Select(tc => tc.Id).Contains(tcs.TicketCategoryId)
                          && request.SeatIds.Contains(tcs.SeatId))
            .AnyAsync(ct);

        if (alreadyAssigned)
            return Result.Failure<Guid>(Error.BusinessRule(
                "TicketCategory.SeatAlreadyAssigned",
                "One or more seats are already assigned to another ticket category."));

        foreach (var seatId in request.SeatIds)
            category.AssignSeat(seatId);

        var addResult = ev.AddTicketCategory(category);
        if (addResult.IsFailure) return Result.Failure<Guid>(addResult.Error);

        db.TicketCategories.Add(category);

        // Persist seat assignments to join table
        foreach (var seatId in request.SeatIds)
            db.TicketCategorySeats.Add(new() { TicketCategoryId = category.Id, SeatId = seatId });

        await db.SaveChangesAsync(ct);
        return category.Id;
    }
}
