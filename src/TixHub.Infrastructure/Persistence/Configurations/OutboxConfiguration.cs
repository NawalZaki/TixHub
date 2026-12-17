using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Domain.Common.Outbox;

namespace TixHub.Infrastructure.Persistence.Configurations;

public sealed class OutboxConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable("OutboxMessages");
        b.HasKey(o => o.Id);
        b.Property(o => o.Type).HasMaxLength(500).IsRequired();
        b.Property(o => o.Payload).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(o => o.Error).HasMaxLength(2000);
        // Index to find unprocessed messages quickly
        b.HasIndex(o => o.ProcessedAt);
    }
}
