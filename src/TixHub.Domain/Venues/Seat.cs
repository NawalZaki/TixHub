using TixHub.Domain.Common.Abstractions;

namespace TixHub.Domain.Venues;

/// <summary>
/// A physical seat inside a venue. Identity = (VenueId, Section, Row, Number).
/// </summary>
public sealed class Seat : Entity<Guid>
{
    private Seat(Guid id, Guid venueId, string section, string row, int number)
        : base(id)
    {
        VenueId = venueId;
        Section = section;
        Row = row;
        Number = number;
    }

    private Seat() { } // EF Core

    public Guid VenueId { get; private set; }
    public string Section { get; private set; } = string.Empty;
    public string Row { get; private set; } = string.Empty;
    public int Number { get; private set; }

    public static Seat Create(Guid venueId, string section, string row, int number) =>
        new(Guid.NewGuid(), venueId, section, row, number);

    public string DisplayName => $"{Section}-{Row}-{Number}";
}
