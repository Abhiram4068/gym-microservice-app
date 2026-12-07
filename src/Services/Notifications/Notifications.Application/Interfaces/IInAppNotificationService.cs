using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Notifications.Application.DTOs;

namespace Notifications.Application.Interfaces;

public interface IInAppNotificationService
{
    Task<InAppNotificationDto> CreateAndPublishAsync(
        Guid? gymId,
        string? targetRole,
        Guid? recipientUserId,
        string title,
        string message,
        string type,
        string? referenceUrl = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InAppNotificationDto>> GetForUserAsync(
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
