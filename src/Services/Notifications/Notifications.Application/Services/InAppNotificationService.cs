using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Notifications.Application.DTOs;
using Notifications.Application.Interfaces;
using Notifications.Domain.Entities;

namespace Notifications.Application.Services;

public class InAppNotificationService : IInAppNotificationService
{
    private readonly IInAppNotificationRepository _repository;
    private readonly IRealtimeNotificationPublisher _realtimePublisher;
    private readonly ILogger<InAppNotificationService> _logger;

    public InAppNotificationService(
        IInAppNotificationRepository repository,
        IRealtimeNotificationPublisher realtimePublisher,
        ILogger<InAppNotificationService> logger)
    {
        _repository = repository;
        _realtimePublisher = realtimePublisher;
        _logger = logger;
    }

    public async Task<InAppNotificationDto> CreateAndPublishAsync(
        Guid? gymId,
        string? targetRole,
        Guid? recipientUserId,
        string title,
        string message,
        string type,
        string? referenceUrl = null,
        CancellationToken cancellationToken = default)
    {
        var entity = new InAppNotification
        {
            Id = Guid.NewGuid(),
            GymId = gymId,
            TargetRole = targetRole,
            RecipientUserId = recipientUserId,
            Title = title,
            Message = message,
            Type = type,
            ReferenceUrl = referenceUrl,
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAsync(entity, cancellationToken);

        var dto = MapToDto(entity);

        //call the real-time publisher
        try
        {
            if (recipientUserId.HasValue)
            {
                await _realtimePublisher.PublishToUserAsync(recipientUserId.Value, dto, cancellationToken);
            }
            else if (gymId.HasValue && !string.IsNullOrWhiteSpace(targetRole))
            {
                await _realtimePublisher.PublishToGymRoleAsync(gymId.Value, targetRole, dto, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Saved in-app notification {NotificationId}, but failed to push via realtime publisher.",
                entity.Id);
        }

        return dto;
    }

    public async Task<IReadOnlyList<InAppNotificationDto>> GetForUserAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        bool unreadOnly = false,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetForUserAsync(userId, gymId, role, unreadOnly, take, cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public Task<int> GetUnreadCountAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetUnreadCountAsync(userId, gymId, role, cancellationToken);
    }

    public Task<bool> MarkAsReadAsync(
        Guid id,
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        return _repository.MarkAsReadAsync(id, userId, gymId, role, cancellationToken);
    }

    public Task<int> MarkAllAsReadAsync(
        Guid? userId,
        Guid? gymId,
        string? role,
        CancellationToken cancellationToken = default)
    {
        return _repository.MarkAllAsReadAsync(userId, gymId, role, cancellationToken);
    }

    private static InAppNotificationDto MapToDto(InAppNotification entity) =>
        new(
            entity.Id,
            entity.GymId,
            entity.TargetRole,
            entity.RecipientUserId,
            entity.Title,
            entity.Message,
            entity.Type,
            entity.ReferenceUrl,
            entity.IsRead,
            entity.ReadAtUtc,
            entity.CreatedAtUtc);
}
