using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class BillingMemberConfiguration : IEntityTypeConfiguration<BillingMember>
{
    public void Configure(EntityTypeBuilder<BillingMember> builder)
    {
        builder.ToTable("BillingMembers");

        builder.HasKey(m => m.MemberId);

        builder.Property(m => m.GymId)
            .IsRequired();

        builder.Property(m => m.MemberCode)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(m => m.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.PhoneNumber)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(m => m.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(m => m.SyncedAtUtc)
            .IsRequired();

        builder.HasIndex(m => new { m.GymId, m.IsDeleted });
        builder.HasIndex(m => new { m.GymId, m.MemberCode });
    }
}
