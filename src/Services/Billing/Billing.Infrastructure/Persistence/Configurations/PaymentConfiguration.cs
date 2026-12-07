using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.GymId)
            .IsRequired();

        builder.Property(p => p.InvoiceId)
            .IsRequired();

        builder.Property(p => p.MemberId)
            .IsRequired();

        builder.Property(p => p.MembershipId)
            .IsRequired(false);

        builder.Property(p => p.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(p => p.Status)
            .IsRequired();

        builder.Property(p => p.RazorpayReferenceId)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(p => p.RazorpayReferenceId)
            .IsUnique();

        builder.Property(p => p.RazorpayPaymentLinkId)
            .IsRequired(false)
            .HasMaxLength(64);

        builder.HasIndex(p => p.RazorpayPaymentLinkId)
            .IsUnique()
            .HasFilter("[RazorpayPaymentLinkId] IS NOT NULL");

        builder.Property(p => p.RazorpayPaymentLinkUrl)
            .IsRequired(false)
            .HasMaxLength(256);

        builder.Property(p => p.RazorpayPaymentId)
            .IsRequired(false)
            .HasMaxLength(64);

        builder.HasIndex(p => p.RazorpayPaymentId)
            .IsUnique()
            .HasFilter("[RazorpayPaymentId] IS NOT NULL");

        builder.Property(p => p.PaymentMethod)
            .IsRequired(false)
            .HasMaxLength(40);

        builder.Property(p => p.FailureReason)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(p => p.ExpiresAtUtc)
            .IsRequired(false);

        builder.Property(p => p.PaidAtUtc)
            .IsRequired(false);

        builder.Property(p => p.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSDATETIMEOFFSET()");

        builder.Property(p => p.UpdatedAt)
            .IsRequired(false);

        builder.HasIndex(p => new { p.GymId, p.InvoiceId, p.Status });
    }
}
