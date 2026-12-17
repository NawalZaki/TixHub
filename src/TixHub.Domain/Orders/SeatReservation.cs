using TixHub.Domain.Common.Abstractions;

namespace TixHub.Domain.Orders;

/// <summary>
/// A temporary claim on seats while the customer completes payment.
/// BR-2: lasts 10 minutes.
/// </summary>
public sealed class SeatReservation : Entity<Guid>
{
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(10);

    private readonly List<ReservedSeat> _seats = [];

    private SeatReservation(Guid id, Guid customerId, Guid eventId, DateTime createdAt)
        : base(id)
    {
        CustomerId = customerId;
        EventId = eventId;
        CreatedAt = createdAt;
        ExpiresAt = createdAt.Add(Duration);
    }

    private SeatReservation() { } // EF Core

    public Guid CustomerId { get; private set; }
    public Guid EventId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsReleased { get; private set; }

    public IReadOnlyList<ReservedSeat> Seats => _seats.AsReadOnly();
    public bool IsExpired(DateTime now) => now >= ExpiresAt;
    public bool IsActive(DateTime now) => !IsReleased && !IsExpired(now);

    public static SeatReservation Create(Guid customerId, Guid eventId, IEnumerable<Guid> seatIds,
        DateTime now)
    {
        var reservation = new SeatReservation(Guid.NewGuid(), customerId, eventId, now);
        foreach (var seatId in seatIds)
            reservation._seats.Add(new ReservedSeat(seatId, reservation.Id));
        return reservation;
    }

    public void Release() => IsReleased = true;
}

public sealed class ReservedSeat
{
    public ReservedSeat(Guid seatId, Guid reservationId)
    {
        SeatId = seatId;
        ReservationId = reservationId;
    }

    private ReservedSeat() { } // EF Core

    public Guid SeatId { get; private set; }
    public Guid ReservationId { get; private set; }
}
