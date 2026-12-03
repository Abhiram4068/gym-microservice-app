using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.Repositories;
using Billing.Domain.Entities;
using Billing.Infrastructure.Persistence;
using GymPlatform.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public class MembershipPlanRepository : IMembershipPlanRepository
{
    private readonly BillingDbContext _context;

    public MembershipPlanRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<MembershipPlan?> GetByIdAndGymIdAsync(Guid id, Guid gymId, CancellationToken cancellationToken = default)
    {
        return await _context.MembershipPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.GymId == gymId, cancellationToken);
    }

    public async Task<MembershipPlan?> GetByIdAndGymIdForUpdateAsync(Guid id, Guid gymId, CancellationToken cancellationToken = default)
    {
        return await _context.MembershipPlans
            .FirstOrDefaultAsync(p => p.Id == id && p.GymId == gymId, cancellationToken);
    }

    public async Task<(IReadOnlyList<MembershipPlan> Items, int TotalCount)> GetPagedByGymIdAsync(
        Guid gymId,
        string? search,
        bool? isActive,
        string? sortBy,
        string? sortOrder,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.MembershipPlans
            .Where(p => p.GymId == gymId);

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy?.ToLowerInvariant()) switch
        {
            "name" => isDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "price" => isDescending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "duration" => isDescending
                ? query.OrderByDescending(p => p.DurationUnit).ThenByDescending(p => p.DurationValue)
                : query.OrderBy(p => p.DurationUnit).ThenBy(p => p.DurationValue),
            "status" or "isactive" => isDescending
                ? query.OrderByDescending(p => p.IsActive)
                : query.OrderBy(p => p.IsActive),
            _ => isDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt)
        };

        var (page, size) = PaginationHelper.Normalize(pageNumber, pageSize);

        var items = await query
            .AsNoTracking()
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsByNameAsync(
        Guid gymId,
        string name,
        Guid? excludePlanId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLowerInvariant();

        var query = _context.MembershipPlans
            .Where(p => p.GymId == gymId && p.Name.ToLower() == normalized);

        if (excludePlanId.HasValue)
        {
            query = query.Where(p => p.Id != excludePlanId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(MembershipPlan plan, CancellationToken cancellationToken = default)
    {
        await _context.MembershipPlans.AddAsync(plan, cancellationToken);
    }
}

public class UnitOfWork : IUnitOfWork
{
    private readonly BillingDbContext _context;

    public UnitOfWork(BillingDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
