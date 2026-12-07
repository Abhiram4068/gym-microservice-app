using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using Microsoft.Extensions.Logging;
using Notifications.Application.Interfaces;

namespace Notifications.Application.Services;

public class MemberNotificationService : IMemberNotificationService
{
    private readonly IGymContactRepository _gymContactRepository;
    private readonly IEmailSender _emailSender;
    private readonly ISmsSender _smsSender;
    private readonly IInAppNotificationService _inAppNotificationService;
    private readonly ILogger<MemberNotificationService> _logger;

    public MemberNotificationService(
        IGymContactRepository gymContactRepository,
        IEmailSender emailSender,
        ISmsSender smsSender,
        IInAppNotificationService inAppNotificationService,
        ILogger<MemberNotificationService> logger)
    {
        _gymContactRepository = gymContactRepository;
        _emailSender = emailSender;
        _smsSender = smsSender;
        _inAppNotificationService = inAppNotificationService;
        _logger = logger;
    }

    public async Task NotifyOwnerOnMemberRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default)
    {
        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = gymContact?.GymName ?? "GymFlow";

        // 0. Persist and push In-App notifications for Gym Owner (Role 2) & Receptionist (Role 3)
        try
        {
            var title = "New Member Registered";
            var notificationMessage = $"{message.FullName} ({message.MemberCode}) joined {gymName}.";

            await _inAppNotificationService.CreateAndPublishAsync(
                gymId: message.GymId,
                targetRole: "2",
                recipientUserId: null,
                title: title,
                message: notificationMessage,
                type: "MemberRegistered",
                referenceUrl: "/gym-owner/dashboard",
                cancellationToken: cancellationToken);

            await _inAppNotificationService.CreateAndPublishAsync(
                gymId: message.GymId,
                targetRole: "3",
                recipientUserId: null,
                title: title,
                message: notificationMessage,
                type: "MemberRegistered",
                referenceUrl: $"/receptionist/customers/{message.MemberId}",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to create in-app notifications for Gym {GymId} regarding Member {MemberId} ({MemberCode}).",
                message.GymId, message.MemberId, message.MemberCode);
        }

        // 1. Send Email notification to Gym Owner
        if (gymContact == null || string.IsNullOrWhiteSpace(gymContact.OwnerEmail))
        {
            _logger.LogWarning(
                "Could not find gym owner email for Gym {GymId}. Skipping email notification for Member {MemberId}.",
                message.GymId, message.MemberId);
        }
        else
        {
            var safeGymName = WebUtility.HtmlEncode(gymContact.GymName);
            var safeOwnerName = WebUtility.HtmlEncode(gymContact.OwnerName);
            var safeMemberName = WebUtility.HtmlEncode(message.FullName);
            var safeMemberCode = WebUtility.HtmlEncode(message.MemberCode);
            var safeEmail = WebUtility.HtmlEncode(message.Email);
            var safePhone = WebUtility.HtmlEncode(message.PhoneNumber);

            var subject = $"New Member Registered: {message.FullName} ({message.MemberCode})";
            var htmlBody = $"""
                <div style="font-family: Arial, sans-serif; line-height: 1.6; color: #0f172a;">
                    <h2>New Member Registration — {safeGymName}</h2>
                    <p>Hi {safeOwnerName},</p>
                    <p>A new member has just been registered at <strong>{safeGymName}</strong>:</p>
                    <ul>
                        <li><strong>Member Code:</strong> {safeMemberCode}</li>
                        <li><strong>Name:</strong> {safeMemberName}</li>
                        <li><strong>Email:</strong> {safeEmail}</li>
                        <li><strong>Phone:</strong> {safePhone}</li>
                        <li><strong>Registered (UTC):</strong> {message.OccurredAtUtc:yyyy-MM-dd HH:mm} UTC</li>
                    </ul>
                    <p style="color: #64748b; font-size: 12px;">GymFlow Automated Notifications</p>
                </div>
                """;

            try
            {
                await _emailSender.SendEmailAsync(gymContact.OwnerEmail, subject, htmlBody, cancellationToken);

                _logger.LogInformation(
                    "Owner notification email processed for Gym {GymId} ({OwnerEmail}) regarding Member {MemberId} ({MemberCode}).",
                    message.GymId, gymContact.OwnerEmail, message.MemberId, message.MemberCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send owner notification email for Gym {GymId} ({OwnerEmail}) regarding Member {MemberId}.",
                    message.GymId, gymContact.OwnerEmail, message.MemberId);
            }
        }

        // 2. Send Welcome SMS to the newly registered Member via Twilio
        if (string.IsNullOrWhiteSpace(message.PhoneNumber))
        {
            _logger.LogWarning(
                "No phone number provided for Member {MemberId} ({MemberCode}). Skipping SMS notification.",
                message.MemberId, message.MemberCode);
            return;
        }

        var smsText = $"Welcome to {gymName}, {message.FullName}! Your registration is confirmed. Member ID: {message.MemberCode}.";
        try
        {
            await _smsSender.SendSmsAsync(message.PhoneNumber, smsText, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send welcome SMS to {PhoneNumber} for Member {MemberId} ({MemberCode}).",
                message.PhoneNumber, message.MemberId, message.MemberCode);
        }
    }

    public async Task NotifyMemberOnRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message.Email))
        {
            _logger.LogWarning(
                "No email address provided for Member {MemberId} ({MemberCode}). Skipping member email notification.",
                message.MemberId, message.MemberCode);
            return;
        }

        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = gymContact?.GymName ?? "GymFlow";

        // 0. Persist and push In-App notifications for Gym Owner (Role 2) & Receptionist (Role 3)
        try
        {
            var title = "New Member Registered";
            var notificationMessage = $"{message.FullName} ({message.MemberCode}) joined {gymName}.";

            await _inAppNotificationService.CreateAndPublishAsync(
                gymId: message.GymId,
                targetRole: "2",
                recipientUserId: null,
                title: title,
                message: notificationMessage,
                type: "MemberRegistered",
                referenceUrl: "/gym-owner/dashboard",
                cancellationToken: cancellationToken);

            await _inAppNotificationService.CreateAndPublishAsync(
                gymId: message.GymId,
                targetRole: "3",
                recipientUserId: null,
                title: title,
                message: notificationMessage,
                type: "MemberRegistered",
                referenceUrl: $"/receptionist/customers/{message.MemberId}",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to create in-app notifications for Gym {GymId} regarding Member {MemberId} ({MemberCode}).",
                message.GymId, message.MemberId, message.MemberCode);
        }

        var safeGymName = WebUtility.HtmlEncode(gymName);
        var safeMemberName = WebUtility.HtmlEncode(message.FullName);
        var safeMemberCode = WebUtility.HtmlEncode(message.MemberCode);
        var paymentLink = $"http://localhost:5173/member/payments?memberId={message.MemberId}&code={Uri.EscapeDataString(message.MemberCode)}";
        var safePaymentLink = WebUtility.HtmlEncode(paymentLink);

        var subject = $"Complete Your Registration at {gymName} — Pending Payment";
        var htmlBody = $"""
            <div style="font-family: Arial, sans-serif; line-height: 1.6; color: #0f172a;">
                <h2>Welcome to {safeGymName}!</h2>
                <p>Hi {safeMemberName},</p>
                <p>Your member profile has been created (Member ID: <strong>{safeMemberCode}</strong>).</p>
                <p>You have a <strong>pending payment</strong> required to complete your registration and activate your membership.</p>
                <p style="margin: 20px 0;">
                    <a href="{safePaymentLink}" style="display: inline-block; padding: 10px 18px; background-color: #116dff; color: #ffffff; text-decoration: none; border-radius: 6px; font-weight: 600;">
                        Complete Pending Payment
                    </a>
                </p>
                <p style="font-size: 12px; color: #475569;">Or copy this link into your browser: {safePaymentLink}</p>
                <p style="color: #64748b; font-size: 12px;">GymFlow Automated Notifications</p>
            </div>
            """;

        try
        {
            await _emailSender.SendEmailAsync(message.Email, subject, htmlBody, cancellationToken);

            _logger.LogInformation(
                "Member registration & payment email processed for {MemberEmail} (Member {MemberId}, {MemberCode}).",
                message.Email, message.MemberId, message.MemberCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send registration & payment email to {MemberEmail} for Member {MemberId} ({MemberCode}).",
                message.Email, message.MemberId, message.MemberCode);
        }
    }
}
