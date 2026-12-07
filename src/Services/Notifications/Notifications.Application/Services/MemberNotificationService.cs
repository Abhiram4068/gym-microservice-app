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

            await TrySendEmailAsync(
                gymContact.OwnerEmail,
                subject,
                htmlBody,
                $"owner registration alert for Gym {message.GymId}, Member {message.MemberId}",
                cancellationToken);
        }

        var smsText = $"Welcome to {gymName}, {message.FullName}! Your registration is confirmed. Member ID: {message.MemberCode}.";
        await TrySendSmsAsync(
            message.PhoneNumber,
            smsText,
            $"welcome SMS for Member {message.MemberId} ({message.MemberCode})",
            cancellationToken);
    }

    public async Task NotifyMemberOnRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message.Email))
        {
            _logger.LogWarning(
                "No email address provided for Member {MemberId} ({MemberCode}). Skipping member welcome email.",
                message.MemberId, message.MemberCode);
            return;
        }

        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = gymContact?.GymName ?? "GymFlow";

        var safeGymName = WebUtility.HtmlEncode(gymName);
        var safeMemberName = WebUtility.HtmlEncode(message.FullName);
        var safeMemberCode = WebUtility.HtmlEncode(message.MemberCode);

        var subject = $"Welcome to {gymName} — Profile Created";
        var htmlBody = $"""
            <div style="font-family: Arial, sans-serif; line-height: 1.6; color: #0f172a;">
                <h2>Welcome to {safeGymName}!</h2>
                <p>Hi {safeMemberName},</p>
                <p>Your member profile has been created (Member ID: <strong>{safeMemberCode}</strong>).</p>
                <p>You will receive a secure payment link shortly to complete your membership payment and activate access.</p>
                <p style="color: #64748b; font-size: 12px;">GymFlow Automated Notifications</p>
            </div>
            """;

        await TrySendEmailAsync(
            message.Email,
            subject,
            htmlBody,
            $"member welcome email for Member {message.MemberId} ({message.MemberCode})",
            cancellationToken);
    }

    public async Task NotifyMemberPaymentLinkCreatedAsync(
        PaymentLinkCreatedV1 message,
        CancellationToken cancellationToken = default)
    {
        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = gymContact?.GymName ?? "GymFlow";

        var safeGymName = WebUtility.HtmlEncode(gymName);
        var safeMemberName = WebUtility.HtmlEncode(message.MemberFullName);
        var safePlanName = WebUtility.HtmlEncode(message.PlanName);
        var safeInvoiceNumber = WebUtility.HtmlEncode(message.InvoiceNumber);
        var safeUrl = WebUtility.HtmlEncode(message.ShortUrl);
        var amountFormatted = message.Amount.ToString("N2");
        var expiryLine = message.ExpiresAtUtc.HasValue
            ? $"<p style=\"font-size: 13px; color: #475569;\">Link valid until: <strong>{message.ExpiresAtUtc.Value:dd MMM yyyy, HH:mm} UTC</strong></p>"
            : string.Empty;

        var isRenewal = string.Equals(message.Purpose, "Renewal", StringComparison.OrdinalIgnoreCase);
        var subject = isRenewal
            ? $"Renewal Payment Link for {message.PlanName} — {gymName}"
            : $"Complete Your Membership Payment — {gymName} ({message.InvoiceNumber})";

        var htmlBody = $"""
            <div style="font-family: Arial, sans-serif; line-height: 1.6; color: #0f172a;">
                <h2>{(isRenewal ? "Membership Renewal Payment" : "Membership Payment Link")} — {safeGymName}</h2>
                <p>Hi {safeMemberName},</p>
                <p>Please complete your payment for <strong>{safePlanName}</strong> (Invoice: <strong>{safeInvoiceNumber}</strong>).</p>
                <p style="font-size: 18px; font-weight: 700; color: #0f172a;">Amount Due: &#8377;{amountFormatted}</p>
                {expiryLine}
                <p style="margin: 20px 0;">
                    <a href="{safeUrl}" style="display: inline-block; padding: 12px 22px; background-color: #116dff; color: #ffffff; text-decoration: none; border-radius: 6px; font-weight: 600;">
                        Pay &#8377;{amountFormatted} Now
                    </a>
                </p>
                <p style="font-size: 12px; color: #475569;">Or open this Razorpay link in your browser: {safeUrl}</p>
                <p style="color: #64748b; font-size: 12px;">GymFlow Automated Notifications</p>
            </div>
            """;

        await TrySendEmailAsync(
            message.MemberEmail,
            subject,
            htmlBody,
            $"payment link email for Invoice {message.InvoiceNumber}, Member {message.MemberId}",
            cancellationToken);

        var smsText = $"{gymName}: Pay Rs.{message.Amount:0.##} for {message.PlanName} ({message.InvoiceNumber}) via Razorpay: {message.ShortUrl}";
        await TrySendSmsAsync(
            message.MemberPhoneNumber,
            smsText,
            $"payment link SMS for Invoice {message.InvoiceNumber}, Member {message.MemberId}",
            cancellationToken);
    }

    public async Task NotifyMemberPaymentCapturedAsync(
        PaymentCapturedV1 message,
        CancellationToken cancellationToken = default)
    {
        var gymContact = await _gymContactRepository.GetByGymIdAsync(message.GymId, cancellationToken);
        var gymName = string.IsNullOrWhiteSpace(gymContact?.GymName) ? "GymFlow" : gymContact.GymName;
        var gymSupportEmail = !string.IsNullOrWhiteSpace(gymContact?.GymEmail)
            ? gymContact.GymEmail
            : gymContact?.OwnerEmail;

        var safeGymName = WebUtility.HtmlEncode(gymName);
        var safeMemberName = WebUtility.HtmlEncode(message.MemberFullName);
        var safeMemberEmail = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(message.MemberEmail) ? "—" : message.MemberEmail);
        var safeMemberPhone = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(message.MemberPhoneNumber) ? "—" : message.MemberPhoneNumber);
        var safePlanName = WebUtility.HtmlEncode(message.PlanName);
        var safeInvoiceNumber = WebUtility.HtmlEncode(message.InvoiceNumber);
        var safeReceiptId = WebUtility.HtmlEncode(message.RazorpayPaymentId);
        var methodLabel = string.IsNullOrWhiteSpace(message.PaymentMethod)
            ? "Online"
            : message.PaymentMethod.Trim().ToUpperInvariant();
        var safeMethod = WebUtility.HtmlEncode(methodLabel);
        var amountFormatted = message.Amount.ToString("N2");
        var paidAtIstFormatted = FormatIstTimestamp(message.PaidAtUtc);

        var supportLine = !string.IsNullOrWhiteSpace(gymSupportEmail)
            ? $"Questions about this receipt? Reply or contact <strong>{safeGymName}</strong> at <a href=\"mailto:{WebUtility.HtmlEncode(gymSupportEmail)}\" style=\"color: #2563eb; text-decoration: none;\">{WebUtility.HtmlEncode(gymSupportEmail)}</a>."
            : $"Questions about this receipt? Please reach out to <strong>{safeGymName}</strong> front desk.";

        var subject = $"Payment Receipt & Invoice {message.InvoiceNumber} — {gymName}";
        var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                <title>Payment Receipt — {safeInvoiceNumber}</title>
            </head>
            <body style="margin: 0; padding: 0; background-color: #f1f5f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif; color: #0f172a;">
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color: #f1f5f9; padding: 32px 16px;">
                    <tr>
                        <td align="center">
                            <table role="presentation" width="600" cellspacing="0" cellpadding="0" border="0" style="max-width: 600px; width: 100%; background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden;">
                                <!-- Header -->
                                <tr>
                                    <td style="background-color: #0f172a; padding: 24px 28px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                                            <tr>
                                                <td style="vertical-align: middle;">
                                                    <div style="font-size: 18px; font-weight: 700; color: #ffffff; letter-spacing: -0.01em;">{safeGymName}</div>
                                                    <div style="font-size: 12px; color: #94a3b8; margin-top: 3px;">Official Payment Confirmation &amp; Invoice</div>
                                                </td>
                                                <td align="right" style="vertical-align: middle;">
                                                    <span style="display: inline-block; padding: 5px 12px; background-color: #065f46; color: #ecfdf5; border: 1px solid #10b981; border-radius: 999px; font-size: 11px; font-weight: 700; letter-spacing: 0.06em;">
                                                        &#10003; PAID
                                                    </span>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>

                                <!-- Greeting + Amount Hero -->
                                <tr>
                                    <td style="padding: 28px 28px 20px 28px;">
                                        <p style="margin: 0 0 8px 0; font-size: 15px; color: #334155;">Hi <strong style="color: #0f172a;">{safeMemberName}</strong>,</p>
                                        <p style="margin: 0 0 20px 0; font-size: 14px; line-height: 1.6; color: #475569;">
                                            Thank you for your payment! Your transaction is verified and your membership at <strong>{safeGymName}</strong> is now <strong style="color: #059669;">Active</strong>.
                                        </p>

                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px;">
                                            <tr>
                                                <td style="padding: 18px 20px;">
                                                    <div style="font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.08em; color: #64748b;">Amount Paid</div>
                                                    <div style="font-size: 28px; font-weight: 800; color: #0f172a; margin-top: 4px; font-variant-numeric: tabular-nums;">&#8377;{amountFormatted}</div>
                                                    <div style="font-size: 12px; color: #64748b; margin-top: 6px;">Paid on {WebUtility.HtmlEncode(paidAtIstFormatted)} via <strong>{safeMethod}</strong></div>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>

                                <!-- Billed To & Invoice Info -->
                                <tr>
                                    <td style="padding: 4px 28px 20px 28px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-top: 1px solid #e2e8f0; padding-top: 18px;">
                                            <tr>
                                                <td width="50%" style="vertical-align: top; padding-right: 12px;">
                                                    <div style="font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #64748b; margin-bottom: 6px;">Billed To</div>
                                                    <div style="font-size: 13px; font-weight: 600; color: #0f172a;">{safeMemberName}</div>
                                                    <div style="font-size: 12px; color: #475569; margin-top: 2px;">{safeMemberEmail}</div>
                                                    <div style="font-size: 12px; color: #475569; margin-top: 2px;">{safeMemberPhone}</div>
                                                </td>
                                                <td width="50%" style="vertical-align: top; padding-left: 12px;">
                                                    <div style="font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #64748b; margin-bottom: 6px;">Invoice Details</div>
                                                    <div style="font-size: 12px; color: #475569;">Invoice No: <strong style="color: #0f172a; font-family: Consolas, monospace;">{safeInvoiceNumber}</strong></div>
                                                    <div style="font-size: 12px; color: #475569; margin-top: 3px;">Payment ID: <strong style="color: #0f172a; font-family: Consolas, monospace;">{safeReceiptId}</strong></div>
                                                    <div style="font-size: 12px; color: #475569; margin-top: 3px;">Status: <strong style="color: #059669;">Captured</strong></div>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>

                                <!-- Line Items Table -->
                                <tr>
                                    <td style="padding: 0 28px 24px 28px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <thead>
                                                <tr style="background-color: #f8fafc; border-top: 1px solid #e2e8f0; border-bottom: 1px solid #e2e8f0;">
                                                    <th align="left" style="padding: 10px 12px; font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #64748b;">Description</th>
                                                    <th align="center" style="padding: 10px 12px; font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #64748b;">Qty</th>
                                                    <th align="right" style="padding: 10px 12px; font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.06em; color: #64748b;">Amount</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                <tr style="border-bottom: 1px solid #e2e8f0;">
                                                    <td style="padding: 14px 12px; font-size: 13px; color: #0f172a;">
                                                        <strong>{safePlanName}</strong>
                                                        <div style="font-size: 11px; color: #64748b; margin-top: 2px;">Gym Membership Plan</div>
                                                    </td>
                                                    <td align="center" style="padding: 14px 12px; font-size: 13px; color: #475569;">1</td>
                                                    <td align="right" style="padding: 14px 12px; font-size: 13px; font-weight: 600; color: #0f172a; font-variant-numeric: tabular-nums;">&#8377;{amountFormatted}</td>
                                                </tr>
                                                <tr>
                                                    <td colspan="2" align="right" style="padding: 14px 12px 6px 12px; font-size: 13px; font-weight: 700; color: #0f172a;">Total Paid (INR)</td>
                                                    <td align="right" style="padding: 14px 12px 6px 12px; font-size: 16px; font-weight: 800; color: #059669; font-variant-numeric: tabular-nums;">&#8377;{amountFormatted}</td>
                                                </tr>
                                            </tbody>
                                        </table>
                                    </td>
                                </tr>

                                <!-- Footer -->
                                <tr>
                                    <td style="background-color: #f8fafc; border-top: 1px solid #e2e8f0; padding: 18px 28px;">
                                        <p style="margin: 0 0 6px 0; font-size: 12px; line-height: 1.5; color: #475569;">{supportLine}</p>
                                        <p style="margin: 0; font-size: 11px; color: #94a3b8;">This is an automated payment receipt from {safeGymName} &bull; Powered by GymFlow</p>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;

        await TrySendEmailAsync(
            message.MemberEmail,
            subject,
            htmlBody,
            $"payment receipt email for Invoice {message.InvoiceNumber}, Member {message.MemberId}",
            cancellationToken);

        var smsText =
            $"{gymName} - Payment Confirmed\n" +
            $"Invoice: {message.InvoiceNumber}\n" +
            $"Plan: {message.PlanName}\n" +
            $"Paid: Rs.{amountFormatted} ({methodLabel})\n" +
            $"Txn ID: {message.RazorpayPaymentId}\n" +
            "Your membership is now ACTIVE!";

        await TrySendSmsAsync(
            message.MemberPhoneNumber,
            smsText,
            $"payment receipt SMS for Invoice {message.InvoiceNumber}, Member {message.MemberId}",
            cancellationToken);
    }

    private static string FormatIstTimestamp(DateTimeOffset utcTime)
    {
        TimeZoneInfo tz;
        try
        {
            tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                tz = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return $"{utcTime:dd MMM yyyy, HH:mm} UTC";
            }
        }

        var ist = TimeZoneInfo.ConvertTime(utcTime, tz);
        return $"{ist:dd MMM yyyy, hh:mm tt} IST";
    }

    private async Task TrySendEmailAsync(
        string? toEmail,
        string subject,
        string htmlBody,
        string contextDescription,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            _logger.LogWarning("Missing recipient email; skipping {Context}.", contextDescription);
            return;
        }

        try
        {
            await _emailSender.SendEmailAsync(toEmail, subject, htmlBody, cancellationToken);
            _logger.LogInformation("Processed email ({Context}) to {Email}.", contextDescription, toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email ({Context}) to {Email}.", contextDescription, toEmail);
        }
    }

    private async Task TrySendSmsAsync(
        string? phoneNumber,
        string messageText,
        string contextDescription,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            _logger.LogWarning("Missing recipient phone number; skipping {Context}.", contextDescription);
            return;
        }

        try
        {
            await _smsSender.SendSmsAsync(phoneNumber, messageText, cancellationToken);
            _logger.LogInformation("Processed SMS ({Context}) to {PhoneNumber}.", contextDescription, phoneNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMS ({Context}) to {PhoneNumber}.", contextDescription, phoneNumber);
        }
    }
}
