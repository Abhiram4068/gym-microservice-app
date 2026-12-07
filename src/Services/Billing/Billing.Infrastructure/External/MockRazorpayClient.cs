using System;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.External;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Billing.Infrastructure.External;

/// <summary>
/// Non-production offline stub for local development when real Razorpay API keys are unavailable.
/// </summary>
public class MockRazorpayClient : IRazorpayClient
{
    private readonly RazorpaySettings _settings;
    private readonly ILogger<MockRazorpayClient> _logger;

    public MockRazorpayClient(
        IOptions<RazorpaySettings> settings,
        ILogger<MockRazorpayClient> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public Task<RazorpayPaymentLinkResult> CreatePaymentLinkAsync(
        CreateRazorpayPaymentLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        var shortId = request.ReferenceId.Length >= 12 ? request.ReferenceId[..12] : request.ReferenceId;
        var linkId = $"plink_mock_{shortId}";
        var shortUrl = string.IsNullOrWhiteSpace(request.CallbackUrl)
            ? $"http://localhost:5173/payment-status?mock=1&linkId={linkId}"
            : $"{request.CallbackUrl}?mock=1&linkId={linkId}";

        _logger.LogWarning(
            "MockRazorpayClient generated simulated payment link {PaymentLinkId} for ReferenceId {ReferenceId}.",
            linkId, request.ReferenceId);

        return Task.FromResult(new RazorpayPaymentLinkResult(
            linkId,
            shortUrl,
            "created",
            request.ExpireByUtc));
    }

    public Task<RazorpayPaymentLinkStatusResult> GetPaymentLinkAsync(
        string paymentLinkId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new RazorpayPaymentLinkStatusResult(
            paymentLinkId,
            null,
            "created",
            0,
            "INR",
            null,
            null,
            null));
    }

    public bool VerifyWebhookSignature(string rawPayload, string? signatureHeader)
        => RazorpaySignatureHelper.VerifyHmacSha256(rawPayload, signatureHeader, _settings.WebhookSecret);
}
