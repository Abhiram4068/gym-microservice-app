using System;

namespace GymPlatform.Contracts.Events;

/// <summary>
/// Published by Billing whenever a Razorpay payment link is created for registration, renewal, or manual billing.
/// </summary>
public sealed record PaymentLinkCreatedV1(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid GymId,
    Guid InvoiceId,
    string InvoiceNumber,
    Guid PaymentId,
    Guid MemberId,
    Guid? MembershipId,
    Guid PlanId,
    string PlanName,
    decimal Amount,
    string Purpose,
    string PaymentLinkId,
    string ShortUrl,
    DateTimeOffset? ExpiresAtUtc,
    string MemberFullName,
    string MemberEmail,
    string MemberPhoneNumber);
