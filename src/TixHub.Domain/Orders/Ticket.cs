using TixHub.Domain.Common.Abstractions;

namespace TixHub.Domain.Orders;

public sealed class Ticket : Entity<Guid>
{
    private Ticket(Guid id, Guid orderId, Guid eventId, Guid seatId, string uniqueCode, decimal price)
        : base(id)
    {
        OrderId = orderId;
        EventId = eventId;
        SeatId = seatId;
        UniqueCode = uniqueCode;
        Price = price;
        IsUsed = false;
    }

    private Ticket() { } // EF Core

    public Guid OrderId { get; private set; }
    public Guid EventId { get; private set; }
    public Guid SeatId { get; private set; }
    public string UniqueCode { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTime? UsedAt { get; private set; }
    public Guid? UsedAtGate { get; private set; }
    public bool IsValid { get; private set; } = true;

    public static Ticket Create(Guid orderId, Guid eventId, Guid seatId, decimal price)
    {
        // Cryptographically random, unguessable code (BR-7 requirement)
        var code = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
            .Replace("/", "_").Replace("+", "-").TrimEnd('=');
        return new Ticket(Guid.NewGuid(), orderId, eventId, seatId, code, price);
    }

    /// <summary>BR-7: Admits once only. Returns false if already used or invalid.</summary>
    public bool TryUse(Guid gateId, DateTime now)
    {
        if (!IsValid || IsUsed) return false;
        IsUsed = true;
        UsedAt = now;
        UsedAtGate = gateId;
        return true;
    }

    public void Invalidate() => IsValid = false;
}
