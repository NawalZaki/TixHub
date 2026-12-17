using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Documents;

public sealed class PdfTicketGenerator : IPdfTicketGenerator
{
    static PdfTicketGenerator()
    {
        // Required by QuestPDF for non-commercial or licensed use
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(IReadOnlyList<TicketPdfRequest> tickets)
    {
        return Document.Create(container =>
        {
            foreach (var ticket in tickets)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A6.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Content().Column(col =>
                    {
                        col.Item().Text(ticket.EventTitle)
                            .FontSize(16).Bold();

                        col.Item().Text($"{ticket.EventStartsAt:f}")
                            .FontSize(11);

                        col.Item().Text($"Venue: {ticket.VenueName}");
                        col.Item().Text($"Seat: {ticket.SeatDisplay}");
                        col.Item().Text($"Code: {ticket.UniqueCode}").FontFamily(Fonts.CourierNew);

                        // Embed QR code
                        if (!string.IsNullOrEmpty(ticket.QrCodeBase64))
                        {
                            var imgBytes = Convert.FromBase64String(ticket.QrCodeBase64);
                            col.Item().Padding(8).Width(80).Image(imgBytes);
                        }
                    });
                });
            }
        }).GeneratePdf();
    }
}
