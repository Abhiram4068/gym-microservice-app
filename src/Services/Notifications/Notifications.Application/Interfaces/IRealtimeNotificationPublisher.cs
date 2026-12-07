using System;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Application.DTOs;

namespace Notifications.Application.Interfaces;

public interface IRealtimeNotificationPublisher
{
    Task PublishToGymRoleAsync(
        Guid gymId,
        string role,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default);

    Task PublishToUserAsync(
        Guid userId,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default);
}
