using System;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Application.DTOs;

namespace Notifications.Application.Interfaces;

public interface IGymContactClient
{
    Task<GymContactDto?> GetGymContactAsync(
        Guid gymId,
        CancellationToken cancellationToken = default);
}
