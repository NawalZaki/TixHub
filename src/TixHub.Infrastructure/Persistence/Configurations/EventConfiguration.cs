using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Domain.Events;

namespace TixHub.Infrastructure.Persistence.Configurations;

public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> b)
    {
        b.ToTable("Events");
        b.HasKey(e => e.Id);
        b.Property(e => e.Title).HasMaxLength(300).IsRequired();
        b.Property(e => e.Description).HasMaxLength(2000);
        b.Property(e => e.Category).HasMaxLength(100);
        b.Property(e => e.City).HasMaxLength(100);
        b.Property(e => e.State).HasConversion<int>();

        b.HasMany(e => e.TicketCategories)
            .WithOne()
            .HasForeignKey(tc => tc.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // GateStaff stored as a separate join table via shadow entity
        b.Ignore(e => e.GateStaffIds);
    }
}

public sealed class TicketCategoryConfiguration : IEntityTypeConfiguration<TicketCategory>
{
    public void Configure(EntityTypeBuilder<TicketCategory> b)
    {
        b.ToTable("TicketCategories");
        b.HasKey(tc => tc.Id);
        b.Property(tc => tc.Name).HasMaxLength(100);
        b.Property(tc => tc.Price).HasColumnType("decimal(18,2)");
        b.Property(tc => tc.EarlyBirdPrice).HasColumnType("decimal(18,2)");

        // SeatIds stored as a child table
        b.Ignore(tc => tc.SeatIds);
    }
}
