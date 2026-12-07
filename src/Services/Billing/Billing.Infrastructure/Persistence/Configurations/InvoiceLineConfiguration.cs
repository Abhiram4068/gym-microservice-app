using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.InvoiceId)
            .IsRequired();

        builder.Property(l => l.PlanId)
            .IsRequired();

        builder.Property(l => l.PlanName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(l => l.DurationValue)
            .IsRequired();

        builder.Property(l => l.DurationUnit)
            .IsRequired();

        builder.Property(l => l.UnitPrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(l => l.Quantity)
            .IsRequired();

        builder.Property(l => l.LineTotal)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(l => l.InvoiceId);
    }
}
