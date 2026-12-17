using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Venues.Commands.CreateVenue;

namespace TixHub.API.Controllers;

[Route("api/venues")]
[Authorize(Roles = "Organizer")]
public sealed class VenuesController(ISender sender) : ApiController(sender)
{
    /// <summary>US-2.1: Organizer creates a venue.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateVenue([FromBody] CreateVenueRequest request, CancellationToken ct)
    {
        var organizerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await Sender.Send(new CreateVenueCommand(
            organizerId, request.Name, request.Address, request.City, request.Capacity), ct);

        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(CreateVenue), result.Value);
    }
}

public sealed record CreateVenueRequest(string Name, string Address, string City, int Capacity);
