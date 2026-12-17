using TixHub.Domain.Common.Abstractions;

namespace TixHub.Domain.Waitlist;

/// <summary>BR-8: offered seats held for 15 minutes for that customer only.</summary>
public sealed class WaitlistEntry : Entity<Guid>
{
    public static readonly TimeSpan OfferWindow = TimeSpan.FromMinutes(15);

    private WaitlistEntry(Guid id, Guid eventId, Guid customerId, int seatCount, DateTime joinedAt)
        : base(id)
    {
        EventId = eventId;
        CustomerId = customerId;
        SeatCount = seatCount;
        JoinedAt = joinedAt;
    }

    private WaitlistEntry() { } // EF Core

    public Guid EventId { get; private set; }
    public Guid CustomerId { get; private set; }
    public int SeatCount { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime? OfferedAt { get; private set; }
    public DateTime? OfferExpiresAt { get; private set; }
    public bool IsActive { get; private set; } = true;

    public bool HasActiveOffer(DateTime now) =>
        OfferedAt.HasValue && OfferExpiresAt.HasValue && now < OfferExpiresAt.Value && IsActive;

    public static WaitlistEntry Create(Guid eventId, Guid customerId, int seatCount, DateTime now) =>
        new(Guid.NewGuid(), eventId, customerId, seatCount, now);

    public void SendOffer(DateTime now)
    {
        OfferedAt = now;
        OfferExpiresAt = now.Add(OfferWindow);
    }

    public void Remove() => IsActive = false;
}
