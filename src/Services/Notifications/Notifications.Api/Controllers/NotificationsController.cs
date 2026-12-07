using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Common.Responses;
using GymPlatform.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.DTOs;
using Notifications.Application.Interfaces;

namespace Notifications.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly IInAppNotificationService _notificationService;

    public NotificationsController(IInAppNotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<InAppNotificationDto>>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetRecipientContext(out var userId, out var gymId, out var role))
        {
            return Unauthorized(ApiResponse<IReadOnlyList<InAppNotificationDto>>.Unauthorized("Missing recipient identity claims."));
        }

        var items = await _notificationService.GetForUserAsync(userId, gymId, role, unreadOnly, take, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<InAppNotificationDto>>.Ok(items));
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<int>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        if (!TryGetRecipientContext(out var userId, out var gymId, out var role))
        {
            return Unauthorized(ApiResponse<int>.Unauthorized("Missing recipient identity claims."));
        }

        var count = await _notificationService.GetUnreadCountAsync(userId, gymId, role, cancellationToken);
        return Ok(ApiResponse<int>.Ok(count));
    }

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken = default)
    {
        if (!TryGetRecipientContext(out var userId, out var gymId, out var role))
        {
            return Unauthorized(ApiResponse<bool>.Unauthorized("Missing recipient identity claims."));
        }

        var updated = await _notificationService.MarkAsReadAsync(id, userId, gymId, role, cancellationToken);
        if (!updated)
        {
            return NotFound(ApiResponse<bool>.NotFound("Notification not found."));
        }

        return Ok(ApiResponse<bool>.Ok(true));
    }

    [HttpPatch("read-all")]
    [ProducesResponseType(typeof(ApiResponse<int>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default)
    {
        if (!TryGetRecipientContext(out var userId, out var gymId, out var role))
        {
            return Unauthorized(ApiResponse<int>.Unauthorized("Missing recipient identity claims."));
        }

        var updatedCount = await _notificationService.MarkAllAsReadAsync(userId, gymId, role, cancellationToken);
        return Ok(ApiResponse<int>.Ok(updatedCount));
    }

    private bool TryGetRecipientContext(out Guid? userId, out Guid? gymId, out string? role)
    {
        var parsedUserId = User.GetUserId();
        userId = parsedUserId != Guid.Empty ? parsedUserId : null;

        gymId = User.TryGetGymId(out var parsedGymId) ? parsedGymId : null;
        role = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;

        return userId.HasValue || gymId.HasValue;
    }
}
