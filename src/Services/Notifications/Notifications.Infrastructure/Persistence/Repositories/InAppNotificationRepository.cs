using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Notifications.Application.Interfaces;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Repositories;

public class InAppNotificationRepository : IInAppNotificationRepository
{
    private readonly NotificationsDbContext _dbContext;

    public InAppNotificationRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(InAppNotification notification, CancellationToken cancellationToken = default)
    {
        await _dbContext.InAppNotifications.AddAsync(notification, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InAppNotification>> GetForUserAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        bool unreadOnly = false,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.InAppNotifications
            .AsNoTracking()
            .Where(BuildRecipientFilter(userId, gymId, role));

        if (unreadOnly)
        {
            query = query.Where(x => !x.IsRead);
        }

        return await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.InAppNotifications
            .AsNoTracking()
            .Where(BuildRecipientFilter(userId, gymId, role))
            .CountAsync(x => !x.IsRead, cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(
        Guid id,
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.InAppNotifications
            .Where(BuildRecipientFilter(userId, gymId, role))
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (notification is null)
        {
            return false;
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _dbContext.InAppNotifications
            .Where(BuildRecipientFilter(userId, gymId, role))
            .Where(x => !x.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsRead, true)
                .SetProperty(x => x.ReadAtUtc, now),
                cancellationToken);
    }

    private static Expression<Func<InAppNotification, bool>> BuildRecipientFilter(
        Guid? userId,
        Guid? gymId,
        string? role)
    {
        return x =>
            (userId.HasValue && x.RecipientUserId == userId.Value) ||
            (gymId.HasValue && x.GymId == gymId.Value && (x.TargetRole == null || x.TargetRole == role));
    }
}
