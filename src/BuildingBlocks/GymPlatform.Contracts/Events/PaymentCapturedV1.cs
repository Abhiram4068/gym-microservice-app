using System;

namespace GymPlatform.Contracts.Events;

/// <summary>
/// Published by Billing once a Razorpay payment is verified via webhook signature or Razorpay API reconciliation.
/// </summary>
public sealed record PaymentCapturedV1(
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
    string RazorpayPaymentId,
    string RazorpayPaymentLinkId,
    string? PaymentMethod,
    DateTimeOffset PaidAtUtc,
    string MemberFullName,
    string MemberEmail,
    string MemberPhoneNumber);
