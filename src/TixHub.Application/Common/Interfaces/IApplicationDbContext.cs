using Microsoft.EntityFrameworkCore;
using TixHub.Domain.Accounts;
using TixHub.Domain.Common.Outbox;
using TixHub.Domain.Events;
using TixHub.Domain.Orders;
using TixHub.Domain.Venues;
using TixHub.Domain.Waitlist;

namespace TixHub.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Venue> Venues { get; }
    DbSet<Seat> Seats { get; }
    DbSet<Event> Events { get; }
    DbSet<TicketCategory> TicketCategories { get; }
    DbSet<SeatReservation> Reservations { get; }
    DbSet<Order> Orders { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<WaitlistEntry> WaitlistEntries { get; }
    DbSet<TicketCategorySeat> TicketCategorySeats { get; }
    DbSet<EventGateStaff> EventGateStaff { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
