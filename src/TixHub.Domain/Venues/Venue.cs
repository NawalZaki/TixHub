using TixHub.Domain.Common.Abstractions;
using TixHub.Domain.Common.Errors;

namespace TixHub.Domain.Venues;

public sealed class Venue : AggregateRoot<Guid>
{
    private readonly List<Seat> _seats = [];

    private Venue(Guid id, Guid ownerId, string name, string address, string city, int capacity)
        : base(id)
    {
        OwnerId = ownerId;
        Name = name;
        Address = address;
        City = city;
        Capacity = capacity;
        CreatedAt = DateTime.UtcNow;
    }

    private Venue() { } // EF Core

    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public int Capacity { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool HasOpenSales { get; private set; } // set by domain service

    public IReadOnlyList<Seat> Seats => _seats.AsReadOnly();

    public static Result<Venue> Create(Guid ownerId, string name, string address, string city, int capacity)
    {
        if (capacity <= 0)
            return Result.Failure<Venue>(Error.Validation("Capacity", "Capacity must be positive."));

        return new Venue(Guid.NewGuid(), ownerId, name, address, city, capacity);
    }

    public Result AddSeat(string section, string row, int number)
    {
        if (HasOpenSales)
            return Result.Failure(Error.BusinessRule(
                "Venue.LayoutLocked",
                "Layout cannot be changed while an event at this venue has sales open."));

        if (_seats.Count >= Capacity)
            return Result.Failure(Error.BusinessRule(
                "Venue.CapacityExceeded",
                $"Venue capacity of {Capacity} is already reached."));

        if (_seats.Any(s => s.Section == section && s.Row == row && s.Number == number))
            return Result.Failure(Error.Conflict("Seat"));

        _seats.Add(Seat.Create(Id, section, row, number));
        return Result.Success();
    }

    // Called by infrastructure when event sales state changes
    public void SetOpenSalesFlag(bool hasOpenSales) => HasOpenSales = hasOpenSales;
}
