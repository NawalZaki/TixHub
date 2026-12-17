using TixHub.Domain.Common.Abstractions;

namespace TixHub.Domain.Events;

public sealed class TicketCategory : Entity<Guid>
{
    private readonly List<Guid> _seatIds = [];

    private TicketCategory(Guid id, Guid eventId, string name, decimal price,
        decimal? earlyBirdPrice, DateTime? earlyBirdEndsAt)
        : base(id)
    {
        EventId = eventId;
        Name = name;
        Price = price;
        EarlyBirdPrice = earlyBirdPrice;
        EarlyBirdEndsAt = earlyBirdEndsAt;
    }

    private TicketCategory() { } // EF Core

    public Guid EventId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public decimal? EarlyBirdPrice { get; private set; }
    public DateTime? EarlyBirdEndsAt { get; private set; }

    public IReadOnlyList<Guid> SeatIds => _seatIds.AsReadOnly();

    /// <summary>BR-9: price is early-bird if reservation is before early-bird end date.</summary>
    public decimal PriceAt(DateTime reservationTime)
    {
        if (EarlyBirdPrice.HasValue && EarlyBirdEndsAt.HasValue && reservationTime < EarlyBirdEndsAt.Value)
            return EarlyBirdPrice.Value;
        return Price;
    }

    public static TicketCategory Create(Guid eventId, string name, decimal price,
        decimal? earlyBirdPrice = null, DateTime? earlyBirdEndsAt = null)
    {
        var cat = new TicketCategory(Guid.NewGuid(), eventId, name, price, earlyBirdPrice, earlyBirdEndsAt);
        return cat;
    }

    public void AssignSeat(Guid seatId)
    {
        if (!_seatIds.Contains(seatId))
            _seatIds.Add(seatId);
    }
}
