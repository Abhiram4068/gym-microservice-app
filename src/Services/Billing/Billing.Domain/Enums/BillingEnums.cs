namespace Billing.Domain.Enums;

public enum InvoiceStatus
{
    Pending = 1,
    Paid = 2,
    Expired = 3,
    Void = 4
}

public enum PaymentStatus
{
    Created = 1,
    LinkSent = 2,
    Captured = 3,
    Failed = 4,
    Expired = 5,
    Refunded = 6
}

public enum InvoicePurpose
{
    InitialRegistration = 1,
    Renewal = 2,
    Manual = 3
}
