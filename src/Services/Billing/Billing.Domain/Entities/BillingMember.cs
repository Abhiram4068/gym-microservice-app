using System;

namespace Billing.Domain.Entities;

/// <summary>
/// Local read-model projection of a gym member synced via MemberRegisteredV1 / MemberDeletedV1.
/// </summary>
public class BillingMember
{
    public Guid MemberId { get; private set; }
    public Guid GymId { get; private set; }
    public string MemberCode { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public bool IsDeleted { get; private set; }
    public DateTimeOffset SyncedAtUtc { get; private set; }

    private BillingMember()
    {
    }

    public static BillingMember Create(
        Guid memberId,
        Guid gymId,
        string memberCode,
        string fullName,
        string email,
        string phoneNumber,
        DateTimeOffset syncedAtUtc)
    {
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (gymId == Guid.Empty) throw new ArgumentException("GymId is required.", nameof(gymId));

        return new BillingMember
        {
            MemberId = memberId,
            GymId = gymId,
            MemberCode = memberCode.Trim(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            IsDeleted = false,
            SyncedAtUtc = syncedAtUtc
        };
    }

    public void UpdateContact(
        string memberCode,
        string fullName,
        string email,
        string phoneNumber,
        DateTimeOffset syncedAtUtc)
    {
        if (syncedAtUtc < SyncedAtUtc) return;

        MemberCode = memberCode.Trim();
        FullName = fullName.Trim();
        Email = email.Trim();
        PhoneNumber = phoneNumber.Trim();
        SyncedAtUtc = syncedAtUtc;
    }

    public void MarkDeleted(DateTimeOffset deletedAtUtc)
    {
        if (deletedAtUtc < SyncedAtUtc) return;

        IsDeleted = true;
        SyncedAtUtc = deletedAtUtc;
    }
}
