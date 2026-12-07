using System;
using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public class InvoiceLine
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid PlanId { get; private set; }
    public string PlanName { get; private set; } = string.Empty;
    public int DurationValue { get; private set; }
    public PlanDurationUnit DurationUnit { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }

    public Invoice? Invoice { get; private set; }

    private InvoiceLine()
    {
    }

    internal static InvoiceLine CreateSnapshot(
        Guid invoiceId,
        Guid planId,
        string planName,
        int durationValue,
        PlanDurationUnit durationUnit,
        decimal unitPrice,
        int quantity = 1)
    {
        if (invoiceId == Guid.Empty) throw new ArgumentException("InvoiceId is required.", nameof(invoiceId));
        if (planId == Guid.Empty) throw new ArgumentException("PlanId is required.", nameof(planId));
        if (string.IsNullOrWhiteSpace(planName)) throw new ArgumentException("PlanName is required.", nameof(planName));
        if (durationValue <= 0) throw new ArgumentOutOfRangeException(nameof(durationValue));
        if (unitPrice <= 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));

        var roundedUnitPrice = decimal.Round(unitPrice, 2, MidpointRounding.AwayFromZero);

        return new InvoiceLine
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            PlanId = planId,
            PlanName = planName.Trim(),
            DurationValue = durationValue,
            DurationUnit = durationUnit,
            UnitPrice = roundedUnitPrice,
            Quantity = quantity,
            LineTotal = decimal.Round(roundedUnitPrice * quantity, 2, MidpointRounding.AwayFromZero)
        };
    }
}
