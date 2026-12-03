using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Members.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Members.Infrastructure.Data.Configurations;

public class PlanSummaryConfiguration : IEntityTypeConfiguration<PlanSummary>
{
    public void Configure(EntityTypeBuilder<PlanSummary> builder)
    {
        builder.ToTable("PlanSummaries");

        builder.HasKey(p => p.PlanId);

        builder.Property(p => p.PlanId)
            .ValueGeneratedNever();

        builder.Property(p => p.GymId)
            .IsRequired();

        builder.HasIndex(p => new { p.GymId, p.IsActive, p.IsDeleted });

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(p => p.Description)
            .IsRequired(false)
            .HasMaxLength(500);

        var perksComparer = new ValueComparer<List<string>>(
            (c1, c2) => (c1 ?? new List<string>()).SequenceEqual(c2 ?? new List<string>()),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, StringComparer.Ordinal.GetHashCode(v))),
            c => c.ToList());

        builder.Property(p => p.Perks)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
            .HasColumnType("nvarchar(max)")
            .IsRequired()
            .Metadata.SetValueComparer(perksComparer);

        builder.Property(p => p.DurationValue)
            .IsRequired();

        builder.Property(p => p.DurationUnit)
            .IsRequired();

        builder.Property(p => p.Price)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(p => p.IsActive)
            .IsRequired();

        builder.Property(p => p.IsDeleted)
            .IsRequired();

        builder.Property(p => p.SyncedAtUtc)
            .IsRequired();
    }
}
