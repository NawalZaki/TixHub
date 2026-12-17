using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Domain.Venues;

namespace TixHub.Infrastructure.Persistence.Configurations;

public sealed class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> b)
    {
        b.ToTable("Venues");
        b.HasKey(v => v.Id);
        b.Property(v => v.Name).HasMaxLength(200).IsRequired();
        b.Property(v => v.Address).HasMaxLength(500);
        b.Property(v => v.City).HasMaxLength(100);

        b.HasMany<Seat>()
            .WithOne()
            .HasForeignKey(s => s.VenueId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> b)
    {
        b.ToTable("Seats");
        b.HasKey(s => s.Id);
        b.Property(s => s.Section).HasMaxLength(50);
        b.Property(s => s.Row).HasMaxLength(10);
        b.HasIndex(s => new { s.VenueId, s.Section, s.Row, s.Number }).IsUnique();
        b.Ignore(s => s.DisplayName);
    }
}
