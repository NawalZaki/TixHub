using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Persistence.Configurations;

// ─── EventGateStaff ──────────────────────────────────────────────────────────
public sealed class EventGateStaffConfiguration : IEntityTypeConfiguration<EventGateStaff>
{
    public void Configure(EntityTypeBuilder<EventGateStaff> b)
    {
        b.ToTable("EventGateStaff");
        b.HasKey(x => new { x.EventId, x.UserId });
    }
}

// ─── TicketCategorySeat ───────────────────────────────────────────────────────
public sealed class TicketCategorySeatConfiguration : IEntityTypeConfiguration<TicketCategorySeat>
{
    public void Configure(EntityTypeBuilder<TicketCategorySeat> b)
    {
        b.ToTable("TicketCategorySeats");
        b.HasKey(x => new { x.TicketCategoryId, x.SeatId });
    }
}
