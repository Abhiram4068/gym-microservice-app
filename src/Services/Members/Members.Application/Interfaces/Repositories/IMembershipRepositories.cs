using System;
using System.Threading;
using System.Threading.Tasks;
using Members.Domain.Entities;

namespace Members.Application.Interfaces.Repositories;

public interface IPlanSummaryRepository
{
    Task<PlanSummary?> GetByPlanIdAndGymIdAsync(Guid planId, Guid gymId, CancellationToken cancellationToken = default);
    Task UpsertAsync(PlanSummary summary, CancellationToken cancellationToken = default);
}

public interface IMembershipRepository
{
    Task AddAsync(Membership membership, CancellationToken cancellationToken = default);
    Task<Membership?> GetByIdAndGymIdForUpdateAsync(Guid membershipId, Guid gymId, CancellationToken cancellationToken = default);
    Task<Membership?> GetLatestPendingByMemberAndPlanForUpdateAsync(Guid memberId, Guid planId, Guid gymId, CancellationToken cancellationToken = default);
    Task<Membership?> GetLatestActiveByMemberAsync(Guid memberId, Guid gymId, Guid excludeMembershipId, CancellationToken cancellationToken = default);
}
