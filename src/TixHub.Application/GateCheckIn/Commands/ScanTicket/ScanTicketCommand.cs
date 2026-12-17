using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.GateCheckIn.Commands.ScanTicket;

public sealed record ScanTicketCommand(
    Guid GateStaffId,
    Guid EventId,
    string TicketCode,
    Guid GateId) : IRequest<Result<ScanTicketResponse>>;

public sealed record ScanTicketResponse(bool Admitted, string Message, DateTime? PreviousScanAt = null);
