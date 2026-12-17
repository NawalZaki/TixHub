using TixHub.Domain.Common.Abstractions;
using TixHub.Domain.Common.Errors;
using TixHub.Domain.Orders.DomainEvents;
using TixHub.Domain.Orders.Enums;

namespace TixHub.Domain.Orders;

public sealed class Order : AggregateRoot<Guid>
{
    private readonly List<Ticket> _tickets = [];

    // BR-5: 48 h cancellation window, 90% refund
    private static readonly TimeSpan CancellationWindow = TimeSpan.FromHours(48);
    private const decimal RefundPercentage = 0.90m;

    private Order(Guid id, Guid customerId, Guid eventId, Guid reservationId,
        decimal total, DateTime eventStartsAt, DateTime createdAt)
        : base(id)
    {
        CustomerId = customerId;
        EventId = eventId;
        ReservationId = reservationId;
        Total = total;
        EventStartsAt = eventStartsAt;
        CreatedAt = createdAt;
        Status = OrderStatus.PendingPayment;
    }

    private Order() { } // EF Core

    public Guid CustomerId { get; private set; }
    public Guid EventId { get; private set; }
    public Guid ReservationId { get; private set; }
    public decimal Total { get; private set; }
    public DateTime EventStartsAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; }
    public string? PaymentGatewayRef { get; private set; }

    public IReadOnlyList<Ticket> Tickets => _tickets.AsReadOnly();

    public static Order Create(Guid customerId, Guid eventId, Guid reservationId,
        decimal total, DateTime eventStartsAt)
    {
        return new Order(Guid.NewGuid(), customerId, eventId, reservationId,
            total, eventStartsAt, DateTime.UtcNow);
    }

    public Result Confirm(string paymentRef, IEnumerable<Ticket> tickets)
    {
        if (Status != OrderStatus.PendingPayment)
            return Result.Failure(Error.BusinessRule("Order.AlreadyProcessed",
                $"Order is already in state {Status}."));

        PaymentGatewayRef = paymentRef;
        Status = OrderStatus.Confirmed;
        _tickets.AddRange(tickets);

        RaiseDomainEvent(new OrderConfirmedDomainEvent(Id, CustomerId, EventId));
        return Result.Success();
    }

    public Result Expire()
    {
        if (Status != OrderStatus.PendingPayment)
            return Result.Failure(Error.BusinessRule("Order.CannotExpire", "Order is not pending."));
        Status = OrderStatus.Expired;
        return Result.Success();
    }

    /// <summary>BR-5: within 48 h of event start, 90% refund.</summary>
    public Result<decimal> Cancel(DateTime now)
    {
        if (Status != OrderStatus.Confirmed)
            return Result.Failure<decimal>(Error.BusinessRule("Order.NotConfirmed",
                "Only confirmed orders can be cancelled."));

        var deadline = EventStartsAt.AddHours(-48);
        if (now > deadline)
            return Result.Failure<decimal>(Error.BusinessRule("Order.CancellationWindowClosed",
                $"Cancellation is only allowed up to 48 hours before the event (deadline: {deadline:u})."));

        // BR-11: round down to nearest cent
        var refund = Math.Floor(Total * RefundPercentage * 100) / 100;

        Status = OrderStatus.Cancelled;
        foreach (var ticket in _tickets) ticket.Invalidate();

        RaiseDomainEvent(new OrderCancelledDomainEvent(Id, CustomerId, refund));
        return Result.Success(refund);
    }

    /// <summary>BR-6: event cancellation refunds 100%.</summary>
    public Result<decimal> RefundFull()
    {
        if (Status != OrderStatus.Confirmed)
            return Result.Failure<decimal>(Error.BusinessRule("Order.NotConfirmed",
                "Only confirmed orders can be refunded."));

        Status = OrderStatus.Refunded;
        foreach (var ticket in _tickets) ticket.Invalidate();

        RaiseDomainEvent(new OrderCancelledDomainEvent(Id, CustomerId, Total));
        return Result.Success(Total);
    }
}
