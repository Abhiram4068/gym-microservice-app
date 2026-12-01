namespace Notifications.Infrastructure.Sms;

public class TwilioSettings
{
    public const string SectionName = "Twilio";

    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromPhoneNumber { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;
    public string DefaultCountryCode { get; set; } = "+91";
    public string TrialTemplateName { get; set; } = "sms_order_confirmation";

    public string EffectiveFromNumber =>
        !string.IsNullOrWhiteSpace(FromPhoneNumber) ? FromPhoneNumber : FromNumber;
}
