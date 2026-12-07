using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Members.Application.Interfaces.Repositories;
using Members.Domain.Entities;
using Members.Domain.Enums;
using Members.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Members.Infrastructure.Repositories;

public class PlanSummaryRepository : IPlanSummaryRepository
{
    private readonly MembersDbContext _context;

    public PlanSummaryRepository(MembersDbContext context)
    {
        _context = context;
    }

    public async Task<PlanSummary?> GetByPlanIdAndGymIdAsync(
        Guid planId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PlanSummaries
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlanId == planId && p.GymId == gymId && !p.IsDeleted, cancellationToken);
    }

    public async Task UpsertAsync(PlanSummary summary, CancellationToken cancellationToken = default)
    {
        var existing = await _context.PlanSummaries
            .FirstOrDefaultAsync(p => p.PlanId == summary.PlanId, cancellationToken);

        if (existing is null)
        {
            await _context.PlanSummaries.AddAsync(summary, cancellationToken);
        }
        else if (summary.SyncedAtUtc >= existing.SyncedAtUtc)
        {
            existing.GymId = summary.GymId;
            existing.Name = summary.Name;
            existing.Description = summary.Description;
            existing.Perks = summary.Perks;
            existing.DurationValue = summary.DurationValue;
            existing.DurationUnit = summary.DurationUnit;
            existing.Price = summary.Price;
            existing.IsActive = summary.IsActive;
            existing.IsDeleted = summary.IsDeleted;
            existing.SyncedAtUtc = summary.SyncedAtUtc;
        }
    }
}

public class MembershipRepository : IMembershipRepository
{
    private readonly MembersDbContext _context;

    public MembershipRepository(MembersDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Membership membership, CancellationToken cancellationToken = default)
    {
        await _context.Memberships.AddAsync(membership, cancellationToken);
    }

    public async Task<Membership?> GetByIdAndGymIdForUpdateAsync(
        Guid membershipId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Memberships
            .FirstOrDefaultAsync(m => m.Id == membershipId && m.GymId == gymId, cancellationToken);
    }

    public async Task<Membership?> GetLatestPendingByMemberAndPlanForUpdateAsync(
        Guid memberId,
        Guid planId,
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Memberships
            .Where(m => m.GymId == gymId &&
                        m.MemberId == memberId &&
                        m.PlanId == planId &&
                        m.Status == MembershipStatus.PendingPayment)
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Membership?> GetLatestActiveByMemberAsync(
        Guid memberId,
        Guid gymId,
        Guid excludeMembershipId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Memberships
            .AsNoTracking()
            .Where(m => m.GymId == gymId &&
                        m.MemberId == memberId &&
                        m.Id != excludeMembershipId &&
                        m.Status == MembershipStatus.Active &&
                        m.EndDate != null)
            .OrderByDescending(m => m.EndDate)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
