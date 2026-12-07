using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Domain.Entities;

namespace Notifications.Application.Interfaces;

public interface IInAppNotificationRepository
{
    Task AddAsync(InAppNotification notification, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InAppNotification>> GetForUserAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        bool unreadOnly = false,
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<bool> MarkAsReadAsync(
        Guid id,
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default);
}
