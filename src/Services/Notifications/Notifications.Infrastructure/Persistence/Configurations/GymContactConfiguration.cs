using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Configurations;

public class GymContactConfiguration : IEntityTypeConfiguration<GymContact>
{
    public void Configure(EntityTypeBuilder<GymContact> builder)
    {
        builder.ToTable("GymContacts");

        builder.HasKey(x => x.GymId);

        builder.Property(x => x.GymId)
            .ValueGeneratedNever();

        builder.Property(x => x.GymName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.GymEmail)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.OwnerName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.OwnerEmail)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();
    }
}
