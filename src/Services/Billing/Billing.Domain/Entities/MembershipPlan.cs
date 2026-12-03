using System;
using System.Collections.Generic;
using System.Linq;
using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public class MembershipPlan
{
    public Guid Id { get; private set; }
    public Guid GymId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public List<string> Perks { get; private set; } = new();
    public int DurationValue { get; private set; }
    public PlanDurationUnit DurationUnit { get; private set; }
    public decimal Price { get; private set; }
    public bool IsActive { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    private MembershipPlan()
    {
    }

    public static MembershipPlan Create(
        Guid gymId,
        string name,
        string? description,
        IEnumerable<string>? perks,
        int durationValue,
        PlanDurationUnit durationUnit,
        decimal price,
        Guid createdBy,
        bool isActive = true)
    {
        if (gymId == Guid.Empty) throw new ArgumentException("GymId is required.", nameof(gymId));
        if (createdBy == Guid.Empty) throw new ArgumentException("CreatedBy is required.", nameof(createdBy));
        ValidateFields(name, durationValue, durationUnit, price);

        return new MembershipPlan
        {
            Id = Guid.NewGuid(),
            GymId = gymId,
            Name = name.Trim(),
            Description = NormalizeDescription(description),
            Perks = NormalizePerks(perks),
            DurationValue = durationValue,
            DurationUnit = durationUnit,
            Price = decimal.Round(price, 2, MidpointRounding.AwayFromZero),
            IsActive = isActive,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Update(
        string name,
        string? description,
        IEnumerable<string>? perks,
        int durationValue,
        PlanDurationUnit durationUnit,
        decimal price,
        Guid updatedBy)
    {
        if (DeletedAt.HasValue) throw new InvalidOperationException("Cannot update a deleted plan.");
        if (updatedBy == Guid.Empty) throw new ArgumentException("UpdatedBy is required.", nameof(updatedBy));
        ValidateFields(name, durationValue, durationUnit, price);

        Name = name.Trim();
        Description = NormalizeDescription(description);
        Perks = NormalizePerks(perks);
        DurationValue = durationValue;
        DurationUnit = durationUnit;
        Price = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetActive(bool isActive, Guid updatedBy)
    {
        if (DeletedAt.HasValue) throw new InvalidOperationException("Cannot change status of a deleted plan.");
        if (updatedBy == Guid.Empty) throw new ArgumentException("UpdatedBy is required.", nameof(updatedBy));

        IsActive = isActive;
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SoftDelete(Guid deletedBy)
    {
        if (DeletedAt.HasValue) return;
        if (deletedBy == Guid.Empty) throw new ArgumentException("DeletedBy is required.", nameof(deletedBy));

        IsActive = false;
        UpdatedBy = deletedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
        DeletedAt = UpdatedAt;
    }

    private static void ValidateFields(string name, int durationValue, PlanDurationUnit durationUnit, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Plan name is required.", nameof(name));
        if (durationValue <= 0) throw new ArgumentOutOfRangeException(nameof(durationValue), "Duration must be greater than zero.");
        if (!Enum.IsDefined(durationUnit)) throw new ArgumentOutOfRangeException(nameof(durationUnit), "Invalid duration unit.");
        if (price <= 0) throw new ArgumentOutOfRangeException(nameof(price), "Price must be greater than zero.");
    }

    private static string? NormalizeDescription(string? description)
        => string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static List<string> NormalizePerks(IEnumerable<string>? perks)
    {
        if (perks is null) return new List<string>();

        return perks
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
