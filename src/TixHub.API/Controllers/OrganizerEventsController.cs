using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Events.Commands.AddTicketCategory;
using TixHub.Application.Events.Commands.AssignGateStaff;
using TixHub.Application.Events.Commands.CancelEvent;
using TixHub.Application.Events.Commands.CreateEvent;
using TixHub.Application.Events.Commands.PublishEvent;
using TixHub.Application.Events.Queries.GetAttendance;
using TixHub.Application.Events.Queries.GetCancellationProgress;
using TixHub.Application.Events.Queries.GetSalesDashboard;

namespace TixHub.API.Controllers;

[Route("api/organizer/events")]
[Authorize(Roles = "Organizer")]
public sealed class OrganizerEventsController(ISender sender) : ApiController(sender)
{
    private Guid OrgId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>US-3.1</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest req, CancellationToken ct)
    {
        var result = await Sender.Send(new CreateEventCommand(
            OrgId, req.VenueId, req.Title, req.Description,
            req.Category, req.City, req.StartsAt, req.EndsAt, req.SalesOpenAt), ct);
        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(Create), result.Value);
    }

    /// <summary>US-3.2 + US-3.3</summary>
    [HttpPost("{eventId:guid}/categories")]
    public async Task<IActionResult> AddCategory(Guid eventId,
        [FromBody] AddCategoryRequest req, CancellationToken ct)
    {
        var result = await Sender.Send(new AddTicketCategoryCommand(
            OrgId, eventId, req.Name, req.Price, req.SeatIds,
            req.EarlyBirdPrice, req.EarlyBirdEndsAt), ct);
        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(AddCategory), result.Value);
    }

    /// <summary>US-3.4: Publish event</summary>
    [HttpPost("{eventId:guid}/publish")]
    public async Task<IActionResult> Publish(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new PublishEventCommand(OrgId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }

    /// <summary>US-1.3: Assign gate staff</summary>
    [HttpPost("{eventId:guid}/gate-staff")]
    public async Task<IActionResult> AssignGateStaff(Guid eventId,
        [FromBody] AssignGateStaffRequest req, CancellationToken ct)
    {
        var result = await Sender.Send(new AssignGateStaffCommand(OrgId, eventId, req.StaffUserId), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }

    /// <summary>US-9.1: Cancel event</summary>
    [HttpDelete("{eventId:guid}")]
    public async Task<IActionResult> Cancel(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new CancelEventCommand(OrgId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Accepted();
    }

    /// <summary>US-9.2: Track cancellation refund progress</summary>
    [HttpGet("{eventId:guid}/cancellation-progress")]
    public async Task<IActionResult> CancellationProgress(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetCancellationProgressQuery(OrgId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-12.1 + 12.2: Sales dashboard</summary>
    [HttpGet("{eventId:guid}/sales")]
    public async Task<IActionResult> SalesDashboard(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetSalesDashboardQuery(OrgId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }

    /// <summary>US-13.2: Live attendance</summary>
    [HttpGet("{eventId:guid}/attendance")]
    public async Task<IActionResult> Attendance(Guid eventId, CancellationToken ct)
    {
        var result = await Sender.Send(new GetAttendanceQuery(OrgId, eventId), ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }
}

public sealed record CreateEventRequest(
    Guid VenueId, string Title, string Description, string Category, string City,
    DateTime StartsAt, DateTime EndsAt, DateTime? SalesOpenAt);

public sealed record AddCategoryRequest(
    string Name, decimal Price, IReadOnlyList<Guid> SeatIds,
    decimal? EarlyBirdPrice, DateTime? EarlyBirdEndsAt);

public sealed record AssignGateStaffRequest(Guid StaffUserId);
