using TixHub.Domain.Common.Abstractions;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Events.DomainEvents;
using TixHub.Domain.Events.Enums;

namespace TixHub.Domain.Events;

public sealed class Event : AggregateRoot<Guid>
{
    private readonly List<TicketCategory> _ticketCategories = [];
    private readonly List<Guid> _gateStaffIds = [];

    private Event(Guid id, Guid organizerId, Guid venueId, string title, string description,
        string category, string city, DateTime startsAt, DateTime endsAt, DateTime? salesOpenAt)
        : base(id)
    {
        OrganizerId = organizerId;
        VenueId = venueId;
        Title = title;
        Description = description;
        Category = category;
        City = city;
        StartsAt = startsAt;
        EndsAt = endsAt;
        SalesOpenAt = salesOpenAt;
        State = EventState.Draft;
        CreatedAt = DateTime.UtcNow;
    }

    private Event() { } // EF Core

    public Guid OrganizerId { get; private set; }
    public Guid VenueId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? SalesOpenAt { get; private set; }
    public EventState State { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyList<TicketCategory> TicketCategories => _ticketCategories.AsReadOnly();
    public IReadOnlyList<Guid> GateStaffIds => _gateStaffIds.AsReadOnly();

    public bool IsSalesOpen => State == EventState.OnSale || State == EventState.SoldOut;

    public static Result<Event> Create(Guid organizerId, Guid venueId, string title, string description,
        string category, string city, DateTime startsAt, DateTime endsAt, DateTime? salesOpenAt = null)
    {
        if (startsAt >= endsAt)
            return Result.Failure<Event>(Error.Validation("StartsAt", "Start time must be before end time."));

        return new Event(Guid.NewGuid(), organizerId, venueId, title, description,
            category, city, startsAt, endsAt, salesOpenAt);
    }

    public Result Publish(IReadOnlyList<Guid> allVenueSeatIds)
    {
        if (State != EventState.Draft)
            return Result.Failure(Error.BusinessRule("Event.InvalidStateTransition",
                $"Cannot publish from state {State}."));

        // Every venue seat must belong to exactly one ticket category
        var assignedSeats = _ticketCategories.SelectMany(tc => tc.SeatIds).ToList();
        if (assignedSeats.Count != allVenueSeatIds.Count ||
            assignedSeats.Distinct().Count() != allVenueSeatIds.Count)
            return Result.Failure(Error.BusinessRule("Event.SeatCoverageIncomplete",
                "Every seat in the venue must belong to exactly one ticket category."));

        State = EventState.Published;
        return Result.Success();
    }

    /// <summary>Called by the System actor (scheduled job) or manually.</summary>
    public Result OpenSales(DateTime now)
    {
        if (State != EventState.Published)
            return Result.Failure(Error.BusinessRule("Event.InvalidStateTransition",
                $"Cannot open sales from state {State}."));

        State = EventState.OnSale;
        RaiseDomainEvent(new SalesOpenedDomainEvent(Id));
        return Result.Success();
    }

    /// <summary>BR-10: Sales close automatically when the event starts.</summary>
    public Result CloseSales(DateTime now)
    {
        if (State is not (EventState.OnSale or EventState.SoldOut))
            return Result.Failure(Error.BusinessRule("Event.InvalidStateTransition",
                $"Cannot close sales from state {State}."));

        State = EventState.Completed;
        return Result.Success();
    }

    public Result MarkSoldOut()
    {
        if (State != EventState.OnSale)
            return Result.Failure(Error.BusinessRule("Event.NotOnSale", "Event is not on sale."));
        State = EventState.SoldOut;
        return Result.Success();
    }

    public Result ReturnToOnSale()
    {
        if (State != EventState.SoldOut)
            return Result.Failure(Error.BusinessRule("Event.NotSoldOut", "Event is not sold out."));
        State = EventState.OnSale;
        return Result.Success();
    }

    public Result Cancel(DateTime now)
    {
        if (State == EventState.Completed || State == EventState.Cancelled)
            return Result.Failure(Error.BusinessRule("Event.CannotCancel",
                $"Cannot cancel event in state {State}."));

        State = EventState.Cancelled;
        RaiseDomainEvent(new EventCancelledDomainEvent(Id));
        return Result.Success();
    }

    public Result UpdateDetails(string title, string description, string category, string city,
        DateTime startsAt, DateTime endsAt)
    {
        if (IsSalesOpen)
            return Result.Failure(Error.BusinessRule("Event.SalesOpen",
                "Cannot edit event details once sales are open."));

        Title = title;
        Description = description;
        Category = category;
        City = city;
        StartsAt = startsAt;
        EndsAt = endsAt;
        return Result.Success();
    }

    public Result AddTicketCategory(TicketCategory category)
    {
        if (IsSalesOpen)
            return Result.Failure(Error.BusinessRule("Event.SalesOpen",
                "Cannot add ticket categories once sales are open."));

        _ticketCategories.Add(category);
        return Result.Success();
    }

    public Result AssignGateStaff(Guid staffUserId)
    {
        if (!_gateStaffIds.Contains(staffUserId))
            _gateStaffIds.Add(staffUserId);
        return Result.Success();
    }

    public bool IsGateStaff(Guid userId) => _gateStaffIds.Contains(userId);
}
