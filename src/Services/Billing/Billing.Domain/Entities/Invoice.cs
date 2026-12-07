using System;
using System.Collections.Generic;
using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public class Invoice
{
    public Guid Id { get; private set; }
    public Guid GymId { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid? MembershipId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public InvoicePurpose Purpose { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTimeOffset DueAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public ICollection<InvoiceLine> Lines { get; private set; } = new List<InvoiceLine>();
    public ICollection<Payment> Payments { get; private set; } = new List<Payment>();

    private Invoice()
    {
    }

    public static Invoice Create(
        Guid gymId,
        Guid memberId,
        Guid? membershipId,
        InvoicePurpose purpose,
        MembershipPlan plan,
        DateTimeOffset dueAtUtc,
        Guid? createdBy = null)
    {
        if (gymId == Guid.Empty) throw new ArgumentException("GymId is required.", nameof(gymId));
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (!Enum.IsDefined(purpose)) throw new ArgumentOutOfRangeException(nameof(purpose), "Invalid invoice purpose.");
        ArgumentNullException.ThrowIfNull(plan);

        var now = DateTimeOffset.UtcNow;
        var invoiceId = Guid.NewGuid();
        var invoiceNumber = $"INV-{now:yyyyMMdd}-{invoiceId.ToString("N")[..6].ToUpperInvariant()}";

        var line = InvoiceLine.CreateSnapshot(
            invoiceId,
            plan.Id,
            plan.Name,
            plan.DurationValue,
            plan.DurationUnit,
            plan.Price);

        var invoice = new Invoice
        {
            Id = invoiceId,
            GymId = gymId,
            MemberId = memberId,
            MembershipId = membershipId,
            InvoiceNumber = invoiceNumber,
            Purpose = purpose,
            Status = InvoiceStatus.Pending,
            TotalAmount = line.LineTotal,
            DueAtUtc = dueAtUtc,
            CreatedBy = createdBy,
            CreatedAt = now
        };

        invoice.Lines.Add(line);
        return invoice;
    }

    public void MarkPaid(DateTimeOffset paidAtUtc)
    {
        if (Status == InvoiceStatus.Paid) return;
        if (Status == InvoiceStatus.Void)
        {
            throw new InvalidOperationException("Cannot mark a voided invoice as paid.");
        }

        Status = InvoiceStatus.Paid;
        PaidAtUtc = paidAtUtc;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkExpired()
    {
        if (Status != InvoiceStatus.Pending) return;

        Status = InvoiceStatus.Expired;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReopenPending(DateTimeOffset newDueAtUtc)
    {
        if (Status == InvoiceStatus.Paid)
        {
            throw new InvalidOperationException("Cannot reopen a paid invoice.");
        }
        if (Status == InvoiceStatus.Void)
        {
            throw new InvalidOperationException("Cannot reopen a voided invoice.");
        }

        Status = InvoiceStatus.Pending;
        if (newDueAtUtc > DueAtUtc)
        {
            DueAtUtc = newDueAtUtc;
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
