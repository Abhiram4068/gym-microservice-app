using System;

namespace Billing.Domain.Entities;

/// <summary>
/// Idempotency ledger for incoming payment provider webhook events and reconciliation receipts.
/// </summary>
public class WebhookReceipt
{
    public Guid Id { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    public string ProviderEventId { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public string? RazorpayPaymentLinkId { get; private set; }
    public string? RazorpayPaymentId { get; private set; }
    public string PayloadSha256 { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; private set; }
    public DateTimeOffset ProcessedAtUtc { get; private set; }

    private WebhookReceipt()
    {
    }

    public static WebhookReceipt Create(
        string provider,
        string providerEventId,
        string eventType,
        string? razorpayPaymentLinkId,
        string? razorpayPaymentId,
        string payloadSha256,
        DateTimeOffset receivedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(provider)) throw new ArgumentException("Provider is required.", nameof(provider));
        if (string.IsNullOrWhiteSpace(providerEventId)) throw new ArgumentException("ProviderEventId is required.", nameof(providerEventId));
        if (string.IsNullOrWhiteSpace(eventType)) throw new ArgumentException("EventType is required.", nameof(eventType));
        if (string.IsNullOrWhiteSpace(payloadSha256)) throw new ArgumentException("PayloadSha256 is required.", nameof(payloadSha256));

        return new WebhookReceipt
        {
            Id = Guid.NewGuid(),
            Provider = provider.Trim(),
            ProviderEventId = providerEventId.Trim(),
            EventType = eventType.Trim(),
            RazorpayPaymentLinkId = string.IsNullOrWhiteSpace(razorpayPaymentLinkId) ? null : razorpayPaymentLinkId.Trim(),
            RazorpayPaymentId = string.IsNullOrWhiteSpace(razorpayPaymentId) ? null : razorpayPaymentId.Trim(),
            PayloadSha256 = payloadSha256.Trim(),
            ReceivedAtUtc = receivedAtUtc,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
