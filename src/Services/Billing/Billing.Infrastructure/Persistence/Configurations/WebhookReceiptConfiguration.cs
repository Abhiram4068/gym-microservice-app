using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class WebhookReceiptConfiguration : IEntityTypeConfiguration<WebhookReceipt>
{
    public void Configure(EntityTypeBuilder<WebhookReceipt> builder)
    {
        builder.ToTable("WebhookReceipts");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Provider)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(w => w.ProviderEventId)
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(w => new { w.Provider, w.ProviderEventId })
            .IsUnique();

        builder.Property(w => w.EventType)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(w => w.RazorpayPaymentLinkId)
            .IsRequired(false)
            .HasMaxLength(64);

        builder.Property(w => w.RazorpayPaymentId)
            .IsRequired(false)
            .HasMaxLength(64);

        builder.Property(w => w.PayloadSha256)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(w => w.ReceivedAtUtc)
            .IsRequired();

        builder.Property(w => w.ProcessedAtUtc)
            .IsRequired();
    }
}
