using System;

namespace Notifications.Application.DTOs;

public sealed record InAppNotificationDto(
    Guid Id,
    Guid? GymId,
    string? TargetRole,
    Guid? RecipientUserId,
    string Title,
    string Message,
    string Type,
    string? ReferenceUrl,
    bool IsRead,
    DateTime? ReadAtUtc,
    DateTime CreatedAtUtc);
