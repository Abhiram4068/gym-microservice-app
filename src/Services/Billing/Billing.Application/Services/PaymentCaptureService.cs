using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.Repositories;
using Billing.Application.Interfaces.Services;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using GymPlatform.Common.Messaging;
using GymPlatform.Contracts.Events;
using Microsoft.Extensions.Logging;

namespace Billing.Application.Services;

public class PaymentCaptureService : IPaymentCaptureService
{
    private readonly IBillingMemberRepository _memberRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IWebhookReceiptRepository _receiptRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly ILogger<PaymentCaptureService> _logger;

    public PaymentCaptureService(
        IBillingMemberRepository memberRepository,
        IPaymentRepository paymentRepository,
        IWebhookReceiptRepository receiptRepository,
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        ILogger<PaymentCaptureService> logger)
    {
        _memberRepository = memberRepository;
        _paymentRepository = paymentRepository;
        _receiptRepository = receiptRepository;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<bool> CapturePaymentAsync(
        Payment payment,
        Invoice invoice,
        string razorpayPaymentId,
        string? paymentMethod,
        DateTimeOffset paidAtUtc,
        string providerEventId,
        string eventType,
        string payloadSha256,
        CancellationToken cancellationToken = default)
    {
        if (payment.Status == PaymentStatus.Captured || invoice.Status == InvoiceStatus.Paid)
        {
            _logger.LogInformation(
                "Invoice {InvoiceId} / Payment {PaymentId} already captured; ignoring duplicate capture for RazorpayPaymentId {RazorpayPaymentId}.",
                invoice.Id, payment.Id, razorpayPaymentId);
            return false;
        }

        if (await _paymentRepository.ExistsCapturedByRazorpayPaymentIdAsync(razorpayPaymentId, cancellationToken))
        {
            _logger.LogWarning(
                "RazorpayPaymentId {RazorpayPaymentId} has already been captured on another payment; skipping duplicate capture.",
                razorpayPaymentId);
            return false;
        }

        payment.MarkCaptured(razorpayPaymentId, paymentMethod, paidAtUtc);
        invoice.MarkPaid(paidAtUtc);

        if (!await _receiptRepository.ExistsAsync("Razorpay", providerEventId, cancellationToken))
        {
            var receipt = WebhookReceipt.Create(
                provider: "Razorpay",
                providerEventId: providerEventId,
                eventType: eventType,
                razorpayPaymentLinkId: payment.RazorpayPaymentLinkId,
                razorpayPaymentId: razorpayPaymentId,
                payloadSha256: payloadSha256,
                receivedAtUtc: DateTimeOffset.UtcNow);

            await _receiptRepository.AddAsync(receipt, cancellationToken);
        }

        var line = invoice.Lines.FirstOrDefault();
        var member = await _memberRepository.GetByMemberIdAndGymIdAsync(invoice.MemberId, invoice.GymId, cancellationToken);

        await _eventBus.PublishAsync(
            new PaymentCapturedV1(
                EventId: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                GymId: invoice.GymId,
                InvoiceId: invoice.Id,
                InvoiceNumber: invoice.InvoiceNumber,
                PaymentId: payment.Id,
                MemberId: invoice.MemberId,
                MembershipId: invoice.MembershipId,
                PlanId: line?.PlanId ?? Guid.Empty,
                PlanName: line?.PlanName ?? "Membership Plan",
                Amount: invoice.TotalAmount,
                RazorpayPaymentId: razorpayPaymentId,
                RazorpayPaymentLinkId: payment.RazorpayPaymentLinkId ?? string.Empty,
                PaymentMethod: paymentMethod,
                PaidAtUtc: paidAtUtc,
                MemberFullName: member?.FullName ?? "Gym Member",
                MemberEmail: member?.Email ?? string.Empty,
                MemberPhoneNumber: member?.PhoneNumber ?? string.Empty),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Captured Razorpay payment {RazorpayPaymentId} for Invoice {InvoiceNumber} ({InvoiceId}), Gym {GymId}.",
            razorpayPaymentId, invoice.InvoiceNumber, invoice.Id, invoice.GymId);

        return true;
    }
}
