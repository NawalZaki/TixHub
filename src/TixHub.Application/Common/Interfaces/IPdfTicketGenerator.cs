namespace TixHub.Application.Common.Interfaces;

public sealed record TicketPdfRequest(
    string EventTitle,
    DateTime EventStartsAt,
    string VenueName,
    string SeatDisplay,
    string UniqueCode,
    string QrCodeBase64);

public interface IPdfTicketGenerator
{
    /// <summary>Returns a PDF byte array containing all tickets for one order.</summary>
    byte[] Generate(IReadOnlyList<TicketPdfRequest> tickets);
}
