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
    private readonly ILogger<MemberNotificationService> _logger;

    public MemberNotificationService(
        IGymContactRepository gymContactRepository,
        IEmailSender emailSender,
        ISmsSender smsSender,
        ILogger<MemberNotificationService> logger)
    {
        _gymContactRepository = gymContactRepository;
        _emailSender = emailSender;
        _smsSender = smsSender;
        _logger = logger;
    }

    public async Task NotifyOwnerOnMemberRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default)
    {
        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = gymContact?.GymName ?? "GymFlow";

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
}
