using System;
using System.Collections.Generic;

namespace GymPlatform.Contracts.Events;

/// <summary>
/// Published whenever a gym membership plan is created, updated, activated/deactivated, or soft-deleted.
/// </summary>
public sealed record MembershipPlanSyncedV1(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid GymId,
    Guid PlanId,
    string Name,
    string? Description,
    int DurationValue,
    int DurationUnit,
    decimal Price,
    bool IsActive,
    bool IsDeleted,
    IReadOnlyList<string>? Perks = null);
