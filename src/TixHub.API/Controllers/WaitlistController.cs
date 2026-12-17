using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Waitlist.Commands.JoinWaitlist;
using TixHub.Application.Waitlist.Commands.LeaveWaitlist;

namespace TixHub.API.Controllers;

[Route("api/events/{eventId:guid}/waitlist")]
[Authorize(Roles = "Customer")]
public sealed class WaitlistController(ISender sender) : ApiController(sender)
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>US-10.1: Join waitlist.</summary>
    [HttpPost]
    public async Task<IActionResult> Join(Guid eventId,
        [FromBody] JoinWaitlistRequest req, CancellationToken ct)
    {
        var result = await Sender.Send(new JoinWaitlistCommand(CurrentUserId, eventId, req.SeatCount), ct);
        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(Join), result.Value);
    }

    /// <summary>US-10.3: Leave waitlist.</summary>
    [HttpDelete]
    public async Task<IActionResult> Leave(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new LeaveWaitlistCommand(CurrentUserId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }
}

public sealed record JoinWaitlistRequest(int SeatCount);
