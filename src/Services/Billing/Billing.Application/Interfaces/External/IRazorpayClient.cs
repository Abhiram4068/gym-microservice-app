using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Billing.Application.Interfaces.External;

public sealed record CreateRazorpayPaymentLinkRequest(
    long AmountInPaise,
    string ReferenceId,
    string Description,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    DateTimeOffset? ExpireByUtc,
    string? CallbackUrl,
    IReadOnlyDictionary<string, string> Notes);

public sealed record RazorpayPaymentLinkResult(
    string PaymentLinkId,
    string ShortUrl,
    string Status,
    DateTimeOffset? ExpiresAtUtc);

public sealed record RazorpayPaymentLinkStatusResult(
    string PaymentLinkId,
    string? ReferenceId,
    string Status,
    long AmountInPaise,
    string Currency,
    string? RazorpayPaymentId,
    string? PaymentMethod,
    DateTimeOffset? PaidAtUtc);

public interface IRazorpayClient
{
    Task<RazorpayPaymentLinkResult> CreatePaymentLinkAsync(
        CreateRazorpayPaymentLinkRequest request,
        CancellationToken cancellationToken = default);

    Task<RazorpayPaymentLinkStatusResult> GetPaymentLinkAsync(
        string paymentLinkId,
        CancellationToken cancellationToken = default);

    bool VerifyWebhookSignature(string rawPayload, string? signatureHeader);
}
