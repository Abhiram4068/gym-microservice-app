using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.External;
using Billing.Application.Interfaces.Repositories;
using Billing.Application.Interfaces.Services;
using Billing.Domain.Entities;
using GymPlatform.Common.Responses;
using Microsoft.Extensions.Logging;

namespace Billing.Application.Services;

public class RazorpayWebhookService : IRazorpayWebhookService
{
    private readonly IRazorpayClient _razorpayClient;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IWebhookReceiptRepository _receiptRepository;
    private readonly IPaymentCaptureService _paymentCaptureService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RazorpayWebhookService> _logger;

    public RazorpayWebhookService(
        IRazorpayClient razorpayClient,
        IPaymentRepository paymentRepository,
        IWebhookReceiptRepository receiptRepository,
        IPaymentCaptureService paymentCaptureService,
        IUnitOfWork unitOfWork,
        ILogger<RazorpayWebhookService> logger)
    {
        _razorpayClient = razorpayClient;
        _paymentRepository = paymentRepository;
        _receiptRepository = receiptRepository;
        _paymentCaptureService = paymentCaptureService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ApiResponse<bool>> ProcessWebhookAsync(
        string rawPayload,
        string? signatureHeader,
        string? eventIdHeader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            return ApiResponse<bool>.ValidationFail("Webhook payload cannot be empty.");
        }

        if (!_razorpayClient.VerifyWebhookSignature(rawPayload, signatureHeader))
        {
            _logger.LogWarning("Rejected Razorpay webhook due to missing or invalid X-Razorpay-Signature.");
            return ApiResponse<bool>.Unauthorized("Invalid webhook signature.");
        }

        var payloadSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawPayload)));
        var providerEventId = string.IsNullOrWhiteSpace(eventIdHeader)
            ? $"sha256:{payloadSha256}"
            : eventIdHeader.Trim();

        if (await _receiptRepository.ExistsAsync("Razorpay", providerEventId, cancellationToken))
        {
            _logger.LogInformation("Duplicate Razorpay webhook event {EventId} ignored idempotently.", providerEventId);
            return ApiResponse<bool>.Ok(true, "Webhook event already processed.");
        }

        using var document = JsonDocument.Parse(rawPayload);
        var root = document.RootElement;
        var eventType = root.TryGetProperty("event", out var eventProp)
            ? eventProp.GetString() ?? string.Empty
            : string.Empty;

        if (!root.TryGetProperty("payload", out var payload))
        {
            await RecordIgnoredReceiptAsync(providerEventId, eventType, null, null, payloadSha256, cancellationToken);
            return ApiResponse<bool>.Ok(true, "Webhook acknowledged.");
        }

        switch (eventType)
        {
            case "payment_link.paid":
                return await HandlePaymentLinkPaidAsync(
                    payload,
                    providerEventId,
                    eventType,
                    payloadSha256,
                    cancellationToken);

            case "payment_link.expired":
                return await HandlePaymentLinkExpiredAsync(
                    payload,
                    providerEventId,
                    eventType,
                    payloadSha256,
                    cancellationToken);

            case "payment.failed":
                return await HandlePaymentFailedAsync(
                    payload,
                    providerEventId,
                    eventType,
                    payloadSha256,
                    cancellationToken);

            default:
                await RecordIgnoredReceiptAsync(providerEventId, eventType, null, null, payloadSha256, cancellationToken);
                return ApiResponse<bool>.Ok(true, $"Unhandled event '{eventType}' acknowledged.");
        }
    }

    private async Task<ApiResponse<bool>> HandlePaymentLinkPaidAsync(
        JsonElement payload,
        string providerEventId,
        string eventType,
        string payloadSha256,
        CancellationToken cancellationToken)
    {
        if (!TryGetEntity(payload, "payment_link", out var linkEntity))
        {
            return ApiResponse<bool>.ValidationFail("Missing payment_link entity in Razorpay webhook payload.");
        }

        var paymentLinkId = GetString(linkEntity, "id");
        var referenceId = GetString(linkEntity, "reference_id");
        var currency = GetString(linkEntity, "currency");
        var linkStatus = GetString(linkEntity, "status");
        var amountInPaise = GetInt64(linkEntity, "amount");

        var payment = await ResolvePaymentAsync(paymentLinkId, referenceId, null, cancellationToken);
        if (payment?.Invoice is null)
        {
            _logger.LogWarning(
                "Razorpay payment_link.paid event {EventId} for link '{PaymentLinkId}' / ref '{ReferenceId}' did not match any local payment.",
                providerEventId, paymentLinkId, referenceId);

            await RecordIgnoredReceiptAsync(providerEventId, eventType, paymentLinkId, null, payloadSha256, cancellationToken);
            return ApiResponse<bool>.Ok(true, "No matching local payment record found.");
        }

        if (!string.Equals(currency, "INR", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError(
                "Currency mismatch on Razorpay webhook {EventId}: received '{Currency}', expected 'INR'.",
                providerEventId, currency);
            return ApiResponse<bool>.ValidationFail("Unexpected payment currency.");
        }

        var expectedPaise = (long)decimal.Round(payment.Amount * 100m, 0, MidpointRounding.AwayFromZero);
        if (amountInPaise != expectedPaise)
        {
            _logger.LogError(
                "Amount mismatch on Razorpay webhook {EventId}: received {ReceivedPaise} paise, expected {ExpectedPaise} paise.",
                providerEventId, amountInPaise, expectedPaise);
            return ApiResponse<bool>.ValidationFail("Payment amount mismatch.");
        }

        if (!string.Equals(linkStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
            await RecordIgnoredReceiptAsync(providerEventId, eventType, paymentLinkId, null, payloadSha256, cancellationToken);
            return ApiResponse<bool>.Ok(true, "Payment link status is not paid.");
        }

        string? razorpayPaymentId = null;
        string? paymentMethod = null;
        DateTimeOffset paidAtUtc = DateTimeOffset.UtcNow;

        if (TryGetEntity(payload, "payment", out var paymentEntity))
        {
            razorpayPaymentId = GetString(paymentEntity, "id");
            paymentMethod = GetString(paymentEntity, "method");
            var createdAtUnix = GetInt64(paymentEntity, "created_at");
            if (createdAtUnix > 0)
            {
                paidAtUtc = DateTimeOffset.FromUnixTimeSeconds(createdAtUnix);
            }
        }

        if (string.IsNullOrWhiteSpace(razorpayPaymentId))
        {
            razorpayPaymentId = $"plink_paid:{paymentLinkId ?? payment.RazorpayReferenceId}";
        }

        await _paymentCaptureService.CapturePaymentAsync(
            payment,
            payment.Invoice,
            razorpayPaymentId,
            paymentMethod,
            paidAtUtc,
            providerEventId,
            eventType,
            payloadSha256,
            cancellationToken);

        return ApiResponse<bool>.Ok(true, "Payment captured.");
    }

    private async Task<ApiResponse<bool>> HandlePaymentLinkExpiredAsync(
        JsonElement payload,
        string providerEventId,
        string eventType,
        string payloadSha256,
        CancellationToken cancellationToken)
    {
        if (!TryGetEntity(payload, "payment_link", out var linkEntity))
        {
            return ApiResponse<bool>.Ok(true, "Expired event acknowledged.");
        }

        var paymentLinkId = GetString(linkEntity, "id");
        var referenceId = GetString(linkEntity, "reference_id");
        var payment = await ResolvePaymentAsync(paymentLinkId, referenceId, null, cancellationToken);

        if (payment?.Invoice is not null)
        {
            payment.MarkExpired();
            payment.Invoice.MarkExpired();
        }

        await RecordIgnoredReceiptAsync(providerEventId, eventType, paymentLinkId, null, payloadSha256, cancellationToken);
        return ApiResponse<bool>.Ok(true, "Payment link expiration recorded.");
    }

    private async Task<ApiResponse<bool>> HandlePaymentFailedAsync(
        JsonElement payload,
        string providerEventId,
        string eventType,
        string payloadSha256,
        CancellationToken cancellationToken)
    {
        if (!TryGetEntity(payload, "payment", out var paymentEntity))
        {
            return ApiResponse<bool>.Ok(true, "Failure event acknowledged.");
        }

        var razorpayPaymentId = GetString(paymentEntity, "id");
        var failureReason = GetString(paymentEntity, "error_description") ?? GetString(paymentEntity, "error_reason");

        Guid? notePaymentId = null;
        if (paymentEntity.TryGetProperty("notes", out var notes) &&
            notes.ValueKind == JsonValueKind.Object &&
            notes.TryGetProperty("paymentId", out var pidProp) &&
            Guid.TryParse(pidProp.GetString(), out var parsedPid))
        {
            notePaymentId = parsedPid;
        }

        var payment = await ResolvePaymentAsync(null, null, notePaymentId, cancellationToken);
        payment?.MarkFailed(failureReason);

        await RecordIgnoredReceiptAsync(providerEventId, eventType, payment?.RazorpayPaymentLinkId, razorpayPaymentId, payloadSha256, cancellationToken);
        return ApiResponse<bool>.Ok(true, "Payment failure recorded.");
    }

    private async Task<Payment?> ResolvePaymentAsync(
        string? paymentLinkId,
        string? referenceId,
        Guid? paymentId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(paymentLinkId))
        {
            var byLink = await _paymentRepository.GetByRazorpayLinkIdForUpdateAsync(paymentLinkId, cancellationToken);
            if (byLink is not null) return byLink;
        }

        if (!string.IsNullOrWhiteSpace(referenceId))
        {
            var byRef = await _paymentRepository.GetByRazorpayReferenceIdForUpdateAsync(referenceId, cancellationToken);
            if (byRef is not null) return byRef;
        }

        if (paymentId.HasValue)
        {
            return await _paymentRepository.GetByIdForUpdateAsync(paymentId.Value, cancellationToken);
        }

        return null;
    }

    private async Task RecordIgnoredReceiptAsync(
        string providerEventId,
        string eventType,
        string? paymentLinkId,
        string? razorpayPaymentId,
        string payloadSha256,
        CancellationToken cancellationToken)
    {
        var receipt = WebhookReceipt.Create(
            provider: "Razorpay",
            providerEventId: providerEventId,
            eventType: eventType,
            razorpayPaymentLinkId: paymentLinkId,
            razorpayPaymentId: razorpayPaymentId,
            payloadSha256: payloadSha256,
            receivedAtUtc: DateTimeOffset.UtcNow);

        await _receiptRepository.AddAsync(receipt, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static bool TryGetEntity(JsonElement payload, string key, out JsonElement entity)
    {
        entity = default;
        return payload.TryGetProperty(key, out var wrapper) &&
               wrapper.ValueKind == JsonValueKind.Object &&
               wrapper.TryGetProperty("entity", out entity) &&
               entity.ValueKind == JsonValueKind.Object;
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static long GetInt64(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var val)
            ? val
            : 0L;
    }
}
