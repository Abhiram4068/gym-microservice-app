using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Invoices;
using Billing.Application.Interfaces.External;
using Billing.Application.Interfaces.Repositories;
using Billing.Application.Interfaces.Services;
using Billing.Application.Options;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using FluentValidation;
using GymPlatform.Common.Messaging;
using GymPlatform.Common.Pagination;
using GymPlatform.Common.Responses;
using GymPlatform.Contracts.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Billing.Application.Services;

public class BillingInvoiceService : IBillingInvoiceService
{
    private readonly IMembershipPlanRepository _planRepository;
    private readonly IBillingMemberRepository _memberRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IRazorpayClient _razorpayClient;
    private readonly IPaymentCaptureService _paymentCaptureService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly IValidator<CreateOrResendPaymentLinkRequestDto> _linkRequestValidator;
    private readonly BillingPaymentOptions _options;
    private readonly ILogger<BillingInvoiceService> _logger;

    public BillingInvoiceService(
        IMembershipPlanRepository planRepository,
        IBillingMemberRepository memberRepository,
        IInvoiceRepository invoiceRepository,
        IPaymentRepository paymentRepository,
        IRazorpayClient razorpayClient,
        IPaymentCaptureService paymentCaptureService,
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        IValidator<CreateOrResendPaymentLinkRequestDto> linkRequestValidator,
        IOptions<BillingPaymentOptions> options,
        ILogger<BillingInvoiceService> logger)
    {
        _planRepository = planRepository;
        _memberRepository = memberRepository;
        _invoiceRepository = invoiceRepository;
        _paymentRepository = paymentRepository;
        _razorpayClient = razorpayClient;
        _paymentCaptureService = paymentCaptureService;
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _linkRequestValidator = linkRequestValidator;
        _options = options.Value;
        _logger = logger;
    }

    public async Task CreateInitialInvoiceAndPaymentLinkAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default)
    {
        var billingMember = BillingMember.Create(
            message.MemberId,
            message.GymId,
            message.MemberCode,
            message.FullName,
            message.Email,
            message.PhoneNumber,
            message.OccurredAtUtc);

        await _memberRepository.UpsertAsync(billingMember, cancellationToken);

        if (!message.PlanId.HasValue || message.PlanId.Value == Guid.Empty)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Synced BillingMember {MemberId} without PlanId; skipping initial invoice generation.",
                message.MemberId);
            return;
        }

        Invoice? existingInvoice = null;
        if (message.MembershipId.HasValue && message.MembershipId.Value != Guid.Empty)
        {
            existingInvoice = await _invoiceRepository.GetByMembershipIdForUpdateAsync(
                message.GymId,
                message.MembershipId.Value,
                cancellationToken);
        }

        if (existingInvoice is not null)
        {
            var hasActiveOrCapturedLink = existingInvoice.Payments.Any(p =>
                p.Status == PaymentStatus.LinkSent || p.Status == PaymentStatus.Captured);

            if (hasActiveOrCapturedLink)
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                _logger.LogInformation(
                    "Initial invoice {InvoiceId} already has an active or captured payment link for Membership {MembershipId}.",
                    existingInvoice.Id, message.MembershipId);
                return;
            }
        }

        var plan = await _planRepository.GetByIdAndGymIdAsync(
            message.PlanId.Value,
            message.GymId,
            cancellationToken);

        if (plan is null)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(
                "MembershipPlan {PlanId} not found in Gym {GymId} when processing MemberRegisteredV1 for Member {MemberId}.",
                message.PlanId, message.GymId, message.MemberId);
            return;
        }

        var expiryDays = Math.Max(1, _options.DefaultLinkExpiryDays);
        var dueAtUtc = DateTimeOffset.UtcNow.AddDays(expiryDays);

        Invoice invoice;
        Payment payment;
        if (existingInvoice is null)
        {
            invoice = Invoice.Create(
                message.GymId,
                message.MemberId,
                message.MembershipId,
                InvoicePurpose.InitialRegistration,
                plan,
                dueAtUtc);

            payment = Payment.Create(
                message.GymId,
                invoice.Id,
                message.MemberId,
                message.MembershipId,
                invoice.TotalAmount);

            await _invoiceRepository.AddAsync(invoice, cancellationToken);
            await _paymentRepository.AddAsync(payment, cancellationToken);
        }
        else
        {
            invoice = existingInvoice;
            payment = existingInvoice.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Created)
                      ?? Payment.Create(
                          message.GymId,
                          invoice.Id,
                          message.MemberId,
                          message.MembershipId,
                          invoice.TotalAmount);

            if (payment.CreatedAt == default || !existingInvoice.Payments.Contains(payment))
            {
                await _paymentRepository.AddAsync(payment, cancellationToken);
            }
        }

        // Persist Invoice + Payment before making the external Razorpay HTTP call
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await IssuePaymentLinkAndPublishAsync(
            invoice,
            payment,
            billingMember,
            plan.Id,
            plan.Name,
            dueAtUtc,
            cancellationToken);
    }

    public async Task<ApiResponse<PagedInvoicesResultDto>> GetInvoicesAsync(
        Guid gymId,
        GetInvoicesRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var (pageNumber, pageSize) = PaginationHelper.Normalize(request.PageNumber, request.PageSize);

        var (invoices, totalCount, summary) = await _invoiceRepository.GetPagedByGymIdAsync(
            gymId,
            request.Search,
            request.Status,
            request.DueFilter,
            request.SortBy,
            request.SortOrder,
            pageNumber,
            pageSize,
            cancellationToken);

        var memberIds = invoices.Select(i => i.MemberId).Distinct().ToList();
        var membersById = await _memberRepository.GetByMemberIdsAsync(gymId, memberIds, cancellationToken);

        var items = invoices
            .Select(i => MapToDto(i, membersById.GetValueOrDefault(i.MemberId)))
            .ToList();

        var result = new PagedInvoicesResultDto
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            Summary = new InvoicesSummaryDto
            {
                TotalPendingAmount = summary.TotalPendingAmount,
                PendingCount = summary.PendingCount,
                OverdueCount = summary.OverdueCount,
                PaidCount = summary.PaidCount,
                TotalCollectedAmount = summary.TotalCollectedAmount
            }
        };

        return ApiResponse<PagedInvoicesResultDto>.Ok(result, "Invoices retrieved successfully.");
    }

    public async Task<ApiResponse<InvoiceDto>> GetInvoiceByIdAsync(
        Guid gymId,
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        if (invoiceId == Guid.Empty)
        {
            return ApiResponse<InvoiceDto>.ValidationFail("A valid Invoice ID must be provided.");
        }

        var invoice = await _invoiceRepository.GetByIdAndGymIdAsync(invoiceId, gymId, cancellationToken);
        if (invoice is null)
        {
            return ApiResponse<InvoiceDto>.NotFound("Invoice not found.");
        }

        var member = await _memberRepository.GetByMemberIdAndGymIdAsync(invoice.MemberId, gymId, cancellationToken);
        return ApiResponse<InvoiceDto>.Ok(MapToDto(invoice, member), "Invoice retrieved successfully.");
    }

    public async Task<ApiResponse<InvoiceDto>> CreateOrResendPaymentLinkAsync(
        Guid gymId,
        Guid userId,
        CreateOrResendPaymentLinkRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _linkRequestValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponse<InvoiceDto>.ValidationFail(
                "Validation failed.",
                validation.Errors.ConvertAll(e => e.ErrorMessage));
        }

        var expiryDays = Math.Max(1, _options.DefaultLinkExpiryDays);
        var expireAtUtc = DateTimeOffset.UtcNow.AddDays(expiryDays);

        Invoice? invoice;
        BillingMember? member;
        Guid planId;
        string planName;

        if (request.InvoiceId.HasValue)
        {
            invoice = await _invoiceRepository.GetByIdAndGymIdForUpdateAsync(
                request.InvoiceId.Value,
                gymId,
                cancellationToken);

            if (invoice is null)
            {
                return ApiResponse<InvoiceDto>.NotFound("Invoice not found.");
            }

            if (invoice.Status == InvoiceStatus.Paid)
            {
                return ApiResponse<InvoiceDto>.Conflict("This invoice has already been paid.");
            }

            if (invoice.Status == InvoiceStatus.Void)
            {
                return ApiResponse<InvoiceDto>.ValidationFail("Cannot generate a payment link for a voided invoice.");
            }

            member = await _memberRepository.GetByMemberIdAndGymIdAsync(invoice.MemberId, gymId, cancellationToken);
            if (member is null || member.IsDeleted)
            {
                return ApiResponse<InvoiceDto>.NotFound("Member billing contact was not found.");
            }

            var line = invoice.Lines.FirstOrDefault();
            planId = line?.PlanId ?? Guid.Empty;
            planName = line?.PlanName ?? "Membership Plan";

            // Reopen expired invoices and expire stale open links before issuing a fresh Payment attempt
            invoice.ReopenPending(expireAtUtc);
            foreach (var stale in invoice.Payments.Where(p => p.Status == PaymentStatus.LinkSent))
            {
                stale.MarkExpired();
            }

            var payment = Payment.Create(
                gymId,
                invoice.Id,
                invoice.MemberId,
                invoice.MembershipId,
                invoice.TotalAmount);

            await _paymentRepository.AddAsync(payment, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await IssuePaymentLinkAndPublishAsync(
                invoice,
                payment,
                member,
                planId,
                planName,
                expireAtUtc,
                cancellationToken);

            var refreshed = await _invoiceRepository.GetByIdAndGymIdAsync(invoice.Id, gymId, cancellationToken);
            return ApiResponse<InvoiceDto>.Ok(
                MapToDto(refreshed ?? invoice, member),
                "Payment link generated and queued for delivery.");
        }

        member = await _memberRepository.GetByMemberIdAndGymIdAsync(request.MemberId!.Value, gymId, cancellationToken);
        if (member is null)
        {
            if (string.IsNullOrWhiteSpace(request.MemberFullName) ||
                (string.IsNullOrWhiteSpace(request.MemberEmail) && string.IsNullOrWhiteSpace(request.MemberPhoneNumber)))
            {
                return ApiResponse<InvoiceDto>.NotFound("Member billing contact was not found in this gym.");
            }

            member = BillingMember.Create(
                request.MemberId.Value,
                gymId,
                string.IsNullOrWhiteSpace(request.MemberCode) ? "MEM" : request.MemberCode.Trim(),
                request.MemberFullName.Trim(),
                request.MemberEmail?.Trim() ?? string.Empty,
                request.MemberPhoneNumber?.Trim() ?? string.Empty,
                DateTimeOffset.UtcNow);

            await _memberRepository.UpsertAsync(member, cancellationToken);
        }
        else if (member.IsDeleted)
        {
            return ApiResponse<InvoiceDto>.NotFound("Member billing contact was not found in this gym.");
        }

        if (request.MembershipId.HasValue && request.MembershipId.Value != Guid.Empty)
        {
            var existingForMembership = await _invoiceRepository.GetByMembershipIdForUpdateAsync(
                gymId,
                request.MembershipId.Value,
                cancellationToken);
            if (existingForMembership is not null)
            {
                return ApiResponse<InvoiceDto>.Conflict(
                    "An invoice already exists for this membership. Resend the link on that invoice instead.");
            }
        }

        var plan = await _planRepository.GetByIdAndGymIdAsync(request.PlanId!.Value, gymId, cancellationToken);
        if (plan is null)
        {
            return ApiResponse<InvoiceDto>.NotFound("Membership plan not found.");
        }

        if (!plan.IsActive)
        {
            return ApiResponse<InvoiceDto>.ValidationFail("Cannot create an invoice for an inactive membership plan.");
        }

        var purpose = request.Purpose ?? InvoicePurpose.Manual;
        invoice = Invoice.Create(
            gymId,
            member.MemberId,
            request.MembershipId,
            purpose,
            plan,
            expireAtUtc,
            userId);

        var newPayment = Payment.Create(
            gymId,
            invoice.Id,
            member.MemberId,
            request.MembershipId,
            invoice.TotalAmount);

        await _invoiceRepository.AddAsync(invoice, cancellationToken);
        await _paymentRepository.AddAsync(newPayment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await IssuePaymentLinkAndPublishAsync(
            invoice,
            newPayment,
            member,
            plan.Id,
            plan.Name,
            expireAtUtc,
            cancellationToken);

        var created = await _invoiceRepository.GetByIdAndGymIdAsync(invoice.Id, gymId, cancellationToken);
        return ApiResponse<InvoiceDto>.Ok(
            MapToDto(created ?? invoice, member),
            "Invoice and payment link created successfully.");
    }

    public async Task<ApiResponse<InvoiceDto>> SyncInvoicePaymentStatusAsync(
        Guid gymId,
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        if (invoiceId == Guid.Empty)
        {
            return ApiResponse<InvoiceDto>.ValidationFail("A valid Invoice ID must be provided.");
        }

        var invoice = await _invoiceRepository.GetByIdAndGymIdForUpdateAsync(invoiceId, gymId, cancellationToken);
        if (invoice is null)
        {
            return ApiResponse<InvoiceDto>.NotFound("Invoice not found.");
        }

        var member = await _memberRepository.GetByMemberIdAndGymIdAsync(invoice.MemberId, gymId, cancellationToken);

        if (invoice.Status == InvoiceStatus.Paid)
        {
            return ApiResponse<InvoiceDto>.Ok(MapToDto(invoice, member), "Invoice is already paid.");
        }

        var latestLinkedPayment = invoice.Payments
            .Where(p => !string.IsNullOrWhiteSpace(p.RazorpayPaymentLinkId))
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefault();

        if (latestLinkedPayment is null || string.IsNullOrWhiteSpace(latestLinkedPayment.RazorpayPaymentLinkId))
        {
            return ApiResponse<InvoiceDto>.ValidationFail(
                "No Razorpay payment link exists for this invoice yet. Generate a payment link first.");
        }

        var statusResult = await _razorpayClient.GetPaymentLinkAsync(
            latestLinkedPayment.RazorpayPaymentLinkId,
            cancellationToken);

        if (!string.Equals(statusResult.Currency, "INR", StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<InvoiceDto>.ValidationFail(
                $"Unexpected Razorpay currency '{statusResult.Currency}'. Expected INR.");
        }

        var expectedPaise = ToPaise(invoice.TotalAmount);
        if (statusResult.AmountInPaise != expectedPaise)
        {
            return ApiResponse<InvoiceDto>.ValidationFail(
                $"Payment link amount mismatch ({statusResult.AmountInPaise} paise vs expected {expectedPaise} paise).");
        }

        if (string.Equals(statusResult.Status, "paid", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(statusResult.RazorpayPaymentId))
        {
            var eventId = $"sync:{statusResult.RazorpayPaymentId}";
            var payloadHash = ComputeSha256($"{statusResult.PaymentLinkId}:{statusResult.RazorpayPaymentId}:{statusResult.AmountInPaise}");

            await _paymentCaptureService.CapturePaymentAsync(
                latestLinkedPayment,
                invoice,
                statusResult.RazorpayPaymentId,
                statusResult.PaymentMethod,
                statusResult.PaidAtUtc ?? DateTimeOffset.UtcNow,
                eventId,
                "payment_link.sync",
                payloadHash,
                cancellationToken);

            var updated = await _invoiceRepository.GetByIdAndGymIdAsync(invoice.Id, gymId, cancellationToken);
            return ApiResponse<InvoiceDto>.Ok(
                MapToDto(updated ?? invoice, member),
                "Payment verified with Razorpay and invoice marked as paid.");
        }

        if (string.Equals(statusResult.Status, "expired", StringComparison.OrdinalIgnoreCase))
        {
            latestLinkedPayment.MarkExpired();
            invoice.MarkExpired();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ApiResponse<InvoiceDto>.Ok(
                MapToDto(invoice, member),
                "Razorpay reports that this payment link has expired.");
        }

        return ApiResponse<InvoiceDto>.Ok(
            MapToDto(invoice, member),
            $"Payment is still pending on Razorpay (status: {statusResult.Status}).");
    }

    private async Task IssuePaymentLinkAndPublishAsync(
        Invoice invoice,
        Payment payment,
        BillingMember member,
        Guid planId,
        string planName,
        DateTimeOffset expireAtUtc,
        CancellationToken cancellationToken)
    {
        var linkResult = await _razorpayClient.CreatePaymentLinkAsync(
            new CreateRazorpayPaymentLinkRequest(
                AmountInPaise: ToPaise(payment.Amount),
                ReferenceId: payment.RazorpayReferenceId,
                Description: $"{planName} ({invoice.InvoiceNumber})",
                CustomerName: member.FullName,
                CustomerEmail: member.Email,
                CustomerPhone: member.PhoneNumber,
                ExpireByUtc: expireAtUtc,
                CallbackUrl: string.IsNullOrWhiteSpace(_options.CallbackUrl) ? null : _options.CallbackUrl,
                Notes: new Dictionary<string, string>
                {
                    ["gymId"] = invoice.GymId.ToString("D"),
                    ["invoiceId"] = invoice.Id.ToString("D"),
                    ["paymentId"] = payment.Id.ToString("D"),
                    ["memberId"] = invoice.MemberId.ToString("D"),
                    ["membershipId"] = invoice.MembershipId?.ToString("D") ?? string.Empty
                }),
            cancellationToken);

        payment.AttachPaymentLink(
            linkResult.PaymentLinkId,
            linkResult.ShortUrl,
            linkResult.ExpiresAtUtc ?? expireAtUtc);

        await _eventBus.PublishAsync(
            new PaymentLinkCreatedV1(
                EventId: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                GymId: invoice.GymId,
                InvoiceId: invoice.Id,
                InvoiceNumber: invoice.InvoiceNumber,
                PaymentId: payment.Id,
                MemberId: invoice.MemberId,
                MembershipId: invoice.MembershipId,
                PlanId: planId,
                PlanName: planName,
                Amount: invoice.TotalAmount,
                Purpose: invoice.Purpose.ToString(),
                PaymentLinkId: linkResult.PaymentLinkId,
                ShortUrl: linkResult.ShortUrl,
                ExpiresAtUtc: payment.ExpiresAtUtc,
                MemberFullName: member.FullName,
                MemberEmail: member.Email,
                MemberPhoneNumber: member.PhoneNumber),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Issued Razorpay PaymentLink {PaymentLinkId} for Invoice {InvoiceNumber} ({InvoiceId}) in Gym {GymId}.",
            linkResult.PaymentLinkId, invoice.InvoiceNumber, invoice.Id, invoice.GymId);
    }

    private static long ToPaise(decimal amountInInr)
        => (long)decimal.Round(amountInInr * 100m, 0, MidpointRounding.AwayFromZero);

    private static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(bytes);
    }

    private static InvoiceDto MapToDto(Invoice invoice, BillingMember? member)
    {
        var firstLine = invoice.Lines.FirstOrDefault();
        var latestPayment = invoice.Payments
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefault();

        return new InvoiceDto
        {
            Id = invoice.Id,
            GymId = invoice.GymId,
            MemberId = invoice.MemberId,
            MembershipId = invoice.MembershipId,
            InvoiceNumber = invoice.InvoiceNumber,
            Purpose = invoice.Purpose,
            Status = invoice.Status,
            TotalAmount = invoice.TotalAmount,
            DueAtUtc = invoice.DueAtUtc,
            PaidAtUtc = invoice.PaidAtUtc,
            CreatedAt = invoice.CreatedAt,
            MemberCode = member?.MemberCode ?? "—",
            MemberFullName = member?.FullName ?? "Gym Member",
            MemberEmail = member?.Email ?? string.Empty,
            MemberPhoneNumber = member?.PhoneNumber ?? string.Empty,
            PlanName = firstLine?.PlanName ?? "Membership Plan",
            PaymentLinkUrl = latestPayment?.RazorpayPaymentLinkUrl,
            RazorpayPaymentLinkId = latestPayment?.RazorpayPaymentLinkId,
            RazorpayPaymentId = latestPayment?.RazorpayPaymentId,
            PaymentMethod = latestPayment?.PaymentMethod,
            LatestPaymentStatus = latestPayment?.Status,
            Lines = invoice.Lines.Select(l => new InvoiceLineDto
            {
                Id = l.Id,
                PlanId = l.PlanId,
                PlanName = l.PlanName,
                DurationValue = l.DurationValue,
                DurationUnit = l.DurationUnit,
                UnitPrice = l.UnitPrice,
                Quantity = l.Quantity,
                LineTotal = l.LineTotal
            }).ToList(),
            Payments = invoice.Payments
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PaymentSummaryDto
                {
                    Id = p.Id,
                    Amount = p.Amount,
                    Status = p.Status,
                    RazorpayPaymentLinkId = p.RazorpayPaymentLinkId,
                    RazorpayPaymentLinkUrl = p.RazorpayPaymentLinkUrl,
                    RazorpayPaymentId = p.RazorpayPaymentId,
                    PaymentMethod = p.PaymentMethod,
                    FailureReason = p.FailureReason,
                    ExpiresAtUtc = p.ExpiresAtUtc,
                    PaidAtUtc = p.PaidAtUtc,
                    CreatedAt = p.CreatedAt
                })
                .ToList()
        };
    }
}
