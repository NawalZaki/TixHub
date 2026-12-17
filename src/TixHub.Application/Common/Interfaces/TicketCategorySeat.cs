namespace TixHub.Application.Common.Interfaces;

/// <summary>
/// Read model for the TicketCategory → Seat assignment.
/// Stored in Infrastructure; exposed through IApplicationDbContext for queries.
/// </summary>
public sealed class TicketCategorySeat
{
    public Guid TicketCategoryId { get; set; }
    public Guid SeatId { get; set; }
}
