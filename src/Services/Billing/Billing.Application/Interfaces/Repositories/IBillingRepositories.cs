using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Billing.Domain.Entities;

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

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
