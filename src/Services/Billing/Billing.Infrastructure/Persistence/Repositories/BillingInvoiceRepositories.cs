using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.Repositories;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using GymPlatform.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public class BillingMemberRepository : IBillingMemberRepository
{
    private readonly BillingDbContext _context;

    public BillingMemberRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<BillingMember?> GetByMemberIdAndGymIdAsync(
        Guid memberId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MemberId == memberId && m.GymId == gymId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, BillingMember>> GetByMemberIdsAsync(
        Guid gymId,
        IReadOnlyCollection<Guid> memberIds,
        CancellationToken cancellationToken = default)
    {
        if (memberIds.Count == 0)
        {
            return new Dictionary<Guid, BillingMember>();
        }

        return await _context.BillingMembers
            .AsNoTracking()
            .Where(m => m.GymId == gymId && memberIds.Contains(m.MemberId))
            .ToDictionaryAsync(m => m.MemberId, cancellationToken);
    }

    public async Task UpsertAsync(BillingMember member, CancellationToken cancellationToken = default)
    {
        var existing = await _context.BillingMembers
            .FirstOrDefaultAsync(m => m.MemberId == member.MemberId, cancellationToken);

        if (existing is null)
        {
            await _context.BillingMembers.AddAsync(member, cancellationToken);
        }
        else
        {
            existing.UpdateContact(
                member.MemberCode,
                member.FullName,
                member.Email,
                member.PhoneNumber,
                member.SyncedAtUtc);
        }
    }

    public async Task MarkDeletedAsync(
        Guid memberId,
        Guid gymId,
        DateTimeOffset deletedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.BillingMembers
            .FirstOrDefaultAsync(m => m.MemberId == memberId && m.GymId == gymId, cancellationToken);

        existing?.MarkDeleted(deletedAtUtc);
    }
}

public class InvoiceRepository : IInvoiceRepository
{
    private readonly BillingDbContext _context;

    public InvoiceRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<Invoice?> GetByIdAndGymIdAsync(
        Guid invoiceId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invoiceId && i.GymId == gymId, cancellationToken);
    }

    public async Task<Invoice?> GetByIdAndGymIdForUpdateAsync(
        Guid invoiceId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == invoiceId && i.GymId == gymId, cancellationToken);
    }

    public async Task<Invoice?> GetByMembershipIdForUpdateAsync(
        Guid gymId,
        Guid membershipId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.GymId == gymId && i.MembershipId == membershipId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Invoice> Items, int TotalCount, InvoiceListSummary Summary)> GetPagedByGymIdAsync(
        Guid gymId,
        string? search,
        InvoiceStatus? status,
        string? dueFilter,
        string? sortBy,
        string? sortOrder,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // Compute gym-wide summary first (unaffected by table tab/search filters)
        var gymInvoicesQuery = _context.Invoices.AsNoTracking().Where(i => i.GymId == gymId);
        var pendingOrExpired = gymInvoicesQuery.Where(i => i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.Expired);
        var totalPendingAmount = await pendingOrExpired.SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m;
        var pendingCount = await pendingOrExpired.CountAsync(cancellationToken);
        var overdueCount = await pendingOrExpired.CountAsync(i => i.Status == InvoiceStatus.Expired || i.DueAtUtc < now, cancellationToken);
        var paidInvoices = gymInvoicesQuery.Where(i => i.Status == InvoiceStatus.Paid);
        var paidCount = await paidInvoices.CountAsync(cancellationToken);
        var totalCollectedAmount = await paidInvoices.SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m;
        var summary = new InvoiceListSummary(totalPendingAmount, pendingCount, overdueCount, paidCount, totalCollectedAmount);

        var query = gymInvoicesQuery;

        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(dueFilter))
        {
            switch (dueFilter.Trim().ToLowerInvariant())
            {
                case "due":
                    query = query.Where(i => i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.Expired);
                    break;
                case "overdue":
                    query = query.Where(i =>
                        (i.Status == InvoiceStatus.Pending && i.DueAtUtc < now) ||
                        i.Status == InvoiceStatus.Expired);
                    break;
                case "due_soon":
                    query = query.Where(i => i.Status == InvoiceStatus.Pending && i.DueAtUtc >= now);
                    break;
                case "paid":
                    query = query.Where(i => i.Status == InvoiceStatus.Paid);
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var matchingMemberIds = _context.BillingMembers
                .AsNoTracking()
                .Where(m => m.GymId == gymId &&
                            (m.FullName.Contains(term) ||
                             m.MemberCode.Contains(term) ||
                             m.Email.Contains(term) ||
                             m.PhoneNumber.Contains(term)))
                .Select(m => m.MemberId);

            query = query.Where(i =>
                i.InvoiceNumber.Contains(term) ||
                i.Lines.Any(l => l.PlanName.Contains(term)) ||
                matchingMemberIds.Contains(i.MemberId));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy?.ToLowerInvariant()) switch
        {
            "amount" or "totalamount" => isDescending
                ? query.OrderByDescending(i => i.TotalAmount)
                : query.OrderBy(i => i.TotalAmount),
            "dueat" or "duedate" => isDescending
                ? query.OrderByDescending(i => i.DueAtUtc)
                : query.OrderBy(i => i.DueAtUtc),
            "status" => isDescending
                ? query.OrderByDescending(i => i.Status)
                : query.OrderBy(i => i.Status),
            "invoicenumber" => isDescending
                ? query.OrderByDescending(i => i.InvoiceNumber)
                : query.OrderBy(i => i.InvoiceNumber),
            _ => isDescending
                ? query.OrderByDescending(i => i.CreatedAt)
                : query.OrderBy(i => i.CreatedAt)
        };

        var (page, size) = PaginationHelper.Normalize(pageNumber, pageSize);

        var items = await query
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount, summary);
    }

    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        await _context.Invoices.AddAsync(invoice, cancellationToken);
    }
}

public class PaymentRepository : IPaymentRepository
{
    private readonly BillingDbContext _context;

    public PaymentRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<Payment?> GetByIdForUpdateAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .Include(p => p.Invoice!)
            .ThenInclude(i => i.Lines)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
    }

    public async Task<Payment?> GetByRazorpayLinkIdForUpdateAsync(
        string paymentLinkId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .Include(p => p.Invoice!)
            .ThenInclude(i => i.Lines)
            .FirstOrDefaultAsync(p => p.RazorpayPaymentLinkId == paymentLinkId, cancellationToken);
    }

    public async Task<Payment?> GetByRazorpayReferenceIdForUpdateAsync(
        string referenceId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .Include(p => p.Invoice!)
            .ThenInclude(i => i.Lines)
            .FirstOrDefaultAsync(p => p.RazorpayReferenceId == referenceId, cancellationToken);
    }

    public async Task<bool> ExistsCapturedByRazorpayPaymentIdAsync(
        string razorpayPaymentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Payments
            .AsNoTracking()
            .AnyAsync(p => p.RazorpayPaymentId == razorpayPaymentId && p.Status == PaymentStatus.Captured, cancellationToken);
    }

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        await _context.Payments.AddAsync(payment, cancellationToken);
    }
}

public class WebhookReceiptRepository : IWebhookReceiptRepository
{
    private readonly BillingDbContext _context;

    public WebhookReceiptRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(
        string provider,
        string providerEventId,
        CancellationToken cancellationToken = default)
    {
        return await _context.WebhookReceipts
            .AsNoTracking()
            .AnyAsync(w => w.Provider == provider && w.ProviderEventId == providerEventId, cancellationToken);
    }

    public async Task AddAsync(WebhookReceipt receipt, CancellationToken cancellationToken = default)
    {
        await _context.WebhookReceipts.AddAsync(receipt, cancellationToken);
    }
}
