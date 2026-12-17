using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.GateCheckIn.Commands.ScanTicket;

namespace TixHub.API.Controllers;

[Route("api/events/{eventId:guid}/checkin")]
[Authorize(Roles = "GateStaff")]
public sealed class GateCheckInController(ISender sender) : ApiController(sender)
{
    /// <summary>US-13.1: Gate staff scans a ticket.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ScanTicketResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Scan(
        Guid eventId,
        [FromBody] ScanRequest request,
        CancellationToken ct)
    {
        var staffId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await Sender.Send(
            new ScanTicketCommand(staffId, eventId, request.TicketCode, request.GateId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }
}

public sealed record ScanRequest(string TicketCode, Guid GateId);
