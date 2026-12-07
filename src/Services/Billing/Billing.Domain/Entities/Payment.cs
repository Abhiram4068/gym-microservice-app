using System;
using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public class Payment
{
    public Guid Id { get; private set; }
    public Guid GymId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid? MembershipId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string RazorpayReferenceId { get; private set; } = string.Empty;
    public string? RazorpayPaymentLinkId { get; private set; }
    public string? RazorpayPaymentLinkUrl { get; private set; }
    public string? RazorpayPaymentId { get; private set; }
    public string? PaymentMethod { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public Invoice? Invoice { get; private set; }

    private Payment()
    {
    }

    public static Payment Create(
        Guid gymId,
        Guid invoiceId,
        Guid memberId,
        Guid? membershipId,
        decimal amount)
    {
        if (gymId == Guid.Empty) throw new ArgumentException("GymId is required.", nameof(gymId));
        if (invoiceId == Guid.Empty) throw new ArgumentException("InvoiceId is required.", nameof(invoiceId));
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");

        var id = Guid.NewGuid();
        return new Payment
        {
            Id = id,
            GymId = gymId,
            InvoiceId = invoiceId,
            MemberId = memberId,
            MembershipId = membershipId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Status = PaymentStatus.Created,
            RazorpayReferenceId = id.ToString("N"),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void AttachPaymentLink(string paymentLinkId, string shortUrl, DateTimeOffset? expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(paymentLinkId))
            throw new ArgumentException("PaymentLinkId is required.", nameof(paymentLinkId));
        if (string.IsNullOrWhiteSpace(shortUrl))
            throw new ArgumentException("ShortUrl is required.", nameof(shortUrl));
        if (Status == PaymentStatus.Captured)
            throw new InvalidOperationException("Cannot attach a new payment link to a captured payment.");

        RazorpayPaymentLinkId = paymentLinkId.Trim();
        RazorpayPaymentLinkUrl = shortUrl.Trim();
        ExpiresAtUtc = expiresAtUtc;
        Status = PaymentStatus.LinkSent;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkCaptured(string razorpayPaymentId, string? paymentMethod, DateTimeOffset paidAtUtc)
    {
        if (string.IsNullOrWhiteSpace(razorpayPaymentId))
            throw new ArgumentException("RazorpayPaymentId is required.", nameof(razorpayPaymentId));

        var trimmedPaymentId = razorpayPaymentId.Trim();
        if (Status == PaymentStatus.Captured)
        {
            if (string.Equals(RazorpayPaymentId, trimmedPaymentId, StringComparison.Ordinal))
            {
                return;
            }

            throw new InvalidOperationException(
                $"Payment {Id} is already captured with RazorpayPaymentId '{RazorpayPaymentId}'.");
        }

        RazorpayPaymentId = trimmedPaymentId;
        PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? null : paymentMethod.Trim();
        FailureReason = null;
        PaidAtUtc = paidAtUtc;
        Status = PaymentStatus.Captured;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string? reason)
    {
        if (Status == PaymentStatus.Captured) return;

        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Payment failed." : reason.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkExpired()
    {
        if (Status == PaymentStatus.Captured) return;

        Status = PaymentStatus.Expired;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
