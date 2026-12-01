using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Notifications.Application.Interfaces;
using Twilio;
using Twilio.Exceptions;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace Notifications.Infrastructure.Sms;

public class TwilioSmsSender : ISmsSender
{
    private readonly TwilioSettings _settings;
    private readonly ILogger<TwilioSmsSender> _logger;

    public TwilioSmsSender(IOptions<TwilioSettings> options, ILogger<TwilioSmsSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendSmsAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        var fromNumber = _settings.EffectiveFromNumber;

        if (string.IsNullOrWhiteSpace(_settings.AccountSid) ||
            string.IsNullOrWhiteSpace(_settings.AuthToken) ||
            string.IsNullOrWhiteSpace(fromNumber))
        {
            _logger.LogWarning(
                "Twilio settings not configured. Simulated SMS -> To: {ToPhone} | Message: {Message}",
                toPhoneNumber, message);
            return;
        }

        // Hardcoded verified recipient for Twilio trial testing
        var normalizedTo = NormalizePhoneNumber("7736299405", _settings.DefaultCountryCode);

        TwilioClient.Init(_settings.AccountSid, _settings.AuthToken);

        try
        {
            var result = await MessageResource.CreateAsync(
                to: new PhoneNumber(normalizedTo),
                from: new PhoneNumber(fromNumber),
                body: message);

            _logger.LogInformation(
                "SMS sent successfully via Twilio to {ToPhone}. Sid: {MessageSid}, Status: {Status}",
                normalizedTo, result.Sid, result.Status);
        }
        catch (ApiException ex) when (ex.Code == 572006 && !string.IsNullOrWhiteSpace(_settings.TrialTemplateName))
        {
            _logger.LogWarning(
                "Twilio trial account rejected custom SMS body for {ToPhone} (Code 572006). Retrying with predefined trial template '{TemplateName}'.",
                normalizedTo, _settings.TrialTemplateName);

            try
            {
                var fallbackResult = await MessageResource.CreateAsync(
                    to: new PhoneNumber(normalizedTo),
                    from: new PhoneNumber(fromNumber),
                    body: _settings.TrialTemplateName);

                _logger.LogInformation(
                    "Trial template SMS sent successfully via Twilio to {ToPhone}. Sid: {MessageSid}, Status: {Status}",
                    normalizedTo, fallbackResult.Sid, fallbackResult.Status);
            }
            catch (ApiException fallbackEx)
            {
                _logger.LogWarning(
                    fallbackEx,
                    "Twilio rejected trial template SMS to {ToPhone} (Code {ErrorCode}): {ErrorMessage}.",
                    normalizedTo, fallbackEx.Code, fallbackEx.Message);
            }
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(
                ex,
                "Twilio rejected SMS to {ToPhone} (Code {ErrorCode}): {ErrorMessage}. On a Twilio trial account, add the recipient number to Verified Caller IDs in the Twilio Console.",
                normalizedTo, ex.Code, ex.Message);
        }
    }

    private static string NormalizePhoneNumber(string phone, string defaultCountryCode)
    {
        var cleaned = phone.Trim().Replace(" ", "").Replace("-", "");
        if (cleaned.StartsWith("+"))
        {
            return cleaned;
        }

        var prefix = string.IsNullOrWhiteSpace(defaultCountryCode) ? "+91" : defaultCountryCode.Trim();
        if (!prefix.StartsWith("+"))
        {
            prefix = "+" + prefix;
        }

        return $"{prefix}{cleaned}";
    }
}
