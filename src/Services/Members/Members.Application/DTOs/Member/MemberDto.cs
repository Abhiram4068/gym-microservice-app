using System;
using Members.Domain.Enums;

namespace Members.Application.DTOs.Member;

public record MemberCurrentMembershipDto
{
    public Guid MembershipId { get; init; }
    public Guid PlanId { get; init; }
    public string PlanName { get; init; } = string.Empty;
    public int DurationValue { get; init; }
    public int DurationUnit { get; init; }
    public decimal Price { get; init; }
    public MembershipStatus Status { get; init; }
    public string StatusName => Status.ToString();
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}

public record MemberDto
{
    public Guid Id { get; init; }
    public Guid GymId { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public DateOnly? DateOfBirth { get; init; }
    public Gender? Gender { get; init; }
    public string? GenderName => Gender?.ToString();
    public string? Address { get; init; }
    public string? EmergencyContactName { get; init; }
    public string? EmergencyContactPhone { get; init; }
    public string? EmergencyContactRelation { get; init; }
    public DateOnly JoiningDate { get; init; }
    public MemberStatus Status { get; init; }
    public string StatusName => Status.ToString();
    public bool IsActive => Status == MemberStatus.Active;
    public MemberCurrentMembershipDto? CurrentMembership { get; init; }
    public Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? UpdatedBy { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
