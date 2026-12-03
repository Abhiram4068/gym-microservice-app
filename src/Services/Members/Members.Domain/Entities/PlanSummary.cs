using System;
using System.Collections.Generic;

namespace Members.Domain.Entities;

/// <summary>
/// Read-only projection of Billing's MembershipPlan synchronized via MembershipPlanSyncedV1.
/// </summary>
public class PlanSummary
{
    public Guid PlanId { get; set; }
    public Guid GymId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Perks { get; set; } = new();
    public int DurationValue { get; set; }
    public int DurationUnit { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset SyncedAtUtc { get; set; }
}
