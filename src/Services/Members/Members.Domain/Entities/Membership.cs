using System;
using Members.Domain.Enums;

namespace Members.Domain.Entities;

public class Membership
{
    public Guid Id { get; private set; }
    public Guid GymId { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid PlanId { get; private set; }
    public string PlanName { get; private set; } = string.Empty;
    public int DurationValue { get; private set; }
    public int DurationUnit { get; private set; }
    public decimal Price { get; private set; }
    public DateOnly? StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public MembershipStatus Status { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public Member? Member { get; private set; }

    private Membership()
    {
    }

    public static Membership CreatePending(
        Guid gymId,
        Guid memberId,
        PlanSummary plan,
        Guid createdBy)
    {
        if (gymId == Guid.Empty) throw new ArgumentException("GymId is required.", nameof(gymId));
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (createdBy == Guid.Empty) throw new ArgumentException("CreatedBy is required.", nameof(createdBy));
        ArgumentNullException.ThrowIfNull(plan);

        return new Membership
        {
            Id = Guid.NewGuid(),
            GymId = gymId,
            MemberId = memberId,
            PlanId = plan.PlanId,
            PlanName = plan.Name,
            DurationValue = plan.DurationValue,
            DurationUnit = plan.DurationUnit,
            Price = plan.Price,
            Status = MembershipStatus.PendingPayment,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Activate(DateOnly startDate, DateOnly endDate)
    {
        if (Status != MembershipStatus.PendingPayment)
        {
            throw new InvalidOperationException($"Cannot activate membership in state {Status}.");
        }
        if (endDate < startDate)
        {
            throw new ArgumentException("EndDate cannot precede StartDate.", nameof(endDate));
        }

        StartDate = startDate;
        EndDate = endDate;
        Status = MembershipStatus.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkExpired()
    {
        if (Status != MembershipStatus.Active) return;

        Status = MembershipStatus.Expired;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status == MembershipStatus.Cancelled) return;

        Status = MembershipStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
