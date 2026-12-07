using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.External;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Billing.Infrastructure.External;

public static class RazorpaySignatureHelper
{
    public static bool VerifyHmacSha256(string rawPayload, string? signatureHeader, string webhookSecret)
    {
        if (string.IsNullOrWhiteSpace(rawPayload) ||
            string.IsNullOrWhiteSpace(signatureHeader) ||
            string.IsNullOrWhiteSpace(webhookSecret))
        {
            return false;
        }

        var keyBytes = Encoding.UTF8.GetBytes(webhookSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(rawPayload);
        var hashBytes = HMACSHA256.HashData(keyBytes, payloadBytes);
        var expectedHex = Convert.ToHexStringLower(hashBytes);

        var expectedBytes = Encoding.ASCII.GetBytes(expectedHex);
        var providedBytes = Encoding.ASCII.GetBytes(signatureHeader.Trim().ToLowerInvariant());

        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}

public class RazorpayClient : IRazorpayClient
{
    private readonly HttpClient _httpClient;
    private readonly RazorpaySettings _settings;
    private readonly ILogger<RazorpayClient> _logger;

    public RazorpayClient(
        HttpClient httpClient,
        IOptions<RazorpaySettings> settings,
        ILogger<RazorpayClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<RazorpayPaymentLinkResult> CreatePaymentLinkAsync(
        CreateRazorpayPaymentLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureApiCredentialsConfigured();

        var customer = new Dictionary<string, object?>
        {
            ["name"] = string.IsNullOrWhiteSpace(request.CustomerName) ? "Gym Member" : request.CustomerName.Trim()
        };
        if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
        {
            customer["email"] = request.CustomerEmail.Trim();
        }

        var normalizedPhone = NormalizePhoneForRazorpay(request.CustomerPhone);
        if (!string.IsNullOrWhiteSpace(normalizedPhone))
        {
            customer["contact"] = normalizedPhone;
        }

        var body = new Dictionary<string, object?>
        {
            ["amount"] = request.AmountInPaise,
            ["currency"] = "INR",
            ["accept_partial"] = false,
            ["reference_id"] = request.ReferenceId,
            ["description"] = request.Description,
            ["customer"] = customer,
            ["notify"] = new Dictionary<string, bool>
            {
                ["sms"] = false,
                ["email"] = false
            },
            ["reminder_enable"] = false,
            ["notes"] = request.Notes
        };

        if (request.ExpireByUtc.HasValue)
        {
            body["expire_by"] = request.ExpireByUtc.Value.ToUnixTimeSeconds();
        }

        if (IsPublicHttpsUrl(request.CallbackUrl))
        {
            body["callback_url"] = request.CallbackUrl!.Trim();
            body["callback_method"] = "get";
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "payment_links")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json")
        };
        httpRequest.Headers.Authorization = CreateBasicAuthHeader();

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorDetail = ExtractRazorpayError(responseJson);
            _logger.LogError(
                "Razorpay CreatePaymentLink failed with HTTP {StatusCode}: {ResponseBody}",
                (int)response.StatusCode, responseJson);
            throw new InvalidOperationException(
                $"Razorpay Payment Link creation failed ({(int)response.StatusCode}): {errorDetail}");
        }

        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;

        var id = root.GetProperty("id").GetString()
                 ?? throw new InvalidOperationException("Razorpay response missing payment link id.");
        var shortUrl = root.GetProperty("short_url").GetString()
                       ?? throw new InvalidOperationException("Razorpay response missing short_url.");
        var status = root.TryGetProperty("status", out var statusProp) ? statusProp.GetString() ?? "created" : "created";

        DateTimeOffset? expiresAt = null;
        if (root.TryGetProperty("expire_by", out var expireProp) &&
            expireProp.ValueKind == JsonValueKind.Number &&
            expireProp.TryGetInt64(out var expireUnix) &&
            expireUnix > 0)
        {
            expiresAt = DateTimeOffset.FromUnixTimeSeconds(expireUnix);
        }

        return new RazorpayPaymentLinkResult(id, shortUrl, status, expiresAt);
    }

    public async Task<RazorpayPaymentLinkStatusResult> GetPaymentLinkAsync(
        string paymentLinkId,
        CancellationToken cancellationToken = default)
    {
        EnsureApiCredentialsConfigured();

        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"payment_links/{Uri.EscapeDataString(paymentLinkId)}");
        httpRequest.Headers.Authorization = CreateBasicAuthHeader();

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Razorpay GetPaymentLink ({PaymentLinkId}) failed with HTTP {StatusCode}: {ResponseBody}",
                paymentLinkId, (int)response.StatusCode, responseJson);
            throw new InvalidOperationException($"Failed to query Razorpay payment link ({(int)response.StatusCode}).");
        }

        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;

        var id = root.GetProperty("id").GetString() ?? paymentLinkId;
        var referenceId = root.TryGetProperty("reference_id", out var refProp) && refProp.ValueKind == JsonValueKind.String
            ? refProp.GetString()
            : null;
        var status = root.TryGetProperty("status", out var statusProp) && statusProp.ValueKind == JsonValueKind.String
            ? statusProp.GetString() ?? "unknown"
            : "unknown";
        var amountInPaise = root.TryGetProperty("amount", out var amtProp) && amtProp.TryGetInt64(out var amt)
            ? amt
            : 0L;
        var currency = root.TryGetProperty("currency", out var curProp) && curProp.ValueKind == JsonValueKind.String
            ? curProp.GetString() ?? "INR"
            : "INR";

        string? razorpayPaymentId = null;
        string? paymentMethod = null;
        DateTimeOffset? paidAtUtc = null;

        if (root.TryGetProperty("payments", out var paymentsProp) && paymentsProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in paymentsProp.EnumerateArray())
            {
                var pStatus = item.TryGetProperty("status", out var psProp) ? psProp.GetString() : null;
                if (string.Equals(pStatus, "captured", StringComparison.OrdinalIgnoreCase) ||
                    razorpayPaymentId is null)
                {
                    razorpayPaymentId = item.TryGetProperty("payment_id", out var pidProp) ? pidProp.GetString() : null;
                    paymentMethod = item.TryGetProperty("method", out var mProp) ? mProp.GetString() : null;
                    if (item.TryGetProperty("created_at", out var cProp) && cProp.TryGetInt64(out var unix) && unix > 0)
                    {
                        paidAtUtc = DateTimeOffset.FromUnixTimeSeconds(unix);
                    }

                    if (string.Equals(pStatus, "captured", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                }
            }
        }

        return new RazorpayPaymentLinkStatusResult(
            id,
            referenceId,
            status,
            amountInPaise,
            currency,
            razorpayPaymentId,
            paymentMethod,
            paidAtUtc);
    }

    public bool VerifyWebhookSignature(string rawPayload, string? signatureHeader)
        => RazorpaySignatureHelper.VerifyHmacSha256(rawPayload, signatureHeader, _settings.WebhookSecret);

    private AuthenticationHeaderValue CreateBasicAuthHeader()
    {
        var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.KeyId}:{_settings.KeySecret}"));
        return new AuthenticationHeaderValue("Basic", token);
    }

    private void EnsureApiCredentialsConfigured()
    {
        if (string.IsNullOrWhiteSpace(_settings.KeyId) || string.IsNullOrWhiteSpace(_settings.KeySecret))
        {
            throw new InvalidOperationException(
                "Razorpay:KeyId and Razorpay:KeySecret must be configured via dotnet user-secrets or environment variables.");
        }
    }

    private static bool IsPublicHttpsUrl(string? url)
    {
        return !string.IsNullOrWhiteSpace(url) &&
               Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
               uri.Scheme == Uri.UriSchemeHttps &&
               !uri.IsLoopback;
    }

    private static string? NormalizePhoneForRazorpay(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var trimmed = phone.Trim();
        var builder = new StringBuilder(trimmed.Length);
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsDigit(c) || (c == '+' && builder.Length == 0))
            {
                builder.Append(c);
            }
        }

        var normalized = builder.ToString();
        var digitCount = normalized.StartsWith('+') ? normalized.Length - 1 : normalized.Length;
        return normalized.Length is >= 8 and <= 14 && digitCount >= 8
            ? normalized
            : null;
    }

    private static string ExtractRazorpayError(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
        {
            return "Empty response body.";
        }

        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("error", out var errorObj))
            {
                var description = errorObj.TryGetProperty("description", out var descProp)
                    ? descProp.GetString()
                    : null;
                var field = errorObj.TryGetProperty("field", out var fieldProp)
                    ? fieldProp.GetString()
                    : null;

                if (!string.IsNullOrWhiteSpace(description))
                {
                    return string.IsNullOrWhiteSpace(field)
                        ? description
                        : $"{description} (field: {field})";
                }
            }
        }
        catch (JsonException)
        {
        }

        return responseJson;
    }
}
