using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.GymId)
            .IsRequired();

        builder.Property(i => i.MemberId)
            .IsRequired();

        builder.Property(i => i.MembershipId)
            .IsRequired(false);

        builder.Property(i => i.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(i => new { i.GymId, i.InvoiceNumber })
            .IsUnique();

        builder.HasIndex(i => new { i.GymId, i.MembershipId })
            .IsUnique()
            .HasFilter("[MembershipId] IS NOT NULL");

        builder.HasIndex(i => new { i.GymId, i.Status, i.DueAtUtc });

        builder.Property(i => i.Purpose)
            .IsRequired();

        builder.Property(i => i.Status)
            .IsRequired();

        builder.Property(i => i.TotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(i => i.DueAtUtc)
            .IsRequired();

        builder.Property(i => i.PaidAtUtc)
            .IsRequired(false);

        builder.Property(i => i.CreatedBy)
            .IsRequired(false);

        builder.Property(i => i.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSDATETIMEOFFSET()");

        builder.Property(i => i.UpdatedAt)
            .IsRequired(false);

        builder.HasMany(i => i.Lines)
            .WithOne(l => l.Invoice)
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(i => i.Payments)
            .WithOne(p => p.Invoice)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
