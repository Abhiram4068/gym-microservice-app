using System;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Members.Application.Interfaces.Repositories;
using Members.Domain.Entities;
using Members.Domain.Enums;
using Members.Domain.Services;
using Microsoft.Extensions.Logging;

namespace Members.Infrastructure.Messaging.Consumers;

/// <summary>
/// Activates pending memberships and member status upon verified Razorpay payment capture.
/// </summary>
public sealed class PaymentCapturedConsumer : IConsumer<PaymentCapturedV1>
{
    private readonly IMembershipRepository _membershipRepository;
    private readonly IPlanSummaryRepository _planSummaryRepository;
    private readonly IMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PaymentCapturedConsumer> _logger;

    public PaymentCapturedConsumer(
        IMembershipRepository membershipRepository,
        IPlanSummaryRepository planSummaryRepository,
        IMemberRepository memberRepository,
        IUnitOfWork unitOfWork,
        ILogger<PaymentCapturedConsumer> logger)
    {
        _membershipRepository = membershipRepository;
        _planSummaryRepository = planSummaryRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentCapturedV1> context)
    {
        var message = context.Message;
        var ct = context.CancellationToken;

        Membership? membership = null;
        if (message.MembershipId.HasValue && message.MembershipId.Value != Guid.Empty)
        {
            membership = await _membershipRepository.GetByIdAndGymIdForUpdateAsync(
                message.MembershipId.Value,
                message.GymId,
                ct);
        }

        membership ??= await _membershipRepository.GetLatestPendingByMemberAndPlanForUpdateAsync(
            message.MemberId,
            message.PlanId,
            message.GymId,
            ct);

        if (membership is null && message.PlanId != Guid.Empty)
        {
            var planSummary = await _planSummaryRepository.GetByPlanIdAndGymIdAsync(
                message.PlanId,
                message.GymId,
                ct);

            if (planSummary is not null)
            {
                membership = Membership.CreatePending(
                    message.GymId,
                    message.MemberId,
                    planSummary,
                    message.MemberId);
                await _membershipRepository.AddAsync(membership, ct);
            }
        }

        if (membership is null)
        {
            _logger.LogWarning(
                "PaymentCapturedV1 (EventId: {EventId}) could not find matching Membership for Member {MemberId}, Plan {PlanId}, Gym {GymId}.",
                message.EventId, message.MemberId, message.PlanId, message.GymId);
            return;
        }

        if (membership.Status == MembershipStatus.Active)
        {
            _logger.LogInformation(
                "Membership {MembershipId} is already Active; ignoring duplicate PaymentCapturedV1 (EventId: {EventId}).",
                membership.Id, message.EventId);
            return;
        }

        if (membership.Status != MembershipStatus.PendingPayment)
        {
            _logger.LogWarning(
                "Cannot activate Membership {MembershipId} in state {Status} for PaymentCapturedV1 (EventId: {EventId}).",
                membership.Id, membership.Status, message.EventId);
            return;
        }

        var existingActive = await _membershipRepository.GetLatestActiveByMemberAsync(
            membership.MemberId,
            membership.GymId,
            membership.Id,
            ct);

        var (startDate, endDate) = MembershipPeriodCalculator.CalculateDates(
            message.PaidAtUtc,
            existingActive?.EndDate,
            membership.DurationValue,
            membership.DurationUnit);

        membership.Activate(startDate, endDate);

        var member = await _memberRepository.GetByIdAndGymIdForUpdateAsync(
            membership.MemberId,
            membership.GymId,
            ct);

        if (member is not null &&
            (member.Status == MemberStatus.Pending || member.Status == MemberStatus.Inactive))
        {
            member.Status = MemberStatus.Active;
            member.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Activated Membership {MembershipId} ({StartDate} to {EndDate}) for Member {MemberId} in Gym {GymId} (RazorpayPaymentId: {RazorpayPaymentId}).",
            membership.Id, startDate, endDate, membership.MemberId, membership.GymId, message.RazorpayPaymentId);
    }
}
