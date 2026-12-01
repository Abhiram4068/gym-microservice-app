using System;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Domain.Entities;

namespace Notifications.Application.Interfaces;

public interface IGymContactRepository
{
    Task<GymContact?> GetByGymIdAsync(Guid gymId, CancellationToken cancellationToken = default);
    Task UpsertAsync(GymContact contact, CancellationToken cancellationToken = default);
}
