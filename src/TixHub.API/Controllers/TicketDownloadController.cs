using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TixHub.API.Common;
using TixHub.Application.Common.Interfaces;
using TixHub.Application.Orders.Queries.GetMyTickets;

namespace TixHub.API.Controllers;

/// <summary>US-7.3: Download tickets as PDF.</summary>
[Route("api/me/orders/{orderId:guid}/tickets/pdf")]
[Authorize(Roles = "Customer")]
public sealed class TicketDownloadController(ISender sender, IPdfTicketGenerator pdfGenerator)
    : ApiController(sender)
{
    [HttpGet]
    public async Task<IActionResult> DownloadPdf(Guid orderId, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await Sender.Send(new GetMyTicketsQuery(userId, orderId), ct);
        if (result.IsFailure) return Problem(result.Error);

        var pdfRequests = result.Value.Tickets.Select(t => new TicketPdfRequest(
            EventTitle: "Event",   // enriched in full implementation
            EventStartsAt: DateTime.UtcNow,
            VenueName: "Venue",
            SeatDisplay: t.SeatDisplay,
            UniqueCode: t.UniqueCode,
            QrCodeBase64: t.QrCodeBase64)).ToList();

        var pdf = pdfGenerator.Generate(pdfRequests);
        return File(pdf, "application/pdf", $"tickets-{orderId}.pdf");
    }
}
