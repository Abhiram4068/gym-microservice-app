using Members.Domain.Entities;
using Members.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Members.Infrastructure.Data.Configurations;

public class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("Memberships");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.GymId)
            .IsRequired();

        builder.Property(m => m.MemberId)
            .IsRequired();

        builder.Property(m => m.PlanId)
            .IsRequired();

        builder.Property(m => m.PlanName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(m => m.DurationValue)
            .IsRequired();

        builder.Property(m => m.DurationUnit)
            .IsRequired();

        builder.Property(m => m.Price)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(m => m.StartDate)
            .IsRequired(false);

        builder.Property(m => m.EndDate)
            .IsRequired(false);

        builder.Property(m => m.Status)
            .IsRequired()
            .HasDefaultValue(MembershipStatus.PendingPayment);

        builder.Property(m => m.CreatedBy)
            .IsRequired();

        builder.Property(m => m.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSDATETIMEOFFSET()");

        builder.Property(m => m.UpdatedAt)
            .IsRequired(false);

        builder.HasIndex(m => new { m.GymId, m.MemberId, m.Status });

        builder.HasOne(m => m.Member)
            .WithMany(member => member.Memberships)
            .HasForeignKey(m => m.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
