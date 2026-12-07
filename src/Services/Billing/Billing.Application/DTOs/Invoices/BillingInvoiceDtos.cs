using System;
using System.Collections.Generic;
using Billing.Domain.Enums;

namespace Billing.Application.DTOs.Invoices;

public record GetInvoicesRequestDto
{
    public string? Search { get; init; }
    public InvoiceStatus? Status { get; init; }
    public string? DueFilter { get; init; }
    public string? SortBy { get; init; } = "CreatedAt";
    public string? SortOrder { get; init; } = "desc";
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public record CreateOrResendPaymentLinkRequestDto
{
    public Guid? InvoiceId { get; init; }
    public Guid? MemberId { get; init; }
    public Guid? MembershipId { get; init; }
    public Guid? PlanId { get; init; }
    public InvoicePurpose? Purpose { get; init; }
    public string? MemberCode { get; init; }
    public string? MemberFullName { get; init; }
    public string? MemberEmail { get; init; }
    public string? MemberPhoneNumber { get; init; }
}

public record InvoiceLineDto
{
    public Guid Id { get; init; }
    public Guid PlanId { get; init; }
    public string PlanName { get; init; } = string.Empty;
    public int DurationValue { get; init; }
    public PlanDurationUnit DurationUnit { get; init; }
    public string DurationUnitName => DurationUnit.ToString();
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
}

public record PaymentSummaryDto
{
    public Guid Id { get; init; }
    public decimal Amount { get; init; }
    public PaymentStatus Status { get; init; }
    public string StatusName => Status.ToString();
    public string? RazorpayPaymentLinkId { get; init; }
    public string? RazorpayPaymentLinkUrl { get; init; }
    public string? RazorpayPaymentId { get; init; }
    public string? PaymentMethod { get; init; }
    public string? FailureReason { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public DateTimeOffset? PaidAtUtc { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record InvoiceDto
{
    public Guid Id { get; init; }
    public Guid GymId { get; init; }
    public Guid MemberId { get; init; }
    public Guid? MembershipId { get; init; }
    public string InvoiceNumber { get; init; } = string.Empty;
    public InvoicePurpose Purpose { get; init; }
    public string PurposeName => Purpose.ToString();
    public InvoiceStatus Status { get; init; }
    public string StatusName => Status.ToString();
    public decimal TotalAmount { get; init; }
    public DateTimeOffset DueAtUtc { get; init; }
    public DateTimeOffset? PaidAtUtc { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string MemberFullName { get; init; } = string.Empty;
    public string MemberEmail { get; init; } = string.Empty;
    public string MemberPhoneNumber { get; init; } = string.Empty;
    public string PlanName { get; init; } = string.Empty;
    public string? PaymentLinkUrl { get; init; }
    public string? RazorpayPaymentLinkId { get; init; }
    public string? RazorpayPaymentId { get; init; }
    public string? PaymentMethod { get; init; }
    public PaymentStatus? LatestPaymentStatus { get; init; }
    public string? LatestPaymentStatusName => LatestPaymentStatus?.ToString();
    public IReadOnlyList<InvoiceLineDto> Lines { get; init; } = Array.Empty<InvoiceLineDto>();
    public IReadOnlyList<PaymentSummaryDto> Payments { get; init; } = Array.Empty<PaymentSummaryDto>();
}

public record InvoicesSummaryDto
{
    public decimal TotalPendingAmount { get; init; }
    public int PendingCount { get; init; }
    public int OverdueCount { get; init; }
    public int PaidCount { get; init; }
    public decimal TotalCollectedAmount { get; init; }
}

public record PagedInvoicesResultDto
{
    public IReadOnlyList<InvoiceDto> Items { get; init; } = Array.Empty<InvoiceDto>();
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
    public InvoicesSummaryDto Summary { get; init; } = new();
}
