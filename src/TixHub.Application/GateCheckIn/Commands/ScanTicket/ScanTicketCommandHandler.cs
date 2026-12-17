using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.GateCheckIn.Commands.ScanTicket;

public sealed class ScanTicketCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ScanTicketCommand, Result<ScanTicketResponse>>
{
    public async Task<Result<ScanTicketResponse>> Handle(ScanTicketCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // Verify gate staff is assigned to this event
        var ev = await db.Events.FindAsync([request.EventId], ct);
        if (ev is null) return Result.Failure<ScanTicketResponse>(Error.NotFound("Event", request.EventId));
        if (!ev.IsGateStaff(request.GateStaffId))
            return Result.Failure<ScanTicketResponse>(Error.Unauthorized("Not assigned to this event."));

        var ticket = await db.Tickets
            .FirstOrDefaultAsync(t => t.UniqueCode == request.TicketCode, ct);

        if (ticket is null)
            return new ScanTicketResponse(false, "Ticket not found.");

        if (ticket.EventId != request.EventId)
            return new ScanTicketResponse(false, "Ticket is for a different event.");

        if (!ticket.IsValid)
            return new ScanTicketResponse(false, "Ticket belongs to a cancelled or refunded order.");

        if (ticket.IsUsed)
            return new ScanTicketResponse(false,
                $"Already used at {ticket.UsedAt:u} at gate {ticket.UsedAtGate}.",
                ticket.UsedAt);

        // BR-7: atomic use; concurrent scans handled by optimistic concurrency in EF Core
        var admitted = ticket.TryUse(request.GateId, now);
        if (!admitted)
            return new ScanTicketResponse(false, "Could not admit ticket (concurrent scan).");

        await db.SaveChangesAsync(ct);
        return new ScanTicketResponse(true, "Admitted.");
    }
}
