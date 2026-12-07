namespace Billing.Infrastructure.External;

public class RazorpaySettings
{
    public const string SectionName = "Razorpay";

    public string BaseUrl { get; set; } = "https://api.razorpay.com/v1/";
    public string KeyId { get; set; } = string.Empty;
    public string KeySecret { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
}
