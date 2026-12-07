namespace Billing.Application.Options;

public class BillingPaymentOptions
{
    public const string SectionName = "Billing";

    public string PaymentProvider { get; set; } = "Razorpay";
    public int DefaultLinkExpiryDays { get; set; } = 3;
    public string? CallbackUrl { get; set; }
}
