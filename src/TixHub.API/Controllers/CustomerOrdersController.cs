using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Orders.Commands.ReleaseReservation;
using TixHub.Application.Orders.Queries.GetMyOrders;
using TixHub.Application.Orders.Queries.GetMyTickets;

namespace TixHub.API.Controllers;

[Route("api/me/orders")]
[Authorize(Roles = "Customer")]
public sealed class CustomerOrdersController(ISender sender) : ApiController(sender)
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>US-7.1: List my orders.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await Sender.Send(new GetMyOrdersQuery(CurrentUserId, page, pageSize), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-7.2: View my tickets (with QR codes).</summary>
    [HttpGet("{orderId:guid}/tickets")]
    public async Task<IActionResult> GetMyTickets(Guid orderId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetMyTicketsQuery(CurrentUserId, orderId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-5.3: Release a reservation early.</summary>
    [HttpDelete("reservations/{reservationId:guid}")]
    public async Task<IActionResult> ReleaseReservation(Guid reservationId, CancellationToken ct)
    {
        var result = await Sender.Send(new ReleaseReservationCommand(CurrentUserId, reservationId), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }
}
