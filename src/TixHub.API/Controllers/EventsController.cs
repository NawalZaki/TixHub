using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TixHub.API.Common;
using TixHub.Application.Events.Queries.GetEventDetails;
using TixHub.Application.Events.Queries.GetSeatMap;
using TixHub.Application.Events.Queries.ListEvents;

namespace TixHub.API.Controllers;

[Route("api/events")]
public sealed class EventsController(ISender sender) : ApiController(sender)
{
    /// <summary>US-4.1: List upcoming events with filters.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ListEventsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] string? city,
        [FromQuery] string? category,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await Sender.Send(
            new ListEventsQuery(city, category, from, to, page, pageSize), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-4.2: Get event details and ticket categories.</summary>
    [HttpGet("{eventId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EventDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDetails(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetEventDetailsQuery(eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-4.3: Get seat map — available vs unavailable.</summary>
    [HttpGet("{eventId:guid}/seats")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SeatMapResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSeatMap(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetSeatMapQuery(eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }
}
