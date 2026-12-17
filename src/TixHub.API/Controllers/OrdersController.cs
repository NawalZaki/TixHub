using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Orders.Commands.CancelOrder;
using TixHub.Application.Orders.Commands.Checkout;
using TixHub.Application.Orders.Commands.CreateReservation;

namespace TixHub.API.Controllers;

[Route("api/orders")]
[Authorize(Roles = "Customer")]
public sealed class OrdersController(ISender sender) : ApiController(sender)
{
    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>US-5.1: Reserve seats.</summary>
    [HttpPost("reservations")]
    [ProducesResponseType(typeof(CreateReservationResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Reserve([FromBody] ReserveSeatsRequest request, CancellationToken ct)
    {
        var result = await Sender.Send(
            new CreateReservationCommand(CurrentUserId, request.EventId, request.SeatIds), ct);
        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(Reserve), result.Value);
    }

    /// <summary>US-6.1: Pay for a reservation.</summary>
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken ct)
    {
        var result = await Sender.Send(new CheckoutCommand(CurrentUserId, request.ReservationId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-8.1: Cancel a confirmed order.</summary>
    [HttpDelete("{orderId:guid}")]
    public async Task<IActionResult> CancelOrder(Guid orderId, CancellationToken ct)
    {
        var result = await Sender.Send(new CancelOrderCommand(CurrentUserId, orderId), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }
}

public sealed record ReserveSeatsRequest(Guid EventId, IReadOnlyList<Guid> SeatIds);
public sealed record CheckoutRequest(Guid ReservationId);
