using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Domain.Orders;

namespace TixHub.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("Orders");
        b.HasKey(o => o.Id);
        b.Property(o => o.Total).HasColumnType("decimal(18,2)");
        b.Property(o => o.Status).HasConversion<int>();
        b.Property(o => o.PaymentGatewayRef).HasMaxLength(200);

        b.HasMany(o => o.Tickets)
            .WithOne()
            .HasForeignKey(t => t.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Optimistic concurrency for BR-7 (concurrent scans)
        b.Property<byte[]>("RowVersion").IsRowVersion();
    }
}

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> b)
    {
        b.ToTable("Tickets");
        b.HasKey(t => t.Id);
        b.Property(t => t.UniqueCode).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.UniqueCode).IsUnique();
        b.Property(t => t.Price).HasColumnType("decimal(18,2)");
    }
}

public sealed class SeatReservationConfiguration : IEntityTypeConfiguration<SeatReservation>
{
    public void Configure(EntityTypeBuilder<SeatReservation> b)
    {
        b.ToTable("Reservations");
        b.HasKey(r => r.Id);

        b.OwnsMany(r => r.Seats, s =>
        {
            s.ToTable("ReservationSeats");
            s.WithOwner().HasForeignKey("ReservationId");
            s.Property(rs => rs.SeatId);
        });
    }
}
