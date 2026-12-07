using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Application.Interfaces.Repositories;

public interface IMembershipPlanRepository
{
    Task<MembershipPlan?> GetByIdAndGymIdAsync(Guid id, Guid gymId, CancellationToken cancellationToken = default);
    Task<MembershipPlan?> GetByIdAndGymIdForUpdateAsync(Guid id, Guid gymId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<MembershipPlan> Items, int TotalCount)> GetPagedByGymIdAsync(
        Guid gymId,
        string? search,
        bool? isActive,
        string? sortBy,
        string? sortOrder,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(Guid gymId, string name, Guid? excludePlanId = null, CancellationToken cancellationToken = default);
    Task AddAsync(MembershipPlan plan, CancellationToken cancellationToken = default);
}

public interface IBillingMemberRepository
{
    Task<BillingMember?> GetByMemberIdAndGymIdAsync(Guid memberId, Guid gymId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, BillingMember>> GetByMemberIdsAsync(
        Guid gymId,
        IReadOnlyCollection<Guid> memberIds,
        CancellationToken cancellationToken = default);
    Task UpsertAsync(BillingMember member, CancellationToken cancellationToken = default);
    Task MarkDeletedAsync(Guid memberId, Guid gymId, DateTimeOffset deletedAtUtc, CancellationToken cancellationToken = default);
}

public sealed record InvoiceListSummary(
    decimal TotalPendingAmount,
    int PendingCount,
    int OverdueCount,
    int PaidCount,
    decimal TotalCollectedAmount);

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAndGymIdAsync(Guid invoiceId, Guid gymId, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByIdAndGymIdForUpdateAsync(Guid invoiceId, Guid gymId, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByMembershipIdForUpdateAsync(Guid gymId, Guid membershipId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Invoice> Items, int TotalCount, InvoiceListSummary Summary)> GetPagedByGymIdAsync(
        Guid gymId,
        string? search,
        InvoiceStatus? status,
        string? dueFilter,
        string? sortBy,
        string? sortOrder,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdForUpdateAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<Payment?> GetByRazorpayLinkIdForUpdateAsync(string paymentLinkId, CancellationToken cancellationToken = default);
    Task<Payment?> GetByRazorpayReferenceIdForUpdateAsync(string referenceId, CancellationToken cancellationToken = default);
    Task<bool> ExistsCapturedByRazorpayPaymentIdAsync(string razorpayPaymentId, CancellationToken cancellationToken = default);
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
}

public interface IWebhookReceiptRepository
{
    Task<bool> ExistsAsync(string provider, string providerEventId, CancellationToken cancellationToken = default);
    Task AddAsync(WebhookReceipt receipt, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
