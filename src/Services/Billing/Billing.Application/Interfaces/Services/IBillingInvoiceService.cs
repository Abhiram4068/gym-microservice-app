using System;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Invoices;
using Billing.Domain.Entities;
using GymPlatform.Common.Responses;
using GymPlatform.Contracts.Events;

namespace Billing.Application.Interfaces.Services;

public interface IBillingInvoiceService
{
    Task CreateInitialInvoiceAndPaymentLinkAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedInvoicesResultDto>> GetInvoicesAsync(
        Guid gymId,
        GetInvoicesRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<InvoiceDto>> GetInvoiceByIdAsync(
        Guid gymId,
        Guid invoiceId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<InvoiceDto>> CreateOrResendPaymentLinkAsync(
        Guid gymId,
        Guid userId,
        CreateOrResendPaymentLinkRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<InvoiceDto>> SyncInvoicePaymentStatusAsync(
        Guid gymId,
        Guid invoiceId,
        CancellationToken cancellationToken = default);
}

public interface IRazorpayWebhookService
{
    Task<ApiResponse<bool>> ProcessWebhookAsync(
        string rawPayload,
        string? signatureHeader,
        string? eventIdHeader,
        CancellationToken cancellationToken = default);
}

public interface IPaymentCaptureService
{
    Task<bool> CapturePaymentAsync(
        Payment payment,
        Invoice invoice,
        string razorpayPaymentId,
        string? paymentMethod,
        DateTimeOffset paidAtUtc,
        string providerEventId,
        string eventType,
        string payloadSha256,
        CancellationToken cancellationToken = default);
}
