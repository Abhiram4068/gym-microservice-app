using System;
using System.Collections.Generic;
using Billing.Domain.Enums;

namespace Billing.Application.DTOs.Plans;

public record CreateMembershipPlanRequestDto
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public List<string>? Perks { get; init; }
    public int DurationValue { get; init; }
    public PlanDurationUnit DurationUnit { get; init; }
    public decimal Price { get; init; }
    public bool IsActive { get; init; } = true;
}

public record UpdateMembershipPlanRequestDto
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public List<string>? Perks { get; init; }
    public int DurationValue { get; init; }
    public PlanDurationUnit DurationUnit { get; init; }
    public decimal Price { get; init; }
}

public record GetMembershipPlansRequestDto
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record MembershipPlanDto
{
    public Guid Id { get; init; }
    public Guid GymId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public IReadOnlyList<string> Perks { get; init; } = Array.Empty<string>();
    public int DurationValue { get; init; }
    public PlanDurationUnit DurationUnit { get; init; }
    public string DurationUnitName { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public bool IsActive { get; init; }
    public Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? UpdatedBy { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
