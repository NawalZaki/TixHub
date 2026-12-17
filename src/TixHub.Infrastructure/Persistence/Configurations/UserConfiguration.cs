using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TixHub.Domain.Accounts;

namespace TixHub.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(u => u.Id);
        b.Property(u => u.Email).HasMaxLength(256).IsRequired();
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.FirstName).HasMaxLength(100);
        b.Property(u => u.LastName).HasMaxLength(100);
        b.Property(u => u.PasswordHash).HasMaxLength(512);

        // Roles stored as a comma-separated int string via shadow property
        b.Property<string>("RolesData")
            .HasColumnName("Roles")
            .HasMaxLength(100)
            .HasDefaultValue("1");

        b.Ignore(u => u.Roles);
    }
}
