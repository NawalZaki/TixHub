using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Accounts;
using TixHub.Domain.Common.Abstractions;
using TixHub.Domain.Common.Outbox;
using TixHub.Domain.Events;
using TixHub.Domain.Orders;
using TixHub.Domain.Venues;
using TixHub.Domain.Waitlist;
using TixHub.Infrastructure.Persistence.Configurations;

namespace TixHub.Infrastructure.Persistence;

public sealed class TixHubDbContext(
    DbContextOptions<TixHubDbContext> options,
    IPublisher publisher)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<SeatReservation> Reservations => Set<SeatReservation>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    // Join tables
    public DbSet<EventGateStaff> EventGateStaff => Set<EventGateStaff>();
    public DbSet<TicketCategorySeat> TicketCategorySeats => Set<TicketCategorySeat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TixHubDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Collect domain events, write them to Outbox in the SAME transaction (NFR-4)
        var aggregates = ChangeTracker.Entries<AggregateRoot<Guid>>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = aggregates.SelectMany(a => a.DomainEvents).ToList();
        aggregates.ForEach(a => a.ClearDomainEvents());

        // Persist outbox messages atomically with the aggregate changes
        foreach (var domainEvent in domainEvents)
        {
            var outboxMessage = OutboxMessage.Create(
                domainEvent.GetType().FullName!,
                JsonSerializer.Serialize(domainEvent, domainEvent.GetType()));
            Set<OutboxMessage>().Add(outboxMessage);
        }

        var result = await base.SaveChangesAsync(cancellationToken);

        // Dispatch in-process AFTER save (handlers that query DB see committed state)
        foreach (var domainEvent in domainEvents)
            await publisher.Publish(domainEvent, cancellationToken);

        return result;
    }
}
