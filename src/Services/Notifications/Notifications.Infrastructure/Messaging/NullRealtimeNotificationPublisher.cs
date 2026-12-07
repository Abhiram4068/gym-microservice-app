using System;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Application.DTOs;
using Notifications.Application.Interfaces;

namespace Notifications.Infrastructure.Messaging;

internal sealed class NullRealtimeNotificationPublisher : IRealtimeNotificationPublisher
{
    public Task PublishToGymRoleAsync(
        Guid gymId,
        string role,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task PublishToUserAsync(
        Guid userId,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
